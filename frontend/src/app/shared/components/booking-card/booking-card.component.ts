import { DatePipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { InrCurrencyPipe } from '../../pipes/inr-currency.pipe';
import type { CustomerBookingSummary } from '../../../core/models/customer-booking.model';

@Component({
  selector: 'app-booking-card',
  standalone: true,
  imports: [DatePipe, RouterLink, InrCurrencyPipe],
  template: `
    <article class="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm transition hover:-translate-y-0.5 hover:shadow-lg">
      <div class="grid gap-4 md:grid-cols-[220px_1fr]">
        <img [src]="booking().hotelImageUrl" [alt]="booking().hotelName" class="h-52 w-full object-cover md:h-full" />
        <div class="grid gap-4 p-5">
          <div class="flex flex-wrap items-start justify-between gap-3">
            <div>
              <p class="text-xs font-bold uppercase tracking-wide text-teal-700">{{ booking().bookingReference }}</p>
              <h2 class="mt-1 text-xl font-bold text-slate-950">{{ booking().hotelName }}</h2>
              <p class="mt-1 text-sm text-slate-500">{{ booking().location }} - {{ booking().roomTypeName }}</p>
            </div>
            <span class="rounded-full px-3 py-1 text-xs font-bold" [class]="statusClass(booking().status)">
              {{ statusLabel(booking().status) }}
            </span>
          </div>

          <div class="grid gap-3 text-sm sm:grid-cols-3">
            <div>
              <p class="text-slate-500">Check-in</p>
              <p class="font-bold text-slate-900">{{ booking().checkIn | date:'dd MMM yyyy' }}</p>
            </div>
            <div>
              <p class="text-slate-500">Check-out</p>
              <p class="font-bold text-slate-900">{{ booking().checkOut | date:'dd MMM yyyy' }}</p>
            </div>
            <div>
              <p class="text-slate-500">Total paid</p>
              <p class="font-bold text-slate-900">{{ booking().totalAmount | inrCurrency }}</p>
            </div>
          </div>

          <div class="flex flex-wrap items-center justify-between gap-3 border-t border-slate-100 pt-4">
            <a [routerLink]="['/bookings', booking().bookingId]" class="rounded-lg border border-slate-200 px-4 py-2 text-sm font-bold text-slate-700 transition hover:border-teal-600 hover:text-teal-700">
              View details
            </a>
            @if (booking().status === 'Confirmed') {
              <button type="button" (click)="cancel.emit(booking().bookingId)" class="rounded-lg px-4 py-2 text-sm font-bold text-rose-700 transition hover:bg-rose-50">
                Cancel booking
              </button>
            }
          </div>
        </div>
      </div>
    </article>
  `,
})
export class BookingCardComponent {
  readonly booking = input.required<CustomerBookingSummary>();
  readonly cancel = output<string>();

  statusClass(status: string) {
    const map: Record<string, string> = {
      Pending: 'bg-amber-100 text-amber-800',
      PendingPayment: 'bg-amber-100 text-amber-800',
      Hold: 'bg-amber-100 text-amber-800',
      Failed: 'bg-rose-100 text-rose-800',
      Expired: 'bg-rose-100 text-rose-800',
      Confirmed: 'bg-emerald-100 text-emerald-800',
      Cancelled: 'bg-rose-100 text-rose-800',
      Refunded: 'bg-slate-100 text-slate-700',
    };
    return map[status] ?? 'bg-slate-100 text-slate-700';
  }

  statusLabel(status: string) {
    return status === 'PendingPayment' ? 'Pending payment' : status;
  }
}
