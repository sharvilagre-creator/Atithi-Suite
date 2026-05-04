import { Component, inject, signal, OnInit } from '@angular/core';
import { DatePipe } from '@angular/common';
import { InrCurrencyPipe } from '../../shared/pipes/inr-currency.pipe';
import { OwnerService } from '../../core/services/owner.service';
import type { BookingSummary } from '../../core/models/booking.model';
import type { HotelSummary } from '../../core/models/hotel.model';

@Component({
  selector: 'app-owner-bookings',
  standalone: true,
  imports: [DatePipe, InrCurrencyPipe],
  template: `
    <div>
      <h1 class="text-2xl font-bold text-gray-800 mb-4">Hotel Bookings</h1>
      <div class="mb-4">
        <select (change)="onHotelChange($event)"
          class="border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary">
          <option value="">Select Hotel</option>
          @for (hotel of hotels(); track hotel.hotelId) {
            <option [value]="hotel.hotelId">{{ hotel.name }}</option>
          }
        </select>
      </div>
      @if (loading()) {
        <div class="space-y-3">
          @for (i of [1,2,3]; track i) {
            <div class="h-16 bg-gray-200 animate-pulse rounded-xl"></div>
          }
        </div>
      } @else {
        <div class="space-y-3">
          @for (booking of bookings(); track booking.bookingId) {
            <div class="bg-white rounded-xl p-4 shadow-sm flex items-center justify-between gap-4">
              <div class="flex-1">
                <p class="font-medium text-gray-800">{{ booking.bookingReference }}</p>
                <p class="text-gray-500 text-sm">{{ booking.roomTypeName }}</p>
                <p class="text-gray-400 text-xs">{{ booking.checkIn | date:'dd MMM' }} – {{ booking.checkOut | date:'dd MMM yyyy' }}</p>
              </div>
              <div class="text-right">
                <span class="inline-block px-2 py-0.5 rounded-full text-xs font-medium"
                  [class]="statusClass(booking.status)">{{ booking.status }}</span>
                <p class="text-primary font-bold mt-1">{{ booking.totalAmount | inrCurrency }}</p>
              </div>
            </div>
          } @empty {
            <p class="text-gray-500 text-center py-8">No bookings found.</p>
          }
        </div>
      }
    </div>
  `,
})
export class OwnerBookingsComponent implements OnInit {
  private readonly ownerService = inject(OwnerService);
  readonly hotels = signal<HotelSummary[]>([]);
  readonly bookings = signal<BookingSummary[]>([]);
  readonly loading = signal(false);

  ngOnInit() {
    this.ownerService.getMyHotels().subscribe({
      next: res => this.hotels.set(res.items),
    });
  }

  onHotelChange(event: Event) {
    const id = (event.target as HTMLSelectElement).value;
    if (!id) return;
    this.loading.set(true);
    this.ownerService.getHotelBookings(id).subscribe({
      next: res => { this.bookings.set(res.items); this.loading.set(false); },
      error: () => this.loading.set(false),
    });
  }

  statusClass(status: string) {
    const map: Record<string, string> = {
      Pending: 'bg-yellow-100 text-yellow-700',
      Confirmed: 'bg-green-100 text-green-700',
      Cancelled: 'bg-red-100 text-red-700',
    };
    return map[status] ?? 'bg-gray-100 text-gray-600';
  }
}
