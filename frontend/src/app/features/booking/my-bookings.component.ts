import { Component, inject, signal, OnInit } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { InrCurrencyPipe } from '../../shared/pipes/inr-currency.pipe';
import { BookingService } from '../../core/services/booking.service';
import type { BookingSummary } from '../../core/models/booking.model';

@Component({
  selector: 'app-my-bookings',
  standalone: true,
  imports: [DatePipe, RouterLink, InrCurrencyPipe],
  template: `
    <div class="max-w-4xl mx-auto px-4 py-8">
      <h1 class="text-2xl font-bold text-gray-800 mb-6">My Bookings</h1>

      @if (loading()) {
        <div class="space-y-4">
          @for (i of [1,2,3]; track i) {
            <div class="h-24 bg-gray-200 animate-pulse rounded-xl"></div>
          }
        </div>
      } @else {
        <div class="space-y-4">
          @for (booking of bookings(); track booking.bookingId) {
            <div class="bg-white border border-gray-200 rounded-xl p-5 flex items-center justify-between gap-4">
              <div class="flex-1">
                <h3 class="font-semibold text-gray-800">{{ booking.hotelName }}</h3>
                <p class="text-gray-500 text-sm">{{ booking.roomTypeName }}</p>
                <p class="text-gray-400 text-xs mt-1">
                  {{ booking.checkIn | date:'dd MMM' }} – {{ booking.checkOut | date:'dd MMM yyyy' }}
                  · {{ booking.totalNights }} night(s)
                </p>
              </div>
              <div class="text-right shrink-0">
                <span class="inline-block px-2 py-0.5 rounded-full text-xs font-medium mb-1"
                  [class]="statusClass(booking.status)">{{ booking.status }}</span>
                <p class="font-bold text-primary">{{ booking.totalAmount | inrCurrency }}</p>
                <p class="text-gray-400 text-xs">Ref: {{ booking.bookingReference }}</p>
              </div>
            </div>
          } @empty {
            <div class="text-center py-16">
              <p class="text-gray-500 text-lg">You have no bookings yet.</p>
              <a routerLink="/" class="text-primary hover:underline mt-2 inline-block">Find a Hotel</a>
            </div>
          }
        </div>
      }
    </div>
  `,
})
export class MyBookingsComponent implements OnInit {
  private readonly bookingService = inject(BookingService);
  readonly bookings = signal<BookingSummary[]>([]);
  readonly loading = signal(true);

  ngOnInit() {
    this.bookingService.getMyBookings().subscribe({
      next: res => { this.bookings.set(res.items); this.loading.set(false); },
      error: () => this.loading.set(false),
    });
  }

  statusClass(status: string) {
    const map: Record<string, string> = {
      Pending: 'bg-yellow-100 text-yellow-700',
      Confirmed: 'bg-green-100 text-green-700',
      Cancelled: 'bg-red-100 text-red-700',
      Refunded: 'bg-gray-100 text-gray-700',
    };
    return map[status] ?? 'bg-gray-100 text-gray-600';
  }
}
