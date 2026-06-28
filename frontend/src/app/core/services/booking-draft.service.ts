import { Injectable, signal } from '@angular/core';
import type { BookingDraft, BookingDraftRoomLine } from '../models/booking.model';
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
    this.draft.set(normalizeDraft(draft));
  }

  addRoomLine(draft: BookingDraft) {
    const incoming = normalizeDraft(draft);
    const current = this.draft();
    if (!current || !sameStay(current, incoming)) {
      this.draft.set(incoming);
      return incoming;
    }

    const next = draftFromLines({
      ...current,
      hotelImageUrl: current.hotelImageUrl || incoming.hotelImageUrl,
      location: current.location || incoming.location,
      promoCode: incoming.promoCode || current.promoCode,
    }, mergeLines(roomLines(current), roomLines(incoming)));
    this.draft.set(next);
    return next;
  }

  removeRoomLine(lineId: string) {
    const current = this.draft();
    if (!current) return;
    const remaining = roomLines(current).filter(line => line.lineId !== lineId);
    if (remaining.length === 0) {
      this.clear();
      return;
    }

    this.draft.set(draftFromLines(current, remaining));
  }

  setFromAvailability(selection: AvailabilityBookingDraftPayload) {
    const nights = Math.max(1, daysBetween(selection.checkInDate, selection.checkoutDate));
    this.set({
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
      roomLines: quote.roomLines?.length
        ? roomLines(current).map((line, index) => {
            const quoteLine = quote.roomLines?.[index];
            return quoteLine
              ? {
                  ...line,
                  rooms: quoteLine.rooms,
                  adults: quoteLine.adults,
                  children: quoteLine.children,
                  extraBeds: quoteLine.extraBeds,
                  roomCharges: quoteLine.roomCharges,
                  baseRate: quoteLine.roomCharges,
                  tax: quoteLine.taxAmount,
                  discount: quoteLine.discountAmount,
                  totalAmount: quoteLine.lineTotalAmount,
                  currencyCode: quoteLine.currencyCode,
                  cancellationPolicySummary: quoteLine.cancellationPolicy?.summary,
                  noShowPolicySummary: quoteLine.noShowPolicy?.summary,
                }
              : line;
          })
        : current.roomLines,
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

function normalizeDraft(draft: BookingDraft): BookingDraft {
  return draftFromLines(draft, roomLines(draft));
}

function roomLines(draft: BookingDraft): BookingDraftRoomLine[] {
  if (draft.roomLines?.length) {
    return draft.roomLines.map((line, index) => normalizeLine(line, index));
  }

  const children = Math.max(0, Number(draft.children ?? 0));
  return [normalizeLine({
    lineId: lineKey(draft.roomTypeId, draft.ratePlanId),
    roomTypeId: draft.roomTypeId,
    roomTypeName: draft.roomTypeName,
    ratePlanId: draft.ratePlanId,
    ratePlanName: draft.ratePlanName,
    rooms: Math.max(1, Number(draft.rooms ?? 1)),
    adults: Math.max(1, Number(draft.guestCount || 1) - children),
    children,
    extraBeds: Math.max(0, Number(draft.extraBeds ?? 0)),
    basePricePerNight: draft.basePricePerNight,
    baseRate: draft.baseRate,
    roomCharges: draft.roomCharges,
    tax: draft.tax,
    discount: draft.discount,
    totalAmount: draft.totalAmount,
    currencyCode: draft.currencyCode,
    availabilityOptionId: draft.availabilityOptionId,
    quoteId: draft.quoteId,
    roomImageUrl: draft.roomImageUrl,
    cancellationPolicySummary: draft.cancellationPolicySummary,
    noShowPolicySummary: draft.noShowPolicySummary,
  }, 0)];
}

function normalizeLine(line: BookingDraftRoomLine, index: number): BookingDraftRoomLine {
  return {
    ...line,
    lineId: line.lineId || lineKey(line.roomTypeId, line.ratePlanId, index),
    rooms: Math.max(1, Number(line.rooms || 1)),
    adults: Math.max(1, Number(line.adults || 1)),
    children: Math.max(0, Number(line.children || 0)),
    extraBeds: Math.max(0, Number(line.extraBeds || 0)),
    basePricePerNight: Math.max(0, Number(line.basePricePerNight || 0)),
  };
}

function mergeLines(current: BookingDraftRoomLine[], incoming: BookingDraftRoomLine[]) {
  const lines = [...current];
  for (const line of incoming) {
    const index = lines.findIndex(existing => existing.roomTypeId === line.roomTypeId && (existing.ratePlanId || '') === (line.ratePlanId || ''));
    if (index < 0) {
      lines.push(line);
      continue;
    }

    lines[index] = mergeLine(lines[index], line);
  }

  return lines.map((line, index) => normalizeLine({ ...line, lineId: lineKey(line.roomTypeId, line.ratePlanId, index) }, index));
}

function mergeLine(left: BookingDraftRoomLine, right: BookingDraftRoomLine): BookingDraftRoomLine {
  return {
    ...left,
    rooms: left.rooms + right.rooms,
    adults: left.adults + right.adults,
    children: Number(left.children || 0) + Number(right.children || 0),
    extraBeds: Number(left.extraBeds || 0) + Number(right.extraBeds || 0),
    baseRate: sumOptional(left.baseRate, right.baseRate),
    roomCharges: sumOptional(left.roomCharges, right.roomCharges),
    tax: sumOptional(left.tax, right.tax),
    discount: sumOptional(left.discount, right.discount),
    totalAmount: sumOptional(left.totalAmount, right.totalAmount),
  };
}

function draftFromLines(base: BookingDraft, lines: BookingDraftRoomLine[]): BookingDraft {
  const normalized = lines.map((line, index) => normalizeLine(line, index));
  const first = normalized[0];
  const rooms = normalized.reduce((sum, line) => sum + line.rooms, 0);
  const children = normalized.reduce((sum, line) => sum + Number(line.children || 0), 0);
  const adults = normalized.reduce((sum, line) => sum + line.adults, 0);
  const label = normalized.length === 1 ? first.roomTypeName : `${first.roomTypeName} + ${normalized.length - 1} more`;

  return {
    ...base,
    roomTypeId: first.roomTypeId,
    roomTypeName: label,
    ratePlanId: first.ratePlanId,
    ratePlanName: first.ratePlanName,
    rooms,
    children,
    guestCount: adults + children,
    basePricePerNight: first.basePricePerNight,
    baseRate: sumLines(normalized, 'baseRate'),
    roomCharges: sumLines(normalized, 'roomCharges'),
    tax: sumLines(normalized, 'tax'),
    discount: sumLines(normalized, 'discount'),
    totalAmount: sumLines(normalized, 'totalAmount'),
    currencyCode: normalized.find(line => line.currencyCode)?.currencyCode ?? base.currencyCode,
    availabilityOptionId: normalized.length === 1 ? first.availabilityOptionId : undefined,
    quoteId: normalized.length === 1 ? first.quoteId : base.quoteId,
    roomImageUrl: first.roomImageUrl || base.roomImageUrl,
    cancellationPolicySummary: normalized.length === 1 ? first.cancellationPolicySummary : 'Cancellation policies vary by selected room.',
    noShowPolicySummary: normalized.length === 1 ? first.noShowPolicySummary : base.noShowPolicySummary,
    roomLines: normalized,
  };
}

function sameStay(left: BookingDraft, right: BookingDraft) {
  return left.hotelId === right.hotelId && left.checkIn === right.checkIn && left.checkOut === right.checkOut;
}

function lineKey(roomTypeId: string, ratePlanId?: string, index = 0) {
  return `${roomTypeId}:${ratePlanId || 'rate'}:${index}`;
}

function sumOptional(left?: number, right?: number) {
  return left === undefined && right === undefined ? undefined : Number(left || 0) + Number(right || 0);
}

function sumLines(lines: BookingDraftRoomLine[], key: keyof Pick<BookingDraftRoomLine, 'baseRate' | 'roomCharges' | 'tax' | 'discount' | 'totalAmount'>) {
  return lines.some(line => line[key] !== undefined)
    ? lines.reduce((sum, line) => sum + Number(line[key] || 0), 0)
    : undefined;
}
