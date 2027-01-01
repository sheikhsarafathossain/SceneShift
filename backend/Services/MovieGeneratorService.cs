using System.Globalization;
using Bogus;
using SceneShift.Api.Config;
using SceneShift.Api.Models;

namespace SceneShift.Api.Services;

public sealed record MovieCoreData(
    long SequenceIndex,
    string MediaType,
    string MediaTypeLabel,
    string Title,
    string[] Actors,
    string Director,
    int Year,
    string Genre,
    int RuntimeMinutes,
    IReadOnlyList<SeasonDto> Seasons,
    SeriesLabelsDto SeriesLabels,
    ulong TrailerSeed,
    string Tagline,
    string BillingPrefix,
    string DirectorPrefix,
    string ComingLabel
);

public interface IMovieGeneratorService
{
    MoviesPageResponse GeneratePage(string localeCode, ulong userSeed, string rawSeed, int page, int pageSize, double likesAvg, double reviewsAvg);
    IReadOnlyList<(long CatalogIndex, MovieCoreData Core)> GenerateMatchingPageCores(LocaleDataset locale, ulong userSeed, int page, int pageSize, double minLikes, double minReviews);
    MovieCoreData GenerateMovieCore(LocaleDataset locale, ulong userSeed, int page, long catalogIndex);
}

public sealed class MovieGeneratorService : IMovieGeneratorService
{
    private readonly ILocaleRepository _locales;
    private readonly AppConfig _config;

    public MovieGeneratorService(ILocaleRepository locales, AppConfig config)
    {
        _locales = locales;
        _config = config;
    }

    public MoviesPageResponse GeneratePage(
        string localeCode,
        ulong userSeed,
        string rawSeed,
        int page,
        int pageSize,
        double likesAvg,
        double reviewsAvg)
    {
        var locale = _locales.GetLocaleOrThrow(localeCode);
        var localeHash = DeterministicRng.HashLocale(locale.Code);
        var minLikes = Math.Clamp(likesAvg, 0.0, 10.0);
        var minReviews = Math.Clamp(reviewsAvg, 0.0, 10.0);

        var matches = FindMatchingCatalogEntries(localeHash, userSeed, page, pageSize, minLikes, minReviews);
        var items = new List<MovieDto>(pageSize);

        for (var i = 0; i < matches.Count; i++)
        {
            var (catalogIndex, likes, reviewCount) = matches[i];
            var sequenceIndex = ((long)(page - 1) * pageSize) + i + 1;
            var core = GenerateMovieCore(locale, userSeed, 1, catalogIndex);

            var reviews = GenerateReviews(locale, localeHash, userSeed, catalogIndex, core, reviewCount);
            var (paletteIdx, palette) = TrailerPaletteCatalog.SelectPaletteWithIndex(core.TrailerSeed);
            var localizedMood = locale.MoodLabels.Length > paletteIdx
                ? locale.MoodLabels[paletteIdx]
                : palette.MoodLabel;

            var encodedLocale = Uri.EscapeDataString(locale.Code);
            var encodedSeed = Uri.EscapeDataString(rawSeed);
            var querySuffix = $"locale={encodedLocale}&seed={encodedSeed}&page=1&index={catalogIndex}&v=9";

            var trailer = new TrailerMetadataDto(
                PosterUrl: $"/api/trailers/poster?{querySuffix}",
                VideoUrl: $"/api/trailers/video?{querySuffix}",
                Tagline: core.Tagline,
                DurationSeconds: _config.TrailerDurationSeconds,
                MoodLabel: localizedMood,
                PrimaryColorHex: palette.PrimaryHex,
                SecondaryColorHex: palette.SecondaryHex
            );

            items.Add(new MovieDto(
                SequenceIndex: sequenceIndex,
                MediaType: core.MediaType,
                MediaTypeLabel: core.MediaTypeLabel,
                Title: core.Title,
                Actors: core.Actors,
                Director: core.Director,
                Year: core.Year,
                Genre: core.Genre,
                RuntimeMinutes: core.RuntimeMinutes,
                Likes: likes,
                Reviews: reviews,
                Seasons: core.Seasons,
                SeriesLabels: core.SeriesLabels,
                Trailer: trailer
            ));
        }

        return new MoviesPageResponse(
            Locale: locale.Code,
            Seed: rawSeed,
            Page: page,
            PageSize: pageSize,
            LikesAvg: Math.Round(minLikes, 2),
            ReviewsAvg: Math.Round(minReviews, 2),
            Items: items
        );
    }

    public IReadOnlyList<(long CatalogIndex, MovieCoreData Core)> GenerateMatchingPageCores(
        LocaleDataset locale,
        ulong userSeed,
        int page,
        int pageSize,
        double minLikes,
        double minReviews)
    {
        var localeHash = DeterministicRng.HashLocale(locale.Code);
        var matches = FindMatchingCatalogEntries(
            localeHash,
            userSeed,
            page,
            pageSize,
            Math.Clamp(minLikes, 0.0, 10.0),
            Math.Clamp(minReviews, 0.0, 10.0));

        return matches
            .Select(m => (m.CatalogIndex, GenerateMovieCore(locale, userSeed, 1, m.CatalogIndex)))
            .ToList();
    }

    private static List<(long CatalogIndex, int Likes, int ReviewCount)> FindMatchingCatalogEntries(
        ulong localeHash,
        ulong userSeed,
        int page,
        int pageSize,
        double minLikes,
        double minReviews)
    {
        var skip = (long)(page - 1) * pageSize;
        var matched = 0L;
        var results = new List<(long CatalogIndex, int Likes, int ReviewCount)>(pageSize);

        for (long catalogIndex = 1; results.Count < pageSize; catalogIndex++)
        {
            var likesSeed = DeterministicRng.DeriveSeed(
                userSeed, localeHash, 1, catalogIndex, DeterministicRng.DomainLikes);
            var likes = DeterministicRng.SampleStaticCount(likesSeed);
            if (likes < minLikes) continue;

            var reviewCountSeed = DeterministicRng.DeriveSeed(
                userSeed, localeHash, 1, catalogIndex, DeterministicRng.DomainReviewCount);
            var reviewCount = DeterministicRng.SampleStaticCount(reviewCountSeed);
            if (reviewCount < minReviews) continue;

            if (matched >= skip)
            {
                results.Add((catalogIndex, likes, reviewCount));
            }
            matched++;
        }

        return results;
    }

    public MovieCoreData GenerateMovieCore(LocaleDataset locale, ulong userSeed, int page, long catalogIndex)
    {
        var localeHash = DeterministicRng.HashLocale(locale.Code);
        var coreSeed = DeterministicRng.DeriveSeed(
            userSeed, localeHash, 1, catalogIndex, DeterministicRng.DomainCore);
        var trailerSeed = DeterministicRng.DeriveSeed(
            userSeed, localeHash, 1, catalogIndex, DeterministicRng.DomainTrailer);

        var rng = new SeededSequence(coreSeed);
        var bogusFaker = new Faker(locale.BogusLocale)
        {
            Random = new Randomizer(DeterministicRng.ToBogusIntSeed(coreSeed))
        };

        var isSeries = rng.NextDouble() < 0.40;
        var mediaType = isSeries ? "series" : "movie";
        var mediaTypeLabel = isSeries ? locale.SeriesTypeLabel : locale.MovieTypeLabel;
        var title = BuildTitle(locale, rng);
        var actorCount = rng.NextInt(2, 5);
        var actors = new string[actorCount];
        for (var a = 0; a < actorCount; a++)
        {
            actors[a] = GenerateLocalizedPersonName(locale, bogusFaker);
        }

        var director = GenerateLocalizedPersonName(locale, bogusFaker);
        var year = rng.NextInt(1975, 2027);
        var genre = rng.Pick(locale.Genres);
        var runtimeMinutes = isSeries ? rng.NextInt(32, 64) : rng.NextInt(84, 168);

        var seriesLabels = new SeriesLabelsDto(
            SeasonLabel: locale.SeasonLabel,
            SeasonsPluralLabel: locale.SeasonsPluralLabel,
            EpisodeLabel: locale.EpisodeLabel,
            EpisodesPluralLabel: locale.EpisodesPluralLabel
        );

        var seasons = isSeries ? BuildSeasons(locale, year, rng) : Array.Empty<SeasonDto>();

        var trailerRng = new SeededSequence(trailerSeed);
        var tagline = trailerRng.Pick(locale.TrailerTaglines);

        return new MovieCoreData(
            SequenceIndex: catalogIndex,
            MediaType: mediaType,
            MediaTypeLabel: mediaTypeLabel,
            Title: title,
            Actors: actors,
            Director: director,
            Year: year,
            Genre: genre,
            RuntimeMinutes: runtimeMinutes,
            Seasons: seasons,
            SeriesLabels: seriesLabels,
            TrailerSeed: trailerSeed,
            Tagline: tagline,
            BillingPrefix: locale.TrailerBillingPrefix,
            DirectorPrefix: locale.TrailerDirectorPrefix,
            ComingLabel: locale.TrailerComingLabel
        );
    }

    private static IReadOnlyList<SeasonDto> BuildSeasons(LocaleDataset locale, int startYear, SeededSequence rng)
    {
        var seasonCount = rng.NextInt(1, 6);
        var seasons = new List<SeasonDto>(seasonCount);

        for (var s = 1; s <= seasonCount; s++)
        {
            var episodeCount = rng.NextInt(6, 11);
            var episodes = new List<EpisodeDto>(episodeCount);
            for (var e = 1; e <= episodeCount; e++)
            {
                var epTitle = BuildFromPattern(locale, rng.Pick(locale.EpisodePatterns), rng);
                episodes.Add(new EpisodeDto(
                    EpisodeNumber: e,
                    Title: epTitle,
                    RuntimeMinutes: rng.NextInt(34, 62)
                ));
            }

            var seasonSubtitle = locale.SeriesSubtitleTemplates.Length > 0
                ? rng.Pick(locale.SeriesSubtitleTemplates)
                : $"{locale.SeasonLabel} {s}";

            seasons.Add(new SeasonDto(
                SeasonNumber: s,
                Title: $"{locale.SeasonLabel} {s}: {seasonSubtitle}",
                ReleaseYear: Math.Min(2026, startYear + (s - 1)),
                EpisodeCount: episodeCount,
                Episodes: episodes
            ));
        }

        return seasons;
    }

    private static string GenerateLocalizedPersonName(LocaleDataset locale, Faker faker)
    {
        if (locale.FirstNames is { Length: > 0 } firsts && locale.LastNames is { Length: > 0 } lasts)
        {
            return $"{faker.PickRandom(firsts)} {faker.PickRandom(lasts)}";
        }
        return faker.Name.FullName();
    }

    private static string BuildTitle(LocaleDataset locale, SeededSequence rng) =>
        BuildFromPattern(locale, rng.Pick(locale.TitlePatterns), rng);

    private static string BuildFromPattern(LocaleDataset locale, string pattern, SeededSequence rng)
    {
        var adj = rng.Pick(locale.TitleAdjectives);
        var noun = rng.Pick(locale.TitleNouns);
        var verb = locale.TitleVerbs.Length > 0 ? rng.Pick(locale.TitleVerbs) : adj;
        var place = locale.TitlePlaces.Length > 0 ? rng.Pick(locale.TitlePlaces) : noun;
        var suffix = locale.TitleSuffixes.Length > 0 ? rng.Pick(locale.TitleSuffixes) : string.Empty;
        var tagline = rng.Pick(locale.TrailerTaglines);

        var raw = pattern
            .Replace("{adj}", adj, StringComparison.Ordinal)
            .Replace("{noun}", noun, StringComparison.Ordinal)
            .Replace("{verb}", verb, StringComparison.Ordinal)
            .Replace("{place}", place, StringComparison.Ordinal)
            .Replace("{suffix}", suffix, StringComparison.Ordinal)
            .Replace("{tagline}", CultureInfo.InvariantCulture.TextInfo.ToTitleCase(tagline.ToLowerInvariant()), StringComparison.Ordinal);

        return raw.Trim();
    }

    private static IReadOnlyList<ReviewDto> GenerateReviews(
        LocaleDataset locale,
        ulong localeHash,
        ulong userSeed,
        long catalogIndex,
        MovieCoreData core,
        int reviewCount)
    {
        if (reviewCount <= 0)
        {
            return Array.Empty<ReviewDto>();
        }

        var list = new List<ReviewDto>(reviewCount);
        for (var r = 0; r < reviewCount; r++)
        {
            var reviewSeed = DeterministicRng.DeriveSeed(
                userSeed,
                localeHash,
                1,
                catalogIndex,
                DeterministicRng.DomainReviewItemBase + (ulong)r);

            var rng = new SeededSequence(reviewSeed);
            var faker = new Faker(locale.BogusLocale)
            {
                Random = new Randomizer(DeterministicRng.ToBogusIntSeed(reviewSeed))
            };

            var author = GenerateLocalizedPersonName(locale, faker);
            var outlet = rng.Pick(locale.ReviewOutlets);
            var opener = rng.Pick(locale.ReviewOpeners);
            var leadActor = core.Actors[rng.NextInt(0, core.Actors.Length)];
            var middle = rng.Pick(locale.ReviewMiddles).Replace("{actor}", leadActor, StringComparison.Ordinal);
            var closer = rng.Pick(locale.ReviewClosers);
            var rating = Math.Round(2.5 + rng.NextDouble() * 2.5, 1);

            list.Add(new ReviewDto(
                Id: $"rev-{catalogIndex}-{r + 1}",
                Author: author,
                Outlet: outlet,
                Rating: rating,
                Text: $"{opener}, {middle}. {closer}"
            ));
        }

        return list;
    }
}
