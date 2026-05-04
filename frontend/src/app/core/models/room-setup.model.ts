export interface RoomSetupListQuery {
  page: number;
  size: number;
  sort?: string;
  search?: string;
  status?: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  size: number;
  pageSize: number;
}

export interface RoomSetupSelector {
  id: string | number;
  label: string;
  status: string;
  parentLabel?: string | null;
}

export interface RoomSetupMasterRow {
  id: string | number;
  code: string;
  name: string;
  description?: string | null;
  displayOrder: number;
  status: string;
}

export interface BedType {
  id: number;
  bedTypeCode: string;
  bedTypeName: string;
  description?: string | null;
  displayOrder: number;
  status: string;
}

export interface UpsertBedTypeRequest {
  bedTypeCode: string;
  bedTypeName: string;
  description?: string | null;
  displayOrder: number;
  status?: string | null;
}

export interface RoomViewType {
  id: number;
  viewTypeCode: string;
  viewTypeName: string;
  description?: string | null;
  displayOrder: number;
  status: string;
}

export interface UpsertRoomViewTypeRequest {
  viewTypeCode: string;
  viewTypeName: string;
  description?: string | null;
  displayOrder: number;
  status?: string | null;
}

export interface BuildingSelector {
  id: number;
  hotelId: string;
  buildingCode: string;
  buildingName: string;
  status: string;
}

export interface FloorMaster {
  id: number;
  hotelId: string;
  buildingId: number;
  buildingName?: string | null;
  floorCode: string;
  floorName: string;
  floorNumber?: number | null;
  description?: string | null;
  displayOrder: number;
  status: string;
}

export interface UpsertFloorRequest {
  buildingId: number;
  floorCode: string;
  floorName: string;
  floorNumber?: number | null;
  description?: string | null;
  displayOrder: number;
  status?: string | null;
}

export interface RoomTypeMaster {
  roomTypeId: string;
  hotelId: string;
  roomTypeCode: string;
  roomTypeName: string;
  description?: string | null;
  baseOccupancy: number;
  maxOccupancy: number;
  baseRate?: number | null;
  displayOrder: number;
  status: string;
}

export interface UpsertRoomTypeMasterRequest {
  roomTypeCode: string;
  roomTypeName: string;
  description?: string | null;
  baseOccupancy: number;
  maxOccupancy: number;
  baseRate?: number | null;
  displayOrder: number;
  status?: string | null;
}
