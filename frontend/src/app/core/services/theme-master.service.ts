import { DOCUMENT } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { BehaviorSubject, tap } from 'rxjs';
import type {
  CurrentTheme,
  ThemeAsset,
  ThemeDetail,
  ThemeListItem,
  ThemeListQuery,
  ThemeLookups,
  ThemePagedResult,
  ThemeStatusRequest,
  UpsertThemeRequest,
} from '../models/theme-master.model';

@Injectable({ providedIn: 'root' })
export class ThemeMasterService {
  private readonly http = inject(HttpClient);
  private readonly document = inject(DOCUMENT);
  private readonly baseUrl = '/api/v1';
  private readonly currentThemeSubject = new BehaviorSubject<CurrentTheme | null>(null);
  private readonly appliedCssVariableKeys = new Set<string>();
  readonly currentTheme$ = this.currentThemeSubject.asObservable();

  getLookups() {
    return this.http.get<ThemeLookups>(`${this.baseUrl}/themes/lookups`);
  }

  listThemes(query: Partial<ThemeListQuery> = {}) {
    return this.http.get<ThemePagedResult<ThemeListItem>>(`${this.baseUrl}/themes`, {
      params: toListParams(query),
    });
  }

  getTheme(id: string) {
    return this.http.get<ThemeDetail>(`${this.baseUrl}/themes/${id}`);
  }

  createTheme(request: UpsertThemeRequest) {
    return this.http.post<ThemeDetail>(`${this.baseUrl}/themes`, request);
  }

  updateTheme(id: string, request: UpsertThemeRequest) {
    return this.http.put<void>(`${this.baseUrl}/themes/${id}`, request);
  }

  deleteTheme(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/themes/${id}`);
  }

  changeThemeStatus(id: string, status: string) {
    const request: ThemeStatusRequest = { status };
    return this.http.patch<void>(`${this.baseUrl}/themes/${id}/status`, request);
  }

  selectCurrentTheme(id: string) {
    return this.http.post<void>(`${this.baseUrl}/themes/${id}/select-current`, {});
  }

  getCurrentTheme() {
    return this.http.get<CurrentTheme>(`${this.baseUrl}/themes/current`).pipe(tap(theme => this.applyTheme(theme)));
  }

  getThemePreview(id: string) {
    return this.http.get<CurrentTheme>(`${this.baseUrl}/themes/${id}/preview`);
  }

  uploadThemeAsset(id: string, assetKey: string, file: File) {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<ThemeAsset>(`${this.baseUrl}/themes/${id}/assets/${encodeURIComponent(assetKey)}`, formData);
  }

  applyTheme(theme: CurrentTheme) {
    const root = this.document.documentElement;
    const nextVariables = Object.entries(theme.cssVariables ?? {}).filter(([key, value]) => key.startsWith('--') && !!value);
    const nextKeys = new Set(nextVariables.map(([key]) => key));
    this.appliedCssVariableKeys.forEach(key => {
      if (!nextKeys.has(key)) {
        root.style.removeProperty(key);
        this.appliedCssVariableKeys.delete(key);
      }
    });
    nextVariables.forEach(([key, value]) => {
      root.style.setProperty(key, value);
      this.appliedCssVariableKeys.add(key);
    });
    if (theme.assets.siteBackgroundImageUrl) {
      root.style.setProperty('--atithi-site-background-image', `url("${theme.assets.siteBackgroundImageUrl}")`);
    } else {
      root.style.removeProperty('--atithi-site-background-image');
    }
    if (theme.assets.siteLogoUrl) {
      root.style.setProperty('--atithi-site-logo-url', `url("${theme.assets.siteLogoUrl}")`);
    } else {
      root.style.removeProperty('--atithi-site-logo-url');
    }
    this.updateFavicon(theme.assets.faviconUrl);
    if (theme.titleText) this.document.title = theme.titleText;
    this.currentThemeSubject.next(theme);
  }

  private updateFavicon(url?: string | null) {
    if (!url) return;
    let link = this.document.querySelector<HTMLLinkElement>('link[rel="shortcut icon"], link[rel="icon"]');
    if (!link) {
      link = this.document.createElement('link');
      link.rel = 'icon';
      this.document.head.appendChild(link);
    }
    link.href = url;
  }
}

function toListParams(query: Partial<ThemeListQuery>) {
  let params = new HttpParams()
    .set('page', query.page ?? 1)
    .set('size', query.size ?? 20);
  if (query.search) params = params.set('search', query.search.trim());
  if (query.status) params = params.set('status', query.status);
  if (query.sort) params = params.set('sort', query.sort);
  return params;
}
