import { useState } from 'react';
import { Clock, Layers } from 'lucide-react';
import clsx from 'clsx';
import type {
  SeasonItem,
  SeriesLabels,
  TextDirection,
  UiDictionary,
} from '../types/movie';
import { formatNumber, formatYear, t } from '../utils/localization';

interface SeasonsBrowserProps {
  seasons: SeasonItem[];
  labels: SeriesLabels;
  locale: string;
  textDir: TextDirection;
  ui: UiDictionary;
}

export function SeasonsBrowser({
  seasons,
  labels,
  locale,
  textDir,
  ui,
}: SeasonsBrowserProps) {
  const [activeSeasonNum, setActiveSeasonNum] = useState<number>(
    seasons[0]?.seasonNumber ?? 1
  );

  if (seasons.length === 0) {
    return null;
  }

  const activeSeason =
    seasons.find((s) => s.seasonNumber === activeSeasonNum) ?? seasons[0];

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center gap-1.5">
        {seasons.map((season) => {
          const isActive = season.seasonNumber === activeSeason.seasonNumber;
          return (
            <button
              key={season.seasonNumber}
              type="button"
              onClick={() => setActiveSeasonNum(season.seasonNumber)}
              className={clsx(
                'inline-flex items-center gap-1 rounded-xl px-2.5 py-1 text-[11px] font-semibold transition-all duration-150',
                isActive
                  ? 'bg-gradient-to-r from-violet-500 to-indigo-500 text-white shadow-sm'
                  : 'border border-white/60 bg-white/60 text-slate-700 hover:bg-white'
              )}
            >
              <span dir={textDir}>
                {labels.seasonLabel} {formatNumber(season.seasonNumber, locale)}
              </span>
            </button>
          );
        })}
      </div>

      <div className="rounded-xl border border-white/60 bg-white/55 p-3">
        <div className="mb-2 flex items-center justify-between gap-2 text-xs">
          <span dir={textDir} className="inline-flex items-center gap-1.5 font-semibold text-slate-900">
            <Layers className="h-3.5 w-3.5 text-violet-500" />
            <span>{activeSeason.title}</span>
          </span>
          <span dir={textDir} className="font-mono text-[11px] text-slate-500">
            {formatYear(activeSeason.releaseYear, locale)} •{' '}
            {formatNumber(activeSeason.episodeCount, locale)}{' '}
            {labels.episodesPluralLabel}
          </span>
        </div>

        <ul className="max-h-44 space-y-1.5 overflow-y-auto pr-1">
          {activeSeason.episodes.map((ep) => (
            <li
              key={ep.episodeNumber}
              className="flex items-center justify-between gap-3 rounded-lg border border-white/50 bg-white/65 px-2.5 py-1.5 text-xs"
            >
              <span dir={textDir} className="min-w-0 truncate font-medium text-slate-800">
                <span className="mr-1.5 font-mono text-[11px] font-semibold text-violet-600">
                  {labels.episodeLabel} {formatNumber(ep.episodeNumber, locale)}
                </span>
                {ep.title}
              </span>
              <span className="inline-flex shrink-0 items-center gap-1 font-mono text-[11px] text-slate-500">
                <Clock className="h-3 w-3" />
                {formatNumber(ep.runtimeMinutes, locale)} {t(ui, 'minutesShort')}
              </span>
            </li>
          ))}
        </ul>
      </div>
    </div>
  );
}
