import { HttpClient } from '@angular/common/http';
import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { catchError, map, of, tap } from 'rxjs';
import { LanguageService, SupportedLanguageCode } from './language.service';

type TranslationMap = Record<string, string>;

@Injectable({ providedIn: 'root' })
export class TranslationService {
  private readonly http = inject(HttpClient);
  private readonly languageService = inject(LanguageService);
  private readonly fallbackLanguage: SupportedLanguageCode = 'en-IN';
  private readonly translations = signal<TranslationMap>({});
  private readonly fallbackTranslations = signal<TranslationMap>({});
  readonly activeLanguage = computed(() => this.languageService.currentLanguageSignal());

  constructor() {
    this.loadLanguage(this.fallbackLanguage, true).subscribe();
    effect(() => {
      this.loadLanguage(this.activeLanguage()).subscribe();
    });
  }

  translate(key: string, params?: Record<string, string | number>): string {
    const value = this.translations()[key] ?? this.fallbackTranslations()[key] ?? key;
    return this.interpolate(value, params);
  }

  translateOrDefault(key: string | undefined, defaultValue: string, params?: Record<string, string | number>): string {
    if (!key) {
      return this.interpolate(defaultValue, params);
    }

    const translated = this.translate(key, params);
    return translated === key ? this.interpolate(defaultValue, params) : translated;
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
      tap(map => {
        if (asFallback) {
          this.fallbackTranslations.set(map);
        }

        if (!asFallback || languageCode === this.activeLanguage()) {
          this.translations.set(map);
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
