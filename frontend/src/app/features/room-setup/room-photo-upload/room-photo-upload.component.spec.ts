import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { of } from 'rxjs';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { RoomMediaService } from '../../../core/services/room-media.service';
import { TranslationService } from '../../../core/services/translation.service';
import { RoomPhotoUploadComponent } from './room-photo-upload.component';

describe('RoomPhotoUploadComponent', () => {
  let fixture: ComponentFixture<RoomPhotoUploadComponent>;
  let component: RoomPhotoUploadComponent;
  let media: Record<string, SpyFn>;

  beforeEach(async () => {
    media = {
      listPhotos: spy(() => of([photo('photo-1', true), photo('photo-2', false)])),
      uploadPhoto: spy(() => of(photo('photo-3', false))),
      setPrimaryPhoto: spy(() => of(photo('photo-2', true))),
      deletePhoto: spy(() => of(null)),
    };

    await TestBed.configureTestingModule({
      imports: [RoomPhotoUploadComponent],
      providers: [
        { provide: HotelPropertyService, useValue: { listHotels: spy(() => of(page([hotel]))) } },
        { provide: RoomApiService, useValue: { listRooms: spy(() => of(page([room]))) } },
        { provide: RoomMediaService, useValue: media },
        { provide: TranslationService, useValue: translationService },
        { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap({}) } } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RoomPhotoUploadComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads rooms for the default hotel and photos for the selected room', () => {
    component.changeRoom('room-1');

    expect(component.selectedHotelId()).toBe('hotel-1');
    expect(component.rooms()[0].roomNumber).toBe('101');
    expect(media['listPhotos'].calls.length).toBe(1);
    expect(component.photos().length).toBe(2);
  });

  it('uploads the selected file with draft metadata', () => {
    component.changeRoom('room-1');
    component.selectedFile.set(new File(['photo'], 'room.jpg', { type: 'image/jpeg' }));
    component.draft.altText = 'Balcony';
    component.draft.displayOrder = 3;

    component.uploadPhoto();

    expect(media['uploadPhoto'].calls.length).toBe(1);
    expect(media['uploadPhoto'].calls[0][0]).toBe('room-1');
    expect((media['uploadPhoto'].calls[0][1] as File).name).toBe('room.jpg');
    expect(media['uploadPhoto'].calls[0][2]).toEqual({ altText: 'Balcony', displayOrder: 3, status: 'Active' });
  });

  it('marks photos primary and deletes photos', () => {
    component.changeRoom('room-1');

    component.setPrimary(photo('photo-2', false));
    component.deletePhoto(photo('photo-1', true));

    expect(media['setPrimaryPhoto'].calls[0]).toEqual(['room-1', 'photo-2']);
    expect(media['deletePhoto'].calls[0]).toEqual(['room-1', 'photo-1']);
  });
});

const translationService = {
  translate: (key: string) => key,
  translateOrDefault: (_key: string, fallback: string) => fallback,
};

const hotel = {
  hotelId: 'hotel-1',
  hotelCode: 'HTL',
  hotelName: 'Atithi Test Hotel',
  defaultCurrencyCode: 'INR',
  status: 'Active',
  isDefaultHotel: true,
  createdOnUtc: '2026-05-31T00:00:00Z',
};

const room = {
  roomId: 'room-1',
  hotelId: 'hotel-1',
  hotelName: 'Atithi Test Hotel',
  buildingId: 1,
  buildingName: 'Main',
  floorId: 1,
  floorName: 'First',
  roomTypeId: 'type-1',
  roomTypeName: 'Deluxe',
  roomNumber: '101',
  smokingAllowed: false,
  extraBedAllowed: false,
  maxExtraBeds: 0,
  occupancyStatus: 'Vacant',
  housekeepingStatus: 'Clean',
  maintenanceStatus: 'None',
  operationalStatus: 'Active',
  isAvailableForBooking: true,
  isFeatured: false,
  displayOrder: 1,
};

function photo(id: string, isPrimary: boolean) {
  return {
    id,
    roomId: 'room-1',
    hotelId: 'hotel-1',
    assetType: 'Photo',
    fileName: `${id}.jpg`,
    fileUrl: `/room-photos/${id}.jpg`,
    contentType: 'image/jpeg',
    fileSizeInBytes: 100,
    altText: id,
    displayOrder: 1,
    isPrimary,
    status: 'Active',
    createdOnUtc: '2026-05-31T00:00:00Z',
  };
}

function page<T>(items: T[]) {
  return { items, totalCount: items.length, page: 1, size: 100, pageSize: 100 };
}

type SpyFn = ((...args: unknown[]) => unknown) & { calls: unknown[][] };

function spy(implementation: (...args: unknown[]) => unknown): SpyFn {
  const fn = ((...args: unknown[]) => {
    fn.calls.push(args);
    return implementation(...args);
  }) as SpyFn;
  fn.calls = [];
  return fn;
}
