import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of } from 'rxjs';
import type { BookingOperationsDetail } from '../../core/models/booking-operations.model';
import { BookingOperationsService } from '../../core/services/booking-operations.service';
import { TranslationService } from '../../core/services/translation.service';
import { BookingDetailPageComponent } from './booking-detail-page.component';

describe('BookingDetailPageComponent', () => {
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
});

async function setup(queryParams: Record<string, string> = {}) {
  TestBed.resetTestingModule();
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
      { provide: BookingOperationsService, useValue: bookingApi },
      { provide: Router, useValue: { navigate: vi.fn() } },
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

  return { fixture, bookingApi };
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
