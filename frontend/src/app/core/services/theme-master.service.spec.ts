import { DOCUMENT } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ThemeMasterService } from './theme-master.service';

describe('ThemeMasterService', () => {
  let service: ThemeMasterService;
  let http: HttpTestingController;
  let documentRef: Document;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ThemeMasterService);
    http = TestBed.inject(HttpTestingController);
    documentRef = TestBed.inject(DOCUMENT);
  });

  afterEach(() => {
    documentRef.documentElement.removeAttribute('style');
    documentRef.querySelector('link[rel="icon"]')?.remove();
    http.verify();
  });

  it('sends theme list query params', () => {
    service.listThemes({ page: 2, size: 50, search: ' ocean ', status: 'Active', sort: 'status' }).subscribe();

    const request = http.expectOne(req => req.url === '/api/v1/themes');
    expect(request.request.params.get('page')).toBe('2');
    expect(request.request.params.get('size')).toBe('50');
    expect(request.request.params.get('search')).toBe('ocean');
    expect(request.request.params.get('status')).toBe('Active');
    expect(request.request.params.get('sort')).toBe('status');
    request.flush({ items: [], totalCount: 0, page: 2, size: 50, pageSize: 50 });
  });

  it('uses Theme Master CRUD and status endpoints', () => {
    const payload = {
      themeName: 'Ocean Blue',
      status: 'Active',
      settings: [{ key: 'site.background.color', value: '#112233' }],
    };

    service.createTheme(payload).subscribe(result => expect(result.themeName).toBe('Ocean Blue'));
    const create = http.expectOne('/api/v1/themes');
    expect(create.request.method).toBe('POST');
    expect(create.request.body).toEqual(payload);
    create.flush({ ...payload, id: 'theme-1', isCurrent: false, modifiedOnUtc: null, settings: [], assets: [] });

    service.updateTheme('theme-1', payload).subscribe();
    const update = http.expectOne('/api/v1/themes/theme-1');
    expect(update.request.method).toBe('PUT');
    expect(update.request.body).toEqual(payload);
    update.flush(null);

    service.changeThemeStatus('theme-1', 'Inactive').subscribe();
    const status = http.expectOne('/api/v1/themes/theme-1/status');
    expect(status.request.method).toBe('PATCH');
    expect(status.request.body).toEqual({ status: 'Inactive' });
    status.flush(null);

    service.deleteTheme('theme-1').subscribe();
    const remove = http.expectOne('/api/v1/themes/theme-1');
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null);
  });

  it('applies current theme CSS variables, title, favicon, and asset variables', () => {
    service.getCurrentTheme().subscribe(theme => expect(theme.themeName).toBe('Ocean Blue'));

    const request = http.expectOne('/api/v1/themes/current');
    request.flush({
      id: 'theme-1',
      themeName: 'Ocean Blue',
      titleText: 'Ocean Console',
      cssVariables: {
        '--atithi-header-background-color': '#004477',
        '--atithi-form-control-border-color': '#8899aa',
      },
      assets: {
        siteLogoUrl: '/theme-assets/logo.png',
        siteBackgroundImageUrl: '/theme-assets/background.png',
        faviconUrl: '/theme-assets/favicon.ico',
      },
      tileBackgrounds: {},
    });

    expect(documentRef.documentElement.style.getPropertyValue('--atithi-header-background-color')).toBe('#004477');
    expect(documentRef.documentElement.style.getPropertyValue('--atithi-site-background-image')).toBe(
      'url("/theme-assets/background.png")'
    );
    expect(documentRef.documentElement.style.getPropertyValue('--atithi-site-logo-url')).toBe(
      'url("/theme-assets/logo.png")'
    );
    expect(documentRef.title).toBe('Ocean Console');
    expect(documentRef.querySelector<HTMLLinkElement>('link[rel="icon"]')?.href).toContain('/theme-assets/favicon.ico');
  });

  it('removes CSS variables that were applied by a previous theme but are absent from the next one', () => {
    service.applyTheme({
      id: 'theme-1',
      themeName: 'Temporary',
      titleText: 'Temporary',
      cssVariables: {
        '--atithi-header-background-color': '#112233',
        '--atithi-planner-booking-confirmed-color': '#445566',
      },
      assets: {},
      tileBackgrounds: {},
    });

    service.applyTheme({
      id: 'theme-2',
      themeName: 'Clean',
      titleText: 'Clean',
      cssVariables: {
        '--atithi-header-background-color': '#abcdef',
      },
      assets: {},
      tileBackgrounds: {},
    });

    expect(documentRef.documentElement.style.getPropertyValue('--atithi-header-background-color')).toBe('#abcdef');
    expect(documentRef.documentElement.style.getPropertyValue('--atithi-planner-booking-confirmed-color')).toBe('');
  });

  it('uploads theme assets as multipart form data', () => {
    const file = new File(['logo'], 'logo.png', { type: 'image/png' });

    service.uploadThemeAsset('theme-1', 'site.logo', file).subscribe();

    const request = http.expectOne('/api/v1/themes/theme-1/assets/site.logo');
    expect(request.request.method).toBe('POST');
    expect(request.request.body instanceof FormData).toBe(true);
    expect(request.request.body.get('file')).toBe(file);
    request.flush({
      key: 'site.logo',
      fileName: 'stored-logo.png',
      originalFileName: 'logo.png',
      publicUrl: '/theme-assets/stored-logo.png',
      contentType: 'image/png',
      sizeBytes: 4,
    });
  });
});
