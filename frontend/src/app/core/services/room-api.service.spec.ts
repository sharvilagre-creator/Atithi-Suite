import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { RoomApiService } from './room-api.service';

describe('RoomApiService', () => {
  let service: RoomApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [RoomApiService, provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(RoomApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists bed types with trimmed query params', () => {
    service.listBedTypes({ page: 2, size: 5, search: ' king ' }).subscribe(result => {
      expect(result.items[0].bedTypeCode).toBe('KING');
    });

    const req = http.expectOne('/api/v1/bed-types?page=2&size=5&search=king');
    expect(req.request.method).toBe('GET');
    req.flush({ items: [{ id: 1, bedTypeCode: 'KING', bedTypeName: 'King', displayOrder: 1, status: 'Active' }], totalCount: 1, page: 2, size: 5, pageSize: 5 });
  });

  it('saves room view type payloads', () => {
    const payload = { viewTypeCode: 'SEA', viewTypeName: 'Sea View', displayOrder: 1, status: 'Active' };

    service.createRoomViewType(payload).subscribe(result => expect(result.viewTypeCode).toBe('SEA'));

    const req = http.expectOne('/api/v1/room-view-types');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);
    req.flush({ id: 2, ...payload });
  });

  it('uses hotel scoped floor endpoints', () => {
    service.updateFloor('hotel-1', 7, { buildingId: 3, floorCode: 'F1', floorName: 'First', displayOrder: 1 }).subscribe();

    const req = http.expectOne('/api/v1/hotels/hotel-1/floors/7');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.floorCode).toBe('F1');
    req.flush(null);
  });

  it('uses hotel scoped room type endpoints', () => {
    service.deleteRoomType('hotel-1', 'room-type-1').subscribe();

    const req = http.expectOne('/api/v1/hotels/hotel-1/room-types/room-type-1');
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
  });
});
