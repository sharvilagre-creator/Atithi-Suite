import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { computed } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TranslationService } from './translation.service';

describe('TranslationService', () => {
  let service: TranslationService;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.removeItem('atithi.language');
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(TranslationService);
    http = TestBed.inject(HttpTestingController);
    flushLanguage('en-IN', {
      'layout.logout': 'Logout',
      'nav.dashboard': 'Dashboard',
    });
  });

  afterEach(() => {
    http.verify();
  });

  it('translates loaded keys and interpolates parameters', () => {
    expect(service.translate('layout.logout')).toBe('Logout');
    expect(service.translate('welcome.message', { name: 'Asha' })).toBe('Message');

    service.loadLanguage('mr-IN').subscribe();
    flushLanguage('mr-IN', { 'welcome.message': 'Namaste {name}' });

    expect(service.translate('welcome.message', { name: 'Asha' })).toBe('Namaste Asha');
  });

  it('falls back to English for missing Marathi keys and humanizes keys absent everywhere', () => {
    service.loadLanguage('mr-IN').subscribe();
    flushLanguage('mr-IN', { 'layout.logout': 'Baher pada' });

    expect(service.translate('layout.logout')).toBe('Baher pada');
    expect(service.translate('nav.dashboard')).toBe('Dashboard');
    expect(service.translate('hotelList.hotelCode')).toBe('Hotel Code');
  });

  it('uses explicit defaults before humanizing missing keys', () => {
    expect(service.translateOrDefault('hotelList.addHotel', 'Add Hotel')).toBe('Add Hotel');
    expect(service.translateOrDefault(undefined, 'Fallback {count}', { count: 2 })).toBe('Fallback 2');
  });

  it('repairs mojibake translation values while loading a language file', () => {
    service.loadLanguage('mr-IN').subscribe();
    flushLanguage('mr-IN', { 'roomType.example': '\u00e0\u00a4\u00a1\u00e0\u00a4\u00bf\u00e0\u00a4\u00b2\u00e0\u00a4\u0095\u00e0\u00a5\u008d\u00e0\u00a4\u00b8 \u00e0\u00a4\u00b0\u00e0\u00a5\u0082\u00e0\u00a4\u00ae' });

    expect(service.translate('roomType.example')).toBe('\u0921\u093f\u0932\u0915\u094d\u0938 \u0930\u0942\u092e');
  });

  it('repairs double-encoded translation values while loading a language file', () => {
    service.loadLanguage('mr-IN').subscribe();
    flushLanguage('mr-IN', {
      'roomType.example': '\u00c3\u00a0\u00c2\u00a4\u00c2\u00a1\u00c3\u00a0\u00c2\u00a4\u00c2\u00bf\u00c3\u00a0\u00c2\u00a4\u00c2\u00b2\u00c3\u00a0\u00c2\u00a4\u00c2\u0095\u00c3\u00a0\u00c2\u00a5\u00c2\u008d\u00c3\u00a0\u00c2\u00a4\u00c2\u00b8 \u00c3\u00a0\u00c2\u00a4\u00c2\u00b0\u00c3\u00a0\u00c2\u00a5\u00c2\u0082\u00c3\u00a0\u00c2\u00a4\u00c2\u00ae',
    });

    expect(service.translate('roomType.example')).toBe('\u0921\u093f\u0932\u0915\u094d\u0938 \u0930\u0942\u092e');
  });

  it('records missing keys while rendering a readable fallback', async () => {
    expect(service.translate('roomReports.option.roomList')).toBe('Room List');
    await Promise.resolve();
    expect(service.missingTranslationKeys()).toContain('roomReports.option.roomList');
  });

  it('does not write missing-key state while translations are read inside a computed', async () => {
    const label = computed(() => service.translate('nav.security-menu-permissions'));

    expect(() => label()).not.toThrow();
    expect(label()).toBe('Security Menu Permissions');

    await Promise.resolve();
    expect(service.missingTranslationKeys()).toContain('nav.security-menu-permissions');
  });

  it('restores fallback translations when an active language file fails to load', () => {
    service.loadLanguage('mr-IN').subscribe();

    const request = http.expectOne(req => req.url === '/assets/i18n/mr-IN.json');
    request.flush('missing', { status: 404, statusText: 'Not Found' });

    expect(service.translate('layout.logout')).toBe('Logout');
  });

  function flushLanguage(languageCode: string, body: Record<string, string>) {
    const requests = http.match(req => req.url === `/assets/i18n/${languageCode}.json`);
    expect(requests.length).toBeGreaterThan(0);
    for (const request of requests) {
      request.flush(body);
    }
  }
});
