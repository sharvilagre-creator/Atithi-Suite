import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { RoomListComponent } from './room-list.component';

describe('Room form behavior', () => {
  let fixture: ComponentFixture<RoomListComponent>;
  let component: RoomListComponent;
  let api: Record<string, SpyFn>;

  beforeEach(async () => {
    api = roomApi();
    await TestBed.configureTestingModule({
      imports: [RoomListComponent],
      providers: [
        { provide: RoomApiService, useValue: api },
        { provide: HotelPropertyService, useValue: { listHotels: spy(() => of(page([hotel]))) } },
        { provide: ActivatedRoute, useValue: {} },
        { provide: Router, useValue: { navigate: spy(() => Promise.resolve(true)) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RoomListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('requires hotel, location, room type, and room number before save', () => {
    component.roomDraft = { ...component.roomDraft, hotelId: '', buildingId: 0, floorId: 0, roomTypeId: '', roomNumber: '' };

    component.saveRoom();

    expect(api['createRoom'].calls.length).toBe(0);
    expect(component.toast()?.type).toBe('error');
  });

  it('shows backend validation errors from room save', () => {
    api['createRoom'] = spy(() => throwError(() => ({ error: { message: 'Room number already exists.' } })));
    component.roomDraft = {
      ...component.roomDraft,
      hotelId: 'hotel-1',
      buildingId: 30,
      floorId: 40,
      roomTypeId: 'type-1',
      roomNumber: '101',
    };

    component.saveRoom();

    expect(api['createRoom'].calls.length).toBe(1);
    expect(component.toast()?.message).toBe('Room number already exists.');
  });
});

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
    listBedTypes: spy(() => of(page([]))),
    listRoomViewTypes: spy(() => of(page([]))),
    listBuildings: spy(() => of([{ id: 30, hotelId: 'hotel-1', buildingCode: 'MAIN', buildingName: 'Main Building', status: 'Active' }])),
    listFloors: spy(() => of(page([{ id: 40, hotelId: 'hotel-1', buildingId: 30, floorCode: 'F1', floorName: 'First Floor', displayOrder: 1, status: 'Active' }]))),
    listRoomTypes: spy(() => of(page([{ roomTypeId: 'type-1', hotelId: 'hotel-1', roomTypeCode: 'DLX', roomTypeName: 'Deluxe', baseOccupancy: 1, maxOccupancy: 2, maxAdults: 2, maxChildren: 0, displayOrder: 1, status: 'Active' }]))),
    listRooms: spy(() => of(page([]))),
    createRoom: spy(() => of({})),
    updateRoom: spy(() => of(null)),
    deleteRoom: spy(() => of(null)),
  };
}

function page<T>(items: T[]) {
  return { items, totalCount: items.length, page: 1, size: 50, pageSize: 50 };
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
