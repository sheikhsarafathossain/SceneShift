using Microsoft.AspNetCore.Mvc;
using SceneShift.Api.Config;
using SceneShift.Api.Services;

namespace SceneShift.Api.Controllers;

[ApiController]
[Route("api/trailers")]
public sealed class TrailersController : ControllerBase
{
    private readonly ILocaleRepository _locales;
    private readonly ITrailerMediaService _media;
    private readonly AppConfig _config;

    public TrailersController(
        ILocaleRepository locales,
        ITrailerMediaService media,
        AppConfig config)
    {
        _locales = locales;
        _media = media;
        _config = config;
    }

    [HttpGet("poster")]
    public IActionResult GetPoster(
        [FromQuery] string? locale,
        [FromQuery] string? seed,
        [FromQuery] int page = 1,
        [FromQuery] long index = 1)
    {
        if (page < 1 || index < 1 || !DeterministicRng.TryParseSeed(seed, out var parsedSeed))
        {
            return BadRequest(new { error = "Valid locale, seed, page, and index are required." });
        }

        try
        {
            var dataset = _locales.GetLocaleOrThrow(locale ?? _config.DefaultLocale);
            var jpeg = _media.RenderPoster(dataset, parsedSeed, page, index);
            Response.Headers.CacheControl = "public, max-age=3600";
            return File(jpeg, "image/jpeg");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("video")]
    public async Task<IActionResult> GetTrailerVideo(
        [FromQuery] string? locale,
        [FromQuery] string? seed,
        [FromQuery] int page = 1,
        [FromQuery] long index = 1,
        CancellationToken ct = default)
    {
        if (page < 1 || index < 1 || !DeterministicRng.TryParseSeed(seed, out var parsedSeed))
        {
            return BadRequest(new { error = "Valid locale, seed, page, and index are required." });
        }

        if (!_media.IsFfmpegAvailable)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "Trailer video encoder is not available." });
        }

        try
        {
            var dataset = _locales.GetLocaleOrThrow(locale ?? _config.DefaultLocale);
            var mp4Path = await _media.GetOrRenderTrailerMp4Async(dataset, parsedSeed, page, index, ct);
            Response.Headers.CacheControl = "public, max-age=3600";
            return PhysicalFile(mp4Path, "video/mp4", enableRangeProcessing: true);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
