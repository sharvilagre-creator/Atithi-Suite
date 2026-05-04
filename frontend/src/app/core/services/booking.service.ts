import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type { BookingSummary, BookingDetail, CreateBookingRequest } from '../models/booking.model';
import type { PagedResult } from '../models/api.model';

@Injectable({ providedIn: 'root' })
export class BookingService {
  private readonly http = inject(HttpClient);

  create(request: CreateBookingRequest) {
    return this.http.post<BookingSummary>('/api/bookings', request);
  }

  getMyBookings(page = 1, pageSize = 10, status?: string) {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (status) params = params.set('status', status);
    return this.http.get<PagedResult<BookingSummary>>('/api/bookings/my', { params });
  }

  getById(id: string) {
    return this.http.get<BookingDetail>(`/api/bookings/${id}`);
  }

  cancel(id: string) {
    return this.http.patch<BookingDetail>(`/api/bookings/${id}/cancel`, {});
  }
}
