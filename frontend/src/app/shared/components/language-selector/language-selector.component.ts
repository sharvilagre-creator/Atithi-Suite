import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject } from '@angular/core';
import { AuthService } from '../../../core/auth/auth.service';
import { LanguageService, type SupportedLanguageCode } from '../../../core/services/language.service';

interface LanguagePreferenceResponse {
  languageCode: string;
}

interface CustomerLanguagePreferenceEnvelope {
  data?: LanguagePreferenceResponse | null;
}

type LanguagePreferencePayload = LanguagePreferenceResponse | CustomerLanguagePreferenceEnvelope;

@Component({
  selector: 'app-language-selector',
  standalone: true,
  template: `
    <section class="language-selector" aria-label="Language">
      @for (language of languageService.supportedLanguages; track language.languageCode) {
        <button
          type="button"
          class="language-option"
          [class.active]="languageService.currentLanguage === language.languageCode"
          [attr.aria-pressed]="languageService.currentLanguage === language.languageCode"
          (click)="selectLanguage(language.languageCode)"
        >
          {{ language.languageCode === 'mr-IN' ? language.nativeName : language.nativeName }}
        </button>
      }
    </section>
  `,
  styles: [
    `
      :host {
        display: inline-flex;
        align-items: center;
        vertical-align: middle;
      }

      :host-context(.hotel-erp-page) {
        margin: 0 8px 0 0;
        color: #fff;
      }

      .language-selector {
        display: inline-grid;
        grid-template-columns: repeat(2, minmax(0, auto));
        align-items: center;
        height: 30px;
        overflow: hidden;
        border: 1px solid rgba(255, 255, 255, 0.42);
        border-radius: 2px;
        background: rgba(255, 255, 255, 0.08);
        box-shadow: inset 0 1px rgba(255, 255, 255, 0.1);
      }

      .language-option {
        min-width: 58px;
        height: 100%;
        border: 0;
        border-right: 1px solid rgba(255, 255, 255, 0.28);
        background: transparent;
        color: currentColor;
        cursor: pointer;
        font: inherit;
        font-size: 12px;
        font-weight: 600;
        line-height: 1;
        padding: 0 10px;
        transition:
          background-color 0.16s ease,
          color 0.16s ease;
      }

      .language-option:last-child {
        border-right: 0;
      }

      .language-option.active {
        background: #ffffff;
        color: #073760;
        font-weight: 700;
      }

      .language-option:not(.active):hover {
        background: rgba(255, 255, 255, 0.12);
      }

      .language-option:focus-visible {
        outline: 2px solid #f5a623;
        outline-offset: -2px;
      }
    `,
  ],
})
export class LanguageSelectorComponent implements OnInit {
  readonly languageService = inject(LanguageService);
  private readonly auth = inject(AuthService);
  private readonly http = inject(HttpClient);

  ngOnInit() {
    if (!this.auth.isAuthenticated()) {
      return;
    }

    const endpoint = this.auth.isCustomer() ? '/api/v1/customer/me/language' : '/api/v1/users/me/language';
    this.http.get<LanguagePreferencePayload>(endpoint).subscribe({
      next: response => {
        const languageCode = this.readLanguageCode(response);
        if (languageCode) {
          this.languageService.setLanguage(languageCode);
        }
      },
      error: () => undefined,
    });
  }

  selectLanguage(languageCode: SupportedLanguageCode) {
    const selected = this.languageService.setLanguage(languageCode);
    this.savePreference(selected);
  }

  private savePreference(languageCode: SupportedLanguageCode) {
    if (!this.auth.isAuthenticated()) {
      return;
    }

    const endpoint = this.auth.isCustomer() ? '/api/v1/customer/me/language' : '/api/v1/users/me/language';
    this.http.put(endpoint, { languageCode }).subscribe({ error: () => undefined });
  }

  private readLanguageCode(response: LanguagePreferencePayload | null | undefined): string | null {
    if (!response) {
      return null;
    }

    if ('languageCode' in response) {
      return response.languageCode;
    }

    return response.data?.languageCode ?? null;
  }
}
