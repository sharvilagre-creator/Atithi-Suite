import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of } from 'rxjs';
import type { NoShowCandidate } from '../../core/models/booking-lifecycle.model';
import { BookingLifecycleService } from '../../core/services/booking-lifecycle.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import { NoShowPendingPageComponent } from './no-show-pending-page.component';

describe('NoShowPendingPageComponent', () => {
  it('opens the requested no-show booking from route query params', async () => {
    const candidate: NoShowCandidate = {
      bookingId: 'booking-1',
      bookingNumber: 'BK-1001',
      guestName: 'Asha Mehta',
      mobileNumber: '9999999999',
      checkInDate: '2026-06-20',
      checkoutDate: '2026-06-22',
      expectedArrivalTime: null,
      paymentStatus: 'Unpaid',
      bookingStatus: 'Confirmed',
      paidAmount: 0,
      balanceAmount: 10000,
      rowVersion: 'rv1',
    };
    const lifecycleApi = {
      noShowCandidates: vi.fn(() => of({ hotelId: 'hotel-1', selectedDate: '2026-06-20', items: [candidate] })),
      noShowQuote: vi.fn(),
      markNoShow: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [NoShowPendingPageComponent],
      providers: [
        { provide: BookingLifecycleService, useValue: lifecycleApi },
        { provide: RateInventoryService, useValue: { listHotels: vi.fn(() => of([{ id: 'hotel-1', name: 'Atithi Test Hotel' }])) } },
        { provide: Router, useValue: { navigate: vi.fn() } },
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              queryParamMap: convertToParamMap({
                bookingId: 'booking-1',
                date: '2026-06-20',
                hotelId: 'hotel-1',
              }),
            },
          },
        },
        {
          provide: TranslationService,
          useValue: {
            translate: (key: string) => key,
            translateOrDefault: (_key: string, fallback: string) => fallback,
          },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(NoShowPendingPageComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(lifecycleApi.noShowCandidates).toHaveBeenCalledWith('hotel-1', '2026-06-20');
    expect(fixture.componentInstance.selected?.bookingId).toBe('booking-1');
    expect(fixture.nativeElement.textContent).toContain('Mark as No-show');
  });
});
