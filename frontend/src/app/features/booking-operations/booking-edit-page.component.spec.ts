import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of } from 'rxjs';
import type { BookingOperationsDetail } from '../../core/models/booking-operations.model';
import { BookingOperationsService } from '../../core/services/booking-operations.service';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { GuestCustomerService } from '../../core/services/guest-customer.service';
import { TranslationService } from '../../core/services/translation.service';
import { WalkInBookingService } from '../../core/services/walk-in-booking.service';
import { HeaderOperationNotificationService } from '../../shared/components/header-operation-notification.service';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { BookingEditPageComponent } from './booking-edit-page.component';

describe('BookingEditPageComponent', () => {
  it('publishes edit sections into the shell tab strip above a PMS edit ribbon', async () => {
    const { fixture, router, shellTabStrip } = await setup({ tab: 'payments' });

    expect(fixture.componentInstance.activeTab).toBe('payment');
    expect(shellTabStrip.tabs().map(tab => tab.label)).toEqual([
      'Notes',
      'Customer',
      'Guests',
      'Stay & Rooms',
      'Price & Policy',
      'Payment Option',
    ]);
    const ribbon = fixture.nativeElement.querySelector('.edit-ribbon') as HTMLElement;
    expect(ribbon).not.toBeNull();
    expect(fixture.nativeElement.querySelector('.tabs')).toBeNull();

    const labels = [...fixture.nativeElement.querySelectorAll('.edit-ribbon-label')].map((label: HTMLElement) => label.textContent?.trim());
    expect(labels).toEqual(['Save', 'Exit']);

    const collapseButton = ribbon.querySelector('.edit-ribbon-toggle') as HTMLButtonElement;
    expect(collapseButton.getAttribute('aria-expanded')).toBe('true');

    collapseButton.click();
    fixture.detectChanges();

    expect(ribbon.classList).toContain('edit-ribbon--collapsed');
    expect(collapseButton.getAttribute('aria-expanded')).toBe('false');
    expect(collapseButton.getAttribute('aria-label')).toBe('Expand ribbon');

    collapseButton.click();
    fixture.detectChanges();

    expect(ribbon.classList).not.toContain('edit-ribbon--collapsed');
    expect(collapseButton.getAttribute('aria-expanded')).toBe('true');
    expect(collapseButton.getAttribute('aria-label')).toBe('Collapse ribbon');

    shellTabStrip.tabs().find(tab => tab.label === 'Customer')?.select();
    fixture.detectChanges();

    expect(fixture.componentInstance.activeTab).toBe('customer');
    expect((fixture.nativeElement.querySelector('input[name="customerFirstName"]') as HTMLInputElement).disabled).toBe(false);
    expect(router.navigate).toHaveBeenCalledWith([], expect.objectContaining({
      queryParams: { tab: 'customer' },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    }));

    shellTabStrip.tabs().find(tab => tab.label === 'Guests')?.select();
    fixture.detectChanges();
    expect((fixture.nativeElement.querySelector('input[name="vehicleNumber"]') as HTMLInputElement).disabled).toBe(false);

    shellTabStrip.tabs().find(tab => tab.label === 'Notes')?.select();
    fixture.detectChanges();
    expect((fixture.nativeElement.querySelector('input[name="sourceReferenceNumber"]') as HTMLInputElement).disabled).toBe(false);
  });

  it('preserves list context when returning to view or list', async () => {
    const { fixture, router } = await setup({
      returnPath: '/admin/front-office/bookings',
      hotelId: 'hotel-1',
      search: 'BK-1001',
      pageNumber: '2',
      pageSize: '50',
      listIds: 'booking-0,booking-1,booking-2',
      tab: 'payment',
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
    const { fixture, bookingApi } = await setup();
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
});

async function setup(queryParams: Record<string, string> = {}) {
  TestBed.resetTestingModule();
  const router = { navigate: vi.fn(), url: '/admin/front-office/bookings/booking-1/edit' };
  const bookingApi = {
    detail: vi.fn(() => of(detail())),
    updateBasic: vi.fn(() => of(detail())),
    updateCustomer: vi.fn(() => of(detail())),
    updateGuests: vi.fn(() => of(detail())),
  };

  await TestBed.configureTestingModule({
    imports: [BookingEditPageComponent],
    providers: [
      { provide: BookingOperationsService, useValue: bookingApi },
      { provide: BookingPaymentService, useValue: { summary: vi.fn(), receipt: vi.fn() } },
      { provide: GuestCustomerService, useValue: { listDocumentTypes: vi.fn(() => of({ items: [] })) } },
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
  return { fixture, router, bookingApi, shellTabStrip };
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
