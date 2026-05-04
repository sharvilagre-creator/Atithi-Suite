import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { AmenityMasterService } from './amenity-master.service';

describe('AmenityMasterService', () => {
  let service: AmenityMasterService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [AmenityMasterService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(AmenityMasterService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('sends category list query params and adapts paged responses', () => {
    service
      .listCategories({ page: 2, size: 5, sort: 'categoryName:desc', search: '  internet  ' })
      .subscribe(result => {
        expect(result.page).toBe(2);
        expect(result.size).toBe(5);
        expect(result.pageSize).toBe(5);
        expect(result.totalCount).toBe(1);
        expect(result.items[0].categoryCode).toBe('INTERNET');
      });

    const req = http.expectOne('/api/v1/amenity-categories?page=2&size=5&sort=categoryName:desc&search=internet');
    expect(req.request.method).toBe('GET');
    req.flush({
      items: [
        {
          id: 1,
          categoryCode: 'INTERNET',
          categoryName: 'Internet',
          displayOrder: 1,
          status: 'Active',
        },
      ],
      totalCount: 1,
      page: 2,
      pageSize: 5,
    });
  });

  it('sends amenity filters and adapts legacy array responses', () => {
    service
      .listAmenities({ categoryId: 2, level: 'Hotel', status: 'Active', page: 1, size: 20 })
      .subscribe(result => {
        expect(result.totalCount).toBe(1);
        expect(result.items[0].amenityCode).toBe('POOL');
      });

    const req = http.expectOne(
      '/api/v1/amenities?page=1&size=20&sort=displayOrder:asc&categoryId=2&level=Hotel&status=Active'
    );
    expect(req.request.method).toBe('GET');
    req.flush([
      {
        amenityId: 3,
        amenityCode: 'POOL',
        name: 'Swimming Pool',
        amenityLevel: 'Hotel',
        isChargeable: false,
        displayOrder: 2,
        status: 'Active',
      },
    ]);
  });

  it('uses target selector query params for room assignment screens', () => {
    service.getRoomTargets({ hotelId: 'hotel-1', roomTypeId: 'room-type-1', search: '101' }).subscribe(result => {
      expect(result[0].label).toBe('101');
    });

    const req = http.expectOne('/api/v1/amenity-targets/rooms?hotelId=hotel-1&roomTypeId=room-type-1&search=101');
    expect(req.request.method).toBe('GET');
    req.flush([{ id: 'room-1', label: '101', status: 'Active' }]);
  });

  it('saves room amenity assignment replacement payloads', () => {
    const request = {
      amenities: [
        {
          amenityId: 10,
          isAvailable: true,
          isFree: false,
          chargeAmount: 250,
          description: 'Premium room amenity',
          displayOrder: 1,
          status: 'Active' as const,
        },
      ],
    };

    service.saveRoomAmenities('room-1', request).subscribe(result => {
      expect(result).toBeNull();
    });

    const req = http.expectOne('/api/v1/rooms/room-1/amenities');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual(request);
    req.flush(null);
  });
});
