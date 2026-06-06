import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { LocalizationAdminService } from './localization-admin.service';

describe('LocalizationAdminService', () => {
  let service: LocalizationAdminService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [LocalizationAdminService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(LocalizationAdminService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('loads master translations with a language query parameter', () => {
    service.getMasterTranslation('roomType', 'room-1', 'mr-IN').subscribe(result => {
      expect(result.roomTypeName).toBe('Deluxe Room');
    });

    const req = http.expectOne('/api/v1/room-types/room-1/translations?languageCode=mr-IN');
    expect(req.request.method).toBe('GET');
    req.flush({ languageCode: 'mr-IN', roomTypeName: 'Deluxe Room' });
  });

  it('saves hotel content translations to the public content endpoint', () => {
    service.saveMasterTranslation('hotelContent', 'hotel-1', {
      languageCode: 'mr-IN',
      displayName: 'Atithi Grand',
      shortDescription: 'City hotel',
    }).subscribe(result => {
      expect(result.displayName).toBe('Atithi Grand');
    });

    const req = http.expectOne('/api/v1/hotels/hotel-1/content-translations');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.displayName).toBe('Atithi Grand');
    req.flush({ languageCode: 'mr-IN', displayName: 'Atithi Grand' });
  });

  it('normalizes generic entity translation payloads', () => {
    service.saveEntityTranslations([
      {
        entityType: ' PaymentMethods ',
        entityId: ' 1 ',
        fieldName: ' PaymentMethodName ',
        languageCode: 'mr-IN',
        translatedValue: ' Cash ',
      },
    ]).subscribe(result => {
      expect(result[0].translatedValue).toBe('Cash');
    });

    const req = http.expectOne('/api/v1/localization/entity-translations');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.translations[0]).toEqual({
      entityType: 'PaymentMethods',
      entityId: '1',
      fieldName: 'PaymentMethodName',
      languageCode: 'mr-IN',
      translatedValue: 'Cash',
    });
    req.flush([{ translatedValue: 'Cash' }]);
  });

  it('loads missing translation logs with filters', () => {
    service.getMissingTranslations({
      page: 2,
      pageSize: 25,
      languageCode: ' mr-IN ',
      resourceType: 'DocumentLabel',
      search: ' invoice ',
    }).subscribe(result => {
      expect(result.items[0].resourceKey).toBe('checkout.invoice.title');
    });

    const req = http.expectOne(request =>
      request.url === '/api/v1/localization/missing-translations' &&
      request.params.get('page') === '2' &&
      request.params.get('pageSize') === '25' &&
      request.params.get('languageCode') === 'mr-IN' &&
      request.params.get('resourceType') === 'DocumentLabel' &&
      request.params.get('search') === 'invoice'
    );
    expect(req.request.method).toBe('GET');
    req.flush({
      items: [{ id: '1', languageCode: 'mr-IN', resourceType: 'DocumentLabel', resourceKey: 'checkout.invoice.title', requestedOnUtc: new Date().toISOString() }],
      totalCount: 1,
      page: 2,
      pageSize: 25,
    });
  });

  it('normalizes cache invalidation payloads', () => {
    service.invalidateCache({
      scope: ' MenuTranslations ',
      languageCode: ' mr-IN ',
      key: ' dashboard ',
    }).subscribe(result => {
      expect(result.removedCount).toBe(1);
    });

    const req = http.expectOne('/api/v1/localization/cache/invalidate');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({
      scope: 'MenuTranslations',
      languageCode: 'mr-IN',
      key: 'dashboard',
      entityType: undefined,
      entityId: undefined,
      fieldName: undefined,
    });
    req.flush({ scope: 'MenuTranslations', languageCode: 'mr-IN', key: 'dashboard', removedCount: 1, invalidatedOnUtc: new Date().toISOString() });
  });
});
