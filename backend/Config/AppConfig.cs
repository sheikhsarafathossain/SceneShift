using DotNetEnv;

namespace SceneShift.Api.Config;

public sealed class AppConfig
{
    public required string[] AllowedOrigins { get; init; }
    public required string LocalesDir { get; init; }
    public required string TrailerPlatesDir { get; init; }
    public required string DefaultLocale { get; init; }
    public required int DefaultPageSize { get; init; }
    public required int MaxPageSize { get; init; }
    public required string TrailerCacheDir { get; init; }
    public required int TrailerDurationSeconds { get; init; }
    public required int TrailerWidth { get; init; }
    public required int TrailerHeight { get; init; }
    public required int TrailerFps { get; init; }
    public string? FfmpegPath { get; init; }

    public static AppConfig LoadFromEnvironment(string contentRootPath)
    {
        var envFilePath = Path.Combine(contentRootPath, ".env");
        if (File.Exists(envFilePath))
        {
            Env.Load(envFilePath);
        }

        var allowedOriginsRaw = RequireEnv("ALLOWED_ORIGINS");
        var allowedOrigins = allowedOriginsRaw
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (allowedOrigins.Length == 0)
        {
            throw new InvalidOperationException("ALLOWED_ORIGINS must specify at least one origin.");
        }

        var localesDir = ResolvePath(contentRootPath, RequireEnv("LOCALES_DIR"));
        var trailerPlatesDir = ResolvePath(contentRootPath, RequireEnv("TRAILER_PLATES_DIR"));
        var trailerCacheDir = ResolvePath(contentRootPath, RequireEnv("TRAILER_CACHE_DIR"));
        Directory.CreateDirectory(trailerCacheDir);

        return new AppConfig
        {
            AllowedOrigins = allowedOrigins,
            LocalesDir = localesDir,
            TrailerPlatesDir = trailerPlatesDir,
            DefaultLocale = RequireEnv("DEFAULT_LOCALE"),
            DefaultPageSize = RequirePositiveInt("DEFAULT_PAGE_SIZE"),
            MaxPageSize = RequirePositiveInt("MAX_PAGE_SIZE"),
            TrailerCacheDir = trailerCacheDir,
            TrailerDurationSeconds = RequirePositiveInt("TRAILER_DURATION_SECONDS"),
            TrailerWidth = RequirePositiveInt("TRAILER_WIDTH"),
            TrailerHeight = RequirePositiveInt("TRAILER_HEIGHT"),
            TrailerFps = RequirePositiveInt("TRAILER_FPS"),
            FfmpegPath = Environment.GetEnvironmentVariable("FFMPEG_PATH")
        };
    }

    private static string RequireEnv(string key)
    {
        var value = Environment.GetEnvironmentVariable(key);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"Missing required environment variable: {key}");
        }
        return value.Trim();
    }

    private static int RequirePositiveInt(string key)
    {
        var raw = RequireEnv(key);
        if (!int.TryParse(raw, out var parsed) || parsed <= 0)
        {
            throw new InvalidOperationException($"Environment variable {key} must be a positive integer, got '{raw}'.");
        }
        return parsed;
    }

    private static string ResolvePath(string root, string configured) =>
        Path.IsPathRooted(configured) ? configured : Path.GetFullPath(Path.Combine(root, configured));
}
