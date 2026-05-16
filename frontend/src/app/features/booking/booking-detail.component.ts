import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CustomerBookingMockService } from '../../core/services/customer-booking-mock.service';
import type { CustomerBookingSummary } from '../../core/models/customer-booking.model';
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
  private readonly customerBooking = inject(CustomerBookingMockService);

  readonly booking = signal<CustomerBookingSummary | null>(null);
  readonly loading = signal(true);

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
}
