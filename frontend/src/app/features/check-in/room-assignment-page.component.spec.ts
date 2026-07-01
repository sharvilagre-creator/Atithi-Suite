import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { By } from '@angular/platform-browser';
import { of } from 'rxjs';

import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { CheckInService } from '../../core/services/check-in.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { FrontOfficeArrivalsPageComponent } from './front-office-arrivals-page.component';
import { RoomAssignmentPageComponent } from './room-assignment-page.component';

describe('RoomAssignmentPageComponent', () => {
  let fixture: ComponentFixture<RoomAssignmentPageComponent>;
  let checkInServiceMock: {
    arrivals: ReturnType<typeof vi.fn>;
    roomAssignmentOptions: ReturnType<typeof vi.fn>;
    assignRoom: ReturnType<typeof vi.fn>;
    checkIn: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    const arrivalRows = [{
      bookingId: 'booking-1',
      bookingNumber: 'BK000101',
      hotelId: 'hotel-2',
      hotelName: 'Sunshine Grand Hotel',
      bookingStatus: 'Confirmed',
      paymentStatus: 'Paid',
      checkInDate: '2026-06-27',
      checkoutDate: '2026-06-29',
      nights: 2,
      adults: 2,
      children: 1,
      totalRooms: 2,
      customerName: 'Asha Patil',
      customerMobile: '9028139490',
      primaryGuestName: 'Asha Patil',
      primaryGuestMobile: '9028139490',
      roomTypeNames: 'Deluxe Room',
      assignedRoomNumbers: '201',
      requiredRooms: 2,
      assignedRooms: 1,
      grandTotalAmount: 12000,
      paidAmount: 12000,
      balanceAmount: 0,
      idProofStatus: 'Verified',
      roomAssignmentStatus: 'PartiallyAssigned',
      canAssignRoom: true,
      canCheckIn: true,
      canCollectPayment: false,
      canPrintRegistrationCard: false,
    }, {
      bookingId: 'booking-2',
      bookingNumber: 'BK000102',
      hotelId: 'hotel-2',
      hotelName: 'Sunshine Grand Hotel',
      bookingStatus: 'Confirmed',
      paymentStatus: 'Paid',
      checkInDate: '2026-06-27',
      checkoutDate: '2026-06-28',
      nights: 1,
      adults: 1,
      children: 0,
      totalRooms: 1,
      customerName: 'Vikas More',
      customerMobile: '9898989898',
      primaryGuestName: 'Vikas More',
      primaryGuestMobile: '9898989898',
      roomTypeNames: 'Suite Room',
      assignedRoomNumbers: '',
      requiredRooms: 1,
      assignedRooms: 0,
      grandTotalAmount: 6800,
      paidAmount: 6800,
      balanceAmount: 0,
      idProofStatus: 'Verified',
      roomAssignmentStatus: 'PendingAssignment',
      expectedArrivalTime: '10:30',
      canAssignRoom: true,
      canCheckIn: false,
      canCollectPayment: false,
      canPrintRegistrationCard: false,
    }];
    const roomAssignmentOptions = {
      booking: arrivalRows[1],
      roomLines: [{
        bookingRoomLineId: 'line-1',
        lineNumber: 1,
        roomTypeId: 'suite',
        roomTypeName: 'Suite Room',
        ratePlanId: 'plan-1',
        ratePlanName: 'BAR',
        numberOfRooms: 1,
        assignedRooms: 0,
        assignments: [],
      }],
      rooms: [{
        roomId: 'room-401',
        roomTypeId: 'suite',
        roomNumber: '401',
        roomTypeName: 'Suite Room',
        floorName: '4th Floor',
        buildingName: 'Tower A',
        bedTypeName: 'King',
        viewTypeName: 'City',
        occupancyStatus: 'Vacant',
        housekeepingStatus: 'Dirty',
        maintenanceStatus: 'Clear',
        operationalStatus: 'Active',
        isAvailableForBooking: true,
        isEligible: false,
        blockedReason: 'Housekeeping pending',
      }],
    };
    checkInServiceMock = {
      arrivals: vi.fn(() => of(arrivalRows)),
      roomAssignmentOptions: vi.fn(() => of(roomAssignmentOptions)),
      assignRoom: vi.fn(),
      checkIn: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [RoomAssignmentPageComponent],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            data: of({ mode: 'assignment' }),
            snapshot: { queryParamMap: { get: (key: string) => key === 'hotelId' ? 'hotel-2' : null } },
          },
        },
        {
          provide: CheckInService,
          useValue: checkInServiceMock,
        },
        { provide: BookingPaymentService, useValue: { summary: vi.fn(), receipt: vi.fn() } },
        { provide: RateInventoryService, useValue: { listHotels: vi.fn(() => of([])) } },
        {
          provide: TranslationService,
          useValue: {
            translate: (key: string) => key,
            translateOrDefault: (_key: string, fallback: string) => fallback,
            activeLanguage: () => 'en-IN',
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RoomAssignmentPageComponent);
    fixture.detectChanges();
  });

  it('renders the shared shell in assignment mode', () => {
    const shellTabStrip = TestBed.inject(ShellTabStripService);
    const arrivalsPage = fixture.debugElement.query(By.directive(FrontOfficeArrivalsPageComponent)).componentInstance as FrontOfficeArrivalsPageComponent;

    expect(arrivalsPage.mode).toBe('assignment');
    expect(arrivalsPage.filters.hotelId).toBe('hotel-2');
    expect(shellTabStrip.tabs().map(tab => tab.label)).toEqual([
      'Bookings',
      'Planner',
      'Arrivals',
      'In-house',
      'Departures',
      'Room Assignment',
      'Walk-in',
    ]);
    expect(shellTabStrip.tabs().find(tab => tab.active)?.label).toBe('Room Assignment');
    expect(fixture.nativeElement.textContent).toContain('Room Assignment');
    expect(fixture.nativeElement.textContent).toContain('Room Assignment Queue');
    expect(fixture.nativeElement.textContent).toContain('Room Mix');
    expect(fixture.nativeElement.textContent).toContain('Assignment Progress');
    expect(fixture.nativeElement.textContent).toContain('Pending Rooms');
    expect(fixture.nativeElement.textContent).toContain('Unassigned first, then partial, then fully assigned');
    expect(fixture.nativeElement.textContent).toContain('Override HK');
    expect(fixture.nativeElement.textContent).not.toContain('Complete Check-in');
    expect(
      fixture.nativeElement.querySelector('tbody tr td strong')?.textContent?.trim()
    ).toBe('BK000102');
  });

  it('marks inspected bookings that need assignment attention', () => {
    const firstRow = fixture.nativeElement.querySelector('tbody tr') as HTMLTableRowElement;

    firstRow.click();
    fixture.detectChanges();

    const updatedFirstRow = fixture.nativeElement.querySelector('tbody tr') as HTMLTableRowElement;
    const summaryPanel = fixture.nativeElement.querySelector('.booking-summary') as HTMLElement;
    const attentionBanner = fixture.nativeElement.querySelector('.booking-attention-banner') as HTMLElement;
    expect(checkInServiceMock.roomAssignmentOptions).toHaveBeenCalledWith('booking-2');
    expect(updatedFirstRow.classList.contains('needs-attention')).toBe(true);
    expect(updatedFirstRow.textContent).toContain('Needs Attention');
    expect(updatedFirstRow.textContent).toContain('1 line is blocked by room status');
    expect(summaryPanel.textContent).toContain('Needs Attention');
    expect(attentionBanner.textContent).toContain('Assignment needs review');
    expect(attentionBanner.textContent).toContain('1 line is blocked by room status');
  });
});
