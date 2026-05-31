import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  PagedResult,
  RoomAmenityMapping,
  RoomSetupListQuery,
  UpdateRoomAmenityMappingsRequest,
} from '../models/room-setup.model';

@Injectable({ providedIn: 'root' })
export class RoomAmenityService {
  private readonly http = inject(HttpClient);

  listRoomAmenities(roomId: string, query: Partial<RoomSetupListQuery> = {}) {
    return this.http.get<PagedResult<RoomAmenityMapping>>(`/api/v1/rooms/${roomId}/amenities`, {
      params: toListParams(query),
    });
  }

  saveRoomAmenities(roomId: string, request: UpdateRoomAmenityMappingsRequest) {
    return this.http.put<void>(`/api/v1/rooms/${roomId}/amenities`, request);
  }
}

function toListParams(query: Partial<RoomSetupListQuery>) {
  let params = new HttpParams()
    .set('page', query.page ?? 1)
    .set('size', query.size ?? 20);

  if (query.sort) params = params.set('sort', query.sort);
  if (query.search) params = params.set('search', query.search.trim());
  if (query.status) params = params.set('status', query.status);
  return params;
}
