import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import type { BookingOperationsDetail } from '../../core/models/booking-operations.model';
import { BookingOperationsService } from '../../core/services/booking-operations.service';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { TranslationService } from '../../core/services/translation.service';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { BookingDetailPageComponent } from './booking-detail-page.component';

describe('BookingDetailPageComponent', () => {
  it('publishes booking detail tabs into the shell tab strip above a simple PMS ribbon', async () => {
    const { fixture, shellTabStrip } = await setup();

    expect(shellTabStrip.tabs().map(tab => tab.label)).toEqual([
      'Notes',
      'Customer',
      'Guests',
      'Stay & Rooms',
      'Price & Policy',
      'Payment Option',
      'Summary',
      'Folio / Charges',
      'Documents',
      'Status History',
      'Audit',
    ]);
    const ribbon = fixture.nativeElement.querySelector('.detail-ribbon') as HTMLElement;
    expect(ribbon).not.toBeNull();
    expect([...fixture.nativeElement.querySelectorAll('.detail-ribbon-title')].map((label: HTMLElement) => label.textContent?.trim())[0]).toBe('Booking');
    expect([...fixture.nativeElement.querySelectorAll('.detail-ribbon-label')].map((label: HTMLElement) => label.textContent?.trim())).toEqual(['Edit', 'Exit']);

    const collapseButton = ribbon.querySelector('.detail-ribbon-toggle') as HTMLButtonElement;
    expect(collapseButton.getAttribute('aria-expanded')).toBe('true');

    collapseButton.click();
    fixture.detectChanges();

    expect(ribbon.classList).toContain('detail-ribbon--collapsed');
    expect(collapseButton.getAttribute('aria-expanded')).toBe('false');
    expect(collapseButton.getAttribute('aria-label')).toBe('Expand ribbon');

    collapseButton.click();
    fixture.detectChanges();

    expect(ribbon.classList).not.toContain('detail-ribbon--collapsed');
    expect(collapseButton.getAttribute('aria-expanded')).toBe('true');
    expect(collapseButton.getAttribute('aria-label')).toBe('Collapse ribbon');
  });

  it('loads planner modification history in the audit trail tab', async () => {
    const { fixture, bookingApi } = await setup({ tab: 'audit' });
    const component = fixture.componentInstance;

    expect(bookingApi.modificationHistory).toHaveBeenCalledWith('booking-1', 'hotel-1');
    expect(component.modificationHistory).toHaveLength(1);
    expect(component.activeTab).toBe('audit');

    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Audit Trail');
    expect(text).toContain('Resize');
    expect(text).toContain('10 May 2026 to 12 May 2026 -> 10 May 2026 to 14 May 2026');
    expect(text).toContain('Guest extended stay');
    expect(text).toContain('Admin AtithiSuite');
  });

  it('opens the cancellation dialog when loaded through the cancel route', async () => {
    const { fixture } = await setup({}, '/admin/front-office/bookings/booking-1/cancel');

    expect(fixture.componentInstance.showCancelDialog).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('Cancel Booking');
  });

  it('shows a read-only notice and disables edit when opened without booking edit permission', async () => {
    const { fixture, router } = await setup(
      { readOnlyReason: 'missingEditPermission' },
      '/admin/front-office/bookings/booking-1/view',
      false
    );

    const text = fixture.nativeElement.textContent as string;
    const editButton = fixture.nativeElement.querySelector('button[aria-label="Edit"]') as HTMLButtonElement;

    expect(text).toContain('Opened read-only. You do not have edit permission.');
    expect(editButton.disabled).toBe(true);

    fixture.componentInstance.edit();
    expect(router.navigate).not.toHaveBeenCalledWith(['/admin/front-office/bookings', 'booking-1', 'edit'], expect.anything());
  });

  it('keeps detail tabs and list navigation in the route context', async () => {
    const { fixture, router, shellTabStrip } = await setup({
      returnPath: '/admin/front-office/bookings',
      hotelId: 'hotel-1',
      search: 'BK-1001',
      pageNumber: '2',
      pageSize: '50',
      listIds: 'booking-0,booking-1,booking-2',
    });

    const paymentsTab = shellTabStrip.tabs().find(item => item.label === 'Payment Option');
    paymentsTab?.select();
    fixture.detectChanges();

    expect(router.navigate).toHaveBeenCalledWith([], expect.objectContaining({
      queryParams: { tab: 'payments' },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    }));

    const customerTab = shellTabStrip.tabs().find(item => item.label === 'Customer');
    customerTab?.select();
    fixture.detectChanges();

    (fixture.nativeElement.querySelector('button[aria-label="Edit"]') as HTMLButtonElement).click();
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings', 'booking-1', 'edit'], expect.objectContaining({
      queryParams: expect.objectContaining({ tab: 'customer', highlightBookingId: 'booking-1' }),
    }));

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
});

async function setup(queryParams: Record<string, string> = {}, routerUrl = '/admin/front-office/bookings/booking-1/view', hasBookingEdit = true) {
  TestBed.resetTestingModule();
  const router = { navigate: vi.fn(), url: routerUrl };
  const auth = {
    hasAnyPermission: vi.fn((permissions: string | readonly string[]) => {
      const values = Array.isArray(permissions) ? permissions : [permissions];
      return values.some(permission => permission === 'booking.view' || (permission === 'booking.edit' && hasBookingEdit));
    }),
  };
  const bookingApi = {
    detail: vi.fn(() => of(detail())),
    modificationHistory: vi.fn(() => of([
      {
        id: 'history-1',
        hotelId: 'hotel-1',
        bookingId: 'booking-1',
        actionType: 'Resize',
        oldValueJson: '{"checkInDate":"2026-05-10","checkoutDate":"2026-05-12","grandTotalAmount":10640}',
        newValueJson: '{"checkInDate":"2026-05-10","checkoutDate":"2026-05-14","grandTotalAmount":21280,"paymentStatus":"PartiallyPaid"}',
        reason: 'Guest extended stay',
        modifiedBy: 'user-1',
        modifiedByName: 'Admin AtithiSuite',
        modifiedOnUtc: '2026-05-28T09:00:00Z',
      },
    ])),
  };

  await TestBed.configureTestingModule({
    imports: [BookingDetailPageComponent],
    providers: [
      { provide: AuthService, useValue: auth },
      { provide: BookingOperationsService, useValue: bookingApi },
      {
        provide: BookingPaymentService,
        useValue: {
          summary: vi.fn(),
          receipt: vi.fn(),
        },
      },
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

  const fixture = TestBed.createComponent(BookingDetailPageComponent);
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();

  const shellTabStrip = TestBed.inject(ShellTabStripService);

  return { fixture, bookingApi, router, shellTabStrip };
}

function detail(): BookingOperationsDetail {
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
    roomLines: [],
    roomAssignments: [],
    dailyRates: [],
    payments: [],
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
      canPrintVoucher: true,
      canSendConfirmation: true,
    },
  };
}
