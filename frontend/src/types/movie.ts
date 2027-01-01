export type DisplayMode = 'table' | 'gallery';

export type MediaType = 'movie' | 'series';

export type UiDictionary = Record<string, string>;
export type TextDirection = 'ltr' | 'rtl';

export interface LocaleInfo {
  code: string;
  displayName: string;
  regionBadge: string;
  textDirection: TextDirection;
  ui: UiDictionary;
}

export interface MovieReview {
  id: string;
  author: string;
  outlet: string;
  rating: number;
  text: string;
}

export interface EpisodeItem {
  episodeNumber: number;
  title: string;
  runtimeMinutes: number;
}

export interface SeasonItem {
  seasonNumber: number;
  title: string;
  releaseYear: number;
  episodeCount: number;
  episodes: EpisodeItem[];
}

export interface SeriesLabels {
  seasonLabel: string;
  seasonsPluralLabel: string;
  episodeLabel: string;
  episodesPluralLabel: string;
}

export interface TrailerMetadata {
  posterUrl: string;
  videoUrl: string;
  tagline: string;
  durationSeconds: number;
  moodLabel: string;
  primaryColorHex: string;
  secondaryColorHex: string;
}

export interface MovieItem {
  sequenceIndex: number;
  mediaType: MediaType;
  mediaTypeLabel: string;
  title: string;
  actors: string[];
  director: string;
  year: number;
  genre: string;
  runtimeMinutes: number;
  likes: number;
  reviews: MovieReview[];
  seasons: SeasonItem[];
  seriesLabels: SeriesLabels;
  trailer: TrailerMetadata;
}

export interface MoviesPageResponse {
  locale: string;
  seed: string;
  page: number;
  pageSize: number;
  likesAvg: number;
  reviewsAvg: number;
  items: MovieItem[];
}

export interface GenerationParams {
  locale: string;
  seed: string;
  likesAvg: number;
  reviewsAvg: number;
}
