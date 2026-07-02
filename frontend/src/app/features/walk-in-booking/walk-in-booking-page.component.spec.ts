import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of, Subject, throwError } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import type { UserHotel } from '../../core/models/auth.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { BillingPromotionsService } from '../../core/services/billing-promotions.service';
import { GuestCustomerService } from '../../core/services/guest-customer.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { WalkInBookingService } from '../../core/services/walk-in-booking.service';
import { ShellTopFilterDrawerService } from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { WalkInBookingPageComponent } from './walk-in-booking-page.component';

describe('WalkInBookingPageComponent', () => {
  let fixture: ComponentFixture<WalkInBookingPageComponent>;
  let walkInService: ReturnType<typeof walkInBookingService>;
  let rateInventory: ReturnType<typeof rateInventoryService>;
  let auth: ReturnType<typeof authService>;
  let activatedRoute: { snapshot: { queryParamMap: ReturnType<typeof convertToParamMap> } };
  let router: { navigate: ReturnType<typeof vi.fn>; navigateByUrl: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    walkInService = walkInBookingService();
    rateInventory = rateInventoryService();
    auth = authService();
    activatedRoute = { snapshot: { queryParamMap: convertToParamMap({}) } };
    router = { navigate: vi.fn(), navigateByUrl: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [WalkInBookingPageComponent],
      providers: [
        ShellTopFilterDrawerService,
        { provide: AuthService, useValue: auth },
        { provide: WalkInBookingService, useValue: walkInService },
        { provide: RateInventoryService, useValue: rateInventory },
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
      extraBedCount: '1',
      preferredRoom: '101',
    });

    fixture.detectChanges();

    const component = fixture.componentInstance;
    expect(component.request.hotelId).toBe('hotel-1');
    expect(component.request.checkInDate).toBe('2026-05-13');
    expect(component.request.checkoutDate).toBe('2026-05-14');
    expect(component.request.roomTypeId).toBe('room-type-1');
    expect(component.request.roomId).toBe('room-101');
    expect(component.request.extraBedRequired).toBe(true);
    expect(component.request.extraBedCount).toBe(1);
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

  it('moves the hotel selector into the top drawer for super admin users', () => {
    rateInventory.listHotels.mockReturnValueOnce(of([
      { id: 'hotel-1', code: 'SGH', name: 'Sunshine Grand Hotel', status: 'Active' },
      { id: 'hotel-2', code: 'SDA', name: 'Sai Dwarka Ashirwad', status: 'Active' },
    ] as RateInventoryLookup[]));

    fixture.detectChanges();

    const component = fixture.componentInstance;
    const shellFilters = TestBed.inject(ShellTopFilterDrawerService);

    expect(fixture.nativeElement.querySelector('select[name="hotelId"]')).toBeNull();
    expect(shellFilters.fields().map(field => field.id)).toEqual(['hotelId']);
    expect(shellFilters.values()['hotelId']).toBe('hotel-1');

    shellFilters.setFilter('hotelId', 'hotel-2');
    shellFilters.applyFilters();

    expect(component.request.hotelId).toBe('hotel-2');
    expect(walkInService.checkAvailability).not.toHaveBeenCalled();
  });

  it('hides the hotel drawer filter for non-super-admin users and uses their assigned hotel', () => {
    auth.currentUser.mockReturnValue({
      userType: 'Staff',
      roleCodes: ['FRONT_DESK'],
      selectedHotelId: 'hotel-2',
      hotels: [
        { hotelId: 'hotel-2', hotelName: 'Sai Dwarka Ashirwad', isPrimaryHotel: true, canAccessHotel: true },
      ],
    });
    auth.hasRoleCode.mockReturnValue(false);
    rateInventory.listHotels.mockReturnValueOnce(of([
      { id: 'hotel-1', code: 'SGH', name: 'Sunshine Grand Hotel', status: 'Active' },
      { id: 'hotel-2', code: 'SDA', name: 'Sai Dwarka Ashirwad', status: 'Active' },
    ] as RateInventoryLookup[]));

    fixture.detectChanges();

    const component = fixture.componentInstance;
    const shellFilters = TestBed.inject(ShellTopFilterDrawerService);

    expect(fixture.nativeElement.querySelector('select[name="hotelId"]')).toBeNull();
    expect(shellFilters.fields()).toEqual([]);
    expect(component.hotels).toEqual([{ id: 'hotel-2', code: 'SDA', name: 'Sai Dwarka Ashirwad', status: 'Active' }]);
    expect(component.request.hotelId).toBe('hotel-2');
  });

  it('opens the reusable guest drawer from the Get Guest KPI button', () => {
    fixture.detectChanges();
    const component = fixture.componentInstance;
    const getGuestButton = Array.from(fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>)
      .find((button): button is HTMLButtonElement => button.textContent?.includes('Search Guest'))!;

    expect(component.guestDrawerOpen).toBe(false);

    getGuestButton.click();
    fixture.detectChanges();

    expect(component.guestDrawerOpen).toBe(true);
    expect(fixture.nativeElement.querySelector('.common-drawer--expanded')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('input[name="guestSmartSearch"]')).not.toBeNull();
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
    expect(walkInService.quote).toHaveBeenCalledWith(expect.objectContaining({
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
      roomHolds: [],
      extraBedRequired: false,
      extraBedCount: 0,
      roomLines: [
        expect.objectContaining({
          lineNumber: 1,
          roomTypeId: 'room-type-1',
          ratePlanId: 'rate-plan-1',
          roomId: 'room-101',
        }),
      ],
      paymentOption: 'PayAtHotel',
    }));
    expect(component.quote).toEqual(walkInQuote());
    expect(component.request.quoteId).toBe('quote-1');
  });

  it('adds multiple physical rooms to the walk-in room list and submits room lines', () => {
    const component = fixture.componentInstance;
    component.availableRooms = assignableRooms();
    component.request = {
      ...component.request,
      hotelId: 'hotel-1',
      checkInDate: '2026-05-13',
      checkoutDate: '2026-05-14',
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

    component.addSelectedRoomLine();
    component.request.roomId = 'room-102';
    component.addSelectedRoomLine();

    expect(component.selectedRoomLines.map(line => line.roomId)).toEqual(['room-101', 'room-102']);
    expect(component.request.roomLines?.map(line => line.roomId)).toEqual(['room-101', 'room-102']);
    expect(component.selectedRoomsKpiLabel()).toBe('2 rooms selected');

    component.quote = walkInQuote();
    walkInService.submit.mockReturnValueOnce(of(walkInResponse()));

    component.submit('ConfirmAndCheckIn');

    expect(walkInService.submit).toHaveBeenCalledWith(expect.objectContaining({
      roomId: 'room-102',
      roomLines: [
        expect.objectContaining({ lineNumber: 1, roomId: 'room-101', roomTypeId: 'room-type-1', ratePlanId: 'rate-plan-1' }),
        expect.objectContaining({ lineNumber: 2, roomId: 'room-102', roomTypeId: 'room-type-1', ratePlanId: 'rate-plan-1' }),
      ],
    }));
  });

  it('allows mixed room types in one walk-in booking and submits each selected room line', () => {
    const component = fixture.componentInstance;
    component.roomTypes = [
      { id: 'room-type-1', code: 'DLX', name: 'Deluxe Room', status: 'Active', bedTypeName: 'Queen Bed' },
      { id: 'room-type-2', code: 'STD', name: 'Standard Room', status: 'Active', bedTypeName: 'Twin Beds' },
    ];
    component.ratePlans = [
      { id: 'rate-plan-1', code: 'FLEX', name: 'Flexible Rate', status: 'Active' },
      { id: 'rate-plan-2', code: 'BB', name: 'Bed and Breakfast', status: 'Active' },
    ];
    component.availableRooms = assignableRooms();
    component.request = {
      ...component.request,
      hotelId: 'hotel-1',
      checkInDate: '2026-05-13',
      checkoutDate: '2026-05-14',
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

    component.addSelectedRoomLine();
    component.availableRooms = standardRooms();
    component.request.roomTypeId = 'room-type-2';
    component.request.ratePlanId = 'rate-plan-2';
    component.request.roomId = 'room-301';
    component.addSelectedRoomLine();

    expect(component.selectedRoomLines.map(line => `${line.roomTypeId}:${line.ratePlanId}:${line.roomId}`)).toEqual([
      'room-type-1:rate-plan-1:room-101',
      'room-type-2:rate-plan-2:room-301',
    ]);

    component.quote = walkInQuote();
    component.request.roomHolds = walkInQuote().roomHolds.map(hold => ({
      roomId: hold.roomId,
      holdId: hold.holdId,
      holdToken: hold.holdToken,
    }));
    walkInService.submit.mockReturnValueOnce(of(walkInResponse()));

    component.submit('ConfirmAndCheckIn');

    expect(walkInService.submit).toHaveBeenCalledWith(expect.objectContaining({
      roomLines: [
        expect.objectContaining({ lineNumber: 1, roomId: 'room-101', roomTypeId: 'room-type-1', ratePlanId: 'rate-plan-1' }),
        expect.objectContaining({ lineNumber: 2, roomId: 'room-301', roomTypeId: 'room-type-2', ratePlanId: 'rate-plan-2' }),
      ],
      roomHolds: expect.arrayContaining([
        expect.objectContaining({ roomId: 'room-101', holdId: 'hold-1' }),
        expect.objectContaining({ roomId: 'room-301', holdId: 'hold-3' }),
      ]),
    }));
  });

  it('preserves existing selected-room holds when adding another room before recalculating price', () => {
    const component = fixture.componentInstance;
    component.roomTypes = [
      { id: 'room-type-1', code: 'DLX', name: 'Deluxe Room', status: 'Active', bedTypeName: 'Queen Bed' },
      { id: 'room-type-2', code: 'STD', name: 'Standard Room', status: 'Active', bedTypeName: 'Twin Beds' },
    ];
    component.ratePlans = [
      { id: 'rate-plan-1', code: 'FLEX', name: 'Flexible Rate', status: 'Active' },
      { id: 'rate-plan-2', code: 'BB', name: 'Bed and Breakfast', status: 'Active' },
    ];
    component.availableRooms = assignableRooms();
    component.request = {
      ...component.request,
      hotelId: 'hotel-1',
      checkInDate: '2026-05-13',
      checkoutDate: '2026-05-14',
      roomTypeId: 'room-type-1',
      ratePlanId: 'rate-plan-1',
      roomId: 'room-101',
    };

    component.addSelectedRoomLine();
    component.quote = {
      ...walkInQuote(),
      roomHolds: [
        { roomId: 'room-101', holdId: 'hold-1', holdToken: 'hold-token-1', expiresOnUtc: '2099-01-01T06:10:00Z' },
      ],
    };
    component.request.roomHolds = [
      { roomId: 'room-101', holdId: 'hold-1', holdToken: 'hold-token-1' },
    ];
    walkInService.quote.mockClear();

    component.availableRooms = standardRooms();
    component.request.roomTypeId = 'room-type-2';
    component.request.ratePlanId = 'rate-plan-2';
    component.request.roomId = 'room-301';
    component.addSelectedRoomLine();

    expect(component.request.roomHolds).toEqual([
      expect.objectContaining({ roomId: 'room-101', holdId: 'hold-1', holdToken: 'hold-token-1' }),
    ]);

    component.calculateQuote();

    expect(walkInService.quote).toHaveBeenCalledWith(expect.objectContaining({
      roomHolds: [
        expect.objectContaining({ roomId: 'room-101', holdId: 'hold-1', holdToken: 'hold-token-1' }),
      ],
      roomLines: [
        expect.objectContaining({ roomId: 'room-101', roomTypeId: 'room-type-1', ratePlanId: 'rate-plan-1' }),
        expect.objectContaining({ roomId: 'room-301', roomTypeId: 'room-type-2', ratePlanId: 'rate-plan-2' }),
      ],
    }));
  });

  it('requires a fresh room hold when confirming a booking with an assigned room', () => {
    const component = fixture.componentInstance;
    component.request = {
      ...component.request,
      hotelId: 'hotel-1',
      checkInDate: '2026-05-13',
      checkoutDate: '2026-05-14',
      roomTypeId: 'room-type-1',
      ratePlanId: 'rate-plan-1',
      roomId: 'room-101',
      guest: {
        ...component.request.guest,
        firstName: 'Sohan',
        mobileNumber: '9876543210',
      },
      payment: {
        ...component.request.payment,
        paymentOption: 'NoPayment',
        paymentMode: 'PayAtHotel',
        paymentAmount: 0,
      },
    };
    component.quote = {
      ...walkInQuote(),
      roomHoldId: null,
      roomHoldToken: null,
      roomHoldExpiresOnUtc: null,
      roomHolds: [],
    };

    component.submit('ConfirmBooking');

    expect(component.errors).toContain('Refresh price to hold the selected room before confirming.');
    expect(component.hasInvalidField('roomId')).toBe(true);
    expect(walkInService.submit).not.toHaveBeenCalled();
  });

  it('auto-dismisses the already-added room status notice', () => {
    vi.useFakeTimers();
    try {
      const component = fixture.componentInstance;
      component.availableRooms = assignableRooms();
      component.request = {
        ...component.request,
        hotelId: 'hotel-1',
        checkInDate: '2026-05-13',
        checkoutDate: '2026-05-14',
        adults: 1,
        children: 0,
        infants: 0,
        roomTypeId: 'room-type-1',
        ratePlanId: 'rate-plan-1',
        roomId: 'room-101',
      };

      component.addSelectedRoomLine();

      expect(component.alreadyAddedNoticeRoomId).toBe('room-101');
      expect(component.selectedRoomStatusCard()?.roomId).toBe('room-101');
      expect(component.selectedRoomStatusText(component.selectedRoomStatusCard()!)).toBe('Already added');

      vi.advanceTimersByTime(2500);

      expect(component.alreadyAddedNoticeRoomId).toBeNull();
      expect(component.selectedRoomStatusCard()).toBeNull();
    } finally {
      vi.useRealTimers();
    }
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

  it('previews selected ID proof files and clears them when removed', () => {
    const component = fixture.componentInstance;
    const originalCreateObjectUrl = URL.createObjectURL;
    const originalRevokeObjectUrl = URL.revokeObjectURL;
    const createObjectURL = vi.fn(() => 'blob:id-proof');
    const revokeObjectURL = vi.fn();
    Object.defineProperty(URL, 'createObjectURL', { configurable: true, value: createObjectURL });
    Object.defineProperty(URL, 'revokeObjectURL', { configurable: true, value: revokeObjectURL });

    try {
      const file = new File(['proof'], 'aadhaar.png', { type: 'image/png' });
      const input = document.createElement('input');
      Object.defineProperty(input, 'files', { configurable: true, value: [file] });

      component.idProofSelected({ target: input } as unknown as Event, 'camera');

      expect(component.idProofPreview).toMatchObject({
        fileName: 'aadhaar.png',
        kind: 'image',
        source: 'camera',
        previewUrl: 'blob:id-proof',
      });
      expect(component.request.guest.documentFileName).toBe('aadhaar.png');
      expect(component.idProofStatusLabel()).toBe('Captured - ready to upload');

      component.openIdProofPreview();
      expect(component.idProofPreviewOpen).toBe(true);

      component.removeIdProof();

      expect(component.idProofPreview).toBeNull();
      expect(component.idProofPreviewOpen).toBe(false);
      expect(component.request.guest.documentFileName).toBeNull();
      expect(revokeObjectURL).toHaveBeenCalledWith('blob:id-proof');
    } finally {
      Object.defineProperty(URL, 'createObjectURL', { configurable: true, value: originalCreateObjectUrl });
      Object.defineProperty(URL, 'revokeObjectURL', { configurable: true, value: originalRevokeObjectUrl });
    }
  });

  it('uploads selected ID proof before submitting the walk-in booking', () => {
    const component = fixture.componentInstance;
    const file = new File(['proof'], 'aadhaar.png', { type: 'image/png' });
    const input = document.createElement('input');
    Object.defineProperty(input, 'files', { configurable: true, value: [file] });
    component.idProofSelected({ target: input } as unknown as Event);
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
    walkInService.submit.mockReturnValueOnce(of(walkInResponse()));

    component.submit('ConfirmAndCheckIn');

    expect(walkInService.uploadIdProof).toHaveBeenCalledWith(file, 'hotel-1');
    expect(walkInService.submit).toHaveBeenCalledWith(expect.objectContaining({
      guest: expect.objectContaining({
        documentFileName: 'aadhaar.png',
        documentFileUrl: '/walk-in-documents/2026/06/aadhaar.png',
        documentFileStoragePath: '2026/06/aadhaar.png',
      }),
    }));
    expect(component.idProofPreview?.status).toBe('Uploaded');
  });

  it('validates document number format based on selected document type', () => {
    const component = fixture.componentInstance;
    component.documentTypes = [{ id: 7, documentTypeCode: 'PAN', documentTypeName: 'PAN Card', country: 'India', isMandatory: true, displayOrder: 1, status: 'Active' }];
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
        documentTypeId: 7,
        documentNumber: '12345',
      },
    };
    component.quote = walkInQuote();

    component.submit('ConfirmAndCheckIn');

    expect(component.errors).toContain('PAN number must be in format ABCDE1234F.');
    expect(component.hasInvalidField('guest.documentNumber')).toBe(true);
    expect(walkInService.submit).not.toHaveBeenCalled();

    component.request.guest.documentNumber = 'ABCDE1234F';
    component.documentNumberChanged();
    walkInService.submit.mockReturnValueOnce(of(walkInResponse()));

    component.submit('ConfirmAndCheckIn');

    expect(component.errors).toEqual([]);
    expect(walkInService.submit).toHaveBeenCalled();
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

  it('searches guests from one smart query and prefills a new mobile guest when no match is found', () => {
    const component = fixture.componentInstance;
    component.request.hotelId = 'hotel-1';
    component.request.guest.customerId = 'old-customer';
    component.request.guest.guestId = 'old-guest';
    component.selectedGuestIsBlacklisted = true;
    component.guestSearch.query = ' +91 9876543210 ';
    walkInService.searchGuests.mockReturnValueOnce(of([]));

    component.searchGuest();

    expect(walkInService.searchGuests).toHaveBeenCalledWith({
      hotelId: 'hotel-1',
      query: '+91 9876543210',
      mobileNumber: '+91 9876543210',
      documentNumber: null,
    });
    expect(component.request.guest.customerId).toBeNull();
    expect(component.request.guest.guestId).toBeNull();
    expect(component.request.guest.mobileNumber).toBe('+91 9876543210');
    expect(component.selectedGuestIsBlacklisted).toBe(false);
    expect(component.guestSearchMessage).toBe('No existing guest found. Continue as new guest.');
    expect(component.errors).toEqual([]);
  });

  it('selects an existing guest from document search without copying a masked document number', () => {
    const component = fixture.componentInstance;
    component.request.hotelId = 'hotel-1';
    component.documentTypes = [{ id: 7, documentTypeCode: 'PAN', documentTypeName: 'PAN', country: 'India', isMandatory: true, displayOrder: 1, status: 'Active' }];
    component.guestSearch.query = 'ABCDE1234F';
    walkInService.searchGuests.mockReturnValueOnce(of([existingGuest()]));

    component.searchGuest();

    expect(walkInService.searchGuests).toHaveBeenCalledWith({
      hotelId: 'hotel-1',
      query: 'ABCDE1234F',
      mobileNumber: null,
      documentNumber: 'ABCDE1234F',
    });
    expect(component.request.guest.guestId).toBe('guest-1');
    expect(component.request.guest.firstName).toBe('Raj');
    expect(component.request.guest.documentTypeId).toBe(7);
    expect(component.request.guest.documentNumber).toBe('ABCDE1234F');
    expect(component.guestMatches).toEqual([]);
    expect(component.guestSearchMessage).toBe('Existing guest selected');
  });

  it('keeps secondary booking actions under More Actions and redirects saves to booking detail', () => {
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

    expect(fixture.nativeElement.querySelector('input[name="viewInBookingPlanner"]')).toBeNull();
    expect(fixture.nativeElement.querySelector('input[name="viewInBookingList"]')).toBeNull();
    expect(fixture.nativeElement.querySelector('app-walk-in-booking-ribbon')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('.summary-footer button')?.textContent).toContain('Confirm Booking Only');

    component.submit('ConfirmBooking');

    expect(router.navigateByUrl).toHaveBeenCalledWith('/admin/front-office/bookings/booking-123/view');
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

  it('auto-loads assignable rooms after room type selection and defaults the rate plan', () => {
    vi.useFakeTimers();
    try {
      const component = fixture.componentInstance;
      component.ratePlans = [
        { id: 'rate-plan-1', code: 'FLEX', name: 'Flexible Rate', status: 'Active' },
      ];
      component.request.hotelId = 'hotel-1';
      component.request.checkInDate = '2026-05-13';
      component.request.checkoutDate = '2026-05-14';
      component.request.ratePlanId = '';
      component.request.roomTypeId = 'room-type-1';

      component.roomTypeChanged();

      expect(walkInService.checkAvailability).not.toHaveBeenCalled();
      expect(component.request.ratePlanId).toBe('rate-plan-1');
      expect(component.availabilityStatusLabel()).toBe('Rooms load automatically after room type selection');

      vi.advanceTimersByTime(650);

      expect(walkInService.checkAvailability).toHaveBeenCalledWith({
        hotelId: 'hotel-1',
        checkInDate: '2026-05-13',
        checkoutDate: '2026-05-14',
        adults: 1,
        children: 0,
        infants: 0,
        roomTypeId: 'room-type-1',
        ratePlanId: 'rate-plan-1',
        roomHoldToken: null,
      });
      expect(component.availableRooms).toEqual(assignableRooms());
      expect(component.request.roomId).toBe('room-101');
      expect(component.quote).toEqual(walkInQuote());
    } finally {
      vi.useRealTimers();
    }
  });

  it('deduplicates repeated auto availability checks and formats rate limit errors', () => {
    vi.useFakeTimers();
    try {
      const component = fixture.componentInstance;
      component.ratePlans = [
        { id: 'rate-plan-1', code: 'FLEX', name: 'Flexible Rate', status: 'Active' },
      ];
      component.request.hotelId = 'hotel-1';
      component.request.checkInDate = '2026-05-13';
      component.request.checkoutDate = '2026-05-14';
      component.request.roomTypeId = 'room-type-1';
      walkInService.checkAvailability.mockReturnValueOnce(throwError(() => ({
        status: 429,
        error: {
          errors: {
            room: [{ message: 'Too many requests.' }],
          },
        },
      })));

      component.roomTypeChanged();
      component.roomTypeChanged();
      vi.advanceTimersByTime(650);

      expect(walkInService.checkAvailability).toHaveBeenCalledTimes(1);
      expect(component.errors).toEqual(['Too many room checks. Please wait a few seconds, then click Recheck Rooms.']);

      component.roomTypeChanged();
      vi.advanceTimersByTime(650);

      expect(walkInService.checkAvailability).toHaveBeenCalledTimes(1);
    } finally {
      vi.useRealTimers();
    }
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

  it('shows only policy validation text and blocks repeated auto quote after same-day rejection', () => {
    const component = fixture.componentInstance;
    component.request.hotelId = 'hotel-1';
    component.request.checkInDate = '2026-05-13';
    component.request.checkoutDate = '2026-05-14';
    component.request.roomTypeId = 'room-type-1';
    component.request.ratePlanId = 'rate-plan-1';
    component.request.roomId = 'room-101';
    walkInService.quote.mockReturnValueOnce(throwError(() => ({
      status: 400,
      statusText: 'Bad Request',
      message: 'Http failure response for http://localhost:4200/api/v1/bookings/walk-in/quote: 400 Bad Request',
      error: {
        message: 'Booking quote request is invalid.',
        errors: {
          checkInDate: ['Same-day booking is not allowed for this hotel.'],
        },
      },
    })));

    component.calculateQuote();

    expect(component.errors).toEqual(['Same-day booking is not allowed for this hotel.']);
    expect(component.hasInvalidField('checkInDate')).toBe(true);

    component.roomSelectionChanged();

    expect(walkInService.quote).toHaveBeenCalledTimes(1);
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
    searchGuests: vi.fn(() => of([] as ReturnType<typeof existingGuest>[])),
    uploadIdProof: vi.fn(() => of({
      fileName: 'aadhaar.png',
      fileUrl: '/walk-in-documents/2026/06/aadhaar.png',
      fileStoragePath: '2026/06/aadhaar.png',
      contentType: 'image/png',
      fileSizeInBytes: 5,
    })),
    submit: vi.fn(),
  };
}

function rateInventoryService() {
  return {
    listHotels: vi.fn(() => of([] as RateInventoryLookup[])),
    listRoomTypeLookups: vi.fn(() => of([])),
    listRatePlanLookups: vi.fn(() => of([])),
  };
}

function authState(overrides: Partial<{
  userType: string;
  roleCodes: string[];
  selectedHotelId?: string;
  hotels: UserHotel[];
}> = {}) {
  return {
    userType: 'SuperAdmin',
    roleCodes: ['SUPER_ADMIN'],
    selectedHotelId: undefined as string | undefined,
    hotels: [] as UserHotel[],
    ...overrides,
  };
}

function authService() {
  return {
    currentUser: vi.fn(() => authState()),
    hasRoleCode: vi.fn((roleCode: string) => roleCode === 'SUPER_ADMIN'),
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
    {
      roomId: 'room-102',
      roomTypeId: 'room-type-1',
      roomNumber: '102',
      roomDisplayName: 'Suite Room 102',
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

function existingGuest() {
  return {
    customerId: 'customer-1',
    guestId: 'guest-1',
    firstName: 'Raj',
    lastName: 'Patel',
    mobileNumber: '+91 9876543210',
    email: 'raj@example.com',
    gender: 'Male',
    dateOfBirth: '1990-08-15',
    nationality: 'Indian',
    addressLine: 'Guest address',
    city: 'Pune',
    state: 'Maharashtra',
    country: 'India',
    postalCode: '411001',
    isBlacklisted: false,
    blacklistReason: null,
    documents: [
      {
        id: 'document-1',
        documentTypeId: 7,
        maskedDocumentNumber: '*****1234',
        status: 'Verified',
      },
    ],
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
    roomHolds: [
      { roomId: 'room-101', holdId: 'hold-1', holdToken: 'hold-token-1', expiresOnUtc: '2099-01-01T06:10:00Z' },
      { roomId: 'room-102', holdId: 'hold-2', holdToken: 'hold-token-2', expiresOnUtc: '2099-01-01T06:10:00Z' },
      { roomId: 'room-301', holdId: 'hold-3', holdToken: 'hold-token-3', expiresOnUtc: '2099-01-01T06:10:00Z' },
    ],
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
    roomLines: [
      {
        lineNumber: 1,
        roomTypeId: 'room-type-1',
        ratePlanId: 'rate-plan-1',
        rooms: 1,
        adults: 1,
        children: 0,
        extraBeds: 0,
        roomCharges: 1000,
        extraAdultCharge: 0,
        extraChildCharge: 0,
        extraBedCharge: 0,
        discount: 0,
        tax: 120,
        lineTotal: 1120,
        dailyRates: [],
      },
      {
        lineNumber: 2,
        roomTypeId: 'room-type-2',
        ratePlanId: 'rate-plan-2',
        rooms: 1,
        adults: 1,
        children: 0,
        extraBeds: 0,
        roomCharges: 1500,
        extraAdultCharge: 0,
        extraChildCharge: 0,
        extraBedCharge: 0,
        discount: 0,
        tax: 180,
        lineTotal: 1680,
        dailyRates: [],
      },
    ],
  };
}
