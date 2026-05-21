import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  BookingPlannerDaySummaryResponse,
  BookingPlannerMonthSummaryResponse,
  BookingPlannerQuery,
  BookingPlannerResponse,
} from '../models/booking-planner.model';

@Injectable({ providedIn: 'root' })
export class BookingPlannerService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1';

  planner(hotelId: string, query: BookingPlannerQuery) {
    return this.http.get<BookingPlannerResponse>(`${this.baseUrl}/hotels/${hotelId}/booking-planner`, {
      params: toPlannerParams(query),
    });
  }

  daySummary(hotelId: string, query: Partial<BookingPlannerQuery> & { date: string }) {
    return this.http.get<BookingPlannerDaySummaryResponse>(`${this.baseUrl}/hotels/${hotelId}/booking-summary/day`, {
      params: toPlannerParams(query).set('date', query.date),
    });
  }

  monthSummary(hotelId: string, query: Partial<BookingPlannerQuery> & { year: number; month: number }) {
    return this.http.get<BookingPlannerMonthSummaryResponse>(`${this.baseUrl}/hotels/${hotelId}/booking-summary/month`, {
      params: toPlannerParams(query).set('year', query.year).set('month', query.month),
    });
  }
}

function toPlannerParams(query: Partial<BookingPlannerQuery>) {
  let params = new HttpParams();

  if (query.fromDate) params = params.set('fromDate', query.fromDate);
  if (query.toDate) params = params.set('toDate', query.toDate);
  if (query.view) params = params.set('view', query.view);
  if (query.roomTypeId) params = params.set('roomTypeId', query.roomTypeId);
  if (query.floorId) params = params.set('floorId', query.floorId);
  if (query.bookingStatus) params = params.set('bookingStatus', query.bookingStatus);
  if (query.paymentStatus) params = params.set('paymentStatus', query.paymentStatus);
  if (query.bookingSourceId) params = params.set('bookingSourceId', query.bookingSourceId);
  if (query.search) params = params.set('search', query.search.trim());

  return params;
}
