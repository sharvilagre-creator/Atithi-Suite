import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { RateInventoryService } from './rate-inventory.service';

describe('RateInventoryService', () => {
  let service: RateInventoryService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [RateInventoryService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(RateInventoryService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('repairs mojibake room type lookup labels', () => {
    service.listRoomTypeLookups('hotel-1').subscribe(result => {
      expect(result[0].name).toBe('\u0921\u093f\u0932\u0915\u094d\u0938 \u0930\u0942\u092e');
    });

    const request = http.expectOne(req =>
      req.url === '/api/v1/rate-inventory/lookups/room-types' &&
      req.params.get('hotelId') === 'hotel-1'
    );
    expect(request.request.method).toBe('GET');
    request.flush([
      {
        id: 'room-type-1',
        code: 'DLX',
        name: '\u00e0\u00a4\u00a1\u00e0\u00a4\u00bf\u00e0\u00a4\u00b2\u00e0\u00a4\u0095\u00e0\u00a5\u008d\u00e0\u00a4\u00b8 \u00e0\u00a4\u00b0\u00e0\u00a5\u0082\u00e0\u00a4\u00ae',
        status: 'Active',
      },
    ]);
  });

  it('repairs mojibake hotel labels', () => {
    service.listHotels().subscribe(result => {
      expect(result[0].name).toBe('\u0921\u093f\u0932\u0915\u094d\u0938 \u0930\u0942\u092e');
    });

    const request = http.expectOne('/api/v1/rate-inventory/lookups/hotels');
    expect(request.request.method).toBe('GET');
    request.flush([
      {
        id: 'hotel-1',
        code: 'HOTEL-1',
        name: '\u00e0\u00a4\u00a1\u00e0\u00a4\u00bf\u00e0\u00a4\u00b2\u00e0\u00a4\u0095\u00e0\u00a5\u008d\u00e0\u00a4\u00b8 \u00e0\u00a4\u00b0\u00e0\u00a5\u0082\u00e0\u00a4\u00ae',
        status: 'Active',
      },
    ]);
  });
});
