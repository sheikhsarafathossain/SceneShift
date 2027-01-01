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

var app = builder.Build();

// Force fail-fast validation of locale datasets at startup.
app.Services.GetRequiredService<ILocaleRepository>();

app.UseCors("FrontendPolicy");
app.MapControllers();

app.Run();
