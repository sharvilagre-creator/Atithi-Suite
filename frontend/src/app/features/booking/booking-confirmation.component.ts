import { DatePipe } from '@angular/common';
import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Subscription, catchError, of, switchMap, timer } from 'rxjs';
import type { BookingPaymentStatus } from '../../core/models/customer-api.model';
import type { Booking } from '../../core/models/customer-hotel.model';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import { InrCurrencyPipe } from '../../shared/pipes/inr-currency.pipe';

@Component({
  selector: 'app-booking-confirmation',
  standalone: true,
  imports: [DatePipe, RouterLink, InrCurrencyPipe],
  template: `
    <section class="bg-[#15110e] px-5 pb-16 pt-32 text-white sm:px-8 lg:px-10 lg:pt-40">
      <div class="mx-auto max-w-[1100px] text-center">
        <p class="text-sm font-black uppercase text-[#ff8a2a]">Booking confirmed</p>
        <h1 class="mt-3 text-4xl font-black uppercase leading-tight sm:text-6xl">Your stay is reserved</h1>
      </div>
    </section>

    <section class="bg-[#f7f3ee] px-5 py-16 sm:px-8 lg:px-10">
      <div class="mx-auto max-w-[980px]">
        @if (verificationPending()) {
          <div class="mb-6 border border-amber-200 bg-amber-50 px-5 py-4 text-sm font-bold text-amber-900">
            Payment is being verified by the gateway. We will confirm the booking after backend verification is complete.
          </div>
        }

        @if (loading()) {
          <div class="h-[520px] animate-pulse bg-[#efe7de]"></div>
        } @else if (!booking()) {
          <div class="border border-dashed border-[#d9cec2] bg-white p-12 text-center">
            <h2 class="text-3xl font-black uppercase text-[#1d1a17]">Booking not found</h2>
            <p class="mt-3 text-sm text-[#62574f]">The confirmation may have been cleared from this demo session.</p>
            <a routerLink="/" class="mt-6 inline-flex bg-[#ff8a2a] px-6 py-3 text-sm font-black uppercase text-black">Back to home</a>
          </div>
        } @else {
          <article class="overflow-hidden bg-white shadow-[0_24px_80px_rgba(32,22,16,.14)]">
            <div class="grid md:grid-cols-[320px_1fr]">
              <img [src]="booking()!.roomImageUrl" [alt]="booking()!.roomName" class="h-full min-h-80 w-full object-cover" />
              <div class="p-7 sm:p-9">
                <div [class]="statusBadgeClass()">
                  {{ statusLabel() }}
                </div>
                <p class="text-xs font-black uppercase text-[#ff8a2a]">Booking ID</p>
                <h2 class="mt-2 text-3xl font-black uppercase text-[#1d1a17]">{{ booking()!.bookingReference }}</h2>
                <p class="mt-2 text-sm font-bold text-[#73685e]">{{ booking()!.bookingId }}</p>

                <div class="mt-7 grid gap-4 bg-[#fbf8f4] p-5 sm:grid-cols-2">
                  <div>
                    <p class="text-xs font-bold uppercase text-[#73685e]">Hotel</p>
                    <p class="mt-1 font-black text-[#1d1a17]">{{ booking()!.hotelName }}</p>
                  </div>
                  <div>
                    <p class="text-xs font-bold uppercase text-[#73685e]">Room</p>
                    @if (booking()!.roomLines?.length && booking()!.roomLines!.length > 1) {
                      <div class="mt-1 grid gap-1">
                        @for (line of booking()!.roomLines!; track line.lineId) {
                          <div>
                            <p class="font-black text-[#1d1a17]">{{ line.roomTypeName }} x {{ line.rooms }}</p>
                            @if (line.ratePlanName) {
                              <p class="mt-1 text-xs font-black uppercase text-[#ff8a2a]">Rate plan: {{ line.ratePlanName }}</p>
                            }
                          </div>
                        }
                      </div>
                    } @else {
                      <p class="mt-1 font-black text-[#1d1a17]">{{ booking()!.roomName }}</p>
                      @if (booking()!.roomLines?.[0]?.ratePlanName) {
                        <p class="mt-1 text-xs font-black uppercase text-[#ff8a2a]">Rate plan: {{ booking()!.roomLines![0].ratePlanName }}</p>
                      }
                    }
                  </div>
                  <div>
                    <p class="text-xs font-bold uppercase text-[#73685e]">Check-in</p>
                    <p class="mt-1 font-black text-[#1d1a17]">{{ booking()!.checkIn | date:'dd MMM yyyy' }}</p>
                  </div>
                  <div>
                    <p class="text-xs font-bold uppercase text-[#73685e]">Check-out</p>
                    <p class="mt-1 font-black text-[#1d1a17]">{{ booking()!.checkOut | date:'dd MMM yyyy' }}</p>
                  </div>
                  <div>
                    <p class="text-xs font-bold uppercase text-[#73685e]">Guest</p>
                    <p class="mt-1 font-black text-[#1d1a17]">{{ booking()!.guest.firstName }} {{ booking()!.guest.lastName }}</p>
                  </div>
                  <div>
                    <p class="text-xs font-bold uppercase text-[#73685e]">Total</p>
                    <p class="mt-1 font-black text-[#1d1a17]">{{ booking()!.totalAmount | inrCurrency }}</p>
                  </div>
                </div>

                <div class="mt-7 grid gap-3 text-sm text-[#62574f]">
                  <p><strong>Email:</strong> {{ booking()!.guest.email }}</p>
                  <p><strong>Phone:</strong> {{ booking()!.guest.phone }}</p>
                  <p><strong>Payment:</strong> {{ booking()!.paymentMethod }}</p>
                  @if (paymentStatus()) {
                    <p><strong>Backend payment status:</strong> {{ paymentStatus() }}</p>
                  }
                </div>

                <div class="mt-8 grid gap-3 sm:grid-cols-2">
                  <button type="button" (click)="downloadInvoice()" class="border border-[#1d1a17] px-5 py-3 text-sm font-black uppercase text-[#1d1a17] hover:bg-[#1d1a17] hover:text-white">
                    Download invoice
                  </button>
                  <a routerLink="/" class="bg-[#ff8a2a] px-5 py-3 text-center text-sm font-black uppercase text-black hover:bg-[#ffa051]">
                    Back to home
                  </a>
                </div>
              </div>
            </div>
          </article>
        }
      </div>
    </section>
  `,
})
export class BookingConfirmationComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly hotelService = inject(LuxuryHotelService);
  private readonly customerApi = inject(CustomerBookingApiService);
  private polling?: Subscription;

  readonly booking = signal<Booking | null>(null);
  readonly loading = signal(true);
  readonly verificationPending = signal(false);
  readonly paymentStatus = signal<string | null>(null);

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('bookingId');
    if (!id) {
      this.loading.set(false);
      return;
    }

    this.hotelService.getBooking(id).subscribe(booking => {
      this.booking.set(booking);
      this.paymentStatus.set(booking?.paymentStatus ?? null);
      if (booking && this.shouldPollPayment(booking)) {
        this.startPaymentPolling(booking.bookingId);
      }
      this.loading.set(false);
    });
  }

  ngOnDestroy() {
    this.polling?.unsubscribe();
  }

  downloadInvoice() {
    window.print();
  }

  statusLabel() {
    const booking = this.booking();
    if (!booking) return 'Pending';
    if (booking.status === 'Confirmed') return 'Success';
    if (booking.status === 'Failed') return 'Payment failed';
    if (booking.status === 'Expired') return 'Hold expired';
    return 'Verifying payment';
  }

  statusBadgeClass() {
    const booking = this.booking();
    const tone = booking?.status === 'Confirmed'
      ? 'bg-[#f2fbf2] text-green-800'
      : booking?.status === 'Failed' || booking?.status === 'Expired'
        ? 'bg-red-50 text-red-800'
        : 'bg-amber-50 text-amber-900';
    return `mb-6 inline-flex px-4 py-2 text-sm font-black uppercase ${tone}`;
  }

  private shouldPollPayment(booking: Booking) {
    const queryPayment = this.route.snapshot.queryParamMap?.get('payment');
    return Boolean(
      this.route.snapshot.queryParamMap?.get('paymentSessionId') ||
      queryPayment === 'verifying' ||
      queryPayment === 'pending' ||
      booking.status === 'PendingPayment' ||
      booking.bookingStatus === 'PendingPayment' ||
      booking.paymentSession
    );
  }

  private startPaymentPolling(bookingId: string) {
    this.verificationPending.set(true);
    this.polling?.unsubscribe();
    this.polling = timer(0, 3000).pipe(
      switchMap(() => this.customerApi.getPaymentStatus(bookingId).pipe(catchError(() => of(null))))
    ).subscribe(status => {
      if (!status) return;
      this.applyPaymentStatus(status);
    });
  }

  private applyPaymentStatus(status: BookingPaymentStatus) {
    this.paymentStatus.set(status.paymentStatus);
    const booking = this.booking();
    if (booking) {
      this.booking.set({
        ...booking,
        status: status.bookingStatus === 'Confirmed'
          ? 'Confirmed'
          : status.bookingStatus === 'Failed'
            ? 'Failed'
            : status.bookingStatus === 'Expired'
              ? 'Expired'
              : 'PendingPayment',
        bookingStatus: status.bookingStatus,
        paymentStatus: status.paymentStatus,
        holdExpiresOnUtc: status.holdExpiresOnUtc ?? booking.holdExpiresOnUtc,
      });
    }

    if (['Confirmed', 'Failed', 'Expired', 'Cancelled'].includes(status.bookingStatus) || status.paymentStatus === 'Paid') {
      this.verificationPending.set(false);
      this.polling?.unsubscribe();
    }
  }
}
