import { HttpClient } from '@angular/common/http';
import { Injectable, computed, effect, inject, isDevMode, signal } from '@angular/core';
import { catchError, map, of, tap } from 'rxjs';
import { LanguageService, SupportedLanguageCode } from './language.service';
import { normalizeMojibakePayload } from '../text/mojibake.util';

type TranslationMap = Record<string, string>;

@Injectable({ providedIn: 'root' })
export class TranslationService {
  private readonly http = inject(HttpClient);
  private readonly languageService = inject(LanguageService);
  private readonly fallbackLanguage: SupportedLanguageCode = 'en-IN';
  private readonly translations = signal<TranslationMap>({});
  private readonly fallbackTranslations = signal<TranslationMap>({});
  private readonly missingKeys = new Set<string>();
  private missingKeyUpdateScheduled = false;
  readonly missingTranslationKeys = signal<string[]>([]);
  readonly activeLanguage = computed(() => this.languageService.currentLanguageSignal());

  constructor() {
    this.loadLanguage(this.fallbackLanguage, true).subscribe();
    effect(() => {
      this.loadLanguage(this.activeLanguage()).subscribe();
    });
  }

  translate(key: string, params?: Record<string, string | number>): string {
    const value = this.resolveTranslation(key) ?? this.trackMissingKey(key);
    return this.interpolate(value, params);
  }

  translateOrDefault(key: string | undefined, defaultValue: string, params?: Record<string, string | number>): string {
    if (!key) {
      return this.interpolate(defaultValue, params);
    }

    return this.interpolate(this.resolveTranslation(key) ?? defaultValue, params);
  }

  private resolveTranslation(key: string): string | undefined {
    return this.translations()[key] ?? this.fallbackTranslations()[key];
  }

  private trackMissingKey(key: string) {
    if (!this.missingKeys.has(key)) {
      this.missingKeys.add(key);
      this.scheduleMissingKeyUpdate();
      if (isDevMode()) {
        console.warn(`Missing translation key: ${key}`);
      }
    }

    return humanizeMissingKey(key);
  }

  private scheduleMissingKeyUpdate() {
    if (this.missingKeyUpdateScheduled) {
      return;
    }

    this.missingKeyUpdateScheduled = true;
    queueMicrotask(() => {
      this.missingKeyUpdateScheduled = false;
      this.missingTranslationKeys.set([...this.missingKeys].sort());
    });
  }

  private interpolate(value: string, params?: Record<string, string | number>) {
    if (!params) {
      return value;
    }

    return Object.entries(params).reduce(
      (message, [name, replacement]) => message.replaceAll(`{${name}}`, String(replacement)),
      value
    );
  }

  loadLanguage(languageCode: SupportedLanguageCode, asFallback = false) {
    return this.http.get<TranslationMap>(`/assets/i18n/${languageCode}.json`, {
      params: { v: String(Date.now()) },
    }).pipe(
      tap(translationsMap => {
        const normalizedMap = normalizeMojibakePayload(translationsMap);
        if (asFallback) {
          this.fallbackTranslations.set(normalizedMap);
        }

        if (!asFallback || languageCode === this.activeLanguage()) {
          this.translations.set(normalizedMap);
        }
      }),
      map(() => true),
      catchError(() => {
        if (!asFallback) {
          this.translations.set(this.fallbackTranslations());
        }
        return of(false);
      })
    );
  }
}

function humanizeMissingKey(key: string) {
  const leaf = key.split('.').filter(Boolean).pop() ?? key;
  return leaf
    .replace(/([a-z0-9])([A-Z])/g, '$1 $2')
    .replace(/[-_]+/g, ' ')
    .replace(/\s+/g, ' ')
    .trim()
    .replace(/\b\w/g, match => match.toUpperCase()) || key;
}
