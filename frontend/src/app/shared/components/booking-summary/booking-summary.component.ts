import { Component, input, computed } from '@angular/core';
import { InrCurrencyPipe } from '../../pipes/inr-currency.pipe';
import { DatePipe, DecimalPipe } from '@angular/common';
import type { BookingDraft } from '../../../core/models/booking.model';
import { differenceInDays } from 'date-fns';

@Component({
  selector: 'app-booking-summary',
  standalone: true,
  imports: [InrCurrencyPipe, DatePipe, DecimalPipe],
  template: `
    <div class="bg-gray-50 border border-gray-200 rounded-xl p-5 space-y-3">
      <h3 class="font-semibold text-gray-800 text-lg">Booking Summary</h3>
      <div class="space-y-2 text-sm">
        <div class="flex justify-between">
          <span class="text-gray-500">Hotel</span>
          <span class="font-medium">{{ draft().hotelName }}</span>
        </div>
        <div class="flex justify-between">
          <span class="text-gray-500">Room</span>
          <span class="font-medium">{{ draft().roomTypeName }}</span>
        </div>
        <div class="flex justify-between">
          <span class="text-gray-500">Check-in</span>
          <span class="font-medium">{{ draft().checkIn | date:'dd MMM yyyy' }}</span>
        </div>
        <div class="flex justify-between">
          <span class="text-gray-500">Check-out</span>
          <span class="font-medium">{{ draft().checkOut | date:'dd MMM yyyy' }}</span>
        </div>
        <div class="flex justify-between">
          <span class="text-gray-500">Nights</span>
          <span class="font-medium">{{ nights() }}</span>
        </div>
        <hr class="border-gray-200" />
        <div class="flex justify-between">
          <span class="text-gray-500">Base Amount</span>
          <span>{{ baseAmount() | inrCurrency }}</span>
        </div>
        <div class="flex justify-between">
          <span class="text-gray-500">GST ({{ gstRate() * 100 | number:'1.0-0' }}%)</span>
          <span>{{ gstAmount() | inrCurrency }}</span>
        </div>
        <div class="flex justify-between font-bold text-base border-t border-gray-300 pt-2">
          <span>Total</span>
          <span class="text-primary">{{ totalAmount() | inrCurrency }}</span>
        </div>
      </div>
    </div>
  `,
})
export class BookingSummaryComponent {
  readonly draft = input.required<BookingDraft>();

  readonly nights = computed(() =>
    differenceInDays(new Date(this.draft().checkOut), new Date(this.draft().checkIn))
  );
  readonly baseAmount = computed(() => this.draft().basePricePerNight * this.nights());
  readonly gstRate = computed(() => this.draft().basePricePerNight < 7500 ? 0.12 : 0.18);
  readonly gstAmount = computed(() => this.baseAmount() * this.gstRate());
  readonly totalAmount = computed(() => this.baseAmount() + this.gstAmount());
}
