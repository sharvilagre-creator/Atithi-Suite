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
    <div class="overflow-hidden border border-[#eadfd4] bg-white shadow-[0_18px_50px_rgba(32,22,16,.08)]">
      @if (draft().roomImageUrl || draft().hotelImageUrl) {
        <img [src]="draft().roomImageUrl || draft().hotelImageUrl" [alt]="draft().roomTypeName" class="h-52 w-full object-cover" />
      }
      <div class="space-y-4 p-5">
        <div>
          <p class="text-xs font-black uppercase text-[#ff8a2a]">Selected stay</p>
          <h3 class="mt-1 text-xl font-black text-[#1d1a17]">{{ draft().hotelName }}</h3>
          @if (draft().location) {
            <p class="mt-1 text-sm text-[#73685e]">{{ draft().location }}</p>
          }
        </div>
        <div class="grid gap-3 bg-[#fbf8f4] p-4 text-sm sm:grid-cols-2">
          <div>
            <span class="text-[#73685e]">{{ roomLines().length > 1 ? 'Rooms' : 'Room' }}</span>
            @if (roomLines().length > 1) {
              <div class="mt-1 grid gap-1">
                @for (line of roomLines(); track line.lineId) {
                  <div>
                    <p class="font-bold text-[#1d1a17]">{{ line.roomTypeName }} x {{ line.rooms }}</p>
                    @if (line.ratePlanName) {
                      <p class="mt-1 text-xs font-black uppercase text-[#ff8a2a]">Rate plan: {{ line.ratePlanName }}</p>
                    }
                  </div>
                }
              </div>
            } @else {
              <p class="font-bold text-[#1d1a17]">{{ roomLines()[0].roomTypeName }}</p>
              @if (roomLines()[0].ratePlanName) {
                <p class="mt-1 text-xs font-black uppercase text-[#ff8a2a]">Rate plan: {{ roomLines()[0].ratePlanName }}</p>
              }
            }
          </div>
          <div>
            <span class="text-[#73685e]">Guests</span>
            <p class="font-bold text-[#1d1a17]">{{ guestCount() }} {{ guestLabel() }}, {{ roomCount() }} {{ roomLabel() }}</p>
          </div>
          <div>
            <span class="text-[#73685e]">Check-in</span>
            <p class="font-bold text-[#1d1a17]">{{ draft().checkIn | date:'dd MMM yyyy' }}</p>
          </div>
          <div>
            <span class="text-[#73685e]">Check-out</span>
            <p class="font-bold text-[#1d1a17]">{{ draft().checkOut | date:'dd MMM yyyy' }}</p>
          </div>
        </div>
        <div class="grid gap-2 text-sm">
          <div class="flex justify-between">
            <span class="text-[#73685e]">Nights</span>
            <span class="font-semibold text-[#1d1a17]">{{ nights() }}</span>
          </div>
          <div class="flex justify-between">
            <span class="text-[#73685e]">Estimated total</span>
            <span class="font-black text-[#1d1a17]">{{ totalAmount() | inrCurrency }}</span>
          </div>
        </div>
      </div>
    </div>
  `,
})
export class BookingSummaryComponent {
  readonly draft = input.required<BookingDraft>();

  readonly nights = computed(() =>
    Math.max(1, differenceInDays(new Date(this.draft().checkOut), new Date(this.draft().checkIn)))
  );
  readonly guestCount = computed(() => Math.max(1, Number(this.draft().guestCount || 1)));
  readonly roomCount = computed(() => Math.max(1, Number(this.draft().rooms || 1)));
  readonly roomLines = computed(() => this.draft().roomLines?.length ? this.draft().roomLines! : [{
    lineId: this.draft().roomTypeId,
    roomTypeId: this.draft().roomTypeId,
    roomTypeName: this.draft().roomTypeName,
    ratePlanId: this.draft().ratePlanId,
    ratePlanName: this.draft().ratePlanName,
    rooms: this.roomCount(),
    adults: this.guestCount(),
    children: this.draft().children ?? 0,
    basePricePerNight: this.draft().basePricePerNight,
    baseRate: this.draft().baseRate,
    roomCharges: this.draft().roomCharges,
    tax: this.draft().tax,
    totalAmount: this.draft().totalAmount,
    roomImageUrl: this.draft().roomImageUrl,
  }]);
  readonly guestLabel = computed(() => this.guestCount() === 1 ? 'guest' : 'guests');
  readonly roomLabel = computed(() => this.roomCount() === 1 ? 'room' : 'rooms');
  readonly baseAmount = computed(() =>
    this.roomLines().reduce((sum, line) => sum + this.lineAmount(line), 0)
  );
  readonly gstRate = computed(() => this.draft().basePricePerNight < 7500 ? 0.12 : 0.18);
  readonly gstAmount = computed(() => this.baseAmount() * this.gstRate());
  readonly roomCharges = computed(() => this.draft().roomCharges ?? this.draft().baseRate ?? this.baseAmount());
  readonly taxAmount = computed(() => this.draft().tax ?? this.gstAmount());
  readonly quotedLineTotal = computed(() => {
    const lines = this.roomLines();
    return lines.length && lines.every(line => line.totalAmount !== undefined)
      ? lines.reduce((sum, line) => sum + Number(line.totalAmount || 0), 0)
      : null;
  });
  readonly totalAmount = computed(() =>
    this.quotedLineTotal()
      ?? (this.roomLines().length === 1 ? this.draft().totalAmount : undefined)
      ?? this.baseAmount() + this.gstAmount()
  );

  lineAmount(line: { roomCharges?: number; baseRate?: number; basePricePerNight: number; rooms: number }) {
    return line.roomCharges ?? line.baseRate ?? line.basePricePerNight * this.nights() * line.rooms;
  }
}
