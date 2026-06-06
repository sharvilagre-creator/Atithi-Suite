import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { RoomAmenityService } from './room-amenity.service';

describe('RoomAmenityService', () => {
  let service: RoomAmenityService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [RoomAmenityService, provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(RoomAmenityService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists room amenity mappings with query params', () => {
    service.listRoomAmenities('room-1', { page: 2, size: 25, search: ' tv ', sort: 'name:asc' }).subscribe(result => {
      expect(result.items[0].amenityCode).toBe('TV');
    });

    const req = http.expectOne('/api/v1/rooms/room-1/amenities?page=2&size=25&sort=name:asc&search=tv');
    expect(req.request.method).toBe('GET');
    req.flush({ items: [amenity()], totalCount: 1, page: 2, size: 25, pageSize: 25 });
  });

  it('saves room amenity mappings', () => {
    const payload = {
      amenities: [
        {
          amenityId: 3,
          isAvailable: true,
          isFree: true,
          displayOrder: 1,
          status: 'Active',
        },
      ],
    };

    service.saveRoomAmenities('room-1', payload).subscribe();

    const req = http.expectOne('/api/v1/rooms/room-1/amenities');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual(payload);
    req.flush(null);
  });
});

function amenity() {
  return {
    id: 'mapping-1',
    amenityId: 3,
    amenityCode: 'TV',
    name: 'Television',
    amenityLevel: 'RoomType',
    isAvailable: true,
    isFree: true,
    chargeAmount: null,
    description: 'Mounted smart TV',
    displayOrder: 1,
    status: 'Active',
  };
}
