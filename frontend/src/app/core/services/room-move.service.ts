import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  RoomMoveHistoryResponse,
  RoomMoveOperationResponse,
  RoomMoveOptions,
  RoomMoveOptionsQuery,
  RoomMoveRequest,
} from '../models/room-move.model';

@Injectable({ providedIn: 'root' })
export class RoomMoveService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1';

  roomMoveOptions(bookingId: string, query: RoomMoveOptionsQuery = {}) {
    return this.http.get<RoomMoveOptions>(`${this.baseUrl}/bookings/${bookingId}/room-move-options`, {
      params: toParams(query),
    });
  }

  moveRoom(bookingId: string, request: RoomMoveRequest) {
    return this.http.post<RoomMoveOperationResponse>(
      `${this.baseUrl}/bookings/${bookingId}/room-move`,
      normalizeRequest(request)
    );
  }

  roomMoveHistory(bookingId: string) {
    return this.http.get<RoomMoveHistoryResponse>(`${this.baseUrl}/bookings/${bookingId}/room-move-history`);
  }
}

function toParams(query: RoomMoveOptionsQuery) {
  let params = new HttpParams();
  if (query.currentRoomAssignmentId) params = params.set('currentRoomAssignmentId', query.currentRoomAssignmentId);
  if (query.roomTypeId) params = params.set('roomTypeId', query.roomTypeId);
  if (typeof query.floorId === 'number') params = params.set('floorId', String(query.floorId));
  if (query.search?.trim()) params = params.set('search', query.search.trim());
  return params;
}

function normalizeRequest(request: RoomMoveRequest): RoomMoveRequest {
  return {
    ...request,
    currentRoomAssignmentId: request.currentRoomAssignmentId,
    newRoomId: request.newRoomId,
    moveReason: request.moveReason.trim(),
    moveRemarks: request.moveRemarks?.trim() || null,
    moveDateTimeUtc: request.moveDateTimeUtc || null,
    markOldRoomDirty: request.markOldRoomDirty !== false,
    notifyHousekeeping: request.notifyHousekeeping !== false,
    createMaintenanceRequest: !!request.createMaintenanceRequest,
    rateDifferenceAmount: Number(request.rateDifferenceAmount || 0),
    chargeAmount: Number(request.chargeAmount || 0),
    refundAmount: Number(request.refundAmount || 0),
    bookingRowVersion: request.bookingRowVersion || null,
  };
}
