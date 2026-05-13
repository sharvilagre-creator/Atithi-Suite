import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  ArrivalBooking,
  AssignRoomRequest,
  CheckInListQuery,
  CheckInRequest,
  CheckInResponse,
  RoomAssignmentOptions,
  RoomAssignmentResponse,
} from '../models/check-in.model';

@Injectable({ providedIn: 'root' })
export class CheckInService {
  private readonly http = inject(HttpClient);

  arrivals(query: CheckInListQuery = {}) {
    return this.http.get<ArrivalBooking[]>('/api/v1/check-in/arrivals', {
      params: toParams(query),
    });
  }

  roomAssignmentOptions(bookingId: string) {
    return this.http.get<RoomAssignmentOptions>(`/api/v1/bookings/${bookingId}/room-assignment-options`);
  }

  assignRoom(bookingId: string, request: AssignRoomRequest) {
    return this.http.post<RoomAssignmentResponse>(`/api/v1/bookings/${bookingId}/assign-room`, normalizeAssignRoom(request));
  }

  checkIn(bookingId: string, request: CheckInRequest) {
    return this.http.post<CheckInResponse>(`/api/v1/bookings/${bookingId}/check-in`, normalizeCheckIn(request));
  }
}

function toParams(query: CheckInListQuery) {
  let params = new HttpParams();
  if (query.hotelId) params = params.set('hotelId', query.hotelId);
  if (query.date) params = params.set('date', query.date);
  if (query.status) params = params.set('status', query.status);
  if (query.search?.trim()) params = params.set('search', query.search.trim());
  if (query.mode) params = params.set('mode', query.mode);
  return params;
}

function normalizeAssignRoom(request: AssignRoomRequest): AssignRoomRequest {
  return {
    ...request,
    bookingRoomLineId: request.bookingRoomLineId || null,
    roomId: request.roomId,
    replaceExistingAssignment: request.replaceExistingAssignment !== false,
    overrideHousekeeping: !!request.overrideHousekeeping,
    remarks: request.remarks?.trim() || null,
  };
}

function normalizeCheckIn(request: CheckInRequest): CheckInRequest {
  return {
    ...request,
    bookingRoomLineId: request.bookingRoomLineId || null,
    roomId: request.roomId || null,
    guestDocumentsVerified: !!request.guestDocumentsVerified,
    overrideHousekeeping: !!request.overrideHousekeeping,
    remarks: request.remarks?.trim() || null,
  };
}
