import { Type } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { of } from 'rxjs';
import { RoomApiService } from '../../../core/services/room-api.service';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { BedTypeListComponent } from '../bed-types/bed-type-list.component';
import { RoomListComponent } from '../rooms/room-list.component';
import { RoomTypeListComponent } from '../room-types/room-type-list.component';
import { RoomViewTypeListComponent } from '../room-view-types/room-view-type-list.component';

function page<T>(items: T[]) {
  return { items, totalCount: items.length, page: 1, size: 50, pageSize: 50 };
}

describe('Room setup master screens', () => {
  let api: Record<string, SpyFn>;
  let hotelsApi: Record<string, SpyFn>;

  beforeEach(() => {
    api = {
      listBedTypes: spy(() => of(page([]))),
      createBedType: spy(() => of({})),
      updateBedType: spy(() => of(null)),
      deleteBedType: spy(() => of(null)),
      listRoomViewTypes: spy(() => of(page([]))),
      createRoomViewType: spy(() => of({})),
      updateRoomViewType: spy(() => of(null)),
      deleteRoomViewType: spy(() => of(null)),
      listBuildings: spy(() => of([])),
      listFloors: spy(() => of(page([]))),
      createFloor: spy(() => of({})),
      updateFloor: spy(() => of(null)),
      deleteFloor: spy(() => of(null)),
      listRoomTypes: spy(() => of(page([]))),
      createRoomType: spy(() => of({})),
      updateRoomType: spy(() => of(null)),
      deleteRoomType: spy(() => of(null)),
      listRooms: spy(() => of(page([]))),
      createRoom: spy(() => of({})),
      updateRoom: spy(() => of(null)),
      deleteRoom: spy(() => of(null)),
    };
    hotelsApi = {
      listHotels: spy(() => of(page([
        {
          hotelId: 'hotel-1',
          hotelCode: 'HTL',
          hotelName: 'Atithi Test Hotel',
          defaultCurrencyCode: 'INR',
          status: 'Active',
          isDefaultHotel: true,
          createdOnUtc: '2026-05-08T00:00:00Z',
        },
      ]))),
    };
  });

  async function create<T>(component: Type<T>): Promise<ComponentFixture<T>> {
    await TestBed.configureTestingModule({
      imports: [component],
      providers: [
        { provide: RoomApiService, useValue: api },
        { provide: HotelPropertyService, useValue: hotelsApi },
        { provide: ActivatedRoute, useValue: {} },
        { provide: Router, useValue: { navigate: spy(() => Promise.resolve(true)) } },
      ],
    }).compileComponents();
    const fixture = TestBed.createComponent(component);
    fixture.detectChanges();
    return fixture;
  }

  it('requires bed type code and name before save', async () => {
    const fixture = await create(BedTypeListComponent);
    fixture.componentInstance.save();

    expect(api['createBedType'].calls.length).toBe(0);
  });

  it('requires room view type code and name before save', async () => {
    const fixture = await create(RoomViewTypeListComponent);
    fixture.componentInstance.save();

    expect(api['createRoomViewType'].calls.length).toBe(0);
  });

  it('blocks room type save when max occupancy is below base occupancy', async () => {
    const fixture = await create(RoomTypeListComponent);
    fixture.componentInstance.roomTypeDraft = {
      hotelId: 'hotel-1',
      roomTypeCode: 'DLX',
      roomTypeName: 'Deluxe',
      baseOccupancy: 3,
      maxOccupancy: 2,
      maxAdults: 2,
      maxChildren: 0,
      baseRate: null,
      displayOrder: 0,
      status: 'Active',
    };

    fixture.componentInstance.saveRoomType();

    expect(api['createRoomType'].calls.length).toBe(0);
  });

  it('requires room location and room number before save', async () => {
    const fixture = await create(RoomListComponent);
    fixture.componentInstance.roomDraft = {
      hotelId: 'hotel-1',
      buildingId: 0,
      floorId: 0,
      roomTypeId: '',
      roomNumber: '',
      roomName: '',
      roomDisplayName: '',
      roomDescription: '',
      bedTypeId: null,
      roomViewTypeId: null,
      phoneExtension: '',
      keyCardNumber: '',
      areaSqFt: null,
      areaSqMtr: null,
      smokingAllowed: false,
      extraBedAllowed: false,
      maxExtraBeds: 0,
      occupancyStatus: 'Vacant',
      housekeepingStatus: 'Clean',
      maintenanceStatus: 'None',
      operationalStatus: 'Active',
      isAvailableForBooking: true,
      isFeatured: false,
      displayOrder: 0,
      remarks: '',
    };

    fixture.componentInstance.saveRoom();

    expect(api['createRoom'].calls.length).toBe(0);
  });
});

type SpyFn = ((...args: unknown[]) => unknown) & { calls: unknown[][] };

function spy(implementation: (...args: unknown[]) => unknown): SpyFn {
  const fn = ((...args: unknown[]) => {
    fn.calls.push(args);
    return implementation(...args);
  }) as SpyFn;
  fn.calls = [];
  return fn;
}
