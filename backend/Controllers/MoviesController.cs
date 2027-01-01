using Microsoft.AspNetCore.Mvc;
using SceneShift.Api.Config;
using SceneShift.Api.Models;
using SceneShift.Api.Services;

namespace SceneShift.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class MoviesController : ControllerBase
{
    private readonly ILocaleRepository _locales;
    private readonly IMovieGeneratorService _generator;
    private readonly ITrailerMediaService _media;
    private readonly AppConfig _config;

    public MoviesController(
        ILocaleRepository locales,
        IMovieGeneratorService generator,
        ITrailerMediaService media,
        AppConfig config)
    {
        _locales = locales;
        _generator = generator;
        _media = media;
        _config = config;
    }

    [HttpGet("locales")]
    public ActionResult<IReadOnlyList<LocaleInfoDto>> GetLocales() =>
        Ok(_locales.GetAvailableLocales());

    [HttpGet("movies")]
    public ActionResult<MoviesPageResponse> GetMovies(
        [FromQuery] string? locale,
        [FromQuery] string? seed,
        [FromQuery] int page = 1,
        [FromQuery] int? pageSize = null,
        [FromQuery] double likesAvg = 0,
        [FromQuery] double reviewsAvg = 0)
    {
        if (page < 1)
        {
            return BadRequest(new { error = "Page must be >= 1." });
        }

        var resolvedPageSize = pageSize ?? _config.DefaultPageSize;
        if (resolvedPageSize < 1 || resolvedPageSize > _config.MaxPageSize)
        {
            return BadRequest(new { error = $"pageSize must be between 1 and {_config.MaxPageSize}." });
        }

        if (double.IsNaN(likesAvg) || likesAvg < 0 || likesAvg > 10 ||
            double.IsNaN(reviewsAvg) || reviewsAvg < 0 || reviewsAvg > 10)
        {
            return BadRequest(new { error = "likesAvg and reviewsAvg must be between 0 and 10." });
        }

        if (!DeterministicRng.TryParseSeed(seed, out var parsedSeed))
        {
            return BadRequest(new { error = "A valid seed value is required." });
        }

        try
        {
            var result = _generator.GeneratePage(
                locale ?? _config.DefaultLocale,
                parsedSeed,
                seed!.Trim(),
                page,
                resolvedPageSize,
                likesAvg,
                reviewsAvg);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("movies/export")]
    public async Task<IActionResult> ExportPageTrailersZip(
        [FromQuery] string? locale,
        [FromQuery] string? seed,
        [FromQuery] int page = 1,
        [FromQuery] int? pageSize = null,
        [FromQuery] double likesAvg = 0,
        [FromQuery] double reviewsAvg = 0,
        CancellationToken ct = default)
    {
        if (page < 1)
        {
            return BadRequest(new { error = "Page must be >= 1." });
        }

        var resolvedPageSize = pageSize ?? _config.DefaultPageSize;
        if (resolvedPageSize < 1 || resolvedPageSize > _config.MaxPageSize)
        {
            return BadRequest(new { error = $"pageSize must be between 1 and {_config.MaxPageSize}." });
        }

        if (!DeterministicRng.TryParseSeed(seed, out var parsedSeed))
        {
            return BadRequest(new { error = "A valid seed value is required." });
        }

        if (!_media.IsFfmpegAvailable)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "Trailer video encoder is not available." });
        }

        try
        {
            var dataset = _locales.GetLocaleOrThrow(locale ?? _config.DefaultLocale);
            var zipBytes = await _media.BuildPageTrailersZipAsync(dataset, parsedSeed, page, resolvedPageSize, likesAvg, reviewsAvg, ct);
            var fileName = $"sceneshift-{dataset.Code}-seed-{seed!.Trim()}-page-{page}.zip";
            return File(zipBytes, "application/zip", fileName);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
