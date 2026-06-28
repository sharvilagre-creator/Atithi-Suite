import { Component, computed, input } from '@angular/core';
import { InrCurrencyPipe } from '../../pipes/inr-currency.pipe';
import type { BookingDraft } from '../../../core/models/booking.model';

@Component({
  selector: 'app-price-breakdown',
  standalone: true,
  imports: [InrCurrencyPipe],
  template: `
    <section class="border border-[#eadfd4] bg-white p-5 shadow-[0_18px_50px_rgba(32,22,16,.08)]">
      <h3 class="text-lg font-black text-[#1d1a17]">Price breakdown</h3>
      <div class="mt-4 space-y-3 text-sm">
        @if (roomLines().length > 1) {
          @for (line of roomLines(); track line.lineId) {
            <div class="flex justify-between gap-4">
              <span class="text-[#73685e]">{{ line.roomTypeName }} - {{ line.basePricePerNight | inrCurrency }} x {{ nights() }} nights x {{ line.rooms }} {{ line.rooms === 1 ? 'room' : 'rooms' }}</span>
              <span class="font-semibold text-[#1d1a17]">{{ lineAmount(line) | inrCurrency }}</span>
            </div>
          }
        } @else {
          <div class="flex justify-between gap-4">
            <span class="text-[#73685e]">{{ draft().basePricePerNight | inrCurrency }} x {{ nights() }} nights x {{ rooms() }} {{ roomLabel() }}</span>
            <span class="font-semibold text-[#1d1a17]">{{ baseAmount() | inrCurrency }}</span>
          </div>
        }
        @if (discount() > 0) {
          <div class="flex justify-between gap-4 text-emerald-700">
            <span>Coupon discount</span>
            <span class="font-semibold">-{{ discount() | inrCurrency }}</span>
          </div>
        }
        <div class="flex justify-between gap-4">
          <span class="text-[#73685e]">Taxes and hotel fees</span>
          <span class="font-semibold text-[#1d1a17]">{{ taxAmount() | inrCurrency }}</span>
        </div>
        <div class="flex justify-between gap-4">
          <span class="text-[#73685e]">Service fee</span>
          <span class="font-semibold text-[#1d1a17]">{{ serviceFee() | inrCurrency }}</span>
        </div>
        <div class="border-t border-[#eadfd4] pt-3">
          <div class="flex justify-between gap-4 text-base font-black text-[#1d1a17]">
            <span>Total</span>
            <span>{{ totalAmount() | inrCurrency }}</span>
          </div>
          <p class="mt-2 text-xs font-bold text-[#73685e]">Includes instant booking confirmation and GST-style tax estimate.</p>
        </div>
      </div>
    </section>
  `,
})
export class PriceBreakdownComponent {
  readonly draft = input.required<BookingDraft>();
  readonly couponCode = input('');

  readonly nights = computed(() => nightsBetween(this.draft().checkIn, this.draft().checkOut));
  readonly rooms = computed(() => Math.max(1, Number(this.draft().rooms || 1)));
  readonly roomLines = computed(() => this.draft().roomLines?.length ? this.draft().roomLines! : [{
    lineId: this.draft().roomTypeId,
    roomTypeId: this.draft().roomTypeId,
    roomTypeName: this.draft().roomTypeName,
    rooms: this.rooms(),
    adults: this.draft().guestCount,
    children: this.draft().children ?? 0,
    basePricePerNight: this.draft().basePricePerNight,
    roomCharges: this.draft().roomCharges,
    baseRate: this.draft().baseRate,
  }]);
  readonly roomLabel = computed(() => this.rooms() === 1 ? 'room' : 'rooms');
  readonly baseAmount = computed(() =>
    this.draft().baseRate ?? this.roomLines().reduce((sum, line) => sum + this.lineAmount(line), 0)
  );
  readonly discount = computed(() => couponDiscount(this.couponCode(), this.baseAmount()));
  readonly taxRate = computed(() => this.draft().basePricePerNight < 7500 ? 0.12 : 0.18);
  readonly taxableAmount = computed(() => Math.max(0, this.baseAmount() - this.discount()));
  readonly taxAmount = computed(() => Math.round(this.taxableAmount() * this.taxRate()));
  readonly serviceFee = computed(() => 900);
  readonly totalAmount = computed(() => this.taxableAmount() + this.taxAmount() + this.serviceFee());

  lineAmount(line: { roomCharges?: number; baseRate?: number; basePricePerNight: number; rooms: number }) {
    return line.roomCharges ?? line.baseRate ?? line.basePricePerNight * this.nights() * line.rooms;
  }
}

function couponDiscount(code: string, baseAmount: number) {
  const normalized = code.trim().toUpperCase();
  if (normalized === 'SUNSET10' || normalized === 'ATITHI10') return Math.round(baseAmount * 0.1);
  if ((normalized === 'WEDDING15' || normalized === 'STAYMORE') && baseAmount >= 30000) return Math.round(baseAmount * 0.15);
  return 0;
}

function nightsBetween(checkIn: string, checkOut: string) {
  const start = new Date(`${checkIn}T00:00:00`).getTime();
  const end = new Date(`${checkOut}T00:00:00`).getTime();
  return Math.max(1, Math.round((end - start) / 86_400_000));
}
