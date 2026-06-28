import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { OwnerService } from './owner.service';

describe('OwnerService room inventory replacement', () => {
  let service: OwnerService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(OwnerService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('does not expose legacy room-date block actions', () => {
    expect('blockDates' in service).toBeFalsy();
  });

  it('keeps owner room type creation on hotel room-type route', () => {
    service.createRoomType('hotel-1', {
      hotelId: 'hotel-1',
      name: 'Suite',
      description: 'Top floor',
      maxGuests: 3,
      basePricePerNight: 9000,
    }).subscribe();

    const req = http.expectOne('/api/hotels/hotel-1/room-types');
    expect(req.request.method).toBe('POST');
    expect(req.request.body.name).toBe('Suite');
    req.flush({
      roomTypeId: 'room-type-1',
      hotelId: 'hotel-1',
      name: 'Suite',
      description: 'Top floor',
      maxGuests: 3,
      basePricePerNight: 9000,
      imageUrls: [],
      isActive: true,
    });
  });
});
