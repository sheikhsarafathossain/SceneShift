import { Calendar, Clapperboard, Clock, Users } from 'lucide-react';
import clsx from 'clsx';
import type { MovieItem, TextDirection, UiDictionary } from '../types/movie';
import { formatNumber, formatYear, t } from '../utils/localization';
import { TrailerPlayer } from './TrailerPlayer';
import { ReviewsAccordion } from './ReviewsAccordion';
import { SeasonsBrowser } from './SeasonsBrowser';

interface ExpandedMovieDetailProps {
  movie: MovieItem;
  locale: string;
  textDir: TextDirection;
  ui: UiDictionary;
}

export function ExpandedMovieDetail({
  movie,
  locale,
  textDir,
  ui,
}: ExpandedMovieDetailProps) {
  return (
    <div className="grid grid-cols-1 gap-5 lg:grid-cols-12">
      <div className="min-w-0 lg:col-span-5">
        <TrailerPlayer
          title={movie.title}
          trailer={movie.trailer}
          locale={locale}
          textDir={textDir}
          ui={ui}
        />
      </div>

      <div className="flex min-w-0 flex-col justify-between gap-4 lg:col-span-7">
        <div className="space-y-3">
          <div className="flex flex-wrap items-start justify-between gap-3">
            <div dir={textDir} className={clsx('min-w-0 flex-1', textDir === 'rtl' && 'text-right')}>
              <p className="text-[11px] font-semibold uppercase tracking-widest text-sky-600">
                {movie.trailer.tagline}
              </p>
              <h3 className="text-lg font-bold tracking-tight text-slate-900 sm:text-xl">
                {movie.title}
              </h3>
            </div>
            <span
              dir={textDir}
              className="inline-flex shrink-0 items-center gap-1.5 rounded-full border border-white/70 bg-white/75 px-3 py-1 text-xs font-semibold text-slate-700 shadow-xs"
            >
              <Clock className="h-3.5 w-3.5 text-indigo-500" />
              {formatNumber(movie.runtimeMinutes, locale)} {t(ui, 'minutesUnit')}
            </span>
          </div>

          <div
            dir={textDir}
            className="flex flex-wrap gap-x-4 gap-y-2 text-xs text-slate-600"
          >
            <span className="inline-flex items-center gap-1.5">
              <Clapperboard className="h-3.5 w-3.5 shrink-0 text-sky-500" />
              <strong className="font-semibold">{t(ui, 'directorLabel')}</strong>{' '}
              {movie.director}
            </span>
            <span className="inline-flex items-center gap-1.5">
              <Calendar className="h-3.5 w-3.5 shrink-0 text-indigo-500" />
              <strong className="font-semibold">{t(ui, 'releaseLabel')}</strong>{' '}
              {formatYear(movie.year, locale)}
            </span>
            <span className="inline-flex items-start gap-1.5">
              <Users className="mt-0.5 h-3.5 w-3.5 shrink-0 text-fuchsia-500" />
              <span>
                <strong className="font-semibold">{t(ui, 'castLabel')}</strong>{' '}
                {movie.actors.join(', ')}
              </span>
            </span>
          </div>
        </div>

        <ReviewsAccordion
          likes={movie.likes}
          reviews={movie.reviews}
          locale={locale}
          textDir={textDir}
          ui={ui}
          defaultOpen={true}
        />

        {movie.seasons.length > 0 && (
          <SeasonsBrowser
            seasons={movie.seasons}
            labels={movie.seriesLabels}
            locale={locale}
            textDir={textDir}
            ui={ui}
          />
        )}
      </div>
    </div>
  );
}
