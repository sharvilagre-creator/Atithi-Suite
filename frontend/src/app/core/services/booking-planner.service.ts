import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  BookingPlannerDaySummaryResponse,
  BookingPlannerMovePreviewRequest,
  BookingPlannerMovePreviewResponse,
  BookingPlannerMoveRequest,
  BookingPlannerMoveResponse,
  BookingPlannerModificationHistoryItem,
  BookingPlannerMonthSummaryResponse,
  BookingPlannerQuery,
  BookingPlannerQuickViewResponse,
  BookingPlannerResizePreviewRequest,
  BookingPlannerResizePreviewResponse,
  BookingPlannerResizeRequest,
  BookingPlannerResizeResponse,
  BookingPlannerResponse,
  BookingPlannerRoomMergePreviewRequest,
  BookingPlannerRoomMergePreviewResponse,
  BookingPlannerRoomMergeRequest,
  BookingPlannerRoomMergeResponse,
  BookingPlannerRoomSplitPreviewRequest,
  BookingPlannerRoomSplitPreviewResponse,
  BookingPlannerRoomSplitRequest,
  BookingPlannerRoomSplitResponse,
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

  movePreview(request: BookingPlannerMovePreviewRequest) {
    return this.http.post<BookingPlannerMovePreviewResponse>(`${this.baseUrl}/booking-planner/move-preview`, request);
  }

  move(request: BookingPlannerMoveRequest) {
    return this.http.post<BookingPlannerMoveResponse>(`${this.baseUrl}/booking-planner/move`, request);
  }

  resizePreview(request: BookingPlannerResizePreviewRequest) {
    return this.http.post<BookingPlannerResizePreviewResponse>(`${this.baseUrl}/booking-planner/resize-preview`, request);
  }

  resize(request: BookingPlannerResizeRequest) {
    return this.http.post<BookingPlannerResizeResponse>(`${this.baseUrl}/booking-planner/resize`, request);
  }

  quickView(bookingId: string, hotelId?: string | null) {
    return this.http.get<BookingPlannerQuickViewResponse>(`${this.baseUrl}/bookings/${bookingId}/quick-view`, {
      params: hotelId ? new HttpParams().set('hotelId', hotelId) : undefined,
    });
  }

  modificationHistory(bookingId: string, hotelId?: string | null) {
    return this.http.get<BookingPlannerModificationHistoryItem[]>(`${this.baseUrl}/bookings/${bookingId}/modification-history`, {
      params: hotelId ? new HttpParams().set('hotelId', hotelId) : undefined,
    });
  }

  splitPreview(bookingId: string, request: BookingPlannerRoomSplitPreviewRequest) {
    return this.http.post<BookingPlannerRoomSplitPreviewResponse>(`${this.baseUrl}/bookings/${bookingId}/room-split-preview`, request);
  }

  split(bookingId: string, request: BookingPlannerRoomSplitRequest) {
    return this.http.post<BookingPlannerRoomSplitResponse>(`${this.baseUrl}/bookings/${bookingId}/room-split`, request);
  }

  mergePreview(bookingId: string, request: BookingPlannerRoomMergePreviewRequest) {
    return this.http.post<BookingPlannerRoomMergePreviewResponse>(`${this.baseUrl}/bookings/${bookingId}/room-merge-preview`, request);
  }

  merge(bookingId: string, request: BookingPlannerRoomMergeRequest) {
    return this.http.post<BookingPlannerRoomMergeResponse>(`${this.baseUrl}/bookings/${bookingId}/room-merge`, request);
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
