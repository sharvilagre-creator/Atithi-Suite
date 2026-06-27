import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { BookingPaymentService } from '../../core/services/booking-payment.service';
import type { ArrivalBooking, RoomAssignmentOptions } from '../../core/models/check-in.model';
import { CheckInService } from '../../core/services/check-in.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import { FrontOfficeArrivalsPageComponent } from './front-office-arrivals-page.component';

describe('FrontOfficeArrivalsPageComponent', () => {
  let fixture: ComponentFixture<FrontOfficeArrivalsPageComponent>;
  let checkInApi: ReturnType<typeof checkInService>;
  let paymentApi: ReturnType<typeof paymentService>;
  let rateInventoryApi: { listHotels: ReturnType<typeof vi.fn> };
  let activatedRoute: { data: unknown; snapshot: { queryParamMap: { get: (key: string) => string | null } } };

  beforeEach(async () => {
    checkInApi = checkInService();
    paymentApi = paymentService();
    rateInventoryApi = { listHotels: vi.fn(() => of([])) };
    activatedRoute = { data: of({ mode: 'check-in' }), snapshot: { queryParamMap: { get: () => null } } };

    await TestBed.configureTestingModule({
      imports: [FrontOfficeArrivalsPageComponent],
      providers: [
        provideRouter([]),
        { provide: CheckInService, useValue: checkInApi },
        { provide: BookingPaymentService, useValue: paymentApi },
        { provide: RateInventoryService, useValue: rateInventoryApi },
        { provide: TranslationService, useValue: { translateOrDefault: (_key: string, fallback: string) => fallback, activeLanguage: () => 'en-IN' } },
        { provide: ActivatedRoute, useValue: activatedRoute },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(FrontOfficeArrivalsPageComponent);
  });

  it('opens balance collection for the selected booking', () => {
    const component = fixture.componentInstance;
    component.selectedBooking = arrival({ balanceAmount: 7480 });

    component.collectBalance();

    expect(paymentApi.summary).toHaveBeenCalledWith('booking-1');
    expect(component.selectedSummary?.bookingId).toBe('booking-1');
    expect(component.selectedSummary?.balanceAmount).toBe(7480);
    expect(component.actionLoading).toBe(false);
  });

  it('clears selected booking and keeps completed check-in state after completion', () => {
    const component = fixture.componentInstance;
    component.selectedBooking = arrival({ balanceAmount: 0 });
    component.assignmentOptions = assignmentOptions(component.selectedBooking);
    component.selectedLineId = 'line-1';
    component.guestDocumentsVerified = true;

    component.completeCheckIn();

    expect(checkInApi.checkIn).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      guestDocumentsVerified: true,
      paymentVerified: true,
      balanceAllowed: false,
    }));
    expect(component.selectedBooking).toBeNull();
    expect(component.assignmentOptions).toBeNull();
    expect(component.lastCompletedCheckIn?.bookingNumber).toBe('BK000001');
    expect(component.successMessage).toBe('Check-in completed.');
  });

  it('falls back to the first available hotel when the route hotelId is invalid', () => {
    activatedRoute.snapshot.queryParamMap.get = () => 'missing-hotel';
    rateInventoryApi.listHotels.mockReturnValue(of([
      { id: 'hotel-1', name: 'Sunshine Grand Hotel' },
      { id: 'hotel-2', name: 'Sai Dwarka Ashirwad' },
    ]));

    fixture.detectChanges();

    expect(checkInApi.arrivals).toHaveBeenCalledWith(expect.objectContaining({
      hotelId: 'hotel-1',
      mode: 'check-in',
    }));
    expect(fixture.componentInstance.filters.hotelId).toBe('hotel-1');
  });
});

function checkInService() {
  return {
    arrivals: vi.fn(() => of([])),
    roomAssignmentOptions: vi.fn(() => of(assignmentOptions(arrival()))),
    assignRoom: vi.fn(),
    checkIn: vi.fn(() => of({
      bookingId: 'booking-1',
      bookingNumber: 'BK000001',
      bookingStatus: 'CheckedIn',
      checkedInOnUtc: '2026-05-16T17:00:00Z',
      assignedRoomNumbers: '201',
      rowVersion: 'rv-2',
      registrationCardAvailable: true,
      message: 'Check-in completed.',
    })),
  };
}

function paymentService() {
  return {
    summary: vi.fn(() => of({
      bookingId: 'booking-1',
      bookingNumber: 'BK000001',
      hotelId: 'hotel-1',
      hotelName: 'Sunshine Grand Hotel',
      guestName: 'Nitin Rahane',
      checkInDate: '2026-05-16',
      checkoutDate: '2026-05-17',
      bookingStatus: 'Confirmed',
      paymentStatus: 'PartiallyPaid',
      currencyCode: 'INR',
      grandTotalAmount: 10000,
      paidAmount: 2520,
      balanceAmount: 7480,
      refundDueAmount: 0,
      rowVersion: 'rv-1',
    })),
    receipt: vi.fn(),
  };
}

function arrival(overrides: Partial<ArrivalBooking> = {}): ArrivalBooking {
  return { ...baseArrival(), ...overrides };
}

function baseArrival(): ArrivalBooking {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'BK000001',
    hotelId: 'hotel-1',
    hotelName: 'Sunshine Grand Hotel',
    bookingStatus: 'Confirmed',
    paymentStatus: 'Paid',
    checkInDate: '2026-05-16',
    checkoutDate: '2026-05-17',
    nights: 1,
    adults: 1,
    children: 0,
    totalRooms: 1,
    customerName: 'Nitin Rahane',
    customerMobile: '9028139490',
    primaryGuestName: 'Nitin Rahane',
    primaryGuestMobile: '9028139490',
    roomTypeNames: 'Suite Room',
    assignedRoomNumbers: '201',
    requiredRooms: 1,
    assignedRooms: 1,
    grandTotalAmount: 10000,
    paidAmount: 10000,
    balanceAmount: 0,
    idProofStatus: 'Verified',
    roomAssignmentStatus: 'Assigned',
    canAssignRoom: true,
    canCheckIn: true,
    canCollectPayment: true,
    canPrintRegistrationCard: true,
  };
}

function assignmentOptions(booking: ArrivalBooking = arrival()): RoomAssignmentOptions {
  return {
    booking,
    roomLines: [
      {
        bookingRoomLineId: 'line-1',
        lineNumber: 1,
        roomTypeId: 'room-type-1',
        roomTypeName: 'Suite Room',
        ratePlanId: 'rate-plan-1',
        ratePlanName: 'Flexible Rate',
        numberOfRooms: 1,
        assignedRooms: 1,
        assignments: [
          {
            assignmentId: 'assignment-1',
            roomId: 'room-201',
            roomNumber: '201',
            floorName: 'Second Floor',
            assignmentStatus: 'Assigned',
            assignedOnUtc: '2026-05-16T16:00:00Z',
          },
        ],
      },
    ],
    rooms: [],
  };
}
