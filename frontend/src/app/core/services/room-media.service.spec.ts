import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { RoomMediaService } from './room-media.service';

describe('RoomMediaService', () => {
  let service: RoomMediaService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [RoomMediaService, provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(RoomMediaService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists room photos', () => {
    service.listPhotos('room-1').subscribe(result => expect(result[0].isPrimary).toBe(true));

    const req = http.expectOne('/api/v1/rooms/room-1/photos');
    expect(req.request.method).toBe('GET');
    req.flush([photo('photo-1', true)]);
  });

  it('uploads room photo multipart data', () => {
    const file = new File(['photo'], 'room.jpg', { type: 'image/jpeg' });

    service.uploadPhoto('room-1', file, { altText: ' Balcony ', displayOrder: 2, status: 'Active' }).subscribe(result => {
      expect(result.fileName).toBe('room.jpg');
    });

    const req = http.expectOne('/api/v1/rooms/room-1/photos');
    expect(req.request.method).toBe('POST');
    expect(req.request.body instanceof FormData).toBe(true);
    expect(req.request.body.get('altText')).toBe('Balcony');
    expect(req.request.body.get('displayOrder')).toBe('2');
    req.flush(photo('photo-1', true));
  });

  it('updates, deletes, and marks a primary room photo', () => {
    service.updatePhoto('room-1', 'photo-1', { altText: 'Updated', isPrimary: true }).subscribe(result => expect(result.altText).toBe('Updated'));
    const update = http.expectOne('/api/v1/rooms/room-1/photos/photo-1');
    expect(update.request.method).toBe('PUT');
    expect(update.request.body.isPrimary).toBe(true);
    update.flush({ ...photo('photo-1', true), altText: 'Updated' });

    service.setPrimaryPhoto('room-1', 'photo-1').subscribe(result => expect(result.isPrimary).toBe(true));
    const primary = http.expectOne('/api/v1/rooms/room-1/photos/photo-1/primary');
    expect(primary.request.method).toBe('POST');
    primary.flush(photo('photo-1', true));

    service.deletePhoto('room-1', 'photo-1').subscribe();
    const remove = http.expectOne('/api/v1/rooms/room-1/photos/photo-1');
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null);
  });
});

function photo(id: string, isPrimary: boolean) {
  return {
    id,
    roomId: 'room-1',
    hotelId: 'hotel-1',
    assetType: 'Photo',
    fileName: 'room.jpg',
    fileUrl: '/room-photos/room-1/room.jpg',
    contentType: 'image/jpeg',
    fileSizeInBytes: 128,
    altText: 'Room',
    displayOrder: 1,
    isPrimary,
    status: 'Active',
    createdOnUtc: '2026-05-31T00:00:00Z',
  };
}
