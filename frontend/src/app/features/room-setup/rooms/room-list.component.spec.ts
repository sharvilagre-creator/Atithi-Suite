import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { of } from 'rxjs';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { ShellTopFilterDrawerService } from '../../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { RoomListComponent } from './room-list.component';

describe('RoomListComponent', () => {
  let fixture: ComponentFixture<RoomListComponent>;
  let component: RoomListComponent;
  let api: Record<string, SpyFn>;

  beforeEach(async () => {
    api = roomApi();
    await TestBed.configureTestingModule({
      imports: [RoomListComponent],
      providers: [
        ShellTopFilterDrawerService,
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

  it('moves all room filters except search into the top drawer', () => {
    const shellFilters = TestBed.inject(ShellTopFilterDrawerService);

    expect(fixture.nativeElement.querySelector('input[type="search"]')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('.room-secondary-filters')).toBeNull();
    expect(fixture.nativeElement.querySelectorAll('header.room-toolbar select').length).toBe(0);
    expect(shellFilters.fields().map(field => field.id)).toEqual([
      'hotelId',
      'buildingId',
      'floorId',
      'roomTypeId',
      'occupancyStatus',
      'housekeepingStatus',
      'maintenanceStatus',
      'operationalStatus',
      'isAvailableForBooking',
    ]);

    shellFilters.setFilter('occupancyStatus', 'Vacant');
    shellFilters.setFilter('isAvailableForBooking', 'yes');
    shellFilters.applyFilters();

    expect(component.filteredRows().map(row => row.roomNumber)).toEqual(['101']);
  });

  it('filters rooms by search and status selectors', () => {
    expect(component.filteredRows().length).toBe(2);

    component.search.set('101');
    component.occupancyFilter.set('Vacant');
    component.availableFilter.set('yes');

    const rows = component.filteredRows();
    expect(rows.length).toBe(1);
    expect(rows[0].roomNumber).toBe('101');
  });

  it('resets floor filter when building filter changes', () => {
    component.floorFilter.set(40);

    component.changeBuildingFilter(30);

    expect(component.buildingFilter()).toBe(30);
    expect(component.floorFilter()).toBe(0);
  });

  it('refreshes only the affected hotel details after saving a room', () => {
    component.openDialog(component.rows()[0]);

    component.saveRoom();

    expect(api['updateRoom'].calls.length).toBe(1);
    expect(api['listBedTypes'].calls.length).toBe(1);
    expect(api['listRoomViewTypes'].calls.length).toBe(1);
    expect(api['listRooms'].calls.length).toBe(2);
    expect(api['listRooms'].calls[1][0]).toBe('hotel-1');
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
    listBedTypes: spy(() => of(page([{ id: 10, bedTypeCode: 'KING', bedTypeName: 'King', displayOrder: 1, status: 'Active' }]))),
    listRoomViewTypes: spy(() => of(page([{ id: 20, viewTypeCode: 'SEA', viewTypeName: 'Sea View', displayOrder: 1, status: 'Active' }]))),
    listBuildings: spy(() => of([{ id: 30, hotelId: 'hotel-1', buildingCode: 'MAIN', buildingName: 'Main Building', status: 'Active' }])),
    listFloors: spy(() => of(page([{ id: 40, hotelId: 'hotel-1', buildingId: 30, buildingName: 'Main Building', floorCode: 'F1', floorName: 'First Floor', floorNumber: 1, displayOrder: 1, status: 'Active' }]))),
    listRoomTypes: spy(() => of(page([{ roomTypeId: 'type-1', hotelId: 'hotel-1', roomTypeCode: 'DLX', roomTypeName: 'Deluxe', baseOccupancy: 1, maxOccupancy: 2, maxAdults: 2, maxChildren: 0, displayOrder: 1, status: 'Active' }]))),
    listRooms: spy(() => of(page([
      room('room-1', '101', 'Vacant', true),
      room('room-2', '102', 'Occupied', false),
    ]))),
    createRoom: spy(() => of({})),
    updateRoom: spy(() => of(null)),
    deleteRoom: spy(() => of(null)),
  };
}

function room(roomId: string, roomNumber: string, occupancyStatus: string, isAvailableForBooking: boolean) {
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
    bedTypeName: 'King',
    roomViewTypeName: 'Sea View',
    smokingAllowed: false,
    extraBedAllowed: false,
    maxExtraBeds: 0,
    occupancyStatus,
    housekeepingStatus: 'Clean',
    maintenanceStatus: 'None',
    operationalStatus: 'Active',
    isAvailableForBooking,
    isFeatured: false,
    displayOrder: Number(roomNumber),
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
