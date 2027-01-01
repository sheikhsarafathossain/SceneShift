using SceneShift.Api.Config;
using SceneShift.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var appConfig = AppConfig.LoadFromEnvironment(builder.Environment.ContentRootPath);

var urls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS");
if (string.IsNullOrWhiteSpace(urls))
{
    throw new InvalidOperationException("Missing required environment variable: ASPNETCORE_URLS");
}

builder.WebHost.UseUrls(urls);

builder.Services.AddSingleton(appConfig);
builder.Services.AddSingleton<ILocaleRepository, LocaleRepository>();
builder.Services.AddSingleton<ITrailerPlateRepository, TrailerPlateRepository>();
builder.Services.AddSingleton<IMovieGeneratorService, MovieGeneratorService>();
builder.Services.AddSingleton<ITrailerMediaService, TrailerMediaService>();

builder.Services.AddControllers();

if (appConfig.AllowedOrigins.Length > 0)
{
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("FrontendPolicy", policy =>
        {
            policy.WithOrigins(appConfig.AllowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .WithExposedHeaders("Content-Disposition");
        });
    });
}

var app = builder.Build();

// Force fail-fast validation of locale datasets at startup.
app.Services.GetRequiredService<ILocaleRepository>();

if (appConfig.AllowedOrigins.Length > 0)
{
    app.UseCors("FrontendPolicy");
}

var webRootPath = string.IsNullOrWhiteSpace(app.Environment.WebRootPath)
    ? Path.Combine(app.Environment.ContentRootPath, "wwwroot")
    : app.Environment.WebRootPath;
var hasFrontendBundle = File.Exists(Path.Combine(webRootPath, "index.html"));

if (hasFrontendBundle)
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

app.MapControllers();

if (hasFrontendBundle)
{
    app.MapFallbackToFile("index.html");
}

app.Run();
