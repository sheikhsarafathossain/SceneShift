import axios from 'axios';
import { env } from '../config/env';
import type { LocaleInfo, MoviesPageResponse } from '../types/movie';

const api = axios.create({
  baseURL: env.apiBaseUrl,
  timeout: 60000,
});

export function resolveMediaUrl(relativeOrAbsoluteUrl: string): string {
  if (relativeOrAbsoluteUrl.startsWith('http://') || relativeOrAbsoluteUrl.startsWith('https://')) {
    return relativeOrAbsoluteUrl;
  }
  return `${env.apiBaseUrl}${relativeOrAbsoluteUrl}`;
}

export async function fetchLocales(): Promise<LocaleInfo[]> {
  const { data } = await api.get<LocaleInfo[]>('/api/locales');
  return data;
}

export async function fetchMoviesPage(params: {
  locale: string;
  seed: string;
  page: number;
  pageSize: number;
  likesAvg: number;
  reviewsAvg: number;
}): Promise<MoviesPageResponse> {
  const { data } = await api.get<MoviesPageResponse>('/api/movies', { params });
  return data;
}

export async function downloadPageTrailersZip(params: {
  locale: string;
  seed: string;
  page: number;
  pageSize: number;
  likesAvg: number;
  reviewsAvg: number;
}): Promise<void> {
  const response = await api.get<Blob>('/api/movies/export', {
    params,
    responseType: 'blob',
    timeout: 180000,
  });

  const disposition = response.headers['content-disposition'] as string | undefined;
  let filename = `sceneshift-${params.locale}-page-${params.page}.zip`;
  if (disposition) {
    const match = disposition.match(/filename[^;=\n]*=((['"]).*?\2|[^;\n]*)/i);
    if (match?.[1]) {
      filename = match[1].replace(/['"]/g, '');
    }
  }

  const blobUrl = URL.createObjectURL(response.data);
  const anchor = document.createElement('a');
  anchor.href = blobUrl;
  anchor.download = filename;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  URL.revokeObjectURL(blobUrl);
}
