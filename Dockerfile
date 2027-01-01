FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/SceneShift.Api.csproj ./
RUN dotnet restore SceneShift.Api.csproj

COPY backend/ ./
RUN dotnet publish SceneShift.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update && apt-get install -y --no-install-recommends \
    ffmpeg \
    fontconfig \
    fonts-noto-core \
    fonts-noto-cjk \
    fonts-noto-extra \
    && fc-cache -f \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=build /app/publish ./

ENV LOCALES_DIR=Resources/Locales \
    TRAILER_PLATES_DIR=Resources/TrailerPlates \
    DEFAULT_LOCALE=en-US \
    DEFAULT_PAGE_SIZE=20 \
    MAX_PAGE_SIZE=50 \
    TRAILER_CACHE_DIR=cache/trailers \
    TRAILER_DURATION_SECONDS=7 \
    TRAILER_WIDTH=640 \
    TRAILER_HEIGHT=360 \
    TRAILER_FPS=24 \
    FFMPEG_PATH=""

EXPOSE 10000
ENTRYPOINT ["sh", "-c", "export ASPNETCORE_URLS=\"http://0.0.0.0:${PORT:-10000}\" && exec dotnet SceneShift.Api.dll"]
