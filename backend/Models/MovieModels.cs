namespace SceneShift.Api.Models;

public sealed record LocaleInfoDto(
    string Code,
    string DisplayName,
    string RegionBadge,
    string TextDirection,
    IReadOnlyDictionary<string, string> Ui
);

public sealed record ReviewDto(
    string Id,
    string Author,
    string Outlet,
    double Rating,
    string Text
);

public sealed record TrailerMetadataDto(
    string PosterUrl,
    string VideoUrl,
    string Tagline,
    int DurationSeconds,
    string MoodLabel,
    string PrimaryColorHex,
    string SecondaryColorHex
);

public sealed record EpisodeDto(
    int EpisodeNumber,
    string Title,
    int RuntimeMinutes
);

public sealed record SeasonDto(
    int SeasonNumber,
    string Title,
    int ReleaseYear,
    int EpisodeCount,
    IReadOnlyList<EpisodeDto> Episodes
);

public sealed record MovieDto(
    long SequenceIndex,
    string MediaType,
    string MediaTypeLabel,
    string Title,
    string[] Actors,
    string Director,
    int Year,
    string Genre,
    int RuntimeMinutes,
    int Likes,
    IReadOnlyList<ReviewDto> Reviews,
    IReadOnlyList<SeasonDto> Seasons,
    SeriesLabelsDto SeriesLabels,
    TrailerMetadataDto Trailer
);

public sealed record SeriesLabelsDto(
    string SeasonLabel,
    string SeasonsPluralLabel,
    string EpisodeLabel,
    string EpisodesPluralLabel
);

public sealed record MoviesPageResponse(
    string Locale,
    string Seed,
    int Page,
    int PageSize,
    double LikesAvg,
    double ReviewsAvg,
    IReadOnlyList<MovieDto> Items
);
