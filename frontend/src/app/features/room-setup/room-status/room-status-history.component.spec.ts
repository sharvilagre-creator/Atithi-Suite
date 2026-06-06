import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { of } from 'rxjs';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { RoomStatusService } from '../../../core/services/room-status.service';
import { TranslationService } from '../../../core/services/translation.service';
import { RoomStatusHistoryComponent } from './room-status-history.component';

describe('RoomStatusHistoryComponent', () => {
  let fixture: ComponentFixture<RoomStatusHistoryComponent>;
  let component: RoomStatusHistoryComponent;
  let roomApi: Record<string, SpyFn>;
  let statusApi: Record<string, SpyFn>;

  beforeEach(async () => {
    roomApi = {
      listRooms: spy(() => of(paged([roomRow()]))),
    };
    statusApi = {
      getStatusHistory: spy(() => of({
        roomId: 'room-1',
        items: [historyRow()],
        totalCount: 1,
        page: 1,
        size: 25,
        pageSize: 25,
      })),
    };

    await TestBed.configureTestingModule({
      imports: [RoomStatusHistoryComponent],
      providers: [
        { provide: HotelPropertyService, useValue: hotelService },
        { provide: RoomApiService, useValue: roomApi },
        { provide: RoomStatusService, useValue: statusApi },
        { provide: TranslationService, useValue: translationService },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { queryParamMap: convertToParamMap({ hotelId: 'hotel-1', roomId: 'room-1' }) } },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RoomStatusHistoryComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads rooms and status history from query param preselection', () => {
    expect(roomApi['listRooms'].calls[0][0]).toBe('hotel-1');
    expect(statusApi['getStatusHistory'].calls[0]).toEqual(['room-1', { page: 1, size: 25 }]);
    expect(component.history()[0].newHousekeepingStatus).toBe('Dirty');
    expect(fixture.nativeElement.textContent).toContain('Checkout cleaning');
  });

  it('reloads history when the pager changes', () => {
    component.changePage({ pageIndex: 1, pageSize: 50 });

    const calls = statusApi['getStatusHistory'].calls;
    expect(calls[calls.length - 1]).toEqual(['room-1', { page: 2, size: 50 }]);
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

function roomRow() {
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
}

function historyRow() {
  return {
    id: 'history-1',
    roomId: 'room-1',
    previousOccupancyStatus: 'Vacant',
    newOccupancyStatus: 'Vacant',
    previousHousekeepingStatus: 'Clean',
    newHousekeepingStatus: 'Dirty',
    previousMaintenanceStatus: 'None',
    newMaintenanceStatus: 'None',
    previousOperationalStatus: 'Active',
    newOperationalStatus: 'Active',
    previousIsAvailableForBooking: true,
    newIsAvailableForBooking: false,
    effectiveFrom: '2026-05-31',
    reason: 'Checkout cleaning',
    overrideAllowed: false,
    createdBy: 'user-1',
    createdOnUtc: '2026-05-31T00:00:00Z',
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
