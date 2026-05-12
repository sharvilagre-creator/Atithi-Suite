import { Component, inject, signal, computed } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { BookingSummaryComponent } from '../../shared/components/booking-summary/booking-summary.component';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { BookingService } from '../../core/services/booking.service';
import type { BookingSummary } from '../../core/models/booking.model';

@Component({
  selector: 'app-booking',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, BookingSummaryComponent],
  template: `
    <div class="max-w-2xl mx-auto px-4 py-8">
      @if (!draft()) {
        <div class="text-center py-16">
          <p class="text-gray-500">No booking in progress.</p>
          <a routerLink="/" class="text-primary hover:underline mt-2 inline-block">Search Hotels</a>
        </div>
      } @else if (confirmed()) {
        <div class="bg-green-50 border border-green-200 rounded-2xl p-8 text-center">
          <div class="text-green-500 text-5xl mb-4">✓</div>
          <h1 class="text-2xl font-bold text-gray-800 mb-2">Booking Confirmed!</h1>
          <p class="text-gray-700 font-medium mb-2">{{ confirmedHotelName() }}</p>
          <p class="text-gray-500 mb-4">Your booking reference:</p>
          <p class="text-2xl font-mono font-bold text-primary mb-6">{{ confirmed()!.bookingReference }}</p>
          <a routerLink="/bookings/my" class="px-6 py-2 bg-primary text-white rounded-lg hover:bg-primary-dark transition-colors">
            View My Bookings
          </a>
        </div>
      } @else {
        <header class="mb-6">
          <h1 class="text-2xl font-bold text-gray-800">Complete Your Booking</h1>
          <p class="mt-1 text-sm font-medium text-gray-600">{{ draft()!.hotelName }}</p>
        </header>

        <app-booking-summary [draft]="draft()!" class="mb-6 block" />

        <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-4">
          <div>
            <label class="block text-sm font-medium text-gray-700 mb-1">Number of Guests</label>
            <input formControlName="guestCount" type="number" min="1" max="20"
              class="w-full border border-gray-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-primary" />
          </div>

          @if (error()) {
            <div class="bg-red-50 border border-red-200 text-red-700 px-4 py-3 rounded">
              {{ error() }}
            </div>
          }

          <button type="submit" [disabled]="loading()"
            class="w-full bg-primary text-white py-3 rounded-lg hover:bg-primary-dark transition-colors disabled:opacity-60 font-medium">
            @if (loading()) { Processing… } @else { Confirm Booking }
          </button>
        </form>
      }
    </div>
  `,
})
export class BookingComponent {
  private readonly fb = inject(FormBuilder);
  private readonly bookingDraftService = inject(BookingDraftService);
  private readonly bookingService = inject(BookingService);
  private readonly router = inject(Router);

  readonly draft = this.bookingDraftService.draft;
  readonly confirmed = signal<BookingSummary | null>(null);
  readonly confirmedHotelName = signal('');
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    guestCount: [1, [Validators.required, Validators.min(1), Validators.max(20)]],
  });

  submit() {
    const d = this.draft();
    if (!d || this.form.invalid) return;
    this.loading.set(true);
    this.error.set(null);
    this.bookingService.create({
      hotelId: d.hotelId,
      roomTypeId: d.roomTypeId,
      ratePlanId: d.ratePlanId ?? null,
      checkInDate: d.checkIn,
      checkOutDate: d.checkOut,
      adults: this.form.value.guestCount ?? 1,
      children: d.children ?? 0,
      rooms: d.rooms ?? 1,
      extraBeds: d.extraBeds ?? 0,
      promoCode: d.promoCode ?? null,
      availabilityOptionId: d.availabilityOptionId ?? null,
      quoteId: d.quoteId ?? null,
    }).subscribe({
      next: res => {
        this.confirmed.set(res);
        this.confirmedHotelName.set(res.hotelName || d.hotelName);
        this.bookingDraftService.clear();
        this.loading.set(false);
      },
      error: err => {
        this.error.set(err?.error?.message ?? 'Booking failed. Please try again.');
        this.loading.set(false);
      },
    });
  }
}
