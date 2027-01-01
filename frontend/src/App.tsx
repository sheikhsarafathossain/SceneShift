import { useCallback, useEffect, useMemo, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useDebounce } from 'use-debounce';
import { MotionConfig } from 'framer-motion';
import { Loader2 } from 'lucide-react';
import { env } from './config/env';
import { downloadPageTrailersZip, fetchLocales } from './api/movieClient';
import type {
  DisplayMode,
  GenerationParams,
  TextDirection,
  UiDictionary,
} from './types/movie';
import { IridescentBackdrop } from './components/IridescentBackdrop';
import { TopHeader } from './components/TopHeader';
import { ControlToolbar } from './components/ControlToolbar';
import { MoviesTableView } from './components/MoviesTableView';
import { MoviesGalleryView } from './components/MoviesGalleryView';

function generateRandomSeed48BitPlus(): string {
  const buffer = new Uint32Array(2);
  crypto.getRandomValues(buffer);
  const high = BigInt(buffer[0]);
  const low = BigInt(buffer[1]);
  const combined64 = (high << 32n) | low;
  const min48Bit = 1n << 48n;
  const normalized = combined64 < min48Bit ? combined64 | min48Bit : combined64;
  return normalized.toString(10);
}

export function App() {
  const [mode, setMode] = useState<DisplayMode>('table');
  const [tablePage, setTablePage] = useState<number>(1);
  const [isExporting, setIsExporting] = useState(false);
  const [exportError, setExportError] = useState<string | null>(null);

  const [params, setParams] = useState<GenerationParams>({
    locale: env.defaultLocale,
    seed: env.defaultSeed,
    likesAvg: env.defaultLikesAvg,
    reviewsAvg: env.defaultReviewsAvg,
  });

  const [debouncedSeed] = useDebounce(params.seed.trim() || env.defaultSeed, 150);
  const [debouncedLikes] = useDebounce(params.likesAvg, 80);
  const [debouncedReviews] = useDebounce(params.reviewsAvg, 80);

  const effectiveParams: GenerationParams = {
    locale: params.locale,
    seed: debouncedSeed,
    likesAvg: debouncedLikes,
    reviewsAvg: debouncedReviews,
  };

  const { data: locales = [] } = useQuery({
    queryKey: ['locales'],
    queryFn: fetchLocales,
    staleTime: Infinity,
  });

  const activeLocaleObj = useMemo(() => {
    if (locales.length === 0) return null;
    return locales.find((l) => l.code === params.locale) ?? locales[0];
  }, [locales, params.locale]);

  const activeUi: UiDictionary | null = activeLocaleObj?.ui ?? null;
  const textDir: TextDirection = activeLocaleObj?.textDirection === 'rtl' ? 'rtl' : 'ltr';

  useEffect(() => {
    document.documentElement.lang = params.locale;
    document.documentElement.dir = 'ltr';
    if (activeUi?.appSubtitle) {
      document.title = `${env.appName} — ${activeUi.appSubtitle}`;
    }
  }, [params.locale, activeUi]);

  useEffect(() => {
    setTablePage(1);
    window.scrollTo({ top: 0, behavior: 'instant' });
  }, [
    effectiveParams.locale,
    effectiveParams.seed,
    effectiveParams.likesAvg,
    effectiveParams.reviewsAvg,
  ]);

  const handleParamsChange = useCallback((patch: Partial<GenerationParams>) => {
    setParams((prev) => ({ ...prev, ...patch }));
  }, []);

  const handleRandomizeSeed = useCallback(() => {
    setParams((prev) => ({ ...prev, seed: generateRandomSeed48BitPlus() }));
  }, []);

  const handleExportZip = useCallback(async () => {
    setExportError(null);
    setIsExporting(true);
    try {
      await downloadPageTrailersZip({
        locale: effectiveParams.locale,
        seed: effectiveParams.seed,
        page: tablePage,
        pageSize: env.pageSize,
        likesAvg: effectiveParams.likesAvg,
        reviewsAvg: effectiveParams.reviewsAvg,
      });
    } catch (err) {
      setExportError(
        err instanceof Error
          ? err.message
          : (activeUi?.exportErrorFallback ?? '')
      );
    } finally {
      setIsExporting(false);
    }
  }, [effectiveParams.locale, effectiveParams.seed, tablePage, activeUi]);

  if (!activeUi) {
    return (
      <MotionConfig reducedMotion="user">
        <IridescentBackdrop />
        <main className="flex min-h-screen w-full items-center justify-center px-3 py-4">
          <Loader2 className="h-7 w-7 animate-spin text-sky-500" />
        </main>
      </MotionConfig>
    );
  }

  return (
    <MotionConfig reducedMotion="user">
      <IridescentBackdrop />
      <main className="flex min-h-screen w-full min-w-0 flex-col gap-5 px-3 py-4 sm:px-4">
        <TopHeader
          mode={mode}
          onModeChange={setMode}
          onExportZip={handleExportZip}
          isExporting={isExporting}
          currentPage={tablePage}
          locale={params.locale}
          textDir={textDir}
          ui={activeUi}
        />

        <ControlToolbar
          params={params}
          locales={locales}
          textDir={textDir}
          ui={activeUi}
          onChange={handleParamsChange}
          onRandomizeSeed={handleRandomizeSeed}
        />

        {exportError && (
          <div
            role="alert"
            dir={textDir}
            className="rounded-2xl border border-rose-300/70 bg-rose-50/80 px-4 py-3 text-xs font-medium text-rose-800 backdrop-blur-xl"
          >
            {exportError}
          </div>
        )}

        {mode === 'table' ? (
          <MoviesTableView
            params={effectiveParams}
            page={tablePage}
            textDir={textDir}
            ui={activeUi}
            onPageChange={setTablePage}
          />
        ) : (
          <MoviesGalleryView params={effectiveParams} textDir={textDir} ui={activeUi} />
        )}
      </main>
    </MotionConfig>
  );
}

export default App;
