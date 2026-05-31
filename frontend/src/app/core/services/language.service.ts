import { Injectable, signal } from '@angular/core';

export type SupportedLanguageCode = 'en-IN' | 'mr-IN';

export interface SupportedLanguage {
  languageCode: SupportedLanguageCode;
  languageName: string;
  nativeName: string;
  isDefault: boolean;
}

const STORAGE_KEY = 'atithi.language';
const DEFAULT_LANGUAGE: SupportedLanguageCode = 'en-IN';
const SUPPORTED_LANGUAGES: SupportedLanguage[] = [
  { languageCode: 'en-IN', languageName: 'English India', nativeName: 'English', isDefault: true },
  { languageCode: 'mr-IN', languageName: 'Marathi India', nativeName: '\u092e\u0930\u093e\u0920\u0940', isDefault: false },
];

@Injectable({ providedIn: 'root' })
export class LanguageService {
  readonly supportedLanguages = SUPPORTED_LANGUAGES;
  readonly currentLanguageSignal = signal<SupportedLanguageCode>(this.readInitialLanguage());

  get currentLanguage(): SupportedLanguageCode {
    return this.currentLanguageSignal();
  }

  setLanguage(languageCode: string): SupportedLanguageCode {
    const normalized = this.normalize(languageCode);
    this.currentLanguageSignal.set(normalized);
    localStorage.setItem(STORAGE_KEY, normalized);
    document.cookie = `.AspNetCore.Culture=c=${normalized}|uic=${normalized}; path=/; max-age=31536000; SameSite=Lax`;
    document.documentElement.lang = normalized;
    return normalized;
  }

  normalize(languageCode: string | null | undefined): SupportedLanguageCode {
    switch ((languageCode ?? '').trim().toLowerCase()) {
      case 'mr':
      case 'mr-in':
        return 'mr-IN';
      case 'en':
      case 'en-in':
      default:
        return DEFAULT_LANGUAGE;
    }
  }

  private readInitialLanguage(): SupportedLanguageCode {
    const stored = typeof localStorage === 'undefined' ? null : localStorage.getItem(STORAGE_KEY);
    const language = this.normalize(stored ?? navigator.language);
    if (typeof document !== 'undefined') {
      document.documentElement.lang = language;
    }

    return language;
  }
}
