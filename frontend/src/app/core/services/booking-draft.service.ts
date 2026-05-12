import { Injectable, signal } from '@angular/core';
import type { BookingDraft } from '../models/booking.model';
import type { AvailabilitySelectionPayload } from '../models/availability-search.model';
import type { BookingQuoteResponse } from '../models/booking-quote.model';

export interface AvailabilityBookingDraftPayload extends AvailabilitySelectionPayload {
  hotelName: string;
  roomTypeName: string;
  ratePlanName: string;
}

@Injectable({ providedIn: 'root' })
export class BookingDraftService {
  readonly draft = signal<BookingDraft | null>(null);

  set(draft: BookingDraft) {
    this.draft.set(draft);
  }

  setFromAvailability(selection: AvailabilityBookingDraftPayload) {
    const nights = Math.max(1, daysBetween(selection.checkInDate, selection.checkoutDate));
    this.draft.set({
      hotelId: selection.hotelId,
      hotelName: selection.hotelName,
      roomTypeId: selection.roomTypeId,
      roomTypeName: selection.roomTypeName,
      ratePlanId: selection.ratePlanId,
      ratePlanName: selection.ratePlanName,
      checkIn: selection.checkInDate,
      checkOut: selection.checkoutDate,
      guestCount: selection.adults + selection.children,
      basePricePerNight: selection.baseRate / nights,
      rooms: selection.rooms,
      children: selection.children,
      baseRate: selection.baseRate,
      tax: selection.tax,
      discount: selection.discount,
      totalAmount: selection.totalAmount,
      currencyCode: selection.currencyCode,
      promoCode: selection.promoCode,
      availabilityOptionId: selection.optionId,
    });
  }

  applyQuote(quote: BookingQuoteResponse) {
    const current = this.draft();
    if (!current) return;

    this.draft.set({
      ...current,
      quoteId: quote.quoteId,
      ratePlanId: quote.ratePlanId,
      rooms: quote.rooms,
      children: quote.children,
      extraBeds: quote.extraBeds,
      baseRate: quote.roomCharges,
      roomCharges: quote.roomCharges,
      tax: quote.taxAmount,
      discount: quote.discountAmount,
      totalAmount: quote.grandTotalAmount,
      currencyCode: quote.currencyCode,
      extraAdultAmount: quote.extraAdultAmount,
      extraChildAmount: quote.extraChildAmount,
      extraBedAmount: quote.extraBedAmount,
      advanceRequiredAmount: quote.advanceRequiredAmount,
      balanceAmount: quote.balanceAmount,
      cancellationPolicySummary: quote.cancellationPolicy?.summary,
      noShowPolicySummary: quote.noShowPolicy?.summary,
      promoCode: quote.promo?.applied ? quote.promo.code : current.promoCode,
    });
  }

  clear() {
    this.draft.set(null);
  }
}

function daysBetween(checkInDate: string, checkoutDate: string) {
  const checkIn = new Date(`${checkInDate}T00:00:00Z`).getTime();
  const checkout = new Date(`${checkoutDate}T00:00:00Z`).getTime();
  return Math.round((checkout - checkIn) / 86_400_000);
}
