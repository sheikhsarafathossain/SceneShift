import { Download, LayoutGrid, Loader2, Table2 } from 'lucide-react';
import clsx from 'clsx';
import { env } from '../config/env';
import type { DisplayMode, TextDirection, UiDictionary } from '../types/movie';
import { formatNumber, t } from '../utils/localization';

interface TopHeaderProps {
  mode: DisplayMode;
  onModeChange: (mode: DisplayMode) => void;
  onExportZip: () => void;
  isExporting: boolean;
  currentPage: number;
  locale: string;
  textDir: TextDirection;
  ui: UiDictionary;
}

export function TopHeader({
  mode,
  onModeChange,
  onExportZip,
  isExporting,
  currentPage,
  locale,
  textDir,
  ui,
}: TopHeaderProps) {
  const formattedPage = formatNumber(currentPage, locale);

  return (
    <header className="flex flex-wrap items-center justify-between gap-4 py-2">
      <div className="flex items-center gap-3.5">
        <img
          src="/sceneshift-icon.png"
          alt={env.appName}
          className="h-12 w-12 shrink-0 object-contain drop-shadow-md"
        />
        <div>
          <h1 className="text-xl font-semibold tracking-tight text-slate-900">
            {env.appName}
          </h1>
          <p dir={textDir} className="text-xs font-medium text-slate-500">
            {t(ui, 'appSubtitle')}
          </p>
        </div>
      </div>

      <div className="flex flex-wrap items-center gap-2.5">
        {mode === 'table' && (
          <button
            type="button"
            onClick={onExportZip}
            disabled={isExporting}
            className="inline-flex items-center gap-2 rounded-2xl border border-white/70 bg-white/70 px-4 py-2 text-xs font-semibold text-slate-800 shadow-sm backdrop-blur-xl transition-all duration-200 hover:bg-white/90 hover:shadow-md active:scale-95 disabled:cursor-not-allowed disabled:opacity-60"
          >
            {isExporting ? (
              <Loader2 className="h-3.5 w-3.5 animate-spin text-sky-500" />
            ) : (
              <Download className="h-3.5 w-3.5 text-sky-600" />
            )}
            <span dir={textDir}>
              {isExporting
                ? t(ui, 'renderingPageZip', { page: formattedPage })
                : t(ui, 'exportPageZip', { page: formattedPage })}
            </span>
          </button>
        )}

        <div
          role="group"
          aria-label={t(ui, 'modeTable')}
          className="inline-flex rounded-2xl border border-white/70 bg-white/55 p-1 shadow-sm backdrop-blur-xl"
        >
          <button
            type="button"
            onClick={() => onModeChange('table')}
            className={clsx(
              'inline-flex items-center gap-1.5 rounded-xl px-3.5 py-1.5 text-xs font-semibold transition-all duration-200',
              mode === 'table'
                ? 'bg-white text-slate-900 shadow-sm ring-1 ring-slate-900/5'
                : 'text-slate-600 hover:text-slate-900'
            )}
          >
            <Table2 className="h-3.5 w-3.5" />
            <span dir={textDir}>{t(ui, 'modeTable')}</span>
          </button>
          <button
            type="button"
            onClick={() => onModeChange('gallery')}
            className={clsx(
              'inline-flex items-center gap-1.5 rounded-xl px-3.5 py-1.5 text-xs font-semibold transition-all duration-200',
              mode === 'gallery'
                ? 'bg-white text-slate-900 shadow-sm ring-1 ring-slate-900/5'
                : 'text-slate-600 hover:text-slate-900'
            )}
          >
            <LayoutGrid className="h-3.5 w-3.5" />
            <span dir={textDir}>{t(ui, 'modeGallery')}</span>
          </button>
        </div>
      </div>
    </header>
  );
}
