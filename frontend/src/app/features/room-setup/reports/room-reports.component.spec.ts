import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { TranslationService } from '../../../core/services/translation.service';
import { RoomReportsComponent } from './room-reports.component';

describe('RoomReportsComponent', () => {
  let fixture: ComponentFixture<RoomReportsComponent>;
  let component: RoomReportsComponent;
  let roomApi: Record<string, SpyFn>;

  beforeEach(async () => {
    roomApi = {
      getRoomListReport: spy(() => of(paged([roomReportRow()]))),
      getRoomStatusReport: spy(() => of(paged([roomReportRow()]))),
      getFloorWiseRoomReport: spy(() => of(paged([groupReportRow()]))),
      getRoomTypeWiseReport: spy(() => of(paged([groupReportRow({ groupName: 'Deluxe' })]))),
      getHousekeepingStatusReport: spy(() => of(paged([groupReportRow({ groupName: 'Dirty', dirtyRooms: 1 })]))),
      getOutOfOrderRoomsReport: spy(() => of(paged([roomReportRow({ maintenanceStatus: 'OutOfOrder' })]))),
      getOutOfServiceRoomsReport: spy(() => of(paged([roomReportRow({ maintenanceStatus: 'OutOfService' })]))),
      getRoomMaintenanceHistoryReport: spy(() => of(paged([maintenanceRow()]))),
      getRoomAssignmentHistoryReport: spy(() => of(paged([assignmentRow()]))),
    };

    await TestBed.configureTestingModule({
      imports: [RoomReportsComponent],
      providers: [
        { provide: HotelPropertyService, useValue: hotelService },
        { provide: RoomApiService, useValue: roomApi },
        { provide: TranslationService, useValue: translationService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RoomReportsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads the room list report with the selected hotel filter', () => {
    expect(roomApi['getRoomListReport'].calls.length).toBe(1);
    expect(roomApi['getRoomListReport'].calls[0][0]).toEqual(expect.objectContaining({
      hotelId: 'hotel-1',
      page: 1,
      size: 25,
    }));
    expect(fixture.nativeElement.textContent).toContain('101');
  });

  it('renders grouped report rows when report type changes', () => {
    component.changeReport('floor-wise' as never);
    fixture.detectChanges();

    expect(roomApi['getFloorWiseRoomReport'].calls.length).toBe(1);
    expect(fixture.nativeElement.textContent).toContain('First Floor');
  });

  it('renders history report rows', () => {
    component.changeReport('maintenance-history' as never);
    fixture.detectChanges();

    expect(roomApi['getRoomMaintenanceHistoryReport'].calls.length).toBe(1);
    expect(fixture.nativeElement.textContent).toContain('AC repair');
  });
});

const hotelService = {
  listHotels: () => of(paged([{ hotelId: 'hotel-1', hotelCode: 'HTL', hotelName: 'Test Hotel', status: 'Active' }])),
};

const translationService = {
  translate: (key: string) => key,
  translateOrDefault: (_key: string, fallback: string) => fallback,
};

function paged<T>(items: T[]) {
  return { items, totalCount: items.length, page: 1, size: 25, pageSize: 25 };
}

function roomReportRow(overrides = {}) {
  return {
    roomId: 'room-1',
    hotelId: 'hotel-1',
    hotelName: 'Test Hotel',
    buildingId: 1,
    buildingName: 'Main',
    floorId: 1,
    floorName: 'First Floor',
    roomTypeId: 'type-1',
    roomTypeName: 'Deluxe',
    roomNumber: '101',
    roomName: 'Deluxe 101',
    occupancyStatus: 'Vacant',
    housekeepingStatus: 'Clean',
    maintenanceStatus: 'None',
    operationalStatus: 'Active',
    isAvailableForBooking: true,
    ...overrides,
  };
}

function groupReportRow(overrides = {}) {
  return {
    groupKey: '1',
    groupName: 'First Floor',
    totalRooms: 2,
    availableRooms: 1,
    occupiedRooms: 1,
    dirtyRooms: 0,
    outOfOrderRooms: 0,
    outOfServiceRooms: 0,
    ...overrides,
  };
}

function maintenanceRow() {
  return {
    id: 'history-1',
    roomId: 'room-1',
    roomNumber: '101',
    hotelId: 'hotel-1',
    hotelName: 'Test Hotel',
    previousMaintenanceStatus: 'None',
    newMaintenanceStatus: 'OutOfOrder',
    reason: 'AC repair',
    createdOnUtc: '2026-05-31T00:00:00Z',
  };
}

function assignmentRow() {
  return {
    bookingRoomId: 'booking-room-1',
    bookingId: 'booking-1',
    roomId: 'room-1',
    roomNumber: '101',
    hotelId: 'hotel-1',
    hotelName: 'Test Hotel',
    roomTypeName: 'Deluxe',
    guestName: 'Test Owner',
    checkInDate: '2026-06-01',
    checkOutDate: '2026-06-02',
    bookingStatus: 'Confirmed',
    pricePerNight: 2500,
  };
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
