import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  BedType,
  BulkRoomCreateRequest,
  BulkRoomCreateResult,
  BuildingSelector,
  FloorMaster,
  PagedResult,
  RoomMaster,
  RoomMasterListQuery,
  RoomSetupListQuery,
  RoomStatusUpdateRequest,
  RoomStatusUpdateResult,
  RoomTypeMaster,
  RoomViewType,
  UpsertBedTypeRequest,
  UpsertBuildingRequest,
  UpsertFloorRequest,
  UpsertRoomMasterRequest,
  UpsertRoomTypeMasterRequest,
  UpsertRoomViewTypeRequest,
} from '../models/room-setup.model';

@Injectable({ providedIn: 'root' })
export class RoomApiService {
  private readonly http = inject(HttpClient);

  listBedTypes(query: Partial<RoomSetupListQuery> = {}) {
    return this.http.get<PagedResult<BedType>>('/api/v1/bed-types', {
      params: toListParams(query),
    });
  }

  createBedType(request: UpsertBedTypeRequest) {
    return this.http.post<BedType>('/api/v1/bed-types', request);
  }

  updateBedType(id: number, request: UpsertBedTypeRequest) {
    return this.http.put<void>(`/api/v1/bed-types/${id}`, request);
  }

  deleteBedType(id: number) {
    return this.http.delete<void>(`/api/v1/bed-types/${id}`);
  }

  listRoomViewTypes(query: Partial<RoomSetupListQuery> = {}) {
    return this.http.get<PagedResult<RoomViewType>>('/api/v1/room-view-types', {
      params: toListParams(query),
    });
  }

  createRoomViewType(request: UpsertRoomViewTypeRequest) {
    return this.http.post<RoomViewType>('/api/v1/room-view-types', request);
  }

  updateRoomViewType(id: number, request: UpsertRoomViewTypeRequest) {
    return this.http.put<void>(`/api/v1/room-view-types/${id}`, request);
  }

  deleteRoomViewType(id: number) {
    return this.http.delete<void>(`/api/v1/room-view-types/${id}`);
  }

  listBuildings(hotelId: string) {
    return this.http.get<BuildingSelector[]>(`/api/v1/hotels/${hotelId}/buildings`);
  }

  createBuilding(hotelId: string, request: UpsertBuildingRequest) {
    return this.http.post<BuildingSelector>(`/api/v1/hotels/${hotelId}/buildings`, request);
  }

  updateBuilding(hotelId: string, id: number, request: UpsertBuildingRequest) {
    return this.http.put<void>(`/api/v1/hotels/${hotelId}/buildings/${id}`, request);
  }

  deleteBuilding(hotelId: string, id: number) {
    return this.http.delete<void>(`/api/v1/hotels/${hotelId}/buildings/${id}`);
  }

  listFloors(hotelId: string, query: Partial<RoomSetupListQuery> = {}) {
    return this.http.get<PagedResult<FloorMaster>>(`/api/v1/hotels/${hotelId}/floors`, {
      params: toListParams(query),
    });
  }

  createFloor(hotelId: string, request: UpsertFloorRequest) {
    return this.http.post<FloorMaster>(`/api/v1/hotels/${hotelId}/floors`, request);
  }

  updateFloor(hotelId: string, id: number, request: UpsertFloorRequest) {
    return this.http.put<void>(`/api/v1/hotels/${hotelId}/floors/${id}`, request);
  }

  deleteFloor(hotelId: string, id: number) {
    return this.http.delete<void>(`/api/v1/hotels/${hotelId}/floors/${id}`);
  }

  listRoomTypes(hotelId: string, query: Partial<RoomSetupListQuery> = {}) {
    return this.http.get<PagedResult<RoomTypeMaster>>(`/api/v1/hotels/${hotelId}/room-types`, {
      params: toListParams(query),
    });
  }

  createRoomType(hotelId: string, request: UpsertRoomTypeMasterRequest) {
    return this.http.post<RoomTypeMaster>(`/api/v1/hotels/${hotelId}/room-types`, request);
  }

  updateRoomType(hotelId: string, roomTypeId: string, request: UpsertRoomTypeMasterRequest) {
    return this.http.put<void>(`/api/v1/hotels/${hotelId}/room-types/${roomTypeId}`, request);
  }

  deleteRoomType(hotelId: string, roomTypeId: string) {
    return this.http.delete<void>(`/api/v1/hotels/${hotelId}/room-types/${roomTypeId}`);
  }

  listRooms(hotelId: string, query: Partial<RoomMasterListQuery> = {}) {
    return this.http.get<PagedResult<RoomMaster>>(`/api/v1/hotels/${hotelId}/rooms`, {
      params: toRoomListParams(query),
    });
  }

  getRoom(roomId: string) {
    return this.http.get<RoomMaster>(`/api/v1/rooms/${roomId}`);
  }

  createRoom(hotelId: string, request: UpsertRoomMasterRequest) {
    return this.http.post<RoomMaster>(`/api/v1/hotels/${hotelId}/rooms`, request);
  }

  bulkCreateRooms(hotelId: string, request: BulkRoomCreateRequest) {
    return this.http.post<BulkRoomCreateResult>(`/api/v1/hotels/${hotelId}/rooms/bulk-create`, request);
  }

  updateRoomStatuses(hotelId: string, request: RoomStatusUpdateRequest) {
    return this.http.patch<RoomStatusUpdateResult>(`/api/v1/hotels/${hotelId}/rooms/statuses`, request);
  }

  updateRoom(hotelId: string, roomId: string, request: UpsertRoomMasterRequest) {
    return this.http.put<void>(`/api/v1/hotels/${hotelId}/rooms/${roomId}`, request);
  }

  deleteRoom(hotelId: string, roomId: string) {
    return this.http.delete<void>(`/api/v1/hotels/${hotelId}/rooms/${roomId}`);
  }
}

function toListParams(query: Partial<RoomSetupListQuery>) {
  let params = new HttpParams()
    .set('page', query.page ?? 1)
    .set('size', query.size ?? 8);

  if (query.sort) params = params.set('sort', query.sort);
  if (query.search) params = params.set('search', query.search.trim());
  if (query.status) params = params.set('status', query.status);
  return params;
}

function toRoomListParams(query: Partial<RoomMasterListQuery>) {
  let params = toListParams(query);
  if (query.buildingId) params = params.set('buildingId', query.buildingId);
  if (query.floorId) params = params.set('floorId', query.floorId);
  if (query.roomTypeId) params = params.set('roomTypeId', query.roomTypeId);
  if (query.occupancyStatus) params = params.set('occupancyStatus', query.occupancyStatus);
  if (query.housekeepingStatus) params = params.set('housekeepingStatus', query.housekeepingStatus);
  if (query.maintenanceStatus) params = params.set('maintenanceStatus', query.maintenanceStatus);
  if (query.operationalStatus) params = params.set('operationalStatus', query.operationalStatus);
  if (query.isAvailableForBooking !== undefined) {
    params = params.set('isAvailableForBooking', query.isAvailableForBooking);
  }
  return params;
}
