import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of, Subject, throwError } from 'rxjs';

import { BillingPromotionsService } from '../../core/services/billing-promotions.service';
import { GuestCustomerService } from '../../core/services/guest-customer.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { WalkInBookingService } from '../../core/services/walk-in-booking.service';
import { WalkInBookingPageComponent } from './walk-in-booking-page.component';

describe('WalkInBookingPageComponent', () => {
  let fixture: ComponentFixture<WalkInBookingPageComponent>;
  let walkInService: ReturnType<typeof walkInBookingService>;
  let activatedRoute: { snapshot: { queryParamMap: ReturnType<typeof convertToParamMap> } };
  let router: { navigate: ReturnType<typeof vi.fn>; navigateByUrl: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    walkInService = walkInBookingService();
    activatedRoute = { snapshot: { queryParamMap: convertToParamMap({}) } };
    router = { navigate: vi.fn(), navigateByUrl: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [WalkInBookingPageComponent],
      providers: [
        { provide: WalkInBookingService, useValue: walkInService },
        { provide: RateInventoryService, useValue: rateInventoryService() },
        { provide: SourceChannelService, useValue: sourceChannelService() },
        { provide: GuestCustomerService, useValue: guestCustomerService() },
        { provide: BillingPromotionsService, useValue: billingPromotionsService() },
        { provide: Router, useValue: router },
        { provide: ActivatedRoute, useValue: activatedRoute },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(WalkInBookingPageComponent);
  });

  it('opens from room rack with selected room and date prefilled', () => {
    activatedRoute.snapshot.queryParamMap = convertToParamMap({
      hotelId: 'hotel-1',
      roomId: 'room-101',
      roomTypeId: 'room-type-1',
      checkInDate: '2026-05-13',
      checkoutDate: '2026-05-14',
      preferredRoom: '101',
    });

    fixture.detectChanges();

    const component = fixture.componentInstance;
    expect(component.request.hotelId).toBe('hotel-1');
    expect(component.request.checkInDate).toBe('2026-05-13');
    expect(component.request.checkoutDate).toBe('2026-05-14');
    expect(component.request.roomTypeId).toBe('room-type-1');
    expect(component.request.roomId).toBe('room-101');
    expect(walkInService.checkAvailability).toHaveBeenCalledWith({
      hotelId: 'hotel-1',
      checkInDate: '2026-05-13',
      checkoutDate: '2026-05-14',
      adults: 1,
      children: 0,
      infants: 0,
      roomTypeId: 'room-type-1',
      ratePlanId: null,
      roomHoldToken: null,
    });
  });

  it('checks availability before a room is selected and populates assignable rooms', () => {
    const component = fixture.componentInstance;
    component.request.hotelId = 'hotel-1';
    component.request.checkInDate = '2026-05-13';
    component.request.checkoutDate = '2026-05-14';
    component.request.roomTypeId = 'room-type-1';
    component.request.ratePlanId = '';
    component.request.roomId = null;
    component.request.action = 'ConfirmAndCheckIn';

    component.checkAvailability();

    expect(walkInService.checkAvailability).toHaveBeenCalledWith({
      hotelId: 'hotel-1',
      checkInDate: '2026-05-13',
      checkoutDate: '2026-05-14',
      adults: 1,
      children: 0,
      infants: 0,
      roomTypeId: 'room-type-1',
      ratePlanId: null,
      roomHoldToken: null,
    });
    expect(component.errors).toEqual([]);
    expect(component.availableRooms).toEqual(assignableRooms());
    expect(component.request.roomId).toBe('room-101');
  });

  it('automatically calculates price after availability when room and rate plan are ready', () => {
    const component = fixture.componentInstance;
    component.request.hotelId = 'hotel-1';
    component.request.checkInDate = '2026-05-13';
    component.request.checkoutDate = '2026-05-14';
    component.request.roomTypeId = 'room-type-1';
    component.request.ratePlanId = 'rate-plan-1';
    component.request.roomId = null;

    component.checkAvailability();

    expect(component.request.roomId).toBe('room-101');
    expect(walkInService.quote).toHaveBeenCalledWith({
      hotelId: 'hotel-1',
      checkInDate: '2026-05-13',
      checkoutDate: '2026-05-14',
      adults: 1,
      children: 0,
      infants: 0,
      roomTypeId: 'room-type-1',
      ratePlanId: 'rate-plan-1',
      roomId: 'room-101',
      roomHoldId: null,
      roomHoldToken: null,
      extraBedRequired: false,
      extraBedCount: 0,
      paymentOption: 'PayAtHotel',
    });
    expect(component.quote).toEqual(walkInQuote());
    expect(component.request.quoteId).toBe('quote-1');
  });

  it('highlights missing required fields in red after validation', () => {
    const component = fixture.componentInstance;
    component.request.hotelId = 'hotel-1';
    component.request.checkInDate = '2026-05-13';
    component.request.checkoutDate = '2026-05-14';
    component.request.roomTypeId = 'room-type-1';
    component.request.ratePlanId = 'rate-plan-1';
    component.request.roomId = 'room-101';

    fixture.detectChanges();
    component.submit('ConfirmAndCheckIn');
    fixture.detectChanges();

    const firstName = fixture.nativeElement.querySelector('input[name="firstName"]') as HTMLInputElement;
    const mobileNumber = fixture.nativeElement.querySelector('input[name="mobileNumber"]') as HTMLInputElement;
    const documentType = fixture.nativeElement.querySelector('select[name="documentTypeId"]') as HTMLSelectElement;
    const documentNumber = fixture.nativeElement.querySelector('input[name="documentNumber"]') as HTMLInputElement;

    expect(firstName.classList.contains('control-invalid')).toBe(true);
    expect(mobileNumber.classList.contains('control-invalid')).toBe(true);
    expect(documentType.classList.contains('control-invalid')).toBe(true);
    expect(documentNumber.classList.contains('control-invalid')).toBe(true);
    expect(walkInService.submit).not.toHaveBeenCalled();
  });

  it('clears a required field highlight and message as soon as the user enters a value', async () => {
    const component = fixture.componentInstance;
    component.request.hotelId = 'hotel-1';
    component.request.checkInDate = '2026-05-13';
    component.request.checkoutDate = '2026-05-14';
    component.request.roomTypeId = 'room-type-1';
    component.request.ratePlanId = 'rate-plan-1';
    component.request.roomId = 'room-101';

    fixture.detectChanges();
    component.submit('ConfirmAndCheckIn');
    fixture.detectChanges();

    const firstName = fixture.nativeElement.querySelector('input[name="firstName"]') as HTMLInputElement;
    expect(firstName.classList.contains('control-invalid')).toBe(true);
    expect(component.errors).toContain('First name is required.');

    firstName.value = 'Riya';
    firstName.dispatchEvent(new Event('input', { bubbles: true }));
    await fixture.whenStable();
    fixture.detectChanges();

    expect(component.request.guest.firstName).toBe('Riya');
    expect(firstName.classList.contains('control-invalid')).toBe(false);
    expect(component.errors).not.toContain('First name is required.');
    expect(component.errors).toContain('Mobile number is required.');
  });

  it('uses one View in checkbox at a time and redirects the created booking to the selected screen', () => {
    fixture.detectChanges();
    const component = fixture.componentInstance;
    component.request = {
      ...component.request,
      hotelId: 'hotel-1',
      checkInDate: '2026-05-27',
      checkoutDate: '2026-05-28',
      roomTypeId: 'room-type-1',
      ratePlanId: 'rate-plan-1',
      roomId: 'room-101',
      guest: {
        ...component.request.guest,
        firstName: 'Sohan',
        mobileNumber: '9876543210',
        documentTypeId: 1,
        documentNumber: 'DOC123',
      },
      payment: {
        ...component.request.payment,
        paymentOption: 'NoPayment',
        paymentMode: 'PayAtHotel',
        paymentAmount: 0,
      },
    };
    component.quote = walkInQuote();
    walkInService.submit.mockReturnValue(of(walkInResponse()));
    fixture.detectChanges();

    const plannerCheckbox = fixture.nativeElement.querySelector('input[name="viewInBookingPlanner"]') as HTMLInputElement;
    const listCheckbox = fixture.nativeElement.querySelector('input[name="viewInBookingList"]') as HTMLInputElement;
    expect(plannerCheckbox.checked).toBe(true);
    expect(listCheckbox.checked).toBe(false);

    listCheckbox.click();
    fixture.detectChanges();
    expect(component.viewAfterBooking).toBe('list');
    expect((fixture.nativeElement.querySelector('input[name="viewInBookingPlanner"]') as HTMLInputElement).checked).toBe(false);
    expect((fixture.nativeElement.querySelector('input[name="viewInBookingList"]') as HTMLInputElement).checked).toBe(true);

    component.submit('ConfirmBooking');

    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings'], {
      queryParams: {
        hotelId: 'hotel-1',
        highlightBookingId: 'booking-123',
        highlightBookingNumber: 'BK-2026-000123',
        checkInDate: '2026-05-27',
        checkoutDate: '2026-05-28',
        search: 'BK-2026-000123',
      },
    });

    router.navigate.mockClear();
    component.setViewAfterBooking('planner');
    component.submit('ConfirmBooking');

    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings/planner'], {
      queryParams: {
        hotelId: 'hotel-1',
        highlightBookingId: 'booking-123',
        highlightBookingNumber: 'BK-2026-000123',
        checkInDate: '2026-05-27',
        checkoutDate: '2026-05-28',
      },
    });
  });

  it('unlocks room selection after an unavailable room type and clears stale availability when room type changes', () => {
    const component = fixture.componentInstance;
    component.request.hotelId = 'hotel-1';
    component.request.checkInDate = '2026-05-13';
    component.request.checkoutDate = '2026-05-14';
    component.request.roomTypeId = 'room-type-1';
    component.request.roomId = 'room-101';
    component.availableRooms = assignableRooms();
    walkInService.checkAvailability.mockReturnValueOnce(throwError(() => ({
      error: { message: 'No assignable clean vacant rooms are available for the selected stay.' },
    })));

    component.checkAvailability();

    expect(component.isLoading).toBe(false);
    expect(component.availableRooms).toEqual([]);
    expect(component.errors).toContain('No assignable clean vacant rooms are available for the selected stay.');

    component.request.roomTypeId = 'room-type-2';
    component.roomTypeChanged();

    expect(component.errors).toEqual([]);
    expect(component.request.roomId).toBeNull();
    expect(component.availableRooms).toEqual([]);
  });

  it('shows alternative room types after selected room type has no availability', () => {
    const component = fixture.componentInstance;
    component.roomTypes = [
      { id: 'room-type-1', code: 'STE', name: 'Suite Room', status: 'Active', bedTypeName: 'King' },
      { id: 'room-type-2', code: 'STD', name: 'Standard Room', status: 'Active', bedTypeName: 'Twin Beds' },
    ];
    component.request.hotelId = 'hotel-1';
    component.request.checkInDate = '2026-05-13';
    component.request.checkoutDate = '2026-05-14';
    component.request.roomTypeId = 'room-type-1';
    component.request.ratePlanId = 'rate-plan-1';
    walkInService.checkAvailability
      .mockReturnValueOnce(throwError(() => ({
        error: { message: 'No assignable clean vacant rooms are available for the selected stay.' },
      })))
      .mockReturnValueOnce(of({
        hotelId: 'hotel-1',
        checkInDate: '2026-05-13',
        checkoutDate: '2026-05-14',
        nights: 1,
        roomTypeId: 'room-type-2',
        ratePlanId: null,
        availableRooms: standardRooms(),
        message: 'Assignable rooms loaded successfully.',
      }));

    component.checkAvailability();

    expect(component.errors).toContain('No assignable clean vacant rooms are available for the selected stay.');
    expect(component.alternativeRoomTypes).toHaveLength(1);
    expect(component.alternativeRoomTypes[0].roomTypeLabel).toBe('Standard Room | Twin Beds');

    component.selectRoomTypeSuggestion(component.alternativeRoomTypes[0]);

    expect(component.errors).toEqual([]);
    expect(component.request.roomTypeId).toBe('room-type-2');
    expect(component.request.roomId).toBe('room-301');
    expect(component.availableRooms).toEqual(standardRooms());
    expect(component.selectedRoomLabel()).toBe('301 | Standard Room | Twin Beds | Clean | Second Floor');
  });

  it('clears stale room selection and quote when availability inputs change', () => {
    const component = fixture.componentInstance;
    component.request.hotelId = 'hotel-1';
    component.request.checkInDate = '2026-05-13';
    component.request.checkoutDate = '2026-05-14';
    component.request.roomTypeId = 'room-type-1';
    component.request.ratePlanId = 'rate-plan-1';
    component.request.roomId = 'room-101';
    component.request.quoteId = 'quote-1';
    component.availableRooms = assignableRooms();
    component.quote = walkInQuote();
    component.errors = ['No assignable clean vacant rooms are available for the selected stay.'];

    component.stayAvailabilityChanged('checkoutDate');

    expect(component.request.roomId).toBeNull();
    expect(component.availableRooms).toEqual([]);
    expect(component.quote).toBeNull();
    expect(component.request.quoteId).toBeNull();
    expect(component.errors).toEqual([]);
  });

  it('clears stale quote but keeps available rooms when rate plan changes', () => {
    const component = fixture.componentInstance;
    component.request.roomId = 'room-101';
    component.request.quoteId = 'quote-1';
    component.availableRooms = assignableRooms();
    component.quote = walkInQuote();
    component.errors = ['Rate plan is required.'];

    component.quoteInputChanged('ratePlanId');

    expect(component.request.roomId).toBe('room-101');
    expect(component.availableRooms).toEqual(assignableRooms());
    expect(component.quote).toBeNull();
    expect(component.request.quoteId).toBeNull();
    expect(component.errors).toEqual([]);
  });

  it('ignores stale quote responses after quote inputs change', () => {
    const component = fixture.componentInstance;
    const staleQuote$ = new Subject<ReturnType<typeof walkInQuote>>();
    walkInService.quote.mockReturnValueOnce(staleQuote$.asObservable());
    component.request.hotelId = 'hotel-1';
    component.request.checkInDate = '2026-05-13';
    component.request.checkoutDate = '2026-05-14';
    component.request.roomTypeId = 'room-type-1';
    component.request.ratePlanId = 'rate-plan-1';
    component.request.roomId = 'room-101';

    component.calculateQuote();
    component.request.extraBedCount = 1;
    component.quoteInputChanged('extraBedCount');

    expect(component.quote).toEqual(walkInQuote());
    expect(component.request.quoteId).toBe('quote-1');

    staleQuote$.next({ ...walkInQuote(), quoteId: 'stale-quote', grandTotal: 9999 });
    staleQuote$.complete();

    expect(component.quote).toEqual(walkInQuote());
    expect(component.request.quoteId).toBe('quote-1');
  });

  it('ignores stale alternative room suggestions after stay inputs change', () => {
    const component = fixture.componentInstance;
    const alternatives$ = new Subject<{
      hotelId: string;
      checkInDate: string;
      checkoutDate: string;
      nights: number;
      roomTypeId: string;
      ratePlanId: string | null;
      availableRooms: ReturnType<typeof standardRooms>;
      message: string;
    }>();
    component.roomTypes = [
      { id: 'room-type-1', code: 'STE', name: 'Suite Room', status: 'Active', bedTypeName: 'King' },
      { id: 'room-type-2', code: 'STD', name: 'Standard Room', status: 'Active', bedTypeName: 'Twin Beds' },
    ];
    component.request.hotelId = 'hotel-1';
    component.request.checkInDate = '2026-05-13';
    component.request.checkoutDate = '2026-05-14';
    component.request.roomTypeId = 'room-type-1';
    component.request.ratePlanId = 'rate-plan-1';
    walkInService.checkAvailability
      .mockReturnValueOnce(throwError(() => ({
        error: { message: 'No assignable clean vacant rooms are available for the selected stay.' },
      })))
      .mockReturnValueOnce(alternatives$.asObservable() as any);

    component.checkAvailability();
    expect(component.alternativesLoading).toBe(true);

    component.request.checkoutDate = '2026-05-15';
    component.stayAvailabilityChanged('checkoutDate');

    alternatives$.next({
      hotelId: 'hotel-1',
      checkInDate: '2026-05-13',
      checkoutDate: '2026-05-14',
      nights: 1,
      roomTypeId: 'room-type-2',
      ratePlanId: null,
      availableRooms: standardRooms(),
      message: 'Assignable rooms loaded successfully.',
    });
    alternatives$.complete();

    expect(component.alternativeRoomTypes).toEqual([]);
    expect(component.alternativesLoading).toBe(false);
  });
});

function walkInBookingService() {
  return {
    checkAvailability: vi.fn(() => of({
      hotelId: 'hotel-1',
      checkInDate: '2026-05-13',
      checkoutDate: '2026-05-14',
      nights: 1,
      roomTypeId: 'room-type-1',
      ratePlanId: null,
      availableRooms: assignableRooms(),
      message: 'Assignable rooms loaded successfully.',
    })),
    quote: vi.fn(() => of(walkInQuote())),
    searchGuests: vi.fn(),
    submit: vi.fn(),
  };
}

function rateInventoryService() {
  return {
    listHotels: vi.fn(() => of([])),
    listRoomTypeLookups: vi.fn(() => of([])),
    listRatePlanLookups: vi.fn(() => of([])),
  };
}

function sourceChannelService() {
  return {
    listBookingSources: vi.fn(() => of({ items: [] })),
  };
}

function guestCustomerService() {
  return {
    listCustomerTypes: vi.fn(() => of({ items: [] })),
    listGuestTypes: vi.fn(() => of({ items: [] })),
    listDocumentTypes: vi.fn(() => of({ items: [] })),
  };
}

function billingPromotionsService() {
  return {
    listPaymentMethods: vi.fn(() => of({ items: [] })),
  };
}

function assignableRooms() {
  return [
    {
      roomId: 'room-101',
      roomTypeId: 'room-type-1',
      roomNumber: '101',
      roomDisplayName: 'Suite Room 101',
      roomTypeName: 'Suite Room',
      bedTypeName: 'King',
      floorName: 'First Floor',
      buildingName: 'Main',
      occupancyStatus: 'Vacant',
      housekeepingStatus: 'Clean',
      maintenanceStatus: 'None',
      operationalStatus: 'Active',
      isAvailableForBooking: true,
    },
  ];
}

function standardRooms() {
  return [
    {
      roomId: 'room-301',
      roomTypeId: 'room-type-2',
      roomNumber: '301',
      roomDisplayName: 'Standard Room 301',
      roomTypeName: 'Standard Room',
      bedTypeName: 'Twin Beds',
      floorName: 'Second Floor',
      buildingName: 'Main',
      occupancyStatus: 'Vacant',
      housekeepingStatus: 'Clean',
      maintenanceStatus: 'None',
      operationalStatus: 'Active',
      isAvailableForBooking: true,
    },
  ];
}

function walkInResponse() {
  return {
    bookingId: 'booking-123',
    bookingNumber: 'BK-2026-000123',
    hotelId: 'hotel-1',
    guestId: 'guest-1',
    customerId: 'customer-1',
    roomId: 'room-101',
    roomNumber: '101',
    guestName: 'Sohan',
    checkInDate: '2026-05-27',
    checkoutDate: '2026-05-28',
    nights: 1,
    currencyCode: 'INR',
    grandTotal: 0,
    paidAmount: 0,
    balanceAmount: 0,
    paymentStatus: 'Unpaid',
    bookingStatus: 'Confirmed',
    viewUrl: '/admin/front-office/bookings/booking-123/view',
    message: 'Booking created.',
  };
}

function walkInQuote() {
  return {
    quoteId: 'quote-1',
    quoteToken: 'quote-token-1',
    quoteIssuedOnUtc: '2026-05-13T06:00:00Z',
    quoteExpiresOnUtc: '2099-01-01T06:10:00Z',
    roomHoldId: 'hold-1',
    roomHoldToken: 'hold-token-1',
    roomHoldExpiresOnUtc: '2099-01-01T06:10:00Z',
    currencyCode: 'INR',
    roomCharges: 0,
    extraAdultCharge: 0,
    extraChildCharge: 0,
    extraBedCharge: 0,
    discount: 0,
    tax: 0,
    grandTotal: 0,
    advanceRequired: 0,
    paidAmount: 0,
    balanceAmount: 0,
    dailyRates: [],
  };
}
