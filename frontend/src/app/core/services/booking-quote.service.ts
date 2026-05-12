import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import type { BookingQuoteRequest, BookingQuoteResponse } from '../models/booking-quote.model';

@Injectable({ providedIn: 'root' })
export class BookingQuoteService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/bookings';

  quote(request: BookingQuoteRequest) {
    return this.http.post<BookingQuoteResponse>(`${this.baseUrl}/quote`, normalizeRequest(request));
  }
}

function normalizeRequest(request: BookingQuoteRequest): BookingQuoteRequest {
  return {
    ...request,
    adults: Number(request.adults),
    children: Number(request.children ?? 0),
    rooms: Number(request.rooms),
    extraBeds: Number(request.extraBeds ?? 0),
    promoCode: request.promoCode?.trim() || null,
    availabilityOptionId: request.availabilityOptionId || null,
  };
}
