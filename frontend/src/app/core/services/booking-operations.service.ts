import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  BookingBasicEditRequest,
  BookingCustomerEditRequest,
  BookingGuestEditRequest,
  BookingModificationApplyResponse,
  BookingModificationQuoteRequest,
  BookingModificationQuoteResponse,
  BookingOperationsDetail,
  BookingOperationsListQuery,
  BookingOperationsPagedResponse,
} from '../models/booking-operations.model';
import type { BookingPlannerModificationHistoryItem } from '../models/booking-planner.model';

@Injectable({ providedIn: 'root' })
export class BookingOperationsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1';

  list(hotelId: string, query: Partial<BookingOperationsListQuery>) {
    return this.http.get<BookingOperationsPagedResponse>(`${this.baseUrl}/hotels/${hotelId}/bookings`, {
      params: toListParams(query),
    });
  }

  detail(bookingId: string) {
    return this.http.get<BookingOperationsDetail>(`${this.baseUrl}/bookings/${bookingId}`);
  }

  modificationHistory(bookingId: string, hotelId?: string | null) {
    return this.http.get<BookingPlannerModificationHistoryItem[]>(`${this.baseUrl}/bookings/${bookingId}/modification-history`, {
      params: hotelId ? new HttpParams().set('hotelId', hotelId) : undefined,
    });
  }

  updateBasic(bookingId: string, request: BookingBasicEditRequest) {
    return this.http.put<BookingOperationsDetail>(`${this.baseUrl}/bookings/${bookingId}/basic`, normalizePayload(request));
  }

  updateCustomer(bookingId: string, request: BookingCustomerEditRequest) {
    return this.http.put<BookingOperationsDetail>(`${this.baseUrl}/bookings/${bookingId}/customer`, normalizePayload(request));
  }

  updateGuests(bookingId: string, request: BookingGuestEditRequest) {
    return this.http.put<BookingOperationsDetail>(`${this.baseUrl}/bookings/${bookingId}/guests`, request);
  }

  modificationQuote(bookingId: string, request: BookingModificationQuoteRequest) {
    return this.http.post<BookingModificationQuoteResponse>(
      `${this.baseUrl}/bookings/${bookingId}/modification-quote`,
      normalizePayload(request)
    );
  }

  modificationApply(bookingId: string, request: BookingModificationQuoteRequest) {
    return this.http.post<BookingModificationApplyResponse>(
      `${this.baseUrl}/bookings/${bookingId}/modification-apply`,
      normalizePayload(request)
    );
  }
}

function toListParams(query: Partial<BookingOperationsListQuery>) {
  let params = new HttpParams()
    .set('dateType', query.dateType ?? 'CheckIn')
    .set('fromDate', query.fromDate ?? todayInput())
    .set('toDate', query.toDate ?? todayInput())
    .set('pageNumber', query.pageNumber ?? 1)
    .set('pageSize', query.pageSize ?? 25)
    .set('sortDirection', query.sortDirection ?? 'desc');

  if (query.bookingStatus) params = params.set('bookingStatus', query.bookingStatus);
  if (query.paymentStatus) params = params.set('paymentStatus', query.paymentStatus);
  if (query.bookingSourceId) params = params.set('bookingSourceId', query.bookingSourceId);
  if (query.bookingType) params = params.set('bookingType', query.bookingType.trim());
  if (query.roomTypeId) params = params.set('roomTypeId', query.roomTypeId);
  if (query.customerTypeId) params = params.set('customerTypeId', query.customerTypeId);
  if (query.search) params = params.set('search', query.search.trim());
  if (query.sortBy) params = params.set('sortBy', query.sortBy);
  return params;
}

function normalizePayload<T extends object>(payload: T): T {
  return Object.entries(payload).reduce((result, [key, value]) => {
    result[key as keyof T] = typeof value === 'string' ? value.trim() as T[keyof T] : value as T[keyof T];
    return result;
  }, { ...payload });
}

function todayInput() {
  return new Date().toISOString().slice(0, 10);
}
