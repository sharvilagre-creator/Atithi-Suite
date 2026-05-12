import { Component, input, computed } from '@angular/core';
import { InrCurrencyPipe } from '../../pipes/inr-currency.pipe';
import { DatePipe } from '@angular/common';
import type { BookingDraft } from '../../../core/models/booking.model';
import { differenceInDays } from 'date-fns';

@Component({
  selector: 'app-booking-summary',
  standalone: true,
  imports: [InrCurrencyPipe, DatePipe],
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
          <span class="text-gray-500">Room Charges</span>
          <span>{{ roomCharges() | inrCurrency }}</span>
        </div>
        @if ((draft().extraAdultAmount ?? 0) > 0) {
          <div class="flex justify-between">
            <span class="text-gray-500">Extra Adult</span>
            <span>{{ draft().extraAdultAmount! | inrCurrency }}</span>
          </div>
        }
        @if ((draft().extraChildAmount ?? 0) > 0) {
          <div class="flex justify-between">
            <span class="text-gray-500">Extra Child</span>
            <span>{{ draft().extraChildAmount! | inrCurrency }}</span>
          </div>
        }
        @if ((draft().extraBedAmount ?? 0) > 0) {
          <div class="flex justify-between">
            <span class="text-gray-500">Extra Bed</span>
            <span>{{ draft().extraBedAmount! | inrCurrency }}</span>
          </div>
        }
        @if ((draft().discount ?? 0) > 0) {
          <div class="flex justify-between text-green-700">
            <span>Discount</span>
            <span>-{{ draft().discount! | inrCurrency }}</span>
          </div>
        }
        <div class="flex justify-between">
          <span class="text-gray-500">Tax</span>
          <span>{{ taxAmount() | inrCurrency }}</span>
        </div>
        <div class="flex justify-between font-bold text-base border-t border-gray-300 pt-2">
          <span>Total</span>
          <span class="text-primary">{{ totalAmount() | inrCurrency }}</span>
        </div>
        @if ((draft().advanceRequiredAmount ?? 0) > 0) {
          <div class="flex justify-between">
            <span class="text-gray-500">Advance Required</span>
            <span>{{ draft().advanceRequiredAmount! | inrCurrency }}</span>
          </div>
          <div class="flex justify-between">
            <span class="text-gray-500">Balance</span>
            <span>{{ draft().balanceAmount! | inrCurrency }}</span>
          </div>
        }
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
  readonly roomCharges = computed(() => this.draft().roomCharges ?? this.draft().baseRate ?? this.baseAmount());
  readonly taxAmount = computed(() => this.draft().tax ?? this.gstAmount());
  readonly totalAmount = computed(() => this.draft().totalAmount ?? this.baseAmount() + this.gstAmount());
}
