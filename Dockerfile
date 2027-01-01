FROM node:22-alpine AS frontend-build
WORKDIR /frontend

COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci

COPY frontend/ ./

ENV VITE_API_BASE_URL="" \
    VITE_APP_NAME="SceneShift" \
    VITE_DEFAULT_LOCALE="en-US" \
    VITE_DEFAULT_SEED="798234156201943" \
    VITE_DEFAULT_LIKES_AVG="0" \
    VITE_DEFAULT_REVIEWS_AVG="0" \
    VITE_PAGE_SIZE="20"

RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend-build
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
COPY --from=backend-build /app/publish ./
COPY --from=frontend-build /frontend/dist ./wwwroot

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
