import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of } from 'rxjs';

import { BillingPromotionsService } from '../../core/services/billing-promotions.service';
import { GuestCustomerService } from '../../core/services/guest-customer.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { WalkInBookingService } from '../../core/services/walk-in-booking.service';
import { WalkInBookingPageComponent } from './walk-in-booking-page.component';

describe('WalkInBookingPageComponent', () => {
  let fixture: ComponentFixture<WalkInBookingPageComponent>;
  let walkInService: ReturnType<typeof walkInBookingService>;

  beforeEach(async () => {
    walkInService = walkInBookingService();

    await TestBed.configureTestingModule({
      imports: [WalkInBookingPageComponent],
      providers: [
        { provide: WalkInBookingService, useValue: walkInService },
        { provide: RateInventoryService, useValue: rateInventoryService() },
        { provide: SourceChannelService, useValue: sourceChannelService() },
        { provide: GuestCustomerService, useValue: guestCustomerService() },
        { provide: BillingPromotionsService, useValue: billingPromotionsService() },
        { provide: Router, useValue: { navigate: vi.fn(), navigateByUrl: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(WalkInBookingPageComponent);
  });

  it('checks availability before a room is selected and populates assignable rooms', () => {
    const component = fixture.componentInstance;
    component.request.hotelId = 'hotel-1';
    component.request.checkInDate = '2026-05-13';
    component.request.checkoutDate = '2026-05-14';
    component.request.roomTypeId = 'room-type-1';
    component.request.ratePlanId = 'rate-plan-1';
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
      ratePlanId: 'rate-plan-1',
    });
    expect(component.errors).toEqual([]);
    expect(component.availableRooms).toEqual(assignableRooms());
    expect(component.request.roomId).toBe('room-101');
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
});

function walkInBookingService() {
  return {
    checkAvailability: vi.fn(() => of({
      hotelId: 'hotel-1',
      checkInDate: '2026-05-13',
      checkoutDate: '2026-05-14',
      nights: 1,
      roomTypeId: 'room-type-1',
      ratePlanId: 'rate-plan-1',
      availableRooms: assignableRooms(),
      message: 'Assignable rooms loaded successfully.',
    })),
    quote: vi.fn(),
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
