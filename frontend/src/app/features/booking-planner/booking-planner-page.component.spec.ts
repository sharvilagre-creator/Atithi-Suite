import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of } from 'rxjs';
import type {
  PaymentReceipt,
  PaymentSummary,
} from '../../core/models/booking-payment.model';
import type {
  BookingPlannerBooking,
  BookingPlannerResponse,
  BookingPlannerSummary,
} from '../../core/models/booking-planner.model';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { BookingPlannerService } from '../../core/services/booking-planner.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { RoomApiService } from '../../core/services/room-api.service';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { TranslationService } from '../../core/services/translation.service';
import { BookingPlannerPageComponent } from './booking-planner-page.component';

describe('BookingPlannerPageComponent', () => {
  it('defaults to week room rack with legend and virtualized rows', async () => {
    const { fixture } = await setup();
    const component = fixture.componentInstance;

    expect(component.view).toBe('week');
    expect(component.visibleDates).toEqual([
      '2026-05-10',
      '2026-05-11',
      '2026-05-12',
      '2026-05-13',
      '2026-05-14',
      '2026-05-15',
      '2026-05-16',
    ]);
    expect(component.rackRows.some(row => row.kind === 'group')).toBe(true);
    expect(component.legendItems.map(item => item.label)).toContain('Confirmed');
    expect(fixture.nativeElement.textContent).toContain('Week Room Rack');
    expect(fixture.nativeElement.textContent).toContain('Confirmed');
  });

  it('navigates empty room cells to new reservation with prefilled query params', async () => {
    const { fixture, router } = await setup();
    const component = fixture.componentInstance;
    const room = component.response.rooms.find(item => item.roomNumber === '102')!;

    component.openEmptyCell(room, '2026-05-11');

    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings/new'], {
      queryParams: {
        hotelId: 'hotel-1',
        roomId: 'room-102',
        roomTypeId: 'room-type-1',
        checkInDate: '2026-05-11',
        preferredRoom: '102',
      },
    });
  });

  it('shows balance-aware day actions and room drawer context', async () => {
    const { fixture } = await setup();
    const component = fixture.componentInstance;
    const partialBooking = booking({ balanceAmount: 2500, paymentStatus: 'Partial' });
    const checkedInBooking = booking({ bookingStatus: 'CheckedIn' });
    const fullyPaidCheckedInBooking = booking({ bookingStatus: 'CheckedIn', paymentStatus: 'Paid', paidAmount: 10640, balanceAmount: 0 });

    expect(component.actionLabel(partialBooking, 'arrival')).toBe('Collect / Check-in');
    expect(component.actionLabel(partialBooking, 'departure')).toBe('Collect / Checkout');
    expect(component.actionLabel(checkedInBooking, 'arrival')).toBe('View');
    expect(component.canCollectPayment(fullyPaidCheckedInBooking)).toBe(false);
    expect(component.canCheckInBooking(fullyPaidCheckedInBooking)).toBe(false);
    expect(component.canCheckoutBooking(fullyPaidCheckedInBooking)).toBe(true);
    expect(component.canRoomMoveBooking(fullyPaidCheckedInBooking)).toBe(true);
    expect(component.canMarkNoShowBooking(fullyPaidCheckedInBooking)).toBe(false);

    component.openRoomDrawer(component.response.rooms[0]);

    expect(component.selectedRoom?.buildingName).toBe('A Wing');
    expect(component.selectedRoom?.currentGuestName).toBe('Raj Patel');
    expect(component.selectedRoom?.upcomingGuestName).toBe('Neha Shah');
  });

  it('keeps checked-in bookings out of pending arrivals', async () => {
    const { fixture } = await setup();
    const component = fixture.componentInstance;

    component.daySummary = {
      hotelId: 'hotel-1',
      date: '2026-05-10',
      summary: summary(),
      arrivals: [
        booking({ bookingId: 'arrival-1', bookingNumber: 'BK-ARR', bookingStatus: 'Confirmed' }),
        booking({ bookingId: 'checked-in-1', bookingNumber: 'BK-IN', bookingStatus: 'CheckedIn' }),
      ],
      departures: [
        booking({ bookingId: 'departure-1', bookingNumber: 'BK-DUE', bookingStatus: 'CheckedIn' }),
        booking({ bookingId: 'checked-out-1', bookingNumber: 'BK-OUT', bookingStatus: 'CheckedOut' }),
      ],
      inHouseGuests: [
        booking({ bookingId: 'in-house-1', bookingNumber: 'BK-IN', bookingStatus: 'CheckedIn' }),
        booking({ bookingId: 'reserved-1', bookingNumber: 'BK-RSV', bookingStatus: 'Confirmed' }),
      ],
      rooms: [],
    };

    expect(component.arrivals().map(item => item.bookingNumber)).toEqual(['BK-ARR']);
    expect(component.departures().map(item => item.bookingNumber)).toEqual(['BK-DUE']);
    expect(component.inHouseBookings().map(item => item.bookingNumber)).toEqual(['BK-IN']);
  });

  it('maps month summaries and drills into day view from a date cell', async () => {
    const { fixture } = await setup();
    const component = fixture.componentInstance;

    component.switchView('month');
    fixture.detectChanges();

    const cell = component.monthCells().find(item => item.date === '2026-05-10');
    expect(cell?.summary?.arrivals).toBe(8);

    component.openDay('2026-05-10');

    expect(component.view).toBe('day');
    expect(component.fromDate).toBe('2026-05-10');
    expect(component.toDate).toBe('2026-05-10');
  });

  it('deduplicates list bookings and routes all operational row actions', async () => {
    const { fixture, router, paymentService } = await setup({
      bookings: [
        booking({ balanceAmount: 2500, paymentStatus: 'PartiallyPaid' }),
        booking({ roomId: 'room-103', roomNumber: '103', balanceAmount: 2500, paymentStatus: 'PartiallyPaid' }),
        booking({
          bookingId: 'booking-2',
          bookingNumber: 'BK-2026-000002',
          guestName: 'Unassigned Guest',
          roomId: null,
          roomNumber: null,
        }),
      ],
    });
    const component = fixture.componentInstance;

    expect(component.listBookings().map(item => item.bookingId)).toEqual(['booking-1', 'booking-2']);

    const selected = component.listBookings()[0];
    component.viewBooking(selected);
    component.editBooking(selected);
    component.collectPayment(selected);
    component.checkIn(selected);
    component.checkout(selected);
    component.cancelBooking(selected);
    component.markNoShow(selected);

    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings', 'booking-1', 'view']);
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings', 'booking-1', 'edit']);
    expect(paymentService.summary).toHaveBeenCalledWith('booking-1');
    expect(component.selectedPaymentSummary?.bookingNumber).toBe('BK-2026-000001');
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings', 'booking-1', 'check-in']);
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings', 'booking-1', 'checkout']);
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings', 'booking-1', 'cancel']);
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/no-show-pending'], { queryParams: { bookingId: 'booking-1' } });
  });
});

async function setup(overrides: Partial<BookingPlannerResponse> = {}) {
  TestBed.resetTestingModule();
  const router = { navigate: vi.fn() };
  const plannerService = {
    planner: vi.fn((_hotelId: string, query: { fromDate: string; toDate: string; view: BookingPlannerResponse['view'] }) =>
      of(plannerResponse({ fromDate: query.fromDate, toDate: query.toDate, view: query.view, ...overrides }))
    ),
    daySummary: vi.fn(() => of({
      hotelId: 'hotel-1',
      date: '2026-05-10',
      summary: summary(),
      arrivals: [booking()],
      departures: [booking()],
      inHouseGuests: [booking()],
      rooms: [
        {
          ...room('101'),
          currentBookingId: 'booking-1',
          currentBookingNumber: 'BK-2026-000001',
          currentGuestName: 'Raj Patel',
          currentCheckoutDate: '2026-05-12',
          upcomingBookingId: 'booking-2',
          upcomingBookingNumber: 'BK-2026-000002',
          upcomingGuestName: 'Neha Shah',
          upcomingCheckInDate: '2026-05-14',
        },
      ],
    })),
  };
  const paymentService = {
    summary: vi.fn((bookingId: string) => of(paymentSummary({ bookingId }))),
    receipt: vi.fn((paymentId: string) => of(paymentReceipt({ paymentId }))),
  };

  await TestBed.configureTestingModule({
    imports: [BookingPlannerPageComponent],
    providers: [
      { provide: Router, useValue: router },
      { provide: BookingPlannerService, useValue: plannerService },
      { provide: BookingPaymentService, useValue: paymentService },
      {
        provide: RateInventoryService,
        useValue: {
          listHotels: vi.fn(() => of([{ id: 'hotel-1', name: 'Atithi Grand Pune' }])),
          listRoomTypeLookups: vi.fn(() => of([{ id: 'room-type-1', name: 'Deluxe' }])),
        },
      },
      {
        provide: SourceChannelService,
        useValue: { listBookingSources: vi.fn(() => of({ items: [] })) },
      },
      {
        provide: RoomApiService,
        useValue: { listFloors: vi.fn(() => of({ items: [{ id: 1, name: 'First Floor' }] })) },
      },
      {
        provide: TranslationService,
        useValue: { translateOrDefault: (_key: string, fallback: string) => fallback },
      },
    ],
  }).compileComponents();

  const fixture = TestBed.createComponent(BookingPlannerPageComponent);
  fixture.componentInstance.selectedDate = '2026-05-10';
  fixture.detectChanges();
  fixture.detectChanges();
  router.navigate.mockClear();
  return { fixture, router, plannerService, paymentService };
}

function plannerResponse(overrides: Partial<BookingPlannerResponse> = {}): BookingPlannerResponse {
  return {
    hotelId: 'hotel-1',
    fromDate: '2026-05-10',
    toDate: '2026-05-16',
    view: 'week',
    rooms: [room('101'), room('102')],
    bookings: [booking()],
    roomBlocks: [],
    maintenanceBlocks: [
      {
        id: 'block-1',
        roomId: 'room-103',
        roomNumber: '103',
        blockType: 'Maintenance',
        reason: 'AC repair',
        description: null,
        fromDate: '2026-05-10',
        toDate: '2026-05-12',
        blockStatus: 'Active',
      },
    ],
    dailySummaries: [
      {
        businessDate: '2026-05-10',
        totalBookings: 12,
        arrivals: 8,
        departures: 5,
        inHouse: 42,
        availableRooms: 14,
        occupancyPercentage: 78,
        revenue: 125000,
      },
    ],
    summary: summary(),
    ...overrides,
  };
}

function room(roomNumber: string) {
  return {
    roomId: `room-${roomNumber}`,
    roomNumber,
    roomTypeId: 'room-type-1',
    roomTypeName: 'Deluxe',
    buildingId: 10,
    buildingName: 'A Wing',
    floorId: 1,
    floorName: 'First Floor',
    occupancyStatus: 'Vacant',
    housekeepingStatus: 'Clean',
    maintenanceStatus: 'None',
    operationalStatus: 'Active',
    isAvailableForBooking: true,
    canAssign: true,
  };
}

function booking(overrides: Partial<BookingPlannerBooking> = {}): BookingPlannerBooking {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'BK-2026-000001',
    guestName: 'Raj Patel',
    mobileNumber: '9876543210',
    roomId: 'room-101',
    roomNumber: '101',
    roomTypeId: 'room-type-1',
    roomTypeName: 'Deluxe',
    checkInDate: '2026-05-10',
    checkoutDate: '2026-05-12',
    nights: 2,
    bookingStatus: 'Confirmed',
    paymentStatus: 'Paid',
    grandTotalAmount: 10640,
    paidAmount: 10640,
    balanceAmount: 0,
    bookingSourceId: 1,
    bookingSourceName: 'Direct',
    bookingType: 'Individual',
    specialRequest: 'Late arrival',
    expectedArrivalTime: '14:00:00',
    ...overrides,
  };
}

function summary(): BookingPlannerSummary {
  return {
    arrivals: 8,
    departures: 5,
    inHouse: 42,
    availableRooms: 14,
    blockedRooms: 1,
    maintenanceRooms: 1,
    occupancyPercentage: 78,
    revenue: 125000,
  };
}

function paymentSummary(overrides: Partial<PaymentSummary> = {}): PaymentSummary {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'BK-2026-000001',
    hotelId: 'hotel-1',
    hotelName: 'Atithi Grand Pune',
    guestName: 'Raj Patel',
    mobileNumber: '9876543210',
    checkInDate: '2026-05-10',
    checkoutDate: '2026-05-12',
    bookingStatus: 'CheckedIn',
    paymentStatus: 'PartiallyPaid',
    currencyCode: 'INR',
    grandTotalAmount: 10640,
    paidAmount: 8000,
    balanceAmount: 2640,
    refundDueAmount: 0,
    rowVersion: 'row-version-1',
    ...overrides,
  };
}

function paymentReceipt(overrides: Partial<PaymentReceipt> = {}): PaymentReceipt {
  return {
    paymentId: 'payment-1',
    receiptNumber: 'RCT-1',
    receiptType: 'Payment',
    bookingNumber: 'BK-2026-000001',
    guestName: 'Raj Patel',
    hotelName: 'Atithi Grand Pune',
    amount: 2640,
    currencyCode: 'INR',
    paymentType: 'BalancePayment',
    paymentDirection: 'In',
    paymentMode: 'Cash',
    paymentMethodName: 'Cash',
    transactionReference: null,
    gatewayTransactionId: null,
    paidOnUtc: '2026-05-20T10:00:00Z',
    remarks: null,
    isTaxInvoice: false,
    ...overrides,
  };
}
