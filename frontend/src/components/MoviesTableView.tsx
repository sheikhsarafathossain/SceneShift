import { Fragment, useEffect, useMemo, useState } from 'react';
import {
  createColumnHelper,
  flexRender,
  getCoreRowModel,
  getExpandedRowModel,
  useReactTable,
} from '@tanstack/react-table';
import { keepPreviousData, useQuery } from '@tanstack/react-query';
import {
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  ChevronUp,
  Heart,
  Loader2,
  MessageSquareText,
} from 'lucide-react';
import clsx from 'clsx';
import { fetchMoviesPage } from '../api/movieClient';
import { env } from '../config/env';
import type {
  GenerationParams,
  MovieItem,
  TextDirection,
  UiDictionary,
} from '../types/movie';
import { formatNumber, formatYear, t } from '../utils/localization';
import { ExpandedMovieDetail } from './ExpandedMovieDetail';

interface MoviesTableViewProps {
  params: GenerationParams;
  page: number;
  textDir: TextDirection;
  ui: UiDictionary;
  onPageChange: (nextPage: number) => void;
}

const columnHelper = createColumnHelper<MovieItem>();

function MetricBadges({
  likes,
  reviewCount,
  locale,
}: {
  likes: number;
  reviewCount: number;
  locale: string;
}) {
  return (
    <>
      <span className="inline-flex items-center gap-1 rounded-full bg-rose-500/10 px-2 py-0.5 font-mono text-[11px] font-semibold text-rose-600">
        <Heart className="h-3 w-3 fill-current" />
        <span>{formatNumber(likes, locale)}</span>
      </span>
      <span className="inline-flex items-center gap-1 rounded-full bg-amber-500/10 px-2 py-0.5 font-mono text-[11px] font-semibold text-amber-700">
        <MessageSquareText className="h-3 w-3" />
        <span>{formatNumber(reviewCount, locale)}</span>
      </span>
    </>
  );
}

export function MoviesTableView({
  params,
  page,
  textDir,
  ui,
  onPageChange,
}: MoviesTableViewProps) {
  const [expanded, setExpanded] = useState<Record<string, boolean>>({});
  const [jumpInput, setJumpInput] = useState(String(page));

  useEffect(() => {
    setJumpInput(String(page));
    setExpanded({});
  }, [page, params.locale, params.seed]);

  const { data, isLoading, isFetching, isError, error } = useQuery({
    queryKey: [
      'movies-table',
      params.locale,
      params.seed,
      page,
      env.pageSize,
      params.likesAvg,
      params.reviewsAvg,
    ],
    queryFn: () =>
      fetchMoviesPage({
        locale: params.locale,
        seed: params.seed,
        page,
        pageSize: env.pageSize,
        likesAvg: params.likesAvg,
        reviewsAvg: params.reviewsAvg,
      }),
    placeholderData: keepPreviousData,
  });

  const columns = useMemo(
    () => [
      columnHelper.accessor('sequenceIndex', {
        header: t(ui, 'colIndex'),
        cell: (info) => (
          <span className="inline-flex min-w-8 items-center justify-center rounded-xl bg-slate-900/5 px-2 py-1 font-mono text-xs font-semibold text-slate-700">
            {formatNumber(info.getValue(), params.locale)}
          </span>
        ),
      }),
      columnHelper.accessor('title', {
        header: t(ui, 'colTitle'),
        cell: ({ row }) => {
          const item = row.original;
          const isSeries = item.mediaType === 'series';
          return (
            <div dir={textDir} className="flex flex-wrap items-center gap-2">
              <span className="font-semibold text-slate-900">{item.title}</span>
              <span
                className={clsx(
                  'inline-flex items-center rounded-full px-2 py-0.5 text-[10px] font-semibold',
                  isSeries
                    ? 'bg-violet-500/15 text-violet-700 ring-1 ring-violet-500/25'
                    : 'bg-slate-900/5 text-slate-600 ring-1 ring-slate-900/10'
                )}
              >
                {isSeries
                  ? `${item.mediaTypeLabel} • ${formatNumber(item.seasons.length, params.locale)} ${item.seriesLabels.seasonsPluralLabel}`
                  : item.mediaTypeLabel}
              </span>
            </div>
          );
        },
      }),
      columnHelper.accessor('actors', {
        header: t(ui, 'colActors'),
        cell: (info) => (
          <div dir={textDir} className="flex flex-wrap gap-1.5">
            {info.getValue().map((actor, idx) => (
              <span
                key={`${actor}-${idx}`}
                className="inline-flex items-center rounded-full border border-white/70 bg-white/70 px-2.5 py-0.5 text-xs font-medium text-slate-700"
              >
                {actor}
              </span>
            ))}
          </div>
        ),
      }),
      columnHelper.accessor('year', {
        header: t(ui, 'colYear'),
        cell: (info) => (
          <span className="font-mono text-xs font-semibold text-slate-600">
            {formatYear(info.getValue(), params.locale)}
          </span>
        ),
      }),
      columnHelper.accessor('genre', {
        header: t(ui, 'colGenre'),
        cell: (info) => (
          <span
            dir={textDir}
            className="inline-flex rounded-full bg-gradient-to-r from-sky-500/15 to-indigo-500/15 px-3 py-1 text-xs font-semibold text-sky-800 ring-1 ring-sky-500/20"
          >
            {info.getValue()}
          </span>
        ),
      }),
      columnHelper.display({
        id: 'metrics',
        header: `${t(ui, 'likesLabel')} / ${t(ui, 'reviewsLabel')}`,
        cell: ({ row }) => (
          <div className="flex items-center gap-1.5">
            <MetricBadges
              likes={row.original.likes}
              reviewCount={row.original.reviews.length}
              locale={params.locale}
            />
          </div>
        ),
      }),
      columnHelper.display({
        id: 'expand',
        header: '',
        cell: ({ row }) => (
          <span className="inline-flex h-7 w-7 items-center justify-center rounded-xl bg-white/70 text-slate-600 ring-1 ring-slate-900/5 transition group-hover:bg-white">
            {row.getIsExpanded() ? (
              <ChevronUp className="h-4 w-4" />
            ) : (
              <ChevronDown className="h-4 w-4" />
            )}
          </span>
        ),
      }),
    ],
    [ui, params.locale, textDir]
  );

  const table = useReactTable({
    data: data?.items ?? [],
    columns,
    state: { expanded },
    onExpandedChange: (updater) =>
      setExpanded((old) =>
        typeof updater === 'function'
          ? (updater(old) as Record<string, boolean>)
          : (updater as Record<string, boolean>)
      ),
    getRowId: (row) => String(row.sequenceIndex),
    getRowCanExpand: () => true,
    getCoreRowModel: getCoreRowModel(),
    getExpandedRowModel: getExpandedRowModel(),
  });

  const handleJumpSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const parsed = Number.parseInt(jumpInput, 10);
    if (!Number.isNaN(parsed) && parsed >= 1) {
      onPageChange(parsed);
    }
  };

  if (isLoading && !data) {
    return (
      <div className="flex min-h-72 items-center justify-center rounded-3xl border border-white/70 bg-white/55 backdrop-blur-2xl">
        <div className="flex items-center gap-3 text-sm font-medium text-slate-600">
          <Loader2 className="h-5 w-5 animate-spin text-sky-500" />
          <span>{t(ui, 'loadingCatalog')}</span>
        </div>
      </div>
    );
  }

  if (isError) {
    return (
      <div className="rounded-3xl border border-rose-300/60 bg-rose-50/75 p-6 text-sm text-rose-800 backdrop-blur-xl">
        {t(ui, 'errorCatalog')} {error instanceof Error ? error.message : ''}
      </div>
    );
  }

  const fromRecord = formatNumber((page - 1) * env.pageSize + 1, params.locale);
  const toRecord = formatNumber(page * env.pageSize, params.locale);
  const pageText = formatNumber(page, params.locale);

  return (
    <div className="space-y-4">
      <div className="overflow-hidden rounded-3xl border border-white/75 bg-white/60 shadow-xl shadow-sky-950/5 ring-1 ring-white/40 backdrop-blur-2xl">
        <div className="flex items-center justify-between gap-2 border-b border-white/60 px-4 py-3 sm:px-5">
          <div className="min-w-0 flex-1 text-xs font-medium text-slate-600">
            <span dir={textDir}>{t(ui, 'tableExpandHint')}</span>
          </div>
          {isFetching && (
            <span className="inline-flex shrink-0 items-center gap-1.5 text-xs font-medium text-sky-600">
              <Loader2 className="h-3.5 w-3.5 animate-spin" />
              <span dir={textDir}>{t(ui, 'updatingLabel')}</span>
            </span>
          )}
        </div>

        {/* Mobile Stacked Expandable Table Rows (Zero horizontal scroll) */}
        <div className="divide-y divide-white/50 md:hidden">
          {table.getRowModel().rows.map((row) => {
            const movie = row.original;
            const isExpanded = row.getIsExpanded();
            const isSeries = movie.mediaType === 'series';

            return (
              <div key={row.id} className={clsx(isExpanded && 'bg-sky-50/55')}>
                <button
                  type="button"
                  onClick={() => row.toggleExpanded()}
                  aria-expanded={isExpanded}
                  className="flex w-full items-start justify-between gap-3 p-4 text-left transition-colors hover:bg-white/50"
                >
                  <div className="min-w-0 flex-1 space-y-2">
                    <div className="flex flex-wrap items-center gap-1.5">
                      <span className="inline-flex items-center rounded-lg bg-slate-900/5 px-2 py-0.5 font-mono text-[11px] font-semibold text-slate-700">
                        {formatNumber(movie.sequenceIndex, params.locale)}
                      </span>
                      <span
                        dir={textDir}
                        className={clsx(
                          'inline-flex items-center rounded-full px-2 py-0.5 text-[10px] font-semibold',
                          isSeries
                            ? 'bg-violet-500/15 text-violet-700 ring-1 ring-violet-500/25'
                            : 'bg-slate-900/5 text-slate-600 ring-1 ring-slate-900/10'
                        )}
                      >
                        {isSeries
                          ? `${movie.mediaTypeLabel} • ${formatNumber(movie.seasons.length, params.locale)} ${movie.seriesLabels.seasonsPluralLabel}`
                          : movie.mediaTypeLabel}
                      </span>
                      <span className="font-mono text-xs font-semibold text-slate-500">
                        {formatYear(movie.year, params.locale)}
                      </span>
                    </div>

                    <div
                      dir={textDir}
                      className={clsx(
                        'text-sm font-bold text-slate-900',
                        textDir === 'rtl' && 'text-right'
                      )}
                    >
                      {movie.title}
                    </div>

                    <div className="flex flex-wrap items-center gap-1.5">
                      <span
                        dir={textDir}
                        className="inline-flex rounded-full bg-gradient-to-r from-sky-500/15 to-indigo-500/15 px-2.5 py-0.5 text-[11px] font-semibold text-sky-800 ring-1 ring-sky-500/20"
                      >
                        {movie.genre}
                      </span>
                      <MetricBadges
                        likes={movie.likes}
                        reviewCount={movie.reviews.length}
                        locale={params.locale}
                      />
                    </div>

                    <p
                      dir={textDir}
                      className={clsx(
                        'text-xs text-slate-600',
                        textDir === 'rtl' && 'text-right'
                      )}
                    >
                      {movie.actors.join(', ')}
                    </p>
                  </div>

                  <span className="mt-1 inline-flex h-7 w-7 shrink-0 items-center justify-center rounded-xl bg-white/75 text-slate-600 ring-1 ring-slate-900/5">
                    {isExpanded ? (
                      <ChevronUp className="h-4 w-4" />
                    ) : (
                      <ChevronDown className="h-4 w-4" />
                    )}
                  </span>
                </button>

                {isExpanded && (
                  <div className="border-t border-white/60 bg-white/45 p-4">
                    <ExpandedMovieDetail
                      movie={movie}
                      locale={params.locale}
                      textDir={textDir}
                      ui={ui}
                    />
                  </div>
                )}
              </div>
            );
          })}
        </div>

        {/* Desktop & Tablet Data Table */}
        <div className="hidden overflow-x-auto md:block">
          <table className="w-full border-collapse text-left text-sm">
            <thead>
              {table.getHeaderGroups().map((headerGroup) => (
                <tr
                  key={headerGroup.id}
                  className="border-b border-white/60 bg-white/35 text-[11px] font-semibold uppercase tracking-wider text-slate-500"
                >
                  {headerGroup.headers.map((header) => (
                    <th key={header.id} className="px-4 py-3.5">
                      {header.isPlaceholder
                        ? null
                        : flexRender(header.column.columnDef.header, header.getContext())}
                    </th>
                  ))}
                </tr>
              ))}
            </thead>
            <tbody className="divide-y divide-white/50">
              {table.getRowModel().rows.map((row) => {
                const movie = row.original;
                const isExpanded = row.getIsExpanded();
                return (
                  <Fragment key={row.id}>
                    <tr
                      onClick={() => row.toggleExpanded()}
                      className={clsx(
                        'group cursor-pointer transition-colors duration-150',
                        isExpanded ? 'bg-sky-50/70' : 'hover:bg-white/60'
                      )}
                    >
                      {row.getVisibleCells().map((cell) => (
                        <td key={cell.id} className="px-4 py-3.5 align-middle">
                          {flexRender(cell.column.columnDef.cell, cell.getContext())}
                        </td>
                      ))}
                    </tr>

                    {isExpanded && (
                      <tr className="bg-white/45">
                        <td colSpan={columns.length} className="p-5">
                          <ExpandedMovieDetail
                            movie={movie}
                            locale={params.locale}
                            textDir={textDir}
                            ui={ui}
                          />
                        </td>
                      </tr>
                    )}
                  </Fragment>
                );
              })}
            </tbody>
          </table>
        </div>
      </div>

      <nav
        aria-label={t(ui, 'pageLabel')}
        className="flex flex-col items-center justify-between gap-3 rounded-3xl border border-white/75 bg-white/60 px-4 py-3 shadow-lg shadow-sky-950/5 backdrop-blur-2xl sm:flex-row sm:px-5"
      >
        <div dir={textDir} className="text-center text-xs font-medium text-slate-600 sm:text-left">
          {t(ui, 'showingRecords', {
            from: fromRecord,
            to: toRecord,
            page: pageText,
          })}
        </div>

        <div className="flex flex-wrap items-center justify-center gap-2">
          <button
            type="button"
            disabled={page <= 1}
            onClick={() => onPageChange(Math.max(1, page - 1))}
            className="inline-flex items-center gap-1 rounded-2xl border border-white/70 bg-white/75 px-3.5 py-1.5 text-xs font-semibold text-slate-800 shadow-xs transition hover:bg-white disabled:cursor-not-allowed disabled:opacity-45"
          >
            <ChevronLeft className="h-3.5 w-3.5" />
            <span>{t(ui, 'prevPage')}</span>
          </button>

          <form onSubmit={handleJumpSubmit} className="flex items-center gap-1.5">
            <label htmlFor="page-jump" className="text-xs text-slate-500">
              {t(ui, 'pageLabel')}
            </label>
            <input
              id="page-jump"
              type="number"
              min={1}
              value={jumpInput}
              onChange={(e) => setJumpInput(e.target.value)}
              className="w-16 rounded-xl border border-white/70 bg-white/80 px-2.5 py-1 text-center font-mono text-xs font-semibold text-slate-900 [appearance:textfield] focus:outline-none [&::-webkit-inner-spin-button]:appearance-none [&::-webkit-outer-spin-button]:appearance-none"
            />
          </form>

          <button
            type="button"
            onClick={() => onPageChange(page + 1)}
            className="inline-flex items-center gap-1 rounded-2xl border border-white/70 bg-white/75 px-3.5 py-1.5 text-xs font-semibold text-slate-800 shadow-xs transition hover:bg-white"
          >
            <span>{t(ui, 'nextPage')}</span>
            <ChevronRight className="h-3.5 w-3.5" />
          </button>
        </div>
      </nav>
    </div>
  );
}
