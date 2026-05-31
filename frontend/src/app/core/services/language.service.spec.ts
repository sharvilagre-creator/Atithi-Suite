import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { languageInterceptor } from '../http/language.interceptor';
import { LanguageService } from './language.service';

describe('LanguageService', () => {
  beforeEach(() => {
    localStorage.removeItem('atithi.language');
    document.cookie = '.AspNetCore.Culture=; path=/; max-age=0';
    TestBed.configureTestingModule({
      providers: [
        LanguageService,
        provideHttpClient(withInterceptors([languageInterceptor])),
        provideHttpClientTesting(),
      ],
    });
  });

  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('normalizes neutral and regional language codes', () => {
    const service = TestBed.inject(LanguageService);

    expect(service.normalize('mr')).toBe('mr-IN');
    expect(service.normalize('mr-IN')).toBe('mr-IN');
    expect(service.normalize('en')).toBe('en-IN');
    expect(service.normalize('fr-FR')).toBe('en-IN');
  });

  it('stores the selected language, updates the culture cookie, and sets html lang', () => {
    const service = TestBed.inject(LanguageService);

    expect(service.setLanguage('mr')).toBe('mr-IN');

    expect(service.currentLanguage).toBe('mr-IN');
    expect(localStorage.getItem('atithi.language')).toBe('mr-IN');
    expect(document.documentElement.lang).toBe('mr-IN');
    expect(document.cookie).toContain('.AspNetCore.Culture=');
  });

  it('adds Accept-Language to outgoing API requests', () => {
    const service = TestBed.inject(LanguageService);
    const http = TestBed.inject(HttpClient);
    const httpMock = TestBed.inject(HttpTestingController);
    service.setLanguage('mr-IN');

    http.get('/api/v1/localization/languages').subscribe();

    const request = httpMock.expectOne('/api/v1/localization/languages');
    expect(request.request.headers.get('Accept-Language')).toBe('mr-IN');
    request.flush([]);
  });
});
