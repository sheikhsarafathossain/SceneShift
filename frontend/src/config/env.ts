import { z } from 'zod';

const envSchema = z.object({
  VITE_API_BASE_URL: z
    .string()
    .optional()
    .default('')
    .transform((v) => v.trim())
    .refine((v) => v === '' || z.string().url().safeParse(v).success, {
      message: 'Must be a valid URL or empty for same-origin',
    }),
  VITE_APP_NAME: z.string().min(1),
  VITE_DEFAULT_LOCALE: z.string().min(2),
  VITE_DEFAULT_SEED: z.string().min(1),
  VITE_DEFAULT_LIKES_AVG: z.coerce.number().min(0).max(10),
  VITE_DEFAULT_REVIEWS_AVG: z.coerce.number().min(0).max(10),
  VITE_PAGE_SIZE: z.coerce.number().int().min(1).max(50),
});

const parsed = envSchema.safeParse(import.meta.env);

if (!parsed.success) {
  throw new Error(
    `Invalid frontend environment configuration: ${parsed.error.issues
      .map((issue) => `${issue.path.join('.')}: ${issue.message}`)
      .join(', ')}`
  );
}

export const env = {
  apiBaseUrl: parsed.data.VITE_API_BASE_URL.replace(/\/+$/, ''),
  appName: parsed.data.VITE_APP_NAME,
  defaultLocale: parsed.data.VITE_DEFAULT_LOCALE,
  defaultSeed: parsed.data.VITE_DEFAULT_SEED,
  defaultLikesAvg: parsed.data.VITE_DEFAULT_LIKES_AVG,
  defaultReviewsAvg: parsed.data.VITE_DEFAULT_REVIEWS_AVG,
  pageSize: parsed.data.VITE_PAGE_SIZE,
} as const;
