using Microsoft.AspNetCore.Mvc;
using SceneShift.Api.Services;

namespace SceneShift.Api.Controllers;

[ApiController]
[Route("api/health")]
public sealed class HealthController : ControllerBase
{
    private readonly ITrailerMediaService _media;
    private readonly ILocaleRepository _locales;

    public HealthController(ITrailerMediaService media, ILocaleRepository locales)
    {
        _media = media;
        _locales = locales;
    }

    [HttpGet]
    public IActionResult Get() =>
        Ok(new
        {
            status = "ok",
            ffmpegReady = _media.IsFfmpegAvailable,
            localesCount = _locales.GetAvailableLocales().Count
        });
}
