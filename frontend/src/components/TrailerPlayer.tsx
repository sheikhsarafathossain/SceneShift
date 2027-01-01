import { useEffect, useState } from 'react';
import { Film, Loader2, Play, RotateCcw } from 'lucide-react';
import { resolveMediaUrl } from '../api/movieClient';
import type { TextDirection, TrailerMetadata, UiDictionary } from '../types/movie';
import { formatNumber, t } from '../utils/localization';

interface TrailerPlayerProps {
  title: string;
  trailer: TrailerMetadata;
  locale: string;
  textDir: TextDirection;
  ui: UiDictionary;
  compact?: boolean;
}

export function TrailerPlayer({
  title,
  trailer,
  locale,
  textDir,
  ui,
  compact = false,
}: TrailerPlayerProps) {
  const [isPlayingVideo, setIsPlayingVideo] = useState(false);
  const [isBuffering, setIsBuffering] = useState(false);

  const posterSrc = resolveMediaUrl(trailer.posterUrl);
  const videoSrc = resolveMediaUrl(trailer.videoUrl);

  useEffect(() => {
    setIsPlayingVideo(false);
    setIsBuffering(false);
  }, [posterSrc, videoSrc]);

  return (
    <div className="group relative aspect-video w-full overflow-hidden rounded-2xl border border-white/60 bg-slate-950 shadow-lg ring-1 ring-slate-900/10">
      {isPlayingVideo ? (
        <>
          <video
            key={videoSrc}
            src={videoSrc}
            poster={posterSrc}
            controls
            autoPlay
            playsInline
            onLoadStart={() => setIsBuffering(true)}
            onCanPlay={() => setIsBuffering(false)}
            onError={() => setIsBuffering(false)}
            className="h-full w-full object-cover"
          />
          {isBuffering && (
            <div className="pointer-events-none absolute inset-0 flex flex-col items-center justify-center gap-2 bg-slate-950/65 text-white backdrop-blur-sm">
              <Loader2 className="h-6 w-6 animate-spin text-sky-400" />
              <span dir={textDir} className="text-xs font-medium tracking-wide">
                {t(ui, 'synthesizingTrailer')}
              </span>
            </div>
          )}
          <button
            type="button"
            onClick={() => setIsPlayingVideo(false)}
            aria-label={t(ui, 'freezeFrame')}
            className="absolute top-2.5 right-2.5 inline-flex items-center gap-1 rounded-full border border-white/30 bg-slate-950/65 px-2.5 py-1 text-[11px] font-medium text-white backdrop-blur-md transition hover:bg-slate-900"
          >
            <RotateCcw className="h-3 w-3" />
            <span dir={textDir}>{t(ui, 'freezeFrame')}</span>
          </button>
        </>
      ) : (
        <>
          <img
            src={posterSrc}
            alt={t(ui, 'trailerAlt', { title })}
            loading="lazy"
            className="h-full w-full object-cover transition-transform duration-500 ease-out group-hover:scale-105"
          />
          <div className="pointer-events-none absolute inset-0 bg-gradient-to-t from-slate-950/75 via-transparent to-slate-950/25" />

          <div className="pointer-events-none absolute top-2.5 left-2.5 flex items-center gap-1.5 rounded-full border border-white/25 bg-slate-950/55 px-2.5 py-1 text-[10px] font-semibold uppercase tracking-wider text-white backdrop-blur-md">
            <Film className="h-3 w-3 text-sky-400" />
            <span dir={textDir}>{trailer.moodLabel}</span>
            <span className="text-white/60">•</span>
            <span>
              {formatNumber(trailer.durationSeconds, locale)} {t(ui, 'secondsUnit')}
            </span>
          </div>

          <button
            type="button"
            onClick={() => {
              setIsBuffering(true);
              setIsPlayingVideo(true);
            }}
            aria-label={t(ui, 'playTrailerAria', { title })}
            className="absolute inset-0 flex items-center justify-center focus:outline-none"
          >
            <span
              className={
                compact
                  ? 'inline-flex h-12 w-12 items-center justify-center rounded-full border border-white/60 bg-white/25 text-white shadow-xl backdrop-blur-xl transition-all duration-200 group-hover:scale-110 group-hover:bg-white/35'
                  : 'inline-flex items-center gap-2 rounded-full border border-white/60 bg-white/25 px-5 py-2.5 text-sm font-semibold text-white shadow-xl backdrop-blur-xl transition-all duration-200 group-hover:scale-105 group-hover:bg-white/35'
              }
            >
              <Play className="h-4 w-4 fill-current" />
              {!compact && <span dir={textDir}>{t(ui, 'playTrailer')}</span>}
            </span>
          </button>
        </>
      )}
    </div>
  );
}
