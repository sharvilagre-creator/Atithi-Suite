import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  RoomAssignmentEligibilityRequest,
  RoomAssignmentEligibilityResult,
  RoomStatusChangeRequest,
  RoomStatusChangeResult,
  RoomStatusHistoryQuery,
  RoomStatusHistoryResult,
} from '../models/room-setup.model';

@Injectable({ providedIn: 'root' })
export class RoomStatusService {
  private readonly http = inject(HttpClient);

  updateRoomStatus(roomId: string, request: RoomStatusChangeRequest) {
    return this.http.post<RoomStatusChangeResult>(`/api/v1/rooms/${roomId}/status`, request);
  }

  getStatusHistory(roomId: string, query: RoomStatusHistoryQuery = {}) {
    let params = new HttpParams()
      .set('pageNumber', query.page ?? 1)
      .set('pageSize', query.size ?? 50);

    return this.http.get<RoomStatusHistoryResult>(`/api/v1/rooms/${roomId}/status-history`, { params });
  }

  checkAssignmentEligibility(roomId: string, request: RoomAssignmentEligibilityRequest) {
    return this.http.post<RoomAssignmentEligibilityResult>(`/api/v1/rooms/${roomId}/assignment-eligibility`, request);
  }
}
