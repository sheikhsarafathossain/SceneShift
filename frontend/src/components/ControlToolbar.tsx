import { useEffect, useState, type ReactNode } from 'react';
import { Dices, Globe2, Heart, MessageSquareText, Sparkles } from 'lucide-react';
import type {
  GenerationParams,
  LocaleInfo,
  TextDirection,
  UiDictionary,
} from '../types/movie';
import { formatDecimal, t } from '../utils/localization';

interface ControlToolbarProps {
  params: GenerationParams;
  locales: LocaleInfo[];
  textDir: TextDirection;
  ui: UiDictionary;
  onChange: (patch: Partial<GenerationParams>) => void;
  onRandomizeSeed: () => void;
}

interface MetricControlProps {
  id: string;
  label: string;
  value: number;
  locale: string;
  textDir: TextDirection;
  accentClass: string;
  icon: ReactNode;
  onCommit: (next: number) => void;
}

function clampMetric(raw: string): number {
  const normalized = raw.replace(',', '.').trim();
  const parsed = Number.parseFloat(normalized);
  if (Number.isNaN(parsed)) return 0;
  return Math.min(10, Math.max(0, Math.round(parsed * 10) / 10));
}

function MetricControl({
  id,
  label,
  value,
  locale,
  textDir,
  accentClass,
  icon,
  onCommit,
}: MetricControlProps) {
  const [isEditing, setIsEditing] = useState(false);
  const [draft, setDraft] = useState(() => formatDecimal(value, locale));

  useEffect(() => {
    if (!isEditing) {
      setDraft(formatDecimal(value, locale));
    }
  }, [value, locale, isEditing]);

  return (
    <div className="flex min-w-0 items-center gap-2.5 rounded-2xl border border-white/70 bg-white/65 px-3 py-2 shadow-inner shadow-slate-900/5">
      {icon}
      <div className="flex min-w-0 flex-1 flex-col gap-1">
        <div className="flex items-center justify-between gap-2">
          <label
            htmlFor={id}
            dir={textDir}
            className="text-[10px] font-semibold uppercase tracking-wider text-slate-500"
          >
            {label}
          </label>
          <input
            id={id}
            type="text"
            inputMode="decimal"
            value={isEditing ? draft : formatDecimal(value, locale)}
            onFocus={() => {
              setIsEditing(true);
              setDraft(formatDecimal(value, locale));
            }}
            onChange={(e) => {
              const raw = e.target.value;
              setDraft(raw);
              if (/^\d+([.,]\d+)?$/.test(raw.trim())) {
                onCommit(clampMetric(raw));
              }
            }}
            onBlur={() => {
              setIsEditing(false);
              onCommit(clampMetric(draft));
            }}
            className="w-12 rounded-lg bg-white/80 px-1.5 py-0.5 text-center font-mono text-xs font-semibold text-slate-900 ring-1 ring-slate-900/10 focus:outline-none"
          />
        </div>
        <input
          aria-label={label}
          type="range"
          min={0}
          max={10}
          step={0.1}
          value={value}
          onChange={(e) => onCommit(clampMetric(e.target.value))}
          className={`h-1.5 w-full cursor-pointer ${accentClass}`}
        />
      </div>
    </div>
  );
}

export function ControlToolbar({
  params,
  locales,
  textDir,
  ui,
  onChange,
  onRandomizeSeed,
}: ControlToolbarProps) {
  return (
    <section
      aria-label={t(ui, 'regionLabel')}
      className="rounded-3xl border border-white/75 bg-white/60 p-3 shadow-xl shadow-sky-950/5 ring-1 ring-white/40 backdrop-blur-2xl"
    >
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <div className="flex min-w-0 items-center gap-2.5 rounded-2xl border border-white/70 bg-white/65 px-3 py-2 shadow-inner shadow-slate-900/5">
          <Globe2 className="h-4 w-4 shrink-0 text-sky-600" />
          <div className="flex min-w-0 flex-1 flex-col">
            <label
              htmlFor="locale-select"
              dir={textDir}
              className="text-[10px] font-semibold uppercase tracking-wider text-slate-500"
            >
              {t(ui, 'regionLabel')}
            </label>
            <select
              id="locale-select"
              dir={textDir}
              value={params.locale}
              onChange={(e) => onChange({ locale: e.target.value })}
              className="w-full cursor-pointer bg-transparent text-xs font-semibold text-slate-900 focus:outline-none"
            >
              {locales.map((loc) => (
                <option
                  key={loc.code}
                  value={loc.code}
                  className="bg-white text-slate-900"
                >
                  {loc.displayName}
                </option>
              ))}
            </select>
          </div>
        </div>

        <div className="flex min-w-0 items-center gap-2 rounded-2xl border border-white/70 bg-white/65 px-3 py-2 shadow-inner shadow-slate-900/5">
          <Sparkles className="h-4 w-4 shrink-0 text-indigo-500" />
          <div className="flex min-w-0 flex-1 flex-col">
            <label
              htmlFor="seed-input"
              dir={textDir}
              className="text-[10px] font-semibold uppercase tracking-wider text-slate-500"
            >
              {t(ui, 'seedLabel')}
            </label>
            <input
              id="seed-input"
              type="text"
              inputMode="numeric"
              value={params.seed}
              onChange={(e) => onChange({ seed: e.target.value })}
              placeholder={t(ui, 'seedPlaceholder')}
              className="w-full bg-transparent font-mono text-xs font-semibold text-slate-900 placeholder:text-slate-400 focus:outline-none"
            />
          </div>
          <button
            type="button"
            onClick={onRandomizeSeed}
            title={t(ui, 'seedRandomizeTitle')}
            aria-label={t(ui, 'seedRandomizeTitle')}
            className="inline-flex h-7 w-7 shrink-0 items-center justify-center rounded-xl bg-gradient-to-br from-sky-500/15 to-indigo-500/20 text-indigo-700 transition-all duration-150 hover:from-sky-500/25 hover:to-indigo-500/30 active:scale-90"
          >
            <Dices className="h-3.5 w-3.5" />
          </button>
        </div>

        <MetricControl
          id="likes-number"
          label={t(ui, 'likesLabel')}
          value={params.likesAvg}
          locale={params.locale}
          textDir={textDir}
          accentClass="accent-rose-500"
          icon={<Heart className="h-4 w-4 shrink-0 text-rose-500" />}
          onCommit={(likesAvg) => onChange({ likesAvg })}
        />

        <MetricControl
          id="reviews-number"
          label={t(ui, 'reviewsLabel')}
          value={params.reviewsAvg}
          locale={params.locale}
          textDir={textDir}
          accentClass="accent-amber-500"
          icon={<MessageSquareText className="h-4 w-4 shrink-0 text-amber-500" />}
          onCommit={(reviewsAvg) => onChange({ reviewsAvg })}
        />
      </div>
    </section>
  );
}
