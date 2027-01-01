using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using SceneShift.Api.Config;
using SceneShift.Api.Models;
using SkiaSharp;

namespace SceneShift.Api.Services;

public interface ITrailerMediaService
{
    bool IsFfmpegAvailable { get; }
    byte[] RenderPoster(LocaleDataset locale, ulong userSeed, int page, long sequenceIndex);
    Task<string> GetOrRenderTrailerMp4Async(LocaleDataset locale, ulong userSeed, int page, long sequenceIndex, CancellationToken ct);
    Task<byte[]> BuildPageTrailersZipAsync(LocaleDataset locale, ulong userSeed, int page, int pageSize, double likesAvg, double reviewsAvg, CancellationToken ct);
}

public sealed class TrailerMediaService : ITrailerMediaService
{
    private readonly AppConfig _config;
    private readonly IMovieGeneratorService _movieGenerator;
    private readonly ITrailerPlateRepository _plates;
    private readonly ILogger<TrailerMediaService> _logger;
    private readonly string? _ffmpegExePath;
    private readonly ConcurrentDictionary<string, Lazy<Task<string>>> _inFlightRenders = new();
    private readonly SemaphoreSlim _renderConcurrency = new(Math.Max(2, Environment.ProcessorCount / 2));

    public bool IsFfmpegAvailable => !string.IsNullOrEmpty(_ffmpegExePath);

    public TrailerMediaService(
        AppConfig config,
        IMovieGeneratorService movieGenerator,
        ITrailerPlateRepository plates,
        ILogger<TrailerMediaService> logger)
    {
        _config = config;
        _movieGenerator = movieGenerator;
        _plates = plates;
        _logger = logger;
        _ffmpegExePath = ResolveFfmpegPath(config.FfmpegPath);
        if (_ffmpegExePath is null)
        {
            _logger.LogWarning("FFmpeg executable not found. MP4 trailer rendering will fail until FFMPEG_PATH is configured.");
        }
    }

    public byte[] RenderPoster(LocaleDataset locale, ulong userSeed, int page, long sequenceIndex)
    {
        var core = _movieGenerator.GenerateMovieCore(locale, userSeed, page, sequenceIndex);
        return TrailerSceneComposer.RenderFreezeFrameJpeg(core, _plates, 960, 540);
    }

    public Task<string> GetOrRenderTrailerMp4Async(
        LocaleDataset locale,
        ulong userSeed,
        int page,
        long sequenceIndex,
        CancellationToken ct)
    {
        var cacheKey = BuildCacheKey(locale.Code, userSeed, page, sequenceIndex);
        var mp4Path = Path.Combine(_config.TrailerCacheDir, $"{cacheKey}.mp4");

        if (File.Exists(mp4Path) && new FileInfo(mp4Path).Length > 0)
        {
            return Task.FromResult(mp4Path);
        }

        var lazyTask = _inFlightRenders.GetOrAdd(
            cacheKey,
            _ => new Lazy<Task<string>>(() => RenderMp4InternalAsync(locale, userSeed, page, sequenceIndex, mp4Path, cacheKey)));

        return WaitWithCleanupAsync(cacheKey, lazyTask.Value, ct);
    }

    public async Task<byte[]> BuildPageTrailersZipAsync(
        LocaleDataset locale,
        ulong userSeed,
        int page,
        int pageSize,
        double likesAvg,
        double reviewsAvg,
        CancellationToken ct)
    {
        var matches = _movieGenerator.GenerateMatchingPageCores(locale, userSeed, page, pageSize, likesAvg, reviewsAvg);
        var renderTasks = matches
            .Select(m => RenderForZipAsync(locale, userSeed, 1, m.CatalogIndex, m.Core, ct))
            .ToList();

        var items = await Task.WhenAll(renderTasks);

        using var zipStream = new MemoryStream();
        using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var usedNames = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (var (core, mp4Path) in items)
            {
                var baseName = SanitizeFileName(core.Title);
                if (usedNames.TryGetValue(baseName, out var count))
                {
                    usedNames[baseName] = count + 1;
                    baseName = $"{baseName} ({count + 1})";
                }
                else
                {
                    usedNames[baseName] = 1;
                }

                var entry = archive.CreateEntry($"{baseName}.mp4", CompressionLevel.NoCompression);
                await using var entryStream = entry.Open();
                await using var fileStream = File.OpenRead(mp4Path);
                await fileStream.CopyToAsync(entryStream, ct);
            }
        }

        return zipStream.ToArray();
    }

    private async Task<(MovieCoreData Core, string Mp4Path)> RenderForZipAsync(
        LocaleDataset locale,
        ulong userSeed,
        int page,
        long seqIndex,
        MovieCoreData core,
        CancellationToken ct)
    {
        var path = await GetOrRenderTrailerMp4Async(locale, userSeed, page, seqIndex, ct);
        return (core, path);
    }

    private async Task<string> WaitWithCleanupAsync(string cacheKey, Task<string> renderTask, CancellationToken ct)
    {
        try
        {
            return await renderTask.WaitAsync(ct);
        }
        finally
        {
            if (renderTask.IsCompleted)
            {
                _inFlightRenders.TryRemove(cacheKey, out _);
            }
        }
    }

    private async Task<string> RenderMp4InternalAsync(
        LocaleDataset locale,
        ulong userSeed,
        int page,
        long sequenceIndex,
        string finalMp4Path,
        string cacheKey)
    {
        if (_ffmpegExePath is null)
        {
            throw new InvalidOperationException("FFmpeg executable is unavailable on the server.");
        }

        await _renderConcurrency.WaitAsync();
        var tempWavPath = Path.Combine(_config.TrailerCacheDir, $"{cacheKey}_{Guid.NewGuid():N}.wav");
        var tempMp4Path = Path.Combine(_config.TrailerCacheDir, $"{cacheKey}_{Guid.NewGuid():N}.tmp.mp4");

        try
        {
            if (File.Exists(finalMp4Path) && new FileInfo(finalMp4Path).Length > 0)
            {
                return finalMp4Path;
            }

            var core = _movieGenerator.GenerateMovieCore(locale, userSeed, page, sequenceIndex);
            var recipe = TrailerSceneComposer.BuildRecipe(core.TrailerSeed, _plates.Count);
            var wavBytes = TrailerAudioSynthesizer.SynthesizeTrailerWav(core.TrailerSeed, _config.TrailerDurationSeconds);
            await File.WriteAllBytesAsync(tempWavPath, wavBytes);

            var width = _config.TrailerWidth;
            var height = _config.TrailerHeight;
            var fps = _config.TrailerFps;
            var duration = _config.TrailerDurationSeconds;
            var totalFrames = duration * fps;

            var args = $"-y -loglevel error -f rawvideo -pixel_format bgra -video_size {width}x{height} -framerate {fps} -i pipe:0 " +
                       $"-i \"{tempWavPath}\" -c:v libx264 -preset ultrafast -crf 24 -pix_fmt yuv420p " +
                       $"-c:a aac -b:a 128k -shortest -movflags +faststart \"{tempMp4Path}\"";

            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = _ffmpegExePath,
                    Arguments = args,
                    UseShellExecute = false,
                    RedirectStandardInput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };

            process.Start();
            var stderrTask = process.StandardError.ReadToEndAsync();

            var imageInfo = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
            using var surface = SKSurface.Create(imageInfo);
            var frameByteCount = width * height * 4;
            var frameBuffer = new byte[frameByteCount];

            for (var f = 0; f < totalFrames; f++)
            {
                var timeSeconds = (float)f / fps;
                TrailerSceneComposer.RenderFrame(surface.Canvas, width, height, core, recipe, _plates, timeSeconds, duration);

                using var pixmap = surface.PeekPixels();
                Marshal.Copy(pixmap.GetPixels(), frameBuffer, 0, frameByteCount);
                await process.StandardInput.BaseStream.WriteAsync(frameBuffer);
            }

            await process.StandardInput.BaseStream.FlushAsync();
            process.StandardInput.Close();

            await process.WaitForExitAsync();
            var stderr = await stderrTask;

            if (process.ExitCode != 0 || !File.Exists(tempMp4Path))
            {
                throw new InvalidOperationException($"FFmpeg failed (exit {process.ExitCode}): {stderr}");
            }

            File.Move(tempMp4Path, finalMp4Path, overwrite: true);
            return finalMp4Path;
        }
        finally
        {
            TryDeleteFile(tempWavPath);
            TryDeleteFile(tempMp4Path);
            _renderConcurrency.Release();
        }
    }

    private static string BuildCacheKey(string localeCode, ulong userSeed, int page, long sequenceIndex)
    {
        var raw = $"{localeCode}|{userSeed}|{page}|{sequenceIndex}|v9";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(hash[..12]).ToLowerInvariant();
    }

    private static string SanitizeFileName(string title)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(title.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "Movie_Trailer" : cleaned;
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch
        {
            // Ignore cleanup errors for temporary render files.
        }
    }

    private static string? ResolveFfmpegPath(string? configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath) && File.Exists(configuredPath))
        {
            return configuredPath;
        }

        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "ffmpeg", "ffmpeg.exe"),
            Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe"),
            Path.Combine(AppContext.BaseDirectory, "ffmpeg")
        ];

        foreach (var c in candidates)
        {
            if (File.Exists(c)) return c;
        }

        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var dir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var exe = Path.Combine(dir.Trim(), OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg");
            if (File.Exists(exe)) return exe;
        }

        return null;
    }
}
