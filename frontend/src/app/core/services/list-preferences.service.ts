import { Injectable, signal } from '@angular/core';

export const DEFAULT_ROWS_PER_PAGE = 20;
export const MIN_ROWS_PER_PAGE = 1;
export const MAX_ROWS_PER_PAGE = 100;
export const ROWS_PER_PAGE_STORAGE_KEY = 'atithi.rowsPerPage';

@Injectable({ providedIn: 'root' })
export class ListPreferencesService {
  private readonly rowsPerPageSignal = signal<number | null>(readStoredRowsPerPage());
  readonly rowsPerPage = this.rowsPerPageSignal.asReadonly();

  getRowsPerPage(fallback = DEFAULT_ROWS_PER_PAGE) {
    return normalizeRowsPerPage(this.rowsPerPageSignal()) ?? coerceRowsPerPage(fallback);
  }

  setRowsPerPage(value: number | null | undefined) {
    const rowsPerPage = normalizeRowsPerPage(value);
    this.rowsPerPageSignal.set(rowsPerPage);

    const storage = safeStorage();
    if (!storage) return;

    if (rowsPerPage === null) {
      storage.removeItem(ROWS_PER_PAGE_STORAGE_KEY);
      return;
    }

    storage.setItem(ROWS_PER_PAGE_STORAGE_KEY, String(rowsPerPage));
  }
}

export function normalizeRowsPerPage(value: number | string | null | undefined) {
  if (value === null || value === undefined || value === '') return null;
  const numeric = Number(value);
  if (!Number.isFinite(numeric)) return null;
  return coerceRowsPerPage(numeric);
}

export function coerceRowsPerPage(value: number) {
  return Math.min(MAX_ROWS_PER_PAGE, Math.max(MIN_ROWS_PER_PAGE, Math.trunc(value)));
}

function readStoredRowsPerPage() {
  return normalizeRowsPerPage(safeStorage()?.getItem(ROWS_PER_PAGE_STORAGE_KEY));
}

function safeStorage() {
  try {
    return typeof localStorage === 'undefined' ? null : localStorage;
  } catch {
    return null;
  }
}
