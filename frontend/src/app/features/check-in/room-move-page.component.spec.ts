import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, Router } from '@angular/router';
import { of } from 'rxjs';
import type { RoomMoveOptions } from '../../core/models/room-move.model';
import { CheckInService } from '../../core/services/check-in.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { RoomMoveService } from '../../core/services/room-move.service';
import { TranslationService } from '../../core/services/translation.service';
import { RoomMovePageComponent } from './room-move-page.component';

describe('RoomMovePageComponent', () => {
  let fixture: ComponentFixture<RoomMovePageComponent>;
  let component: RoomMovePageComponent;
  let roomMoveApi: {
    roomMoveOptions: ReturnType<typeof vi.fn>;
    moveRoom: ReturnType<typeof vi.fn>;
    roomMoveHistory: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date('2026-06-18T10:00:00Z'));

    roomMoveApi = {
      roomMoveOptions: vi.fn(() => of(roomMoveOptions())),
      moveRoom: vi.fn(() => of({
        success: true,
        message: 'Room moved successfully.',
        data: {
          roomMoveHistoryId: 'history-1',
          bookingId: 'booking-1',
          bookingNumber: 'BK-0001',
          bookingStatus: 'CheckedIn',
          oldRoomNumber: '101',
          newRoomNumber: '102',
          oldAssignmentStatus: 'Changed',
          newAssignmentStatus: 'CheckedIn',
          oldRoomStatusAfterMove: 'Vacant/Dirty',
          newRoomStatusAfterMove: 'Occupied/Clean',
          movedOnUtc: '2026-06-18T10:00:00Z',
          rowVersion: 'rv-2',
        },
      })),
      roomMoveHistory: vi.fn(() => of({ bookingId: 'booking-1', bookingNumber: 'BK-0001', items: [] })),
    };

    await TestBed.configureTestingModule({
      imports: [RoomMovePageComponent],
      providers: [
        { provide: RoomMoveService, useValue: roomMoveApi },
        { provide: CheckInService, useValue: { inHouseGuests: vi.fn(() => of({ hotelId: 'hotel-1', date: '2026-06-18', items: [], totalCount: 0, pageNumber: 1, pageSize: 20 })) } },
        { provide: RateInventoryService, useValue: { listHotels: vi.fn(() => of([{ id: 'hotel-1', name: 'Atithi Grand' }])) } },
        { provide: TranslationService, useValue: { translateOrDefault: (_key: string, fallback: string) => fallback } },
        { provide: Router, useValue: { navigate: vi.fn() } },
        { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap({}) } } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RoomMovePageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('does not preselect a destination room after loading options', () => {
    component.bookingId = 'booking-1';

    component.load();

    expect(component.newRoomId).toBe('');
    expect(component.workflowStep()).toBe(2);
    expect(component.canSubmit()).toBe(false);
  });

  it('advances to confirmation only after an eligible room is selected', () => {
    component.bookingId = 'booking-1';
    component.load();

    component.selectRoom(component.options!.availableRooms[0]);

    expect(component.newRoomId).toBe('room-102');
    expect(component.workflowStep()).toBe(3);
    expect(component.canSubmit()).toBe(true);
  });

  it('preserves the success message after the post-move refresh', () => {
    component.bookingId = 'booking-1';
    component.load();
    component.selectRoom(component.options!.availableRooms[0]);

    component.confirmMove();

    expect(roomMoveApi.moveRoom).toHaveBeenCalledWith('booking-1', expect.objectContaining({ newRoomId: 'room-102' }));
    expect(roomMoveApi.roomMoveOptions).toHaveBeenCalledTimes(2);
    expect(component.successMessage).toBe('Room moved successfully.');
    expect(component.newRoomId).toBe('');
  });

  it('loads and submits the explicitly selected current assignment', () => {
    roomMoveApi.roomMoveOptions
      .mockReturnValueOnce(of(roomMoveOptions()))
      .mockReturnValueOnce(of(roomMoveOptions({ currentAssignment: secondAssignment(), availableRooms: [room({ roomId: 'room-202', roomNumber: '202' })] })));
    component.bookingId = 'booking-1';

    component.load();
    component.assignmentChanged('assignment-2');
    component.selectRoom(component.options!.availableRooms[0]);
    component.confirmMove();

    expect(roomMoveApi.roomMoveOptions).toHaveBeenNthCalledWith(2, 'booking-1', expect.objectContaining({ currentRoomAssignmentId: 'assignment-2' }));
    expect(roomMoveApi.moveRoom).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      currentRoomAssignmentId: 'assignment-2',
      newRoomId: 'room-202',
    }));
  });

  it('blocks submission for a future move date', () => {
    component.bookingId = 'booking-1';
    component.load();
    component.selectRoom(component.options!.availableRooms[0]);
    component.moveDateTimeLocal = '2026-06-19T12:00';

    expect(component.moveDateTimeIssue()).toBe('Move date cannot be in the future.');
    expect(component.canSubmit()).toBe(false);
  });
});

function roomMoveOptions(overrides: Partial<RoomMoveOptions> = {}): RoomMoveOptions {
  const first = firstAssignment();
  const base: RoomMoveOptions = {
    bookingId: 'booking-1',
    bookingNumber: 'BK-0001',
    hotelId: 'hotel-1',
    guestId: 'guest-1',
    guestName: 'Asha Patel',
    bookingStatus: 'CheckedIn',
    checkInDate: '2026-06-18',
    checkoutDate: '2026-06-20',
    rowVersion: 'rv-1',
    currentAssignment: first,
    currentAssignments: [first, secondAssignment()],
    allowedReasons: ['Guest Request', 'Maintenance', 'Other'],
    defaults: {
      moveDateTimeUtc: '2026-06-18T10:00:00Z',
      markOldRoomDirty: true,
      notifyHousekeeping: true,
      createMaintenanceRequest: false,
      sameRoomTypeOnly: true,
    },
    pricingImpact: {
      rateDifferenceAmount: 0,
      chargeAmount: 0,
      refundAmount: 0,
      currencyCode: 'INR',
      postingMode: 'RecordOnly',
    },
    availableRooms: [room()],
  };

  return { ...base, ...overrides };
}

function firstAssignment() {
  return {
    assignmentId: 'assignment-1',
    bookingRoomLineId: 'line-1',
    roomId: 'room-101',
    roomNumber: '101',
    roomTypeId: 'type-deluxe',
    roomTypeName: 'Deluxe',
    floorName: 'First',
    ratePlanId: 'rate-1',
    ratePlanName: 'BAR',
    assignmentStatus: 'CheckedIn',
  };
}

function secondAssignment() {
  return {
    assignmentId: 'assignment-2',
    bookingRoomLineId: 'line-2',
    roomId: 'room-201',
    roomNumber: '201',
    roomTypeId: 'type-deluxe',
    roomTypeName: 'Deluxe',
    floorName: 'Second',
    ratePlanId: 'rate-1',
    ratePlanName: 'BAR',
    assignmentStatus: 'CheckedIn',
  };
}

function room(overrides: Partial<RoomMoveOptions['availableRooms'][number]> = {}) {
  return {
    roomId: 'room-102',
    roomNumber: '102',
    roomTypeId: 'type-deluxe',
    roomTypeName: 'Deluxe',
    floorName: 'First',
    buildingName: 'Main',
    bedTypeName: 'Queen',
    viewTypeName: 'City',
    occupancyStatus: 'Vacant',
    housekeepingStatus: 'Clean',
    maintenanceStatus: 'None',
    operationalStatus: 'Active',
    isAvailableForBooking: true,
    isEligible: true,
    blockedReason: null,
    ...overrides,
  };
}
