import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { TranslationService } from '../../../core/services/translation.service';
import { BulkRoomCreationComponent } from './bulk-room-creation.component';

describe('BulkRoomCreationComponent', () => {
  let fixture: ComponentFixture<BulkRoomCreationComponent>;
  let component: BulkRoomCreationComponent;
  let api: Record<string, SpyFn>;

  beforeEach(async () => {
    api = roomApi();
    await TestBed.configureTestingModule({
      imports: [BulkRoomCreationComponent],
      providers: [
        { provide: RoomApiService, useValue: api },
        { provide: HotelPropertyService, useValue: { listHotels: spy(() => of(page([hotel], 'hotels'))) } },
        { provide: TranslationService, useValue: translationService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BulkRoomCreationComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('previews generated rows and marks existing room numbers', () => {
    component.draft = {
      ...component.draft,
      hotelId: 'hotel-1',
      buildingId: 30,
      floorId: 40,
      roomTypeId: 'type-1',
      startNumber: 101,
      endNumber: 102,
      numberPadding: 0,
    };
    component.existingRooms.set([room('room-101', '101')]);

    const rows = component.previewRows();

    expect(rows.map(row => row.roomNumber)).toEqual(['101', '102']);
    expect(component.duplicatePreviewCount()).toBe(1);
    expect(component.readyPreviewCount()).toBe(1);
  });

  it('posts the bulk create request and shows the result summary', () => {
    component.draft = {
      ...component.draft,
      hotelId: 'hotel-1',
      buildingId: 30,
      floorId: 40,
      roomTypeId: 'type-1',
      startNumber: 201,
      endNumber: 201,
    };

    component.createRooms();

    expect(api['bulkCreateRooms'].calls.length).toBe(1);
    expect(api['bulkCreateRooms'].calls[0][0]).toBe('hotel-1');
    expect((api['bulkCreateRooms'].calls[0][1] as { startNumber: number }).startNumber).toBe(201);
    expect(component.toast()?.message).toContain('1 rooms created');
  });
});

const translationService = {
  translate: (key: string) => key,
  translateOrDefault: (_key: string, fallback: string, params?: Record<string, string | number>) =>
    interpolate(fallback, params),
};

const hotel = {
  hotelId: 'hotel-1',
  hotelCode: 'HTL',
  hotelName: 'Atithi Test Hotel',
  defaultCurrencyCode: 'INR',
  status: 'Active',
  isDefaultHotel: true,
  createdOnUtc: '2026-05-08T00:00:00Z',
};

function roomApi() {
  return {
    listBedTypes: spy(() => of(page([{ id: 10, bedTypeCode: 'KING', bedTypeName: 'King', displayOrder: 1, status: 'Active' }]))),
    listRoomViewTypes: spy(() => of(page([{ id: 20, viewTypeCode: 'SEA', viewTypeName: 'Sea View', displayOrder: 1, status: 'Active' }]))),
    listBuildings: spy(() => of([{ id: 30, hotelId: 'hotel-1', buildingCode: 'MAIN', buildingName: 'Main Building', status: 'Active' }])),
    listFloors: spy(() => of(page([{ id: 40, hotelId: 'hotel-1', buildingId: 30, floorCode: 'F1', floorName: 'First Floor', displayOrder: 1, status: 'Active' }]))),
    listRoomTypes: spy(() => of(page([{ roomTypeId: 'type-1', hotelId: 'hotel-1', roomTypeCode: 'DLX', roomTypeName: 'Deluxe', baseOccupancy: 1, maxOccupancy: 2, maxAdults: 2, maxChildren: 0, displayOrder: 1, status: 'Active' }]))),
    listRooms: spy(() => of(page([room('room-101', '101')]))),
    bulkCreateRooms: spy(() => of({ requestedCount: 1, createdCount: 1, skippedCount: 0, createdRooms: [{ roomId: 'room-201', roomNumber: '201' }], skippedRooms: [] })),
  };
}

function room(roomId: string, roomNumber: string) {
  return {
    roomId,
    hotelId: 'hotel-1',
    hotelName: 'Atithi Test Hotel',
    buildingId: 30,
    buildingName: 'Main Building',
    floorId: 40,
    floorName: 'First Floor',
    roomTypeId: 'type-1',
    roomTypeName: 'Deluxe',
    roomNumber,
    smokingAllowed: false,
    extraBedAllowed: false,
    maxExtraBeds: 0,
    occupancyStatus: 'Vacant',
    housekeepingStatus: 'Clean',
    maintenanceStatus: 'None',
    operationalStatus: 'Active',
    isAvailableForBooking: true,
    isFeatured: false,
    displayOrder: Number(roomNumber),
  };
}

function page<T>(items: T[], root = 'items') {
  return { [root]: { items, totalCount: items.length, page: 1, size: 50, pageSize: 50 }, items, totalCount: items.length, page: 1, size: 50, pageSize: 50 };
}

function interpolate(value: string, params?: Record<string, string | number>) {
  if (!params) return value;
  return Object.entries(params).reduce((message, [name, replacement]) => message.replaceAll(`{${name}}`, String(replacement)), value);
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
