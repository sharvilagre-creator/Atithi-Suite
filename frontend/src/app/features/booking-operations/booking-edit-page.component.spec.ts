import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import type { BookingOperationsDetail } from '../../core/models/booking-operations.model';
import type { GuestFolioDetail } from '../../core/models/guest-folio.model';
import { BookingOperationsService } from '../../core/services/booking-operations.service';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { GuestCustomerService } from '../../core/services/guest-customer.service';
import { GuestFolioService } from '../../core/services/guest-folio.service';
import { TranslationService } from '../../core/services/translation.service';
import { WalkInBookingService } from '../../core/services/walk-in-booking.service';
import { HeaderOperationNotificationService } from '../../shared/components/header-operation-notification.service';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { BookingEditPageComponent } from './booking-edit-page.component';

describe('BookingEditPageComponent', () => {
  it('renders grouped local edit sections and a compact action bar', async () => {
    const { fixture, router, shellTabStrip, folioApi } = await setup(
      { tab: 'payments' },
      { bookingDetail: detail({ canViewFolio: true }) }
    );

    expect(fixture.componentInstance.activeTab).toBe('payments');
    expect(folioApi.folio).toHaveBeenCalledWith('booking-1');
    expect(shellTabStrip.tabs()).toEqual([]);
    expect([...fixture.nativeElement.querySelectorAll('.booking-section-tabs button')].map((tab: HTMLElement) => tab.textContent?.trim())).toEqual([
      'Summary',
      'Stay & Rooms',
      'Guest & Customer',
      'Charges & Payments',
      'Source & Communication',
      'Notes & History',
    ]);
    expect(fixture.nativeElement.querySelector('.edit-ribbon')).toBeNull();
    expect(fixture.nativeElement.querySelector('.tabs')).toBeNull();
    const actionBar = fixture.nativeElement.querySelector('[data-testid="booking-command-panel"]') as HTMLElement;
    expect(actionBar.textContent).toContain('Save');
    expect(actionBar.textContent).toContain('Exit');
    expect(actionBar.textContent).toContain('More Actions');
    expect(fixture.nativeElement.querySelector('.booking-section-tabs button.active')?.textContent).toContain('Charges & Payments');
    expect(fixture.nativeElement.textContent).toContain('Folio Line Items');
    expect(fixture.nativeElement.textContent).toContain('Room night 10-May');
    expect(fixture.nativeElement.textContent).toContain('Laundry');
    expect(fixture.nativeElement.textContent).toContain('RCPT-1001');

    const guestTab = [...fixture.nativeElement.querySelectorAll('.booking-section-tabs button')]
      .find((tab: HTMLElement) => tab.textContent?.trim() === 'Guest & Customer') as HTMLButtonElement;
    guestTab.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.activeTab).toBe('guestCustomer');
    expect((fixture.nativeElement.querySelector('input[name="customerFirstName"]') as HTMLInputElement).disabled).toBe(false);
    expect(router.navigate).toHaveBeenCalledWith([], expect.objectContaining({
      queryParams: { tab: 'guestCustomer' },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    }));

    expect((fixture.nativeElement.querySelector('input[name="vehicleNumber"]') as HTMLInputElement).disabled).toBe(false);

    const notesTab = [...fixture.nativeElement.querySelectorAll('.booking-section-tabs button')]
      .find((tab: HTMLElement) => tab.textContent?.trim() === 'Notes & History') as HTMLButtonElement;
    notesTab.click();
    fixture.detectChanges();
    expect((fixture.nativeElement.querySelector('input[name="sourceReferenceNumber"]') as HTMLInputElement).disabled).toBe(false);
  });

  it('does not fetch or render folio lines without folio permission and keeps booking payments visible', async () => {
    const { fixture, folioApi } = await setup(
      { tab: 'payments' },
      {
        hasFolioPermission: false,
        bookingDetail: detail({
          canViewFolio: true,
          payments: [
            {
              paymentId: 'detail-payment-1',
              receiptNumber: 'RCPT-DETAIL',
              paymentType: 'AdvancePayment',
              paymentMode: 'Card',
              paymentAmount: 2500,
              paymentStatus: 'Success',
              paidOnUtc: '2026-05-10T09:00:00Z',
            },
          ],
        }),
      }
    );

    expect(folioApi.folio).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).not.toContain('Folio Line Items');
    expect(fixture.nativeElement.textContent).toContain('RCPT-DETAIL');
    expect(fixture.nativeElement.textContent).toContain('Card');
  });

  it('preserves list context when returning to view or list', async () => {
    const { fixture, router } = await setup({
      returnPath: '/admin/front-office/bookings',
      hotelId: 'hotel-1',
      search: 'BK-1001',
      pageNumber: '2',
      pageSize: '50',
      listIds: 'booking-0,booking-1,booking-2',
      tab: 'payments',
    });

    (fixture.nativeElement.querySelector('button[aria-label="Exit"]') as HTMLButtonElement).click();
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings'], {
      queryParams: expect.objectContaining({
        hotelId: 'hotel-1',
        search: 'BK-1001',
        pageNumber: '2',
        pageSize: '50',
        highlightBookingId: 'booking-1',
      }),
    });
  });

  it('asks before canceling dirty edits', async () => {
    const { fixture, router } = await setup();
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(false);

    fixture.componentInstance.basic.remarks = 'Changed locally';
    (fixture.nativeElement.querySelector('button[aria-label="Exit"]') as HTMLButtonElement).click();

    expect(confirmSpy).toHaveBeenCalledWith('Discard unsaved booking edits?');
    expect(router.navigate).not.toHaveBeenCalledWith(['/admin/front-office/bookings'], expect.anything());

    confirmSpy.mockReturnValue(true);
    (fixture.nativeElement.querySelector('button[aria-label="Exit"]') as HTMLButtonElement).click();

    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings'], {
      queryParams: expect.objectContaining({ highlightBookingId: 'booking-1' }),
    });
  });

  it('publishes save confirmations to the shared header notification and auto-dismisses them', async () => {
    const { fixture, bookingApi } = await setup({ tab: 'notes' });
    const headerNotifications = TestBed.inject(HeaderOperationNotificationService);
    vi.useFakeTimers();

    try {
      (fixture.nativeElement.querySelector('button[aria-label="Save"]') as HTMLButtonElement).click();
      await fixture.whenStable();
      fixture.detectChanges();

      expect(bookingApi.updateBasic).toHaveBeenCalledWith('booking-1', expect.anything());
      expect(headerNotifications.notification()).toEqual(expect.objectContaining({
        message: 'Booking changes saved.',
        type: 'success',
      }));
      expect(fixture.nativeElement.querySelector('.alert.success')).toBeNull();

      vi.advanceTimersByTime(3500);
      expect(headerNotifications.notification()).toBeNull();
    } finally {
      headerNotifications.clear();
      vi.useRealTimers();
    }
  });

  it('renders server-driven command buttons and routes supported actions', async () => {
    const { fixture, router } = await setup();

    const panel = fixture.nativeElement.querySelector('[data-testid="booking-command-panel"]') as HTMLElement;
    expect(panel.textContent).toContain('Modify Stay');
    expect(panel.textContent).toContain('Collect Payment');
    expect(panel.textContent).toContain('Print Voucher');

    const printVoucher = panel.querySelector('button[data-action="printVoucher"]') as HTMLButtonElement;
    expect(printVoucher.disabled).toBe(true);
    expect(printVoucher.getAttribute('title')).toBe('Voucher printing is not enabled from Booking Edit yet.');

    (panel.querySelector('button[data-action="modifyStay"]') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(fixture.componentInstance.activeTab).toBe('stay');
    expect(router.navigate).toHaveBeenCalledWith([], expect.objectContaining({
      queryParams: { tab: 'stay' },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    }));

    (panel.querySelector('button[data-action="checkIn"]') as HTMLButtonElement).click();

    expect(router.navigate).toHaveBeenCalledWith(
      ['/admin', 'front-office', 'bookings', 'booking-1', 'check-in'],
      expect.objectContaining({
        queryParams: expect.objectContaining({ bookingId: 'booking-1', hotelId: 'hotel-1' }),
      }),
    );
  });

  it('previews and applies stay modification impact through the backend workflow', async () => {
    const { fixture, bookingApi } = await setup({ tab: 'stay' });

    fixture.componentInstance.stayModification.checkoutDate = '2026-05-13';
    fixture.componentInstance.stayModification.reason = 'Guest requested one extra night.';
    fixture.detectChanges();

    (fixture.nativeElement.querySelector('[data-testid="preview-modification"]') as HTMLButtonElement).click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(bookingApi.modificationQuote).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      bookingRowVersion: 'row-version',
      checkInDate: '2026-05-10',
      checkoutDate: '2026-05-13',
      roomTypeId: 'room-type-1',
      ratePlanId: 'rate-plan-1',
      numberOfRooms: 1,
      adults: 1,
      children: 0,
      reason: 'Guest requested one extra night.',
    }));
    const impact = fixture.nativeElement.querySelector('[data-testid="modification-impact"]') as HTMLElement;
    expect(impact.textContent).toContain('Impact Summary');
    expect(impact.textContent).toContain('₹15,000.00');
    expect(impact.textContent).toContain('checked again');

    (fixture.nativeElement.querySelector('[data-testid="apply-modification"]') as HTMLButtonElement).click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(bookingApi.modificationApply).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      bookingRowVersion: 'row-version',
      checkoutDate: '2026-05-13',
      reason: 'Guest requested one extra night.',
    }));
    expect(bookingApi.detail).toHaveBeenCalledTimes(2);
  });
});

async function setup(
  queryParams: Record<string, string> = {},
  options: { bookingDetail?: BookingOperationsDetail; hasFolioPermission?: boolean } = {}
) {
  TestBed.resetTestingModule();
  const router = { navigate: vi.fn(), url: '/admin/front-office/bookings/booking-1/edit' };
  const bookingDetail = options.bookingDetail ?? detail();
  const bookingApi = {
    detail: vi.fn(() => of(bookingDetail)),
    updateBasic: vi.fn(() => of(bookingDetail)),
    updateCustomer: vi.fn(() => of(bookingDetail)),
    updateGuests: vi.fn(() => of(bookingDetail)),
    modificationQuote: vi.fn(() => of({
      bookingId: 'booking-1',
      oldStay: { checkInDate: '2026-05-10', checkoutDate: '2026-05-12', totalNights: 2 },
      newStay: { checkInDate: '2026-05-10', checkoutDate: '2026-05-13', totalNights: 3 },
      oldRoomSummary: '1 Suite Room',
      newRoomSummary: '1 room(s)',
      oldTotalAmount: 10640,
      newTotalAmount: 15000,
      differenceAmount: 4360,
      taxDifferenceAmount: 0,
      balanceDifferenceAmount: 4360,
      refundDueAmount: 0,
      availabilityStatus: 'PreviewOnly',
      warnings: ['Availability and final price recalculation are checked again when the stay change is applied.'],
      expiresOnUtc: '2026-05-10T08:10:00Z',
    })),
    modificationApply: vi.fn(() => of({
      bookingId: 'booking-1',
      bookingNumber: 'BK000120',
      oldStay: { checkInDate: '2026-05-10', checkoutDate: '2026-05-12', totalNights: 2 },
      newStay: { checkInDate: '2026-05-10', checkoutDate: '2026-05-13', totalNights: 3 },
      oldRoomSummary: '1 Suite Room',
      newRoomSummary: '1 Suite Room',
      oldTotalAmount: 10640,
      newTotalAmount: 15000,
      differenceAmount: 4360,
      taxDifferenceAmount: 0,
      balanceDifferenceAmount: 4360,
      refundDueAmount: 0,
      paymentStatus: 'PartiallyPaid',
      availabilityStatus: 'Applied',
      bookingRowVersion: 'row-version-2',
      appliedOnUtc: '2026-05-10T08:11:00Z',
    })),
  };
  const folioApi = {
    folio: vi.fn(() => of(folio())),
  };

  await TestBed.configureTestingModule({
    imports: [BookingEditPageComponent],
    providers: [
      { provide: BookingOperationsService, useValue: bookingApi },
      { provide: AuthService, useValue: { hasPermission: vi.fn((permission: string) => permission === 'folio.view' ? options.hasFolioPermission !== false : true) } },
      { provide: BookingPaymentService, useValue: { summary: vi.fn(), receipt: vi.fn() } },
      { provide: GuestCustomerService, useValue: { listDocumentTypes: vi.fn(() => of({ items: [] })) } },
      { provide: GuestFolioService, useValue: folioApi },
      { provide: WalkInBookingService, useValue: { uploadIdProof: vi.fn() } },
      { provide: Router, useValue: router },
      {
        provide: ActivatedRoute,
        useValue: {
          snapshot: {
            paramMap: convertToParamMap({ bookingId: 'booking-1' }),
            queryParamMap: convertToParamMap(queryParams),
          },
        },
      },
      { provide: TranslationService, useValue: { translateOrDefault: (_key: string, fallback: string) => fallback } },
    ],
  }).compileComponents();

  const fixture = TestBed.createComponent(BookingEditPageComponent);
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();

  const shellTabStrip = TestBed.inject(ShellTabStripService);
  return { fixture, router, bookingApi, folioApi, shellTabStrip };
}

function detail(overrides: { canViewFolio?: boolean; payments?: BookingOperationsDetail['payments'] } = {}): BookingOperationsDetail {
  return {
    booking: {
      bookingId: 'booking-1',
      bookingNumber: 'BK000120',
      primaryGuestName: 'Sham Kanse',
      mobileNumber: '9028139490',
      email: null,
      hotelId: 'hotel-1',
      hotelName: 'Sunshine Grand Hotel',
      checkInDate: '2026-05-10',
      checkoutDate: '2026-05-12',
      totalNights: 2,
      roomSummary: '109',
      roomTypeSummary: 'Suite Room',
      rooms: 1,
      adults: 1,
      children: 0,
      infants: 0,
      grandTotalAmount: 10640,
      paidAmount: 4660,
      balanceAmount: 5980,
      refundDueAmount: 0,
      bookingSourceId: null,
      bookingSourceName: null,
      bookingType: 'WalkIn',
      bookingStatus: 'Confirmed',
      paymentStatus: 'PartiallyPaid',
      sourceReferenceNumber: null,
      specialRequest: null,
      createdOnUtc: '2026-05-10T08:00:00Z',
      rowVersion: 'row-version',
      subtotalAmount: 9000,
      discountAmount: 0,
      taxAmount: 1640,
      currencyCode: 'INR',
      expectedArrivalTime: null,
      remarks: null,
      createdByName: 'Admin AtithiSuite',
    },
    customer: null,
    primaryGuest: null,
    guests: [],
    roomLines: [
      {
        bookingRoomLineId: 'line-1',
        lineNumber: 1,
        roomTypeId: 'room-type-1',
        ratePlanId: 'rate-plan-1',
        roomTypeName: 'Suite Room',
        ratePlanName: 'Best Available Rate',
        numberOfRooms: 1,
        adults: 1,
        children: 0,
        extraBedRequired: false,
        extraBedCount: 0,
        roomPreference: null,
        lineTotalAmount: 10640,
        lineStatus: 'Active',
      },
    ],
    roomAssignments: [],
    dailyRates: [],
    payments: overrides.payments ?? [],
    documents: [],
    statusHistory: [],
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
      canViewFolio: overrides.canViewFolio ?? false,
      canViewInvoice: false,
      canAddNote: true,
      canViewHistory: true,
      canPrintVoucher: false,
      canSendConfirmation: false,
    },
    actions: [
      { key: 'editBooking', label: 'Edit Booking', visible: true, enabled: true, permissionCode: 'booking.edit', targetTab: 'notes' },
      { key: 'modifyStay', label: 'Modify Stay', visible: true, enabled: true, permissionCode: 'booking.modify-stay', targetTab: 'stay' },
      { key: 'assignRoom', label: 'Assign Room', visible: true, enabled: true, permissionCode: 'checkin.perform', targetRoute: 'front-office/room-assignment' },
      { key: 'collectPayment', label: 'Collect Payment', visible: true, enabled: true, permissionCode: 'payment.collect', targetRoute: 'front-office/bookings/{bookingId}/payment' },
      { key: 'checkIn', label: 'Check-in', visible: true, enabled: true, permissionCode: 'checkin.perform', targetRoute: 'front-office/bookings/{bookingId}/check-in' },
      { key: 'printVoucher', label: 'Print Voucher', visible: true, enabled: false, reason: 'Voucher printing is not enabled from Booking Edit yet.', permissionCode: 'booking.view', targetRoute: 'front-office/bookings/{bookingId}/view' },
      { key: 'viewHistory', label: 'View History', visible: true, enabled: true, permissionCode: 'booking.view', targetRoute: 'front-office/bookings/{bookingId}/view', targetTab: 'history' },
    ],
  };
}

function folio(): GuestFolioDetail {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'BK000120',
    folioId: 'folio-1',
    folioNumber: 'FOL-1001',
    folioStatus: 'Open',
    hotelId: 'hotel-1',
    hotelName: 'Sunshine Grand Hotel',
    guestName: 'Sham Kanse',
    mobileNumber: '9028139490',
    roomNumber: '109',
    roomTypeName: 'Suite Room',
    checkInDate: '2026-05-10',
    checkoutDate: '2026-05-12',
    bookingStatus: 'Confirmed',
    paymentStatus: 'PartiallyPaid',
    currencyCode: 'INR',
    rowVersion: 'folio-row-version',
    summary: {
      roomCharges: 9000,
      extraCharges: 1200,
      taxAmount: 1640,
      discountAmount: 0,
      totalCharges: 11840,
      payments: 4660,
      balance: 7180,
    },
    roomCharges: [
      {
        stayDate: '2026-05-10',
        description: 'Room night 10-May',
        roomRate: 4500,
        discountAmount: 0,
        taxAmount: 820,
        totalAmount: 5320,
      },
    ],
    charges: [
      {
        chargeId: 'charge-1',
        chargeDateUtc: '2026-05-10T08:30:00Z',
        serviceDate: '2026-05-10',
        chargeTypeId: 1,
        chargeTypeName: 'Laundry',
        description: 'Laundry service',
        quantity: 1,
        unitAmount: 1200,
        grossAmount: 1200,
        discountAmount: 0,
        taxPercentage: 0,
        taxAmount: 0,
        netAmount: 1200,
        chargeSource: 'Manual',
        chargeStatus: 'Posted',
        rowVersion: 'charge-row-version',
      },
    ],
    payments: [
      {
        paymentId: 'payment-1',
        receiptNumber: 'RCPT-1001',
        paymentType: 'AdvancePayment',
        paymentMethod: 'Cash',
        paymentDirection: 'In',
        amount: 4660,
        paymentStatus: 'Success',
        paidOnUtc: '2026-05-10T09:00:00Z',
      },
    ],
  };
}
