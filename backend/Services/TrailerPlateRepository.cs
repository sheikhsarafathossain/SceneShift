using SceneShift.Api.Config;
using SkiaSharp;

namespace SceneShift.Api.Services;

public interface ITrailerPlateRepository
{
    int Count { get; }
    SKImage? GetPlate(int index);
}

public sealed class TrailerPlateRepository : ITrailerPlateRepository, IDisposable
{
    private readonly List<SKImage> _plates = [];

    public int Count => _plates.Count;

    public TrailerPlateRepository(AppConfig config, ILogger<TrailerPlateRepository> logger)
    {
        if (!Directory.Exists(config.TrailerPlatesDir))
        {
            logger.LogWarning("Trailer plates directory not found: {Dir}", config.TrailerPlatesDir);
            return;
        }

        string[] extensions = [".jpg", ".jpeg", ".png", ".webp"];
        var files = Directory.EnumerateFiles(config.TrailerPlatesDir, "*.*", SearchOption.TopDirectoryOnly)
            .Where(f => extensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var file in files)
        {
            using var stream = File.OpenRead(file);
            using var sourceImage = SKImage.FromEncodedData(stream);
            if (sourceImage is null) continue;

            using var surface = SKSurface.Create(new SKImageInfo(1280, 720, SKColorType.Bgra8888, SKAlphaType.Premul));
            using var paint = new SKPaint { IsAntialias = true };
            surface.Canvas.DrawImage(
                sourceImage,
                new SKRect(0, 0, 1280, 720),
                new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear),
                paint);
            _plates.Add(surface.Snapshot());
        }

        logger.LogInformation("Loaded {Count} 35mm trailer plates from {Dir}.", _plates.Count, config.TrailerPlatesDir);
    }

    public SKImage? GetPlate(int index)
    {
        if (_plates.Count == 0) return null;
        var safeIdx = ((index % _plates.Count) + _plates.Count) % _plates.Count;
        return _plates[safeIdx];
    }

    public void Dispose()
    {
        foreach (var plate in _plates)
        {
            plate.Dispose();
        }
        _plates.Clear();
    }
}
