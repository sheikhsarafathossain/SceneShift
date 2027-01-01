import { useEffect } from 'react';
import { useInfiniteQuery } from '@tanstack/react-query';
import { useInView } from 'react-intersection-observer';
import { Calendar, Clapperboard, Loader2, Users } from 'lucide-react';
import { motion } from 'framer-motion';
import clsx from 'clsx';
import { fetchMoviesPage } from '../api/movieClient';
import { env } from '../config/env';
import type {
  GenerationParams,
  TextDirection,
  UiDictionary,
} from '../types/movie';
import { formatNumber, formatYear, t } from '../utils/localization';
import { TrailerPlayer } from './TrailerPlayer';
import { ReviewsAccordion } from './ReviewsAccordion';

interface MoviesGalleryViewProps {
  params: GenerationParams;
  textDir: TextDirection;
  ui: UiDictionary;
}

export function MoviesGalleryView({ params, textDir, ui }: MoviesGalleryViewProps) {
  const { ref: sentinelRef, inView } = useInView({
    rootMargin: '400px 0px',
  });

  const {
    data,
    isLoading,
    isError,
    error,
    fetchNextPage,
    hasNextPage,
    isFetchingNextPage,
  } = useInfiniteQuery({
    queryKey: [
      'movies-gallery',
      params.locale,
      params.seed,
      env.pageSize,
      params.likesAvg,
      params.reviewsAvg,
    ],
    initialPageParam: 1,
    queryFn: ({ pageParam }) =>
      fetchMoviesPage({
        locale: params.locale,
        seed: params.seed,
        page: pageParam,
        pageSize: env.pageSize,
        likesAvg: params.likesAvg,
        reviewsAvg: params.reviewsAvg,
      }),
    getNextPageParam: (lastPage) => lastPage.page + 1,
  });

  useEffect(() => {
    if (inView && hasNextPage && !isFetchingNextPage) {
      fetchNextPage();
    }
  }, [inView, hasNextPage, isFetchingNextPage, fetchNextPage]);

  if (isLoading) {
    return (
      <div className="flex min-h-72 items-center justify-center rounded-3xl border border-white/70 bg-white/55 backdrop-blur-2xl">
        <div className="flex items-center gap-3 text-sm font-medium text-slate-600">
          <Loader2 className="h-5 w-5 animate-spin text-sky-500" />
          <span>{t(ui, 'loadingGallery')}</span>
        </div>
      </div>
    );
  }

  if (isError) {
    return (
      <div className="rounded-3xl border border-rose-300/60 bg-rose-50/75 p-6 text-sm text-rose-800 backdrop-blur-xl">
        {t(ui, 'errorGallery')} {error instanceof Error ? error.message : ''}
      </div>
    );
  }

  const allMovies = data?.pages.flatMap((page) => page.items) ?? [];

  return (
    <div className="space-y-8">
      <div className="grid grid-cols-1 items-start gap-5 md:grid-cols-2 xl:grid-cols-3 2xl:grid-cols-4">
        {allMovies.map((movie) => (
          <motion.article
            key={movie.sequenceIndex}
            initial={{ opacity: 0, y: 14 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ duration: 0.25 }}
            className="flex min-w-0 flex-col justify-between gap-4 rounded-3xl border border-white/75 bg-white/60 p-4 shadow-xl shadow-sky-950/5 ring-1 ring-white/40 backdrop-blur-2xl transition-shadow duration-200 hover:shadow-2xl"
          >
            <div className="space-y-3.5">
              <div className="flex h-7 items-center justify-between gap-2">
                <div className="flex shrink-0 items-center gap-1.5">
                  <span className="inline-flex items-center rounded-xl bg-slate-900/5 px-2.5 py-1 font-mono text-xs font-semibold text-slate-700">
                    {t(ui, 'colIndex')}
                    {formatNumber(movie.sequenceIndex, params.locale)}
                  </span>
                  <span
                    className={clsx(
                      'inline-flex items-center rounded-full px-2 py-0.5 text-[10px] font-semibold',
                      movie.mediaType === 'series'
                        ? 'bg-violet-500/15 text-violet-700 ring-1 ring-violet-500/25'
                        : 'bg-slate-900/5 text-slate-600 ring-1 ring-slate-900/10'
                    )}
                  >
                    {movie.mediaTypeLabel}
                  </span>
                </div>
                <span
                  dir={textDir}
                  title={movie.genre}
                  className="inline-flex max-w-[56%] truncate rounded-full bg-gradient-to-r from-sky-500/15 to-indigo-500/15 px-3 py-0.5 text-xs font-semibold text-sky-800 ring-1 ring-sky-500/20"
                >
                  {movie.genre}
                </span>
              </div>

              <TrailerPlayer
                title={movie.title}
                trailer={movie.trailer}
                locale={params.locale}
                textDir={textDir}
                ui={ui}
                compact
              />

              <div className="space-y-2">
                <h2
                  dir={textDir}
                  title={movie.title}
                  className={clsx(
                    'min-h-12 line-clamp-2 text-lg font-bold leading-6 tracking-tight text-slate-900',
                    textDir === 'rtl' && 'text-right'
                  )}
                >
                  {movie.title}
                </h2>

                <div className="flex h-5 items-center gap-x-4 text-xs leading-5 text-slate-600">
                  <span className="inline-flex shrink-0 items-center gap-1">
                    <Calendar className="h-3.5 w-3.5 text-indigo-500" />
                    <span className="font-mono font-semibold">
                      {formatYear(movie.year, params.locale)}
                    </span>
                  </span>
                  <span dir={textDir} className="inline-flex min-w-0 items-center gap-1">
                    <Clapperboard className="h-3.5 w-3.5 shrink-0 text-sky-500" />
                    <span className="truncate">{movie.director}</span>
                  </span>
                </div>

                <div
                  dir={textDir}
                  title={movie.actors.join(', ')}
                  className={clsx(
                    'flex min-h-10 items-start gap-1.5 text-xs leading-5 text-slate-600',
                    textDir === 'rtl' && 'text-right'
                  )}
                >
                  <Users className="mt-0.5 h-3.5 w-3.5 shrink-0 text-fuchsia-500" />
                  <span className="line-clamp-2">{movie.actors.join(', ')}</span>
                </div>
              </div>
            </div>

            <ReviewsAccordion
              likes={movie.likes}
              reviews={movie.reviews}
              locale={params.locale}
              textDir={textDir}
              ui={ui}
              seasons={movie.seasons}
              seriesLabels={movie.seriesLabels}
              defaultOpen={false}
            />
          </motion.article>
        ))}
      </div>

      <div ref={sentinelRef} className="flex items-center justify-center py-6">
        <div className="inline-flex items-center gap-2.5 rounded-full border border-white/70 bg-white/65 px-5 py-2 text-xs font-semibold text-slate-600 shadow-sm backdrop-blur-xl">
          <Loader2 className="h-4 w-4 animate-spin text-sky-500" />
          <span dir={textDir}>{t(ui, 'loadingMore')}</span>
        </div>
      </div>
    </div>
  );
}
