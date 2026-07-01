import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import type { RoomAssignmentOptions } from '../../core/models/check-in.model';
import type { CheckoutReadiness, InvoicePreview } from '../../core/models/checkout-invoice.model';
import type { PaymentReceipt, PaymentSummary } from '../../core/models/booking-payment.model';
import type { BookingOperationsDetail, BookingOperationsPagedResponse } from '../../core/models/booking-operations.model';
import type { ChargeType, GuestFolioDetail } from '../../core/models/guest-folio.model';
import type { RoomMoveOptions } from '../../core/models/room-move.model';
import { BookingOperationsService } from '../../core/services/booking-operations.service';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { BillingPromotionsService } from '../../core/services/billing-promotions.service';
import { CheckInService } from '../../core/services/check-in.service';
import { CheckoutInvoiceService } from '../../core/services/checkout-invoice.service';
import { GuestCustomerService } from '../../core/services/guest-customer.service';
import { HotelScopePreferenceService } from '../../core/services/hotel-scope-preference.service';
import { GuestFolioService } from '../../core/services/guest-folio.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { RoomMoveService } from '../../core/services/room-move.service';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { TranslationService } from '../../core/services/translation.service';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { BookingAuditDrawerComponent } from './booking-audit-drawer.component';
import { BookingCheckInDrawerComponent } from './booking-check-in-drawer.component';
import { BookingCheckoutDrawerComponent } from './booking-checkout-drawer.component';
import { BookingListPageComponent } from './booking-list-page.component';

@Component({
  standalone: true,
  template: '',
})
class TestRouteComponent {}

class FakeTranslationService {
  activeLanguage() {
    return 'en-IN';
  }

  translate(key: string) {
    return key;
  }

  translateOrDefault(_key: string | undefined, fallback: string, params?: Record<string, string | number>) {
    return Object.entries(params ?? {}).reduce(
      (text, [key, value]) => text.replaceAll(`{${key}}`, String(value)),
      fallback
    );
  }
}

const bookingResponse: BookingOperationsPagedResponse = {
  items: [
    {
      bookingId: 'booking-1',
      bookingNumber: 'BK-1001',
      primaryGuestName: 'Asha Mehta',
      mobileNumber: '9999999999',
      hotelId: 'hotel-1',
      hotelName: 'Atithi Test Hotel',
      checkInDate: '2026-06-20',
      checkoutDate: '2026-06-22',
      totalNights: 2,
      roomSummary: '101',
      roomTypeSummary: 'Deluxe',
      roomNumberSummary: '101',
      bedTypeSummary: 'King Bed',
      rooms: 1,
      adults: 2,
      children: 0,
      infants: 0,
      roomChargesAmount: 9800,
      extraChargesAmount: 200,
      taxAmount: 0,
      grandTotalAmount: 10000,
      paidAmount: 4000,
      balanceAmount: 6000,
      refundDueAmount: 0,
      bookingSourceId: 1,
      bookingSourceName: 'Direct',
      bookingType: 'WalkIn',
      bookingStatus: 'Confirmed',
      paymentStatus: 'PartiallyPaid',
      createdOnUtc: '2026-06-19T10:00:00Z',
      rowVersion: 'rv1',
    },
  ],
  summary: {
    totalBookings: 1,
    confirmed: 1,
    checkedIn: 0,
    cancelled: 0,
    noShow: 0,
    unpaid: 0,
    partiallyPaid: 1,
    totalRevenue: 10000,
    totalPaid: 4000,
    totalBalance: 6000,
  },
  pageNumber: 1,
  pageSize: 20,
  totalRecords: 1,
};

describe('BookingListPageComponent', () => {
  let fixture: ComponentFixture<BookingListPageComponent>;
  let bookingApi: { list: ReturnType<typeof vi.fn>; detail: ReturnType<typeof vi.fn>; modificationHistory: ReturnType<typeof vi.fn> };
  let paymentApi: { summary: ReturnType<typeof vi.fn>; receipt: ReturnType<typeof vi.fn>; collectPayment: ReturnType<typeof vi.fn> };
  let billingApi: { listPaymentMethods: ReturnType<typeof vi.fn> };
  let folioApi: { folio: ReturnType<typeof vi.fn>; chargeTypes: ReturnType<typeof vi.fn>; postCharge: ReturnType<typeof vi.fn> };
  let roomMoveApi: { roomMoveOptions: ReturnType<typeof vi.fn>; moveRoom: ReturnType<typeof vi.fn> };
  let checkInApi: { roomAssignmentOptions: ReturnType<typeof vi.fn>; readiness: ReturnType<typeof vi.fn>; assignRoom: ReturnType<typeof vi.fn>; checkIn: ReturnType<typeof vi.fn> };
  let checkoutApi: { readiness: ReturnType<typeof vi.fn>; invoicePreview: ReturnType<typeof vi.fn>; confirmCheckout: ReturnType<typeof vi.fn> };
  let auth: { hasAnyPermission: ReturnType<typeof vi.fn>; currentUser: ReturnType<typeof vi.fn> };
  let listCalls: Array<{ hotelId: string; query: Record<string, unknown> }>;
  let hotelLookups: Array<{ id: string; code?: string; name: string; status?: string }>;

  beforeEach(async () => {
    listCalls = [];
    hotelLookups = [{ id: 'hotel-1', name: 'Atithi Test Hotel', status: 'Active' }];
    bookingApi = {
      list: vi.fn((hotelId: string, query: Record<string, unknown>) => {
        listCalls.push({ hotelId, query: { ...query } });
        return of({
          ...bookingResponse,
          pageNumber: Number(query['pageNumber'] ?? bookingResponse.pageNumber),
          pageSize: Number(query['pageSize'] ?? bookingResponse.pageSize),
        });
      }),
      detail: vi.fn(() => of(bookingDetail())),
      modificationHistory: vi.fn(() => of([
        {
          id: 'mod-1',
          hotelId: 'hotel-1',
          bookingId: 'booking-1',
          actionType: 'Resize',
          oldValueJson: JSON.stringify({ checkInDate: '2026-06-20', checkoutDate: '2026-06-22', roomNumber: '101', grandTotalAmount: 10000 }),
          newValueJson: JSON.stringify({ checkInDate: '2026-06-20', checkoutDate: '2026-06-23', roomNumber: '101', grandTotalAmount: 15000, paymentStatus: 'PartiallyPaid' }),
          reason: 'Guest extended stay',
          modifiedByName: 'Admin AtithiSuite',
          modifiedOnUtc: '2026-06-21T08:30:00Z',
        },
      ])),
    };
    paymentApi = {
      summary: vi.fn(() => of(paymentSummary())),
      receipt: vi.fn(() => of(paymentReceipt())),
      collectPayment: vi.fn(() => of({
        success: true,
        message: 'Payment collected',
        data: {
          paymentId: 'payment-1',
          receiptNumber: 'RCPT-1',
          bookingNumber: 'BK-1001',
          paidAmount: 6000,
          balanceAmount: 0,
          refundDueAmount: 0,
          paymentStatus: 'Paid',
          rowVersion: 'rv2',
        },
      })),
    };
    billingApi = {
      listPaymentMethods: vi.fn(() => of({
        items: [
          { id: 1, paymentMethodCode: 'CASH', paymentMethodName: 'Cash', requiresReferenceNumber: false, isOnline: false, displayOrder: 1, status: 'Active' },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 100,
      })),
    };
    folioApi = {
      folio: vi.fn(() => of(guestFolio())),
      chargeTypes: vi.fn(() => of({ hotelId: 'hotel-1', items: [chargeType()], totalCount: 1 })),
      postCharge: vi.fn(() => of({
        success: true,
        message: 'Charge posted',
        data: {
          chargeId: 'charge-1',
          grossAmount: 1200,
          taxAmount: 0,
          netAmount: 1200,
          folioBalance: 7200,
          folioRowVersion: 'folio-rv2',
        },
      })),
    };
    roomMoveApi = {
      roomMoveOptions: vi.fn(() => of(roomMoveOptions())),
      moveRoom: vi.fn(() => of({
        success: true,
        message: 'Room moved successfully.',
        data: {
          roomMoveHistoryId: 'move-1',
          bookingId: 'booking-1',
          bookingNumber: 'BK-1001',
          bookingStatus: 'CheckedIn',
          oldRoomNumber: '101',
          newRoomNumber: '102',
          oldAssignmentStatus: 'MovedOut',
          newAssignmentStatus: 'CheckedIn',
          oldRoomStatusAfterMove: 'Dirty',
          newRoomStatusAfterMove: 'Occupied',
          movedOnUtc: '2026-06-21T08:00:00Z',
          rowVersion: 'rv2',
        },
      })),
    };
    checkInApi = {
      roomAssignmentOptions: vi.fn(() => of(checkInAssignmentOptions())),
      readiness: vi.fn(() => of({
        bookingId: 'booking-1',
        bookingNumber: 'BK-1001',
        canCheckIn: true,
        rowVersion: 'rv1',
        issues: [],
        warnings: [],
        checklist: [
          { code: 'RoomAssigned', label: 'Room assigned', status: 'Ready', message: '101 assigned' },
          { code: 'Payment', label: 'Payment reviewed', status: 'Warning', message: 'Balance pending' },
        ],
      })),
      assignRoom: vi.fn(() => of({
        bookingId: 'booking-1',
        bookingNumber: 'BK-1001',
        bookingStatus: 'Confirmed',
        assignmentId: 'assignment-1',
        roomNumber: '101',
        assignmentStatus: 'Assigned',
        assignedRooms: 1,
        requiredRooms: 1,
        message: 'Room assigned',
      })),
      checkIn: vi.fn(() => of({
        bookingId: 'booking-1',
        bookingNumber: 'BK-1001',
        bookingStatus: 'CheckedIn',
        checkedInOnUtc: '2026-06-20T08:00:00Z',
        assignedRoomNumbers: '101',
        rowVersion: 'rv2',
        registrationCardAvailable: true,
        message: 'BK-1001 checked in successfully.',
      })),
    };
    checkoutApi = {
      readiness: vi.fn(() => of(checkoutReadiness())),
      invoicePreview: vi.fn(() => of({
        invoicePreview: checkoutInvoicePreview(),
        bookingRowVersion: 'checkout-booking-rv2',
        folioRowVersion: 'checkout-folio-rv2',
      })),
      confirmCheckout: vi.fn(() => of({
        success: true,
        message: 'Checkout completed successfully.',
        data: {
          bookingId: 'booking-1',
          bookingNumber: 'BK-1001',
          bookingStatus: 'CheckedOut',
          invoiceId: 'invoice-1',
          invoiceNumber: 'INV-1',
          invoiceStatus: 'Final',
          folioStatus: 'Closed',
          roomStatus: 'Dirty',
          housekeepingStatus: 'Dirty',
          checkedOutOnUtc: '2026-06-22T10:00:00Z',
        },
      })),
    };
    auth = {
      hasAnyPermission: vi.fn((permissions: string | readonly string[]) => {
        const values = Array.isArray(permissions) ? permissions : [permissions];
        return values.some(permission => ['booking.view', 'booking.edit'].includes(permission));
      }),
      currentUser: vi.fn(() => bookingAuthState()),
    };

    await TestBed.configureTestingModule({
      imports: [BookingListPageComponent],
      providers: [
        provideRouter([
          { path: 'admin/front-office/bookings/:bookingId/view', component: TestRouteComponent },
          { path: 'admin/front-office/bookings/:bookingId/edit', component: TestRouteComponent },
          { path: 'admin/front-office/bookings/:bookingId/cancel', component: TestRouteComponent },
          { path: 'admin/front-office/bookings/:bookingId/payment', component: TestRouteComponent },
          { path: 'admin/front-office/bookings/:bookingId/check-in', component: TestRouteComponent },
          { path: 'admin/front-office/bookings/:bookingId/checkout', component: TestRouteComponent },
          { path: 'admin/billing/folios/:bookingId', component: TestRouteComponent },
          { path: 'admin/billing/post-charges', component: TestRouteComponent },
          { path: 'admin/front-office/bookings/planner', component: TestRouteComponent },
          { path: 'admin/front-office/arrivals', component: TestRouteComponent },
          { path: 'admin/front-office/in-house-guests', component: TestRouteComponent },
          { path: 'admin/front-office/departures', component: TestRouteComponent },
          { path: 'admin/front-office/room-assignment', component: TestRouteComponent },
          { path: 'admin/front-office/room-move', component: TestRouteComponent },
          { path: 'admin/front-office/no-show-pending', component: TestRouteComponent },
          { path: 'admin/front-office-new-reservation', component: TestRouteComponent },
          { path: 'admin/front-office/walk-in', component: TestRouteComponent },
        ]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              queryParamMap: convertToParamMap({ hotelId: 'hotel-1' }),
            },
          },
        },
        { provide: TranslationService, useClass: FakeTranslationService },
        { provide: AuthService, useValue: auth },
        { provide: BookingOperationsService, useValue: bookingApi },
        { provide: BookingPaymentService, useValue: paymentApi },
        { provide: BillingPromotionsService, useValue: billingApi },
        { provide: CheckInService, useValue: checkInApi },
        { provide: CheckoutInvoiceService, useValue: checkoutApi },
        { provide: GuestFolioService, useValue: folioApi },
        { provide: RoomMoveService, useValue: roomMoveApi },
        {
          provide: RateInventoryService,
          useValue: {
            listHotels: vi.fn(() => of(hotelLookups)),
            listRoomTypeLookups: vi.fn(() => of([{ id: 'room-type-1', name: 'Deluxe' }])),
          },
        },
        {
          provide: SourceChannelService,
          useValue: {
            listBookingSources: vi.fn(() => of({ items: [{ id: 1, bookingSourceName: 'Direct' }] })),
          },
        },
        {
          provide: GuestCustomerService,
          useValue: {
            listCustomerTypes: vi.fn(() => of({ items: [{ id: 1, customerTypeName: 'Retail' }] })),
          },
        },
      ],
    }).compileComponents();

    TestBed.inject(HotelScopePreferenceService).clearScope();
    fixture = TestBed.createComponent(BookingListPageComponent);
  });

  it('renders the booking list with reference ribbon, search, grid, table, and pager classes', () => {
    const shellTabStrip = TestBed.inject(ShellTabStripService);
    fixture.detectChanges();
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.ops-page')?.classList).toContain('pms-page');
    expect(fixture.nativeElement.querySelector('.booking-ribbon')?.classList).toContain('pms-command-ribbon');
    expect(fixture.nativeElement.querySelector('.search-box')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('.scroll-columns .worksheet-title')?.textContent?.trim()).toBe('Booking List');
    expect(fixture.nativeElement.querySelector('.table-wrap')?.classList).toContain('pms-grid-wrap');
    expect(fixture.nativeElement.querySelector('table')?.classList).toContain('pms-table');
    expect(fixture.nativeElement.querySelector('.booking-pager')?.classList).toContain('pms-pager');
    expect(shellTabStrip.tabs().map(tab => tab.label)).toEqual([
      'Bookings',
      'Planner',
      'Arrivals',
      'In-house',
      'Departures',
      'Room Assignment',
      'Walk-in',
    ]);
    expect([...fixture.nativeElement.querySelectorAll('.ribbon-label')].map((cell: HTMLElement) => cell.textContent?.trim())).toEqual([
      'Open',
      'Add',
      'Quick Filter',
      'Check-in',
      'Checkout',
      'Room Move',
      'Cancel',
      'No-show',
      'Payment',
      'Charges',
      'Post Charge',
      'Audit',
      'Refresh',
      'Planner',
      'Print Voucher',
      'Send Confirmation',
      'Excel',
    ]);
    expect([...fixture.nativeElement.querySelectorAll('.ribbon-group-title')].map((cell: HTMLElement) => cell.textContent?.trim())).toEqual([
      'Booking',
      'Filter',
      'Operations',
      'Payments',
      'Tools',
      'Documents',
      'Export',
    ]);
    expect(fixture.nativeElement.querySelector('button[aria-label="Notes"]')).toBeNull();
    expect(fixture.nativeElement.querySelector('button[aria-label="Customer"]')).toBeNull();
    expect(fixture.nativeElement.querySelector('button[aria-label="Guests"]')).toBeNull();
    expect(fixture.nativeElement.querySelector('.add-menu')).toBeNull();
    expect((fixture.nativeElement.querySelector('button[aria-label="Print Voucher"]') as HTMLButtonElement).disabled).toBe(true);
    expect((fixture.nativeElement.querySelector('button[aria-label="Send Confirmation"]') as HTMLButtonElement).disabled).toBe(true);
    expect([...fixture.nativeElement.querySelectorAll('thead th')].map((cell: HTMLElement) => cell.textContent?.trim())).toEqual([
      'Booking No',
      'Guest',
      'Mobile',
      'Stay',
      'Room No',
      'Room',
      'Bed Type',
      'Total',
      'Room Charges',
      'Extra Charges',
      'Tax',
      'Balance',
      'State',
      'Check-in',
      'Checkout',
    ]);
  });

  it('defaults the initial hotel to the logged-in selected accessible hotel', () => {
    auth.currentUser.mockReturnValue(bookingAuthState('hotel-2'));
    fixture.componentInstance.hotels = [
      { id: 'hotel-1', code: 'H1', name: 'Wrong First Hotel', status: 'Active' },
      { id: 'hotel-2', code: 'H2', name: 'Assigned Hotel', status: 'Active' },
    ];

    const component = fixture.componentInstance as unknown as {
      defaultBookingListHotelId(currentHotelId?: string): string;
    };

    expect(component.defaultBookingListHotelId('')).toBe('hotel-2');
    expect(component.defaultBookingListHotelId('hotel-unknown')).toBe('hotel-2');
  });

  it('loads initial booking data with the scoped hotel before the drawer is opened', () => {
    hotelLookups = [
      { id: 'hotel-1', code: 'H1', name: 'Wrong First Hotel', status: 'Active' },
      { id: 'hotel-2', code: 'H2', name: 'Scoped Hotel', status: 'Active' },
    ];
    auth.currentUser.mockReturnValue(bookingAuthState('hotel-1'));
    TestBed.inject(HotelScopePreferenceService).setScope(['hotel-2'], [
      { hotelId: 'hotel-1', hotelName: 'Wrong First Hotel', canAccessHotel: true },
      { hotelId: 'hotel-2', hotelName: 'Scoped Hotel', canAccessHotel: true },
    ]);

    fixture.detectChanges();

    expect(listCalls[0]).toEqual({ hotelId: 'hotel-2', query: expect.any(Object) });
    expect(fixture.componentInstance.hotelId).toBe('hotel-2');
  });

  it('scrolls booking list columns from the title row buttons', () => {
    fixture.detectChanges();
    fixture.detectChanges();

    const wrap = fixture.nativeElement.querySelector('.table-wrap') as HTMLElement;
    const buttons = [...fixture.nativeElement.querySelectorAll('.scroll-columns .scroll-button')] as HTMLButtonElement[];
    const scrollBy = vi.fn();
    Object.defineProperty(wrap, 'clientWidth', { configurable: true, value: 800 });
    Object.defineProperty(wrap, 'scrollBy', { configurable: true, value: scrollBy });

    buttons[1].click();
    expect(scrollBy).toHaveBeenCalledWith({ left: 576, behavior: 'smooth' });

    buttons[0].click();
    expect(scrollBy).toHaveBeenLastCalledWith({ left: -576, behavior: 'smooth' });
  });

  it('keeps selected row state available in the reference grid', () => {
    fixture.detectChanges();
    fixture.detectChanges();

    const row = fixture.nativeElement.querySelector('tbody tr') as HTMLTableRowElement;
    const bookingCell = row.querySelector('td') as HTMLTableCellElement;

    expect(bookingCell.textContent).toContain('BK-1001');
    expect(row.classList).toContain('selected');
    expect(row.getAttribute('aria-selected')).toBe('true');

    fixture.componentInstance.quickView = null;
    fixture.detectChanges();
    row.dispatchEvent(new KeyboardEvent('keydown', { key: ' ', bubbles: true }));
    fixture.detectChanges();

    expect(row.getAttribute('aria-selected')).toBe('true');
  });

  it('opens booking rows in edit mode from double-click and keyboard Enter', async () => {
    const router = TestBed.inject(Router);
    fixture.detectChanges();
    fixture.detectChanges();

    const row = fixture.nativeElement.querySelector('tbody tr') as HTMLTableRowElement;

    row.dispatchEvent(new MouseEvent('dblclick', { bubbles: true }));
    await fixture.whenStable();
    expect(router.url).toContain('/admin/front-office/bookings/booking-1/edit');

    await router.navigate(['/admin/front-office/bookings', 'booking-1', 'view']);
    row.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
    await fixture.whenStable();
    expect(router.url).toContain('/admin/front-office/bookings/booking-1/edit');
  });

  it('falls back to read-only detail when the user lacks booking edit permission', async () => {
    auth.hasAnyPermission.mockImplementation((permissions: string | readonly string[]) => {
      const values = Array.isArray(permissions) ? permissions : [permissions];
      return values.includes('booking.view');
    });
    const router = TestBed.inject(Router);
    fixture.detectChanges();
    fixture.detectChanges();

    expect((fixture.nativeElement.querySelector('button[aria-label="Open"]') as HTMLButtonElement).textContent).toContain('Open');

    fixture.componentInstance.openSelected();
    await fixture.whenStable();

    expect(router.url).toContain('/admin/front-office/bookings/booking-1/view');
    expect(router.url).toContain('readOnlyReason=missingEditPermission');
    expect(router.url).toContain('returnPath=%2Fadmin%2Ffront-office%2Fbookings');
  });

  it('opens and completes check-in from the booking list drawer', async () => {
    const router = TestBed.inject(Router);
    fixture.detectChanges();
    fixture.detectChanges();

    const checkInButton = fixture.nativeElement.querySelector('button[aria-label="Check-in"]') as HTMLButtonElement;
    checkInButton.click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(router.url).not.toContain('/check-in');
    expect(checkInApi.roomAssignmentOptions).toHaveBeenCalledWith('booking-1');
    expect(fixture.nativeElement.textContent).toContain('Complete Check-in');
    expect(fixture.nativeElement.textContent).toContain('BK-1001');

    const drawer = fixture.debugElement.query(By.directive(BookingCheckInDrawerComponent)).componentInstance as BookingCheckInDrawerComponent;
    drawer.guestDocumentsVerified = true;
    drawer.balanceAllowed = true;
    drawer.balanceAllowedReason = 'Manager approval';
    drawer.overrideHousekeeping = true;
    drawer.completeCheckIn();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(checkInApi.checkIn).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      guestDocumentsVerified: true,
      balanceAllowed: true,
      balanceAllowedReason: 'Manager approval',
      overrideHousekeeping: true,
      bookingRowVersion: 'rv1',
    }));
    expect(fixture.componentInstance.checkInDrawerBooking).toBeNull();
    expect(fixture.nativeElement.textContent).toContain('Booking BK-1001 checked in.');
    expect(listCalls.at(-1)).toEqual({ hotelId: 'hotel-1', query: expect.objectContaining({ pageNumber: 1 }) });
  });

  it('toggles booking grid sort direction from column headers', () => {
    fixture.detectChanges();
    fixture.detectChanges();

    const headers = [...fixture.nativeElement.querySelectorAll('thead th')] as HTMLElement[];
    const bookingNoHeader = headers[0];
    const bookingNoButton = bookingNoHeader.querySelector('button') as HTMLButtonElement;

    expect(bookingNoHeader.classList).toContain('sort-none');
    expect(bookingNoHeader.getAttribute('aria-sort')).toBe('none');
    expect(bookingNoButton.getAttribute('aria-label')).toBe('Sort Booking No ascending');

    fixture.componentInstance.filters.pageNumber = 3;
    bookingNoButton.click();
    fixture.detectChanges();

    expect(listCalls.at(-1)).toEqual({
      hotelId: 'hotel-1',
      query: expect.objectContaining({ sortBy: 'BookingNumber', sortDirection: 'asc', pageNumber: 1 }),
    });
    expect(bookingNoHeader.classList).toContain('sort-asc');
    expect(bookingNoHeader.getAttribute('aria-sort')).toBe('ascending');
    expect(bookingNoButton.getAttribute('aria-label')).toBe('Sort Booking No descending');

    bookingNoButton.click();
    fixture.detectChanges();

    expect(listCalls.at(-1)).toEqual({
      hotelId: 'hotel-1',
      query: expect.objectContaining({ sortBy: 'BookingNumber', sortDirection: 'desc', pageNumber: 1 }),
    });
    expect(bookingNoHeader.classList).toContain('sort-desc');
    expect(bookingNoHeader.getAttribute('aria-sort')).toBe('descending');
    expect(bookingNoButton.getAttribute('aria-label')).toBe('Sort Booking No ascending');

    const roomHeader = headers.find(header => header.textContent?.trim() === 'Room') as HTMLTableCellElement;
    const roomButton = roomHeader.querySelector('button') as HTMLButtonElement;
    roomButton.click();
    fixture.detectChanges();

    expect(listCalls.at(-1)).toEqual({
      hotelId: 'hotel-1',
      query: expect.objectContaining({ sortBy: 'RoomTypeSummary', sortDirection: 'asc', pageNumber: 1 }),
    });
    expect(bookingNoHeader.classList).toContain('sort-none');
    expect(roomHeader.classList).toContain('sort-asc');
    expect(roomHeader.getAttribute('aria-sort')).toBe('ascending');
  });

  it('closes ribbon dropdowns when clicking outside the active menu', () => {
    fixture.detectChanges();
    fixture.detectChanges();

    const quickTrigger = fixture.nativeElement.querySelector('.quick-filter-trigger') as HTMLButtonElement;
    quickTrigger.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.quickFilterMenuOpen).toBe(true);
    expect(fixture.nativeElement.querySelector('.quick-filter-menu')).not.toBeNull();

    (fixture.nativeElement.querySelector('.quick-filter-option') as HTMLElement).click();
    fixture.detectChanges();

    expect(fixture.componentInstance.quickFilterMenuOpen).toBe(true);

    (fixture.nativeElement.querySelector('.search-box') as HTMLElement).click();
    fixture.detectChanges();

    expect(fixture.componentInstance.quickFilterMenuOpen).toBe(false);
    expect(fixture.nativeElement.querySelector('.quick-filter-menu')).toBeNull();

    const addTrigger = fixture.nativeElement.querySelector('.add-menu-trigger') as HTMLButtonElement;
    addTrigger.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.addMenuOpen).toBe(true);

    (fixture.nativeElement.querySelector('.search-box') as HTMLElement).click();
    fixture.detectChanges();

    expect(fixture.componentInstance.addMenuOpen).toBe(false);
    expect(fixture.nativeElement.querySelector('.add-menu')).toBeNull();
  });

  it('switches the reference ribbon between large and compact button modes from the ribbon button', () => {
    fixture.detectChanges();
    fixture.detectChanges();

    const ribbon = fixture.nativeElement.querySelector('.booking-ribbon') as HTMLElement;
    const collapseButton = ribbon.querySelector('.ribbon-toggle') as HTMLButtonElement;

    expect(collapseButton).not.toBeNull();
    expect(fixture.nativeElement.querySelector('.collapse-row')).toBeNull();
    expect(ribbon.querySelectorAll('.ribbon-command').length).toBeGreaterThan(0);
    expect(ribbon.classList).not.toContain('booking-ribbon--collapsed');
    expect(collapseButton.getAttribute('aria-expanded')).toBe('true');

    collapseButton.click();
    fixture.detectChanges();

    expect(ribbon.classList).toContain('booking-ribbon--collapsed');
    expect(collapseButton.getAttribute('aria-expanded')).toBe('false');

    collapseButton.click();
    fixture.detectChanges();

    expect(ribbon.classList).not.toContain('booking-ribbon--collapsed');
    expect(collapseButton.getAttribute('aria-expanded')).toBe('true');
  });

  it('applies multiple quick filters from the ribbon dropdown', () => {
    fixture.detectChanges();
    fixture.detectChanges();

    const trigger = fixture.nativeElement.querySelector('.quick-filter-trigger') as HTMLButtonElement;
    trigger.click();
    fixture.detectChanges();

    expect(trigger.getAttribute('aria-expanded')).toBe('true');
    expect([...fixture.nativeElement.querySelectorAll('.quick-filter-option')].map((cell: HTMLElement) => cell.textContent?.trim())).toEqual([
      'Today',
      'Tomorrow',
      'This Week',
      'This Month',
      'Arrivals Today',
      'Departures Today',
      'In-house Today',
      'Unpaid',
      'Hold Bookings',
      'Pending Payment',
      'Cancelled',
      'No-show',
    ]);

    setQuickFilterOption('This Month', true);
    setQuickFilterOption('Unpaid', true);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.quick-filter-badge')?.textContent?.trim()).toBe('2');

    (fixture.nativeElement.querySelector('.quick-filter-apply') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(listCalls.at(-1)).toEqual({
      hotelId: 'hotel-1',
      query: expect.objectContaining({
        dateType: 'CheckIn',
        paymentStatus: 'Unpaid',
        pageNumber: 1,
      }),
    });
    expect(trigger.getAttribute('aria-expanded')).toBe('false');
    expect(fixture.nativeElement.querySelector('.active-filter-strip')?.textContent).toContain('This Month');
    expect(fixture.nativeElement.querySelector('.active-filter-strip')?.textContent).toContain('Unpaid');

    function setQuickFilterOption(label: string, checked: boolean) {
      const option = [...fixture.nativeElement.querySelectorAll('.quick-filter-option')]
        .find((item: HTMLElement) => item.textContent?.trim() === label) as HTMLLabelElement;
      const input = option.querySelector('input') as HTMLInputElement;
      input.checked = checked;
      input.dispatchEvent(new Event('change', { bubbles: true }));
    }
  });

  it('exports filtered bookings from the Excel ribbon command', async () => {
    const originalCreateObjectUrl = URL.createObjectURL;
    const originalRevokeObjectUrl = URL.revokeObjectURL;
    const createObjectUrl = vi.fn((_blob: Blob) => 'blob:booking-export');
    const revokeObjectUrl = vi.fn();
    const anchorClick = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {});
    Object.defineProperty(URL, 'createObjectURL', { configurable: true, value: createObjectUrl });
    Object.defineProperty(URL, 'revokeObjectURL', { configurable: true, value: revokeObjectUrl });
    bookingApi.list.mockImplementation((hotelId: string, query: Record<string, unknown>) => {
      listCalls.push({ hotelId, query: { ...query } });
      const pageNumber = Number(query['pageNumber'] ?? 1);
      return of({
        ...bookingResponse,
        items: [
          {
            ...bookingResponse.items[0],
            bookingId: `booking-${pageNumber}`,
            bookingNumber: pageNumber === 1 ? 'BK-1001' : 'BK-1002',
            primaryGuestName: pageNumber === 1 ? 'Asha Mehta' : 'Neha Rao',
          },
        ],
        pageNumber,
        pageSize: Number(query['pageSize'] ?? 20),
        totalRecords: 501,
      });
    });

    try {
      fixture.detectChanges();
      fixture.detectChanges();

      const excelButton = fixture.nativeElement.querySelector('button[aria-label="Excel"]') as HTMLButtonElement;
      expect(excelButton.disabled).toBe(false);

      excelButton.click();

      expect(listCalls).toContainEqual({ hotelId: 'hotel-1', query: expect.objectContaining({ pageNumber: 1, pageSize: 500 }) });
      expect(listCalls).toContainEqual({ hotelId: 'hotel-1', query: expect.objectContaining({ pageNumber: 2, pageSize: 500 }) });
      expect(anchorClick).toHaveBeenCalled();
      expect(revokeObjectUrl).toHaveBeenCalledWith('blob:booking-export');

      const blob = createObjectUrl.mock.calls[0][0] as Blob;
      const html = await blob.text();
      expect(html).toContain('<th>Guest</th>');
      expect(html).toContain('<th>Room</th>');
      expect(html).toContain('<td>BK-1001</td>');
      expect(html).toContain('<td>BK-1002</td>');
      expect(html).toContain('<td>Neha Rao</td>');
    } finally {
      Object.defineProperty(URL, 'createObjectURL', { configurable: true, value: originalCreateObjectUrl });
      Object.defineProperty(URL, 'revokeObjectURL', { configurable: true, value: originalRevokeObjectUrl });
      anchorClick.mockRestore();
    }
  });

  it('preserves search, sort, pagination, and route actions', async () => {
    const router = TestBed.inject(Router);
    fixture.detectChanges();
    fixture.detectChanges();

    fixture.componentInstance.filters.search = 'BK-1001';
    fixture.componentInstance.search();
    expect(listCalls.at(-1)).toEqual({ hotelId: 'hotel-1', query: expect.objectContaining({ search: 'BK-1001', pageNumber: 1 }) });

    fixture.componentInstance.sort('BookingNumber');
    expect(listCalls.at(-1)).toEqual({ hotelId: 'hotel-1', query: expect.objectContaining({ sortBy: 'BookingNumber', sortDirection: 'asc', pageNumber: 1 }) });

    fixture.componentInstance.sort('BookingNumber');
    expect(listCalls.at(-1)).toEqual({ hotelId: 'hotel-1', query: expect.objectContaining({ sortBy: 'BookingNumber', sortDirection: 'desc', pageNumber: 1 }) });

    fixture.componentInstance.sort('MobileNumber');
    expect(listCalls.at(-1)).toEqual({ hotelId: 'hotel-1', query: expect.objectContaining({ sortBy: 'MobileNumber', sortDirection: 'asc', pageNumber: 1 }) });

    fixture.componentInstance.changePage({ pageIndex: 1, pageSize: 50 });
    expect(listCalls.at(-1)).toEqual({ hotelId: 'hotel-1', query: expect.objectContaining({ pageNumber: 2, pageSize: 50 }) });

    fixture.componentInstance.openSelected();
    await fixture.whenStable();
    expect(router.url).toContain('/admin/front-office/bookings/booking-1/edit');
    expect(router.url).toContain('returnPath=%2Fadmin%2Ffront-office%2Fbookings');

    fixture.componentInstance.view(bookingResponse.items[0]);
    await fixture.whenStable();
    expect(router.url).toContain('/admin/front-office/bookings/booking-1/view');
    expect(router.url).toContain('returnPath=%2Fadmin%2Ffront-office%2Fbookings');
    expect(router.url).toContain('search=BK-1001');
    expect(router.url).toContain('pageNumber=2');
    expect(router.url).toContain('pageSize=50');
    expect(router.url).toContain('listIds=booking-1');

    fixture.componentInstance.cancel(bookingResponse.items[0]);
    await fixture.whenStable();
    expect(router.url).toContain('/admin/front-office/bookings/booking-1/cancel');
    expect(router.url).toContain('returnPath=%2Fadmin%2Ffront-office%2Fbookings');

    const beforeCheckInUrl = router.url;
    fixture.componentInstance.checkIn(bookingResponse.items[0]);
    await fixture.whenStable();
    fixture.detectChanges();
    expect(router.url).toBe(beforeCheckInUrl);
    expect(checkInApi.roomAssignmentOptions).toHaveBeenCalledWith('booking-1');
    expect(checkInApi.readiness).toHaveBeenCalledWith('booking-1');
    expect(fixture.componentInstance.checkInDrawerBooking?.bookingId).toBe('booking-1');
    expect(fixture.nativeElement.querySelector('app-booking-check-in-drawer')).not.toBeNull();

    fixture.componentInstance.openFullCheckInFromDrawer('booking-1');
    await fixture.whenStable();
    expect(router.url).toContain('/admin/front-office/bookings/booking-1/check-in');
    expect(router.url).toContain('returnPath=%2Fadmin%2Ffront-office%2Fbookings');

    const checkedInBooking = { ...bookingResponse.items[0], bookingStatus: 'CheckedIn' };
    const beforeCheckoutUrl = router.url;
    fixture.componentInstance.checkout(checkedInBooking);
    await fixture.whenStable();
    fixture.detectChanges();
    expect(router.url).toBe(beforeCheckoutUrl);
    expect(checkoutApi.readiness).toHaveBeenCalledWith('booking-1');
    expect(fixture.componentInstance.checkoutDrawerBooking?.bookingId).toBe('booking-1');
    expect(fixture.nativeElement.querySelector('app-booking-checkout-drawer')).not.toBeNull();

    const checkoutDrawer = fixture.debugElement.query(By.directive(BookingCheckoutDrawerComponent)).componentInstance as BookingCheckoutDrawerComponent;
    checkoutDrawer.collectBalance.emit('booking-1');
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.componentInstance.collectPaymentReturnContext).toBe('checkout');
    expect(fixture.componentInstance.selectedPaymentSummary?.bookingId).toBe('booking-1');
    expect(fixture.nativeElement.querySelector('.common-drawer--top-layer')).not.toBeNull();
    expect(fixture.nativeElement.textContent).toContain('Back to Checkout');
    fixture.componentInstance.closeCollectPayment();
    fixture.detectChanges();

    checkoutDrawer.generatePreview();
    await fixture.whenStable();
    expect(checkoutApi.invoicePreview).toHaveBeenCalledWith('booking-1', expect.objectContaining({ billingName: 'Asha Mehta' }));
    checkoutDrawer.roomKeysReturned = true;
    checkoutDrawer.miniBarChecked = true;
    checkoutDrawer.balanceAllowed = true;
    checkoutDrawer.balanceAllowedReason = 'Manager approval';
    checkoutDrawer.confirmCheckout();
    await fixture.whenStable();
    expect(checkoutApi.confirmCheckout).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      bookingRowVersion: 'checkout-booking-rv2',
      folioRowVersion: 'checkout-folio-rv2',
      balanceAllowed: true,
      balanceAllowedReason: 'Manager approval',
    }));
    expect(fixture.componentInstance.checkoutDrawerBooking).toBeNull();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Booking BK-1001 checked out successfully.');

    fixture.componentInstance.checkout(checkedInBooking);
    await fixture.whenStable();
    fixture.componentInstance.openFullCheckoutFromDrawer('booking-1');
    await fixture.whenStable();
    expect(router.url).toContain('/admin/front-office/bookings/booking-1/checkout');
    expect(router.url).toContain('returnPath=%2Fadmin%2Ffront-office%2Fbookings');

    fixture.componentInstance.roomMove(checkedInBooking);
    await fixture.whenStable();
    fixture.detectChanges();
    expect(router.url).not.toContain('/admin/front-office/room-move');
    expect(fixture.componentInstance.roomMoveBookingId).toBe('booking-1');
    expect(roomMoveApi.roomMoveOptions).toHaveBeenCalledWith('booking-1', expect.objectContaining({ currentRoomAssignmentId: null }));
    expect(fixture.nativeElement.querySelector('app-room-move-drawer')).not.toBeNull();

    const beforePaymentUrl = router.url;
    fixture.componentInstance.openPaymentOption(bookingResponse.items[0]);
    await fixture.whenStable();
    fixture.detectChanges();
    expect(router.url).toBe(beforePaymentUrl);
    expect(paymentApi.summary).toHaveBeenCalledWith('booking-1');
    expect(fixture.componentInstance.defaultPaymentAmount).toBe(6000);
    expect(fixture.componentInstance.selectedPaymentSummary?.bookingId).toBe('booking-1');
    expect(fixture.nativeElement.querySelector('app-collect-payment-dialog')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('.common-drawer--expanded')).not.toBeNull();

    fixture.componentInstance.paymentCollected({
      paymentId: 'payment-1',
      receiptNumber: 'RCPT-1',
      bookingNumber: 'BK-1001',
      paidAmount: 6000,
      balanceAmount: 0,
      refundDueAmount: 0,
      paymentStatus: 'Paid',
      rowVersion: 'rv2',
    });
    expect(fixture.componentInstance.selectedPaymentSummary).toBeNull();
    expect(paymentApi.receipt).toHaveBeenCalledWith('payment-1');
    expect(listCalls.at(-1)).toEqual({ hotelId: 'hotel-1', query: expect.objectContaining({ pageNumber: 2, pageSize: 50 }) });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.receipt-dialog')).not.toBeNull();
    expect(fixture.nativeElement.textContent).toContain('Payment collected successfully.');
    expect(fixture.nativeElement.textContent).toContain('RCPT-1');
    fixture.componentInstance.paymentReceipt = null;

    const beforeChargesUrl = router.url;
    fixture.componentInstance.openFolioCharges(bookingResponse.items[0]);
    await fixture.whenStable();
    fixture.detectChanges();
    expect(router.url).toBe(beforeChargesUrl);
    expect(fixture.componentInstance.chargesBookingId).toBe('booking-1');
    expect(folioApi.folio).toHaveBeenCalledWith('booking-1');
    expect(fixture.nativeElement.querySelector('app-charges-drawer')).not.toBeNull();
    expect(fixture.nativeElement.textContent).toContain('Room Charges');

    fixture.componentInstance.collectPaymentFromCharges('booking-1');
    await fixture.whenStable();
    expect(fixture.componentInstance.chargesBookingId).toBe('');
    expect(paymentApi.summary).toHaveBeenLastCalledWith('booking-1');
    expect(fixture.componentInstance.selectedPaymentSummary?.bookingId).toBe('booking-1');
    fixture.componentInstance.closeCollectPayment();

    fixture.componentInstance.chargesBookingId = 'booking-1';
    fixture.componentInstance.postChargeFromCharges('booking-1');
    expect(fixture.componentInstance.chargesBookingId).toBe('');
    expect(fixture.componentInstance.postChargeBookingId).toBe('booking-1');
    fixture.componentInstance.closePostChargeDrawer();

    fixture.componentInstance.chargesBookingId = 'booking-1';
    fixture.componentInstance.openFullFolioFromCharges('booking-1');
    await fixture.whenStable();
    expect(router.url).toContain('/admin/billing/folios/booking-1');
    expect(router.url).toContain('returnPath=%2Fadmin%2Ffront-office%2Fbookings');

    const beforePostChargeUrl = router.url;
    fixture.componentInstance.postCharge(bookingResponse.items[0]);
    await fixture.whenStable();
    fixture.detectChanges();
    expect(router.url).toBe(beforePostChargeUrl);
    expect(fixture.componentInstance.postChargeBookingId).toBe('booking-1');
    expect(folioApi.folio).toHaveBeenCalledWith('booking-1');
    expect(folioApi.chargeTypes).toHaveBeenCalledWith('hotel-1', { status: 'Active' });
    expect(fixture.nativeElement.querySelector('app-post-charge-drawer')).not.toBeNull();
    expect(fixture.nativeElement.textContent).toContain('Post Charge');

    fixture.componentInstance.markNoShow(bookingResponse.items[0]);
    await fixture.whenStable();
    expect(router.url).toBe('/admin/front-office/no-show-pending?bookingId=booking-1&date=2026-06-20&hotelId=hotel-1');

    const plannerButton = fixture.nativeElement.querySelector('button[aria-label="Open Planner"]') as HTMLButtonElement;
    plannerButton.click();
    expect(fixture.componentInstance.screenLoadingMessage).toBe('Please wait ... screen is loading');
    await fixture.whenStable();
    expect(router.url).toContain('/admin/front-office/bookings/planner?hotelId=hotel-1&date=');

    await router.navigate(['/admin/front-office/bookings/booking-1/view']);
    fixture.detectChanges();
    const beforeAuditUrl = router.url;
    const auditButton = fixture.nativeElement.querySelector('button[aria-label="Audit"]') as HTMLButtonElement;
    auditButton.click();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(router.url).toBe(beforeAuditUrl);
    expect(bookingApi.detail).toHaveBeenCalledWith('booking-1');
    expect(bookingApi.modificationHistory).toHaveBeenCalledWith('booking-1', 'hotel-1');
    expect(fixture.componentInstance.auditDrawerBooking?.bookingId).toBe('booking-1');
    expect(fixture.nativeElement.querySelector('app-booking-audit-drawer')).not.toBeNull();
    expect(fixture.nativeElement.textContent).toContain('Audit / History');
    expect(fixture.nativeElement.textContent).toContain('Confirmed');
    expect(fixture.nativeElement.textContent).toContain('Guest extended stay');

    const auditDrawer = fixture.debugElement.query(By.directive(BookingAuditDrawerComponent)).componentInstance as BookingAuditDrawerComponent;
    auditDrawer.openFullHistory.emit('booking-1');
    await fixture.whenStable();
    expect(router.url).toContain('/admin/front-office/bookings/booking-1/view');
    expect(router.url).toContain('tab=audit');

    const addButton = fixture.nativeElement.querySelector('.add-menu-trigger') as HTMLButtonElement;
    addButton.click();
    fixture.detectChanges();
    let addOptions = [...fixture.nativeElement.querySelectorAll('.add-menu-option')] as HTMLButtonElement[];
    expect(addOptions.map(option => option.textContent?.trim())).toEqual(['New Reservation', 'Walk-in Booking']);

    addOptions[0].click();
    await fixture.whenStable();
    expect(router.url).toBe('/admin/front-office-new-reservation?hotelId=hotel-1');
    expect(fixture.componentInstance.addMenuOpen).toBe(false);

    addButton.click();
    fixture.detectChanges();
    addOptions = [...fixture.nativeElement.querySelectorAll('.add-menu-option')] as HTMLButtonElement[];
    addOptions[1].click();
    await fixture.whenStable();
    expect(router.url).toBe('/admin/front-office/walk-in?hotelId=hotel-1');
    expect(fixture.componentInstance.addMenuOpen).toBe(false);

    fixture.componentInstance.goWalkIn();
    await fixture.whenStable();
    expect(router.url).toBe('/admin/front-office/walk-in?hotelId=hotel-1');
  });

  it('shows an error state when loading bookings fails', () => {
    bookingApi.list.mockReturnValueOnce(throwError(() => ({ error: { message: 'No booking service' } })));

    fixture.detectChanges();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('No booking service');
  });
});

function paymentSummary(): PaymentSummary {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'BK-1001',
    hotelId: 'hotel-1',
    hotelName: 'Atithi Test Hotel',
    guestName: 'Asha Mehta',
    mobileNumber: '9999999999',
    checkInDate: '2026-06-20',
    checkoutDate: '2026-06-22',
    bookingStatus: 'Confirmed',
    paymentStatus: 'PartiallyPaid',
    currencyCode: 'INR',
    grandTotalAmount: 10000,
    paidAmount: 4000,
    balanceAmount: 6000,
    refundDueAmount: 0,
    rowVersion: 'rv1',
  };
}

function bookingDetail(): BookingOperationsDetail {
  const booking = bookingResponse.items[0];
  return {
    booking: {
      ...booking,
      subtotalAmount: 10000,
      discountAmount: 0,
      taxAmount: booking.taxAmount ?? 0,
      currencyCode: 'INR',
      expectedArrivalTime: null,
      remarks: 'Late arrival',
      createdByName: 'Admin AtithiSuite',
      lastModifiedOnUtc: '2026-06-21T08:00:00Z',
      folioStatus: 'Open',
      invoiceStatus: 'Pending',
    },
    customer: null,
    primaryGuest: null,
    guests: [],
    roomLines: [],
    roomAssignments: [],
    dailyRates: [],
    payments: [],
    documents: [],
    statusHistory: [
      {
        id: 'history-1',
        oldStatus: 'Hold',
        newStatus: 'Confirmed',
        reason: 'Advance received',
        remarks: 'Confirmed from list',
        changedBy: 'Front Desk',
        changedOnUtc: '2026-06-19T10:30:00Z',
        sourceAction: 'Confirm',
      },
    ],
    permissions: {
      canEdit: true,
      canEditNotes: true,
      canModifyStay: true,
      canModifyRate: true,
      canModifyGuest: true,
      canEditGuestIdentity: true,
      canModifyCustomer: true,
      canCollectPayment: true,
      canCheckIn: true,
      canCheckout: false,
      canCancel: true,
      canMarkNoShow: true,
      canChangeRoom: false,
      canAssignRoom: true,
      canViewFolio: true,
      canViewInvoice: false,
      canAddNote: true,
      canViewHistory: true,
      canPrintVoucher: false,
      canSendConfirmation: false,
    },
    actions: [],
  };
}

function bookingAuthState(selectedHotelId = 'hotel-1') {
  return {
    selectedHotelId,
    selectedHotelName: selectedHotelId === 'hotel-2' ? 'Assigned Hotel' : 'Atithi Test Hotel',
    hotels: [
      { hotelId: 'hotel-1', hotelName: 'Wrong First Hotel', isPrimaryHotel: false, canAccessHotel: true },
      { hotelId: 'hotel-2', hotelName: 'Assigned Hotel', isPrimaryHotel: selectedHotelId === 'hotel-2', canAccessHotel: true },
    ],
  };
}

function checkInAssignmentOptions(): RoomAssignmentOptions {
  return {
    booking: {
      bookingId: 'booking-1',
      bookingNumber: 'BK-1001',
      hotelId: 'hotel-1',
      hotelName: 'Atithi Test Hotel',
      bookingStatus: 'Confirmed',
      paymentStatus: 'PartiallyPaid',
      checkInDate: '2026-06-20',
      checkoutDate: '2026-06-22',
      nights: 2,
      adults: 2,
      children: 0,
      totalRooms: 1,
      customerName: 'Asha Mehta',
      customerMobile: '9999999999',
      primaryGuestName: 'Asha Mehta',
      primaryGuestMobile: '9999999999',
      roomTypeNames: 'Deluxe',
      assignedRoomNumbers: '101',
      requiredRooms: 1,
      assignedRooms: 1,
      grandTotalAmount: 10000,
      paidAmount: 4000,
      balanceAmount: 6000,
      idProofStatus: 'Pending',
      roomAssignmentStatus: 'Assigned',
      canAssignRoom: true,
      canCheckIn: true,
      canCollectPayment: true,
      canPrintRegistrationCard: false,
      rowVersion: 'rv1',
    },
    roomLines: [
      {
        bookingRoomLineId: 'line-1',
        lineNumber: 1,
        roomTypeId: 'room-type-1',
        roomTypeName: 'Deluxe',
        ratePlanId: 'rate-plan-1',
        ratePlanName: 'Flexible',
        numberOfRooms: 1,
        assignedRooms: 1,
        assignments: [
          {
            assignmentId: 'assignment-1',
            roomId: 'room-101',
            roomNumber: '101',
            floorName: '1',
            buildingName: 'Main',
            assignmentStatus: 'Assigned',
            assignedOnUtc: '2026-06-19T09:00:00Z',
          },
        ],
      },
    ],
    rooms: [
      {
        roomId: 'room-101',
        roomTypeId: 'room-type-1',
        roomNumber: '101',
        roomTypeName: 'Deluxe',
        floorName: '1',
        buildingName: 'Main',
        bedTypeName: 'King Bed',
        viewTypeName: 'City',
        occupancyStatus: 'Vacant',
        housekeepingStatus: 'Clean',
        maintenanceStatus: 'None',
        operationalStatus: 'Operational',
        isAvailableForBooking: true,
        isEligible: true,
        blockedReason: null,
      },
    ],
  };
}

function checkoutReadiness(): CheckoutReadiness {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'BK-1001',
    canCheckout: true,
    bookingRowVersion: 'checkout-booking-rv1',
    folioRowVersion: 'checkout-folio-rv1',
    issues: [],
    warnings: [
      {
        code: 'BalanceDue',
        message: 'Balance is pending.',
        severity: 'Warning',
        canOverride: true,
      },
    ],
    checklist: [
      { code: 'Folio', label: 'Folio reviewed', status: 'Ready', message: 'Folio is open.' },
      { code: 'Invoice', label: 'Invoice preview', status: 'Pending', message: 'Generate invoice preview.' },
    ],
    summary: {
      folioId: 'folio-1',
      folioNumber: 'FOL-1001',
      folioStatus: 'Open',
      currencyCode: 'INR',
      roomCharges: 9800,
      extraCharges: 200,
      taxAmount: 0,
      discountAmount: 0,
      totalCharges: 10000,
      paidAmount: 4000,
      balanceAmount: 6000,
      bookingStatus: 'CheckedIn',
      paymentStatus: 'PartiallyPaid',
      roomNumbers: '101',
      roomTypeNames: 'Deluxe',
      checkInDate: '2026-06-20',
      checkoutDate: '2026-06-22',
      actualCheckInOnUtc: '2026-06-20T08:00:00Z',
    },
  };
}

function checkoutInvoicePreview(): InvoicePreview {
  return {
    invoiceId: null,
    invoiceNumber: null,
    invoiceType: 'TaxInvoice',
    billingTo: 'Guest',
    billingName: 'Asha Mehta',
    billingPhone: '9999999999',
    billingEmail: null,
    billingAddress: null,
    taxRegistrationNumber: null,
    placeOfSupply: null,
    invoiceDateUtc: '2026-06-22T10:00:00Z',
    currencyCode: 'INR',
    subTotalAmount: 10000,
    discountAmount: 0,
    taxableAmount: 10000,
    taxAmount: 0,
    roundOffAmount: 0,
    grandTotalAmount: 10000,
    paidAmount: 4000,
    balanceAmount: 6000,
    invoiceStatus: 'Preview',
    notes: null,
    footerText: 'Thank you for staying with us.',
    lines: [
      {
        id: 'line-1',
        lineType: 'RoomCharge',
        serviceDate: '2026-06-20',
        description: 'Room Charge',
        quantity: 2,
        unitAmount: 4900,
        grossAmount: 9800,
        discountAmount: 0,
        taxProfileId: null,
        taxPercentage: 0,
        taxAmount: 0,
        netAmount: 9800,
        displayOrder: 1,
      },
      {
        id: 'line-2',
        lineType: 'ExtraCharge',
        serviceDate: '2026-06-21',
        description: 'Laundry',
        quantity: 1,
        unitAmount: 200,
        grossAmount: 200,
        discountAmount: 0,
        taxProfileId: null,
        taxPercentage: 0,
        taxAmount: 0,
        netAmount: 200,
        displayOrder: 2,
      },
    ],
    taxBreakdowns: [],
  };
}

function paymentReceipt(): PaymentReceipt {
  return {
    paymentId: 'payment-1',
    receiptNumber: 'RCPT-1',
    receiptType: 'Payment',
    bookingNumber: 'BK-1001',
    guestName: 'Asha Mehta',
    hotelName: 'Atithi Test Hotel',
    amount: 6000,
    currencyCode: 'INR',
    paymentType: 'BalancePayment',
    paymentDirection: 'In',
    paymentMode: 'Cash',
    paymentMethodName: 'Cash',
    paidOnUtc: '2026-06-21T10:00:00Z',
    isTaxInvoice: false,
  };
}

function guestFolio(): GuestFolioDetail {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'BK-1001',
    folioId: 'folio-1',
    folioNumber: 'FOL-1001',
    folioStatus: 'Open',
    hotelId: 'hotel-1',
    hotelName: 'Atithi Test Hotel',
    guestName: 'Asha Mehta',
    mobileNumber: '9999999999',
    roomNumber: '101',
    roomTypeName: 'Deluxe',
    checkInDate: '2026-06-20',
    checkoutDate: '2026-06-22',
    bookingStatus: 'Confirmed',
    paymentStatus: 'PartiallyPaid',
    currencyCode: 'INR',
    rowVersion: 'folio-rv1',
    summary: {
      roomCharges: 10000,
      extraCharges: 0,
      taxAmount: 0,
      discountAmount: 0,
      totalCharges: 10000,
      payments: 4000,
      balance: 6000,
    },
    roomCharges: [],
    charges: [],
    payments: [],
  };
}

function chargeType(): ChargeType {
  return {
    id: 10,
    chargeTypeCode: 'LAUNDRY',
    chargeTypeName: 'Laundry',
    chargeCategory: 'Laundry',
    defaultRate: 1200,
    isTaxable: false,
    allowManualRate: true,
    requiresQuantity: true,
    isRefundable: false,
    displayOrder: 1,
    status: 'Active',
  };
}

function roomMoveOptions(): RoomMoveOptions {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'BK-1001',
    hotelId: 'hotel-1',
    guestId: 'guest-1',
    guestName: 'Asha Mehta',
    bookingStatus: 'CheckedIn',
    checkInDate: '2026-06-20',
    checkoutDate: '2026-06-22',
    rowVersion: 'rv1',
    currentAssignment: {
      assignmentId: 'assignment-1',
      roomId: 'room-101',
      roomNumber: '101',
      roomTypeId: 'room-type-1',
      roomTypeName: 'Deluxe',
      floorName: '1',
      ratePlanId: null,
      ratePlanName: null,
      assignmentStatus: 'CheckedIn',
    },
    currentAssignments: [],
    allowedReasons: ['Guest request', 'Maintenance'],
    defaults: {
      moveDateTimeUtc: '2026-06-21T08:00:00Z',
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
      postingMode: 'Manual',
    },
    availableRooms: [
      {
        roomId: 'room-102',
        roomNumber: '102',
        roomTypeId: 'room-type-1',
        roomTypeName: 'Deluxe',
        floorName: '1',
        buildingName: 'Main',
        bedTypeName: 'King Bed',
        viewTypeName: 'City',
        occupancyStatus: 'Vacant',
        housekeepingStatus: 'Clean',
        maintenanceStatus: 'None',
        operationalStatus: 'Operational',
        isAvailableForBooking: true,
        isEligible: true,
        blockedReason: null,
      },
    ],
  };
}
