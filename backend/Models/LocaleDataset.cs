using System.Text.Json.Serialization;

namespace SceneShift.Api.Models;

public sealed class LocaleDataset
{
    [JsonPropertyName("code")]
    public required string Code { get; init; }

    [JsonPropertyName("displayName")]
    public required string DisplayName { get; init; }

    [JsonPropertyName("bogusLocale")]
    public required string BogusLocale { get; init; }

    [JsonPropertyName("regionBadge")]
    public required string RegionBadge { get; init; }

    [JsonPropertyName("textDirection")]
    public string TextDirection { get; init; } = "ltr";

    [JsonPropertyName("firstNames")]
    public string[]? FirstNames { get; init; }

    [JsonPropertyName("lastNames")]
    public string[]? LastNames { get; init; }

    [JsonPropertyName("genres")]
    public required string[] Genres { get; init; }

    [JsonPropertyName("titlePatterns")]
    public required string[] TitlePatterns { get; init; }

    [JsonPropertyName("titleAdjectives")]
    public required string[] TitleAdjectives { get; init; }

    [JsonPropertyName("titleNouns")]
    public required string[] TitleNouns { get; init; }

    [JsonPropertyName("titleVerbs")]
    public required string[] TitleVerbs { get; init; }

    [JsonPropertyName("titlePlaces")]
    public required string[] TitlePlaces { get; init; }

    [JsonPropertyName("titleSuffixes")]
    public required string[] TitleSuffixes { get; init; }

    [JsonPropertyName("trailerTaglines")]
    public required string[] TrailerTaglines { get; init; }

    [JsonPropertyName("trailerBillingPrefix")]
    public required string TrailerBillingPrefix { get; init; }

    [JsonPropertyName("trailerDirectorPrefix")]
    public required string TrailerDirectorPrefix { get; init; }

    [JsonPropertyName("trailerComingLabel")]
    public required string TrailerComingLabel { get; init; }

    [JsonPropertyName("movieTypeLabel")]
    public required string MovieTypeLabel { get; init; }

    [JsonPropertyName("seriesTypeLabel")]
    public required string SeriesTypeLabel { get; init; }

    [JsonPropertyName("seasonLabel")]
    public required string SeasonLabel { get; init; }

    [JsonPropertyName("seasonsPluralLabel")]
    public required string SeasonsPluralLabel { get; init; }

    [JsonPropertyName("episodeLabel")]
    public required string EpisodeLabel { get; init; }

    [JsonPropertyName("episodesPluralLabel")]
    public required string EpisodesPluralLabel { get; init; }

    [JsonPropertyName("seriesSubtitleTemplates")]
    public required string[] SeriesSubtitleTemplates { get; init; }

    [JsonPropertyName("episodePatterns")]
    public required string[] EpisodePatterns { get; init; }

    [JsonPropertyName("reviewOutlets")]
    public required string[] ReviewOutlets { get; init; }

    [JsonPropertyName("reviewOpeners")]
    public required string[] ReviewOpeners { get; init; }

    [JsonPropertyName("reviewMiddles")]
    public required string[] ReviewMiddles { get; init; }

    [JsonPropertyName("reviewClosers")]
    public required string[] ReviewClosers { get; init; }

    [JsonPropertyName("moodLabels")]
    public required string[] MoodLabels { get; init; }

    [JsonPropertyName("ui")]
    public required Dictionary<string, string> Ui { get; init; }
}
