import { useState } from 'react';
import { ChevronDown, Heart, Layers, MessageSquareText, Star } from 'lucide-react';
import { AnimatePresence, motion } from 'framer-motion';
import clsx from 'clsx';
import type {
  MovieReview,
  SeasonItem,
  SeriesLabels,
  TextDirection,
  UiDictionary,
} from '../types/movie';
import { formatDecimal, formatNumber, t } from '../utils/localization';
import { SeasonsBrowser } from './SeasonsBrowser';

interface ReviewsAccordionProps {
  likes: number;
  reviews: MovieReview[];
  locale: string;
  textDir: TextDirection;
  ui: UiDictionary;
  seasons?: SeasonItem[];
  seriesLabels?: SeriesLabels;
  defaultOpen?: boolean;
}

export function ReviewsAccordion({
  likes,
  reviews,
  locale,
  textDir,
  ui,
  seasons = [],
  seriesLabels,
  defaultOpen = false,
}: ReviewsAccordionProps) {
  const [isOpen, setIsOpen] = useState(defaultOpen);
  const [activeTab, setActiveTab] = useState<'reviews' | 'seasons'>('reviews');
  const hasSeasons = seasons.length > 0 && Boolean(seriesLabels);
  const formattedReviewCount = formatNumber(reviews.length, locale);

  return (
    <div className="rounded-2xl border border-white/60 bg-white/50 backdrop-blur-xl">
      <button
        type="button"
        onClick={() => setIsOpen((prev) => !prev)}
        aria-expanded={isOpen}
        className="flex w-full items-center justify-between gap-2 px-3.5 py-2.5 text-left text-xs font-semibold text-slate-700 transition hover:text-slate-950"
      >
        <div className="flex min-w-0 flex-wrap items-center gap-1.5">
          <span className="inline-flex shrink-0 items-center gap-1 rounded-full bg-rose-500/10 px-2 py-0.5 text-[11px] text-rose-600">
            <Heart className="h-3 w-3 fill-current" />
            <span>{formatNumber(likes, locale)}</span>
          </span>
          <span dir={textDir} className="inline-flex shrink-0 items-center gap-1 rounded-full bg-amber-500/10 px-2 py-0.5 text-[11px] text-amber-700">
            <MessageSquareText className="h-3 w-3" />
            <span>{t(ui, 'reviewsCountLabel', { count: formattedReviewCount })}</span>
          </span>
          {hasSeasons && seriesLabels && (
            <span dir={textDir} className="inline-flex shrink-0 items-center gap-1 rounded-full bg-violet-500/10 px-2 py-0.5 text-[11px] text-violet-700">
              <Layers className="h-3 w-3" />
              <span>
                {formatNumber(seasons.length, locale)} {seriesLabels.seasonsPluralLabel}
              </span>
            </span>
          )}
        </div>
        <ChevronDown
          className={clsx(
            'h-4 w-4 shrink-0 text-slate-400 transition-transform duration-200',
            isOpen && 'rotate-180'
          )}
        />
      </button>

      <AnimatePresence initial={false}>
        {isOpen && (
          <motion.div
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            transition={{ duration: 0.18 }}
            className="border-t border-white/50 px-3.5 py-3"
          >
            {hasSeasons && seriesLabels && (
              <div className="mb-3 inline-flex rounded-xl border border-white/60 bg-white/50 p-0.5">
                <button
                  type="button"
                  onClick={() => setActiveTab('reviews')}
                  className={clsx(
                    'rounded-lg px-3 py-1 text-[11px] font-semibold transition',
                    activeTab === 'reviews'
                      ? 'bg-white text-slate-900 shadow-xs'
                      : 'text-slate-600 hover:text-slate-900'
                  )}
                >
                  {t(ui, 'reviewsTabLabel', { count: formattedReviewCount })}
                </button>
                <button
                  type="button"
                  onClick={() => setActiveTab('seasons')}
                  className={clsx(
                    'rounded-lg px-3 py-1 text-[11px] font-semibold transition',
                    activeTab === 'seasons'
                      ? 'bg-white text-slate-900 shadow-xs'
                      : 'text-slate-600 hover:text-slate-900'
                  )}
                >
                  {seriesLabels.seasonsPluralLabel} ({formatNumber(seasons.length, locale)})
                </button>
              </div>
            )}

            {hasSeasons && seriesLabels && activeTab === 'seasons' ? (
              <SeasonsBrowser
                seasons={seasons}
                labels={seriesLabels}
                locale={locale}
                textDir={textDir}
                ui={ui}
              />
            ) : reviews.length === 0 ? (
              <p dir={textDir} className="text-xs italic text-slate-500">
                {t(ui, 'noReviewsText')}
              </p>
            ) : (
              <ul className="space-y-2.5">
                {reviews.map((review) => (
                  <li
                    key={review.id}
                    className="rounded-xl border border-white/60 bg-white/60 p-2.5 text-xs shadow-xs"
                  >
                    <div className="mb-1 flex items-center justify-between gap-2">
                      <span dir={textDir} className="font-semibold text-slate-900">
                        {review.author}{' '}
                        <span className="font-normal text-slate-500">
                          — {review.outlet}
                        </span>
                      </span>
                      <span className="inline-flex items-center gap-1 font-mono font-semibold text-amber-600">
                        <Star className="h-3 w-3 fill-current" />
                        {formatDecimal(review.rating, locale)}
                      </span>
                    </div>
                    <p
                      dir={textDir}
                      className={clsx(
                        'leading-relaxed text-slate-700',
                        textDir === 'rtl' && 'text-right'
                      )}
                    >
                      {review.text}
                    </p>
                  </li>
                ))}
              </ul>
            )}
          </motion.div>
        )}
      </AnimatePresence>
    </div>
  );
}
