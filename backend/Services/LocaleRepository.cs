using System.Text.Json;
using SceneShift.Api.Config;
using SceneShift.Api.Models;

namespace SceneShift.Api.Services;

public interface ILocaleRepository
{
    IReadOnlyList<LocaleInfoDto> GetAvailableLocales();
    LocaleDataset GetLocaleOrThrow(string? localeCode);
}

public sealed class LocaleRepository : ILocaleRepository
{
    private readonly Dictionary<string, LocaleDataset> _locales;
    private readonly string _defaultLocale;

    public LocaleRepository(AppConfig config)
    {
        if (!Directory.Exists(config.LocalesDir))
        {
            throw new DirectoryNotFoundException($"Locales directory not found: {config.LocalesDir}");
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var loaded = new Dictionary<string, LocaleDataset>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in Directory.EnumerateFiles(config.LocalesDir, "*.json", SearchOption.TopDirectoryOnly))
        {
            var json = File.ReadAllText(file);
            var dataset = JsonSerializer.Deserialize<LocaleDataset>(json, options)
                ?? throw new InvalidOperationException($"Failed to parse locale dataset: {file}");

            ValidateDataset(dataset, file);
            loaded[dataset.Code] = dataset;
        }

        if (loaded.Count == 0)
        {
            throw new InvalidOperationException($"No locale datasets found in {config.LocalesDir}");
        }

        if (!loaded.ContainsKey(config.DefaultLocale))
        {
            throw new InvalidOperationException(
                $"DEFAULT_LOCALE '{config.DefaultLocale}' was not found in {config.LocalesDir}.");
        }

        _locales = loaded;
        _defaultLocale = config.DefaultLocale;
    }

    public IReadOnlyList<LocaleInfoDto> GetAvailableLocales() =>
        _locales.Values
            .OrderBy(l => l.Code == _defaultLocale ? 0 : 1)
            .ThenBy(l => l.DisplayName, StringComparer.Ordinal)
            .Select(l => new LocaleInfoDto(l.Code, l.DisplayName, l.RegionBadge, l.TextDirection, l.Ui))
            .ToList();

    public LocaleDataset GetLocaleOrThrow(string? localeCode)
    {
        var key = string.IsNullOrWhiteSpace(localeCode) ? _defaultLocale : localeCode.Trim();
        if (_locales.TryGetValue(key, out var dataset))
        {
            return dataset;
        }

        throw new ArgumentException($"Unsupported locale '{key}'.");
    }

    private static void ValidateDataset(LocaleDataset d, string filePath)
    {
        if (string.IsNullOrWhiteSpace(d.Code) ||
            string.IsNullOrWhiteSpace(d.DisplayName) ||
            string.IsNullOrWhiteSpace(d.BogusLocale) ||
            d.Genres.Length == 0 ||
            d.TitlePatterns.Length == 0 ||
            d.TitleAdjectives.Length == 0 ||
            d.TitleNouns.Length == 0 ||
            d.ReviewOutlets.Length == 0 ||
            d.ReviewOpeners.Length == 0 ||
            d.ReviewMiddles.Length == 0 ||
            d.ReviewClosers.Length == 0 ||
            d.Ui.Count == 0)
        {
            throw new InvalidOperationException($"Locale dataset '{filePath}' is missing required fields.");
        }
    }
}
