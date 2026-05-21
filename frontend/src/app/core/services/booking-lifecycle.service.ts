import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  CancelBookingRequest,
  CancelBookingResponse,
  CancellationQuoteRequest,
  CancellationQuoteResponse,
  MarkNoShowRequest,
  MarkNoShowResponse,
  NoShowCandidatesResponse,
  NoShowQuoteRequest,
  NoShowQuoteResponse,
} from '../models/booking-lifecycle.model';

@Injectable({ providedIn: 'root' })
export class BookingLifecycleService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1';

  cancellationQuote(bookingId: string, request: CancellationQuoteRequest) {
    return this.http.post<CancellationQuoteResponse>(
      `${this.baseUrl}/bookings/${bookingId}/cancellation-quote`,
      normalizePayload(request)
    );
  }

  cancel(bookingId: string, request: CancelBookingRequest) {
    return this.http.post<CancelBookingResponse>(
      `${this.baseUrl}/bookings/${bookingId}/cancel`,
      normalizePayload(request)
    );
  }

  noShowCandidates(hotelId: string, date: string) {
    return this.http.get<NoShowCandidatesResponse>(
      `${this.baseUrl}/hotels/${hotelId}/bookings/no-show-candidates`,
      { params: new HttpParams().set('date', date) }
    );
  }

  noShowQuote(bookingId: string, request: NoShowQuoteRequest = {}) {
    return this.http.post<NoShowQuoteResponse>(
      `${this.baseUrl}/bookings/${bookingId}/no-show-quote`,
      normalizePayload(request)
    );
  }

  markNoShow(bookingId: string, request: MarkNoShowRequest) {
    return this.http.post<MarkNoShowResponse>(
      `${this.baseUrl}/bookings/${bookingId}/mark-no-show`,
      normalizePayload(request)
    );
  }
}

function normalizePayload<T extends object>(payload: T): T {
  return Object.entries(payload).reduce((result, [key, value]) => {
    result[key as keyof T] = typeof value === 'string' ? value.trim() as T[keyof T] : value as T[keyof T];
    return result;
  }, { ...payload });
}
