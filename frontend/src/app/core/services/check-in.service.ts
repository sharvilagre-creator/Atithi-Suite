import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  ArrivalBooking,
  ArrivalListResponse,
  AssignRoomRequest,
  AssignableRoom,
  CheckInListQuery,
  CheckInRequest,
  CheckInReadiness,
  CheckInResponse,
  InHouseGuestsQuery,
  InHouseGuestsResponse,
  OperationResponse,
  RegistrationCard,
  ReleaseRoomAssignmentRequest,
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

  hotelArrivals(hotelId: string, query: CheckInListQuery = {}) {
    return this.http.get<ArrivalListResponse>(`/api/v1/hotels/${hotelId}/arrivals`, {
      params: toParams(query),
    });
  }

  roomAssignmentOptions(bookingId: string) {
    return this.http.get<RoomAssignmentOptions>(`/api/v1/bookings/${bookingId}/room-assignment-options`);
  }

  availableRooms(bookingId: string, query: CheckInListQuery = {}) {
    return this.http.get<AssignableRoom[]>(`/api/v1/bookings/${bookingId}/available-rooms`, {
      params: toParams(query),
    });
  }

  assignRoom(bookingId: string, request: AssignRoomRequest) {
    return this.http.post<RoomAssignmentResponse>(`/api/v1/bookings/${bookingId}/assign-room`, normalizeAssignRoom(request));
  }

  createRoomAssignment(bookingId: string, request: AssignRoomRequest) {
    return this.http.post<RoomAssignmentResponse>(
      `/api/v1/bookings/${bookingId}/room-assignments`,
      normalizeAssignRoom(request)
    );
  }

  releaseRoomAssignment(assignmentId: string, request: ReleaseRoomAssignmentRequest = {}) {
    return this.http.post<OperationResponse>(`/api/v1/room-assignments/${assignmentId}/release`, {
      reason: request.reason?.trim() || null,
      remarks: request.remarks?.trim() || null,
    });
  }

  readiness(bookingId: string) {
    return this.http.get<CheckInReadiness>(`/api/v1/bookings/${bookingId}/check-in-readiness`);
  }

  checkIn(bookingId: string, request: CheckInRequest) {
    return this.http.post<CheckInResponse>(`/api/v1/bookings/${bookingId}/check-in`, normalizeCheckIn(request));
  }

  inHouseGuests(hotelId: string, query: InHouseGuestsQuery = {}) {
    return this.http.get<InHouseGuestsResponse>(`/api/v1/hotels/${hotelId}/in-house-guests`, {
      params: toParams(query),
    });
  }

  registrationCard(bookingId: string) {
    return this.http.get<RegistrationCard>(`/api/v1/bookings/${bookingId}/registration-card`);
  }
}

function toParams(query: object) {
  let params = new HttpParams();
  const set = (name: string) => {
    const value = (query as Record<string, unknown>)[name];
    if (typeof value === 'string' && value.trim()) params = params.set(name, value.trim());
    if (typeof value === 'number') params = params.set(name, String(value));
  };

  [
    'hotelId',
    'date',
    'status',
    'arrivalDate',
    'bookingStatus',
    'paymentStatus',
    'roomAssigned',
    'roomTypeId',
    'floorId',
    'bedTypeId',
    'viewTypeId',
    'checkInDate',
    'checkoutDate',
    'search',
    'pageNumber',
    'pageSize',
    'mode',
  ].forEach(set);
  return params;
}

function normalizeAssignRoom(request: AssignRoomRequest): AssignRoomRequest {
  return {
    ...request,
    bookingRoomLineId: request.bookingRoomLineId || null,
    roomId: request.roomId,
    guestId: request.guestId || null,
    assignedFromDate: request.assignedFromDate || null,
    assignedToDate: request.assignedToDate || null,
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
    bookingRowVersion: request.bookingRowVersion || null,
    guestDocumentsVerified: !!request.guestDocumentsVerified,
    identityVerified: !!request.identityVerified || !!request.guestDocumentsVerified,
    paymentVerified: request.paymentVerified !== false,
    balanceAllowed: !!request.balanceAllowed,
    balanceAllowedReason: request.balanceAllowedReason?.trim() || null,
    vehicleNumber: request.vehicleNumber?.trim() || null,
    guestSignatureUrl: request.guestSignatureUrl?.trim() || null,
    overrideHousekeeping: !!request.overrideHousekeeping,
    remarks: request.remarks?.trim() || null,
  };
}
