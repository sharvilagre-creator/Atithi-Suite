import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import type { CustomerPaymentSession } from '../../core/models/customer-api.model';
import { CustomerBookingMockService } from '../../core/services/customer-booking-mock.service';
import type { CustomerBookingSummary } from '../../core/models/customer-booking.model';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { InrCurrencyPipe } from '../../shared/pipes/inr-currency.pipe';

@Component({
  selector: 'app-customer-booking-detail',
  standalone: true,
  imports: [DatePipe, RouterLink, InrCurrencyPipe],
  template: `
    <section class="bg-slate-50 py-8">
      <div class="mx-auto max-w-5xl px-4 sm:px-6 lg:px-8">
        <a routerLink="/bookings/my" class="text-sm font-bold text-teal-700 hover:text-teal-900">Back to my bookings</a>
        @if (loading()) {
          <div class="mt-6 h-96 animate-pulse rounded-3xl bg-slate-200"></div>
        } @else if (!booking()) {
          <div class="mt-6 rounded-2xl border border-dashed border-slate-300 bg-white p-12 text-center">
            <h1 class="text-3xl font-black text-slate-950">Booking not found</h1>
          </div>
        } @else {
          <div class="mt-6 grid gap-6 lg:grid-cols-[1fr_320px]">
            <article class="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
              <img [src]="booking()!.hotelImageUrl" [alt]="booking()!.hotelName" class="h-72 w-full object-cover" />
              <div class="p-6">
                <p class="text-sm font-bold uppercase tracking-wide text-teal-700">{{ booking()!.bookingReference }}</p>
                <h1 class="mt-1 text-3xl font-black text-slate-950">{{ booking()!.hotelName }}</h1>
                <p class="mt-1 text-sm font-semibold text-slate-500">{{ booking()!.location }}</p>

                <div class="mt-6 grid gap-4 rounded-2xl bg-slate-50 p-5 sm:grid-cols-2">
                  <div>
                    <p class="text-xs font-bold uppercase text-slate-500">Room</p>
                    <p class="mt-1 font-black text-slate-950">{{ booking()!.roomTypeName }}</p>
                  </div>
                  <div>
                    <p class="text-xs font-bold uppercase text-slate-500">Guest</p>
                    <p class="mt-1 font-black text-slate-950">{{ booking()!.guestName }}</p>
                  </div>
                  <div>
                    <p class="text-xs font-bold uppercase text-slate-500">Check-in</p>
                    <p class="mt-1 font-black text-slate-950">{{ booking()!.checkIn | date:'dd MMM yyyy' }}</p>
                  </div>
                  <div>
                    <p class="text-xs font-bold uppercase text-slate-500">Check-out</p>
                    <p class="mt-1 font-black text-slate-950">{{ booking()!.checkOut | date:'dd MMM yyyy' }}</p>
                  </div>
                </div>

                <div class="mt-6 rounded-2xl border border-slate-200 p-5">
                  <h2 class="text-lg font-black text-slate-950">Cancellation policy</h2>
                  <p class="mt-2 text-sm leading-6 text-slate-600">{{ booking()!.cancellationPolicy }}</p>
                </div>
              </div>
            </article>

            <aside class="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm lg:self-start">
              <h2 class="text-xl font-black text-slate-950">Payment summary</h2>
              <div class="mt-4 grid gap-3 text-sm">
                <div class="flex justify-between">
                  <span class="text-slate-500">Base amount</span>
                  <span class="font-bold text-slate-900">{{ booking()!.baseAmount | inrCurrency }}</span>
                </div>
                <div class="flex justify-between">
                  <span class="text-slate-500">Taxes</span>
                  <span class="font-bold text-slate-900">{{ booking()!.gstAmount | inrCurrency }}</span>
                </div>
                <div class="border-t border-slate-200 pt-3">
                  <div class="flex justify-between text-base font-black text-slate-950">
                    <span>Total</span>
                    <span>{{ booking()!.totalAmount | inrCurrency }}</span>
                  </div>
                </div>
              </div>
              <p class="mt-4 rounded-xl bg-slate-50 p-3 text-xs font-semibold text-slate-600">Paid by {{ booking()!.paymentMethod }}</p>
              @if (isHoldExpired()) {
                <div class="mt-5 rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm font-semibold text-rose-800">
                  This payment hold has expired. The room inventory was released, so please start a new booking.
                </div>
              } @else if (canRetryPayment()) {
                <div class="mt-5 rounded-xl border border-amber-200 bg-amber-50 p-4">
                  <p class="text-sm font-black text-amber-950">Payment is pending</p>
                  @if (booking()!.holdExpiresOnUtc) {
                    <p class="mt-1 text-xs font-semibold text-amber-800">
                      Hold expires {{ booking()!.holdExpiresOnUtc | date:'dd MMM yyyy, h:mm a' }}.
                    </p>
                  }
                  <button
                    type="button"
                    (click)="retryPayment()"
                    [disabled]="retrying()"
                    class="mt-4 w-full rounded-lg bg-teal-700 px-5 py-3 text-sm font-bold text-white transition hover:bg-teal-800 disabled:cursor-wait disabled:opacity-60"
                  >
                    @if (retrying()) { Creating secure session... } @else { Retry payment }
                  </button>
                  @if (retryMessage()) {
                    <p class="mt-3 text-xs font-semibold text-amber-800">{{ retryMessage() }}</p>
                  }
                  @if (retryError()) {
                    <p class="mt-3 text-xs font-semibold text-rose-700">{{ retryError() }}</p>
                  }
                </div>
              }
              @if (booking()!.status === 'Confirmed') {
                <button type="button" (click)="cancelBooking()" class="mt-5 w-full rounded-lg border border-rose-200 px-5 py-3 text-sm font-bold text-rose-700 transition hover:bg-rose-50">
                  Cancel booking
                </button>
              }
            </aside>
          </div>
        }
      </div>
    </section>
  `,
})
export class BookingDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly customerBooking = inject(CustomerBookingMockService);
  private readonly customerApi = inject(CustomerBookingApiService);

  readonly booking = signal<CustomerBookingSummary | null>(null);
  readonly loading = signal(true);
  readonly retrying = signal(false);
  readonly retryMessage = signal<string | null>(null);
  readonly retryError = signal<string | null>(null);

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('bookingId');
    if (!id) {
      this.loading.set(false);
      return;
    }
    this.customerBooking.getBooking(id).subscribe(booking => {
      this.booking.set(booking);
      this.loading.set(false);
    });
  }

  cancelBooking() {
    const booking = this.booking();
    if (!booking) return;
    this.customerBooking.cancelBooking(booking.bookingId).subscribe(updated => this.booking.set(updated));
  }

  canRetryPayment() {
    const booking = this.booking();
    if (!booking || this.isHoldExpired()) return false;

    const status = booking.status;
    const paymentStatus = booking.paymentStatus;
    const method = booking.paymentMethod?.toLowerCase() ?? '';
    return (
      method.includes('online') ||
      method.includes('gateway') ||
      status === 'Hold' ||
      status === 'PendingPayment' ||
      status === 'Failed' ||
      paymentStatus === 'Pending' ||
      paymentStatus === 'Failed' ||
      paymentStatus === 'Unpaid'
    );
  }

  isHoldExpired() {
    const booking = this.booking();
    if (!booking) return false;
    if (booking.status === 'Expired' || booking.paymentSessionStatus === 'Expired') return true;
    if (!booking.holdExpiresOnUtc) return false;
    return new Date(booking.holdExpiresOnUtc).getTime() <= Date.now();
  }

  retryPayment() {
    const booking = this.booking();
    if (!booking || !this.canRetryPayment()) return;

    this.retrying.set(true);
    this.retryError.set(null);
    this.retryMessage.set(null);
    this.customerApi.createPaymentSession(booking.bookingId, {
      paymentPurpose: 'BookingPayment',
      gatewayProviderCode: 'RAZORPAY',
      returnUrl: `${window.location.origin}/bookings/confirmation/${booking.bookingId}`,
      cancelUrl: `${window.location.origin}/bookings/${booking.bookingId}`,
      idempotencyKey: `retry-${booking.bookingId}-${Date.now()}`,
    }).subscribe({
      next: session => void this.handleRetrySession(booking, session),
      error: () => {
        this.retrying.set(false);
        this.retryError.set('We could not create a new payment session. Please try again before the hold expires.');
      },
    });
  }

  private async handleRetrySession(booking: CustomerBookingSummary, session: CustomerPaymentSession) {
    this.retryMessage.set('Secure checkout is opening. Confirmation still depends on gateway verification.');
    const opened = await this.openGatewayCheckout(booking, session);
    this.retrying.set(false);
    if (!opened) {
      await this.navigateToConfirmation(booking.bookingId, session, 'pending');
    }
  }

  private async openGatewayCheckout(booking: CustomerBookingSummary, session: CustomerPaymentSession) {
    const checkout = session.checkoutOptions;
    if (!checkout || !(await this.loadRazorpayScript()) || !window.Razorpay) {
      return false;
    }

    const widget = new window.Razorpay({
      key: checkout.key,
      amount: checkout.amountInSubUnits ?? session.amountInSubUnits,
      currency: checkout.currencyCode ?? session.currencyCode,
      name: checkout.name,
      description: checkout.description,
      order_id: checkout.orderId,
      prefill: checkout.prefill,
      handler: () => {
        void this.navigateToConfirmation(booking.bookingId, session, 'verifying');
      },
      modal: {
        ondismiss: () => {
          void this.navigateToConfirmation(booking.bookingId, session, 'pending');
        },
      },
    });
    widget.on?.('payment.failed', () => {
      void this.navigateToConfirmation(booking.bookingId, session, 'failed');
    });
    widget.open();
    return true;
  }

  private navigateToConfirmation(bookingId: string, session: CustomerPaymentSession, payment: string) {
    return this.router.navigate(['/bookings/confirmation', bookingId], {
      queryParams: {
        paymentSessionId: session.paymentSessionId,
        payment,
      },
    });
  }

  private loadRazorpayScript() {
    if (window.Razorpay) return Promise.resolve(true);

    const existing = document.querySelector<HTMLScriptElement>('script[data-razorpay-checkout="true"]');
    if (existing) {
      return new Promise<boolean>(resolve => {
        existing.addEventListener('load', () => resolve(true), { once: true });
        existing.addEventListener('error', () => resolve(false), { once: true });
      });
    }

    return new Promise<boolean>(resolve => {
      const script = document.createElement('script');
      script.src = 'https://checkout.razorpay.com/v1/checkout.js';
      script.async = true;
      script.dataset['razorpayCheckout'] = 'true';
      script.addEventListener('load', () => resolve(true), { once: true });
      script.addEventListener('error', () => resolve(false), { once: true });
      document.head.appendChild(script);
    });
  }
}
