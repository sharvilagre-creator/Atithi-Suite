export interface RoomSetupListQuery {
  page: number;
  size: number;
  sort?: string;
  search?: string;
  status?: string;
}

export interface RoomMasterListQuery extends RoomSetupListQuery {
  buildingId?: number;
  floorId?: number;
  roomTypeId?: string;
  occupancyStatus?: string;
  housekeepingStatus?: string;
  maintenanceStatus?: string;
  operationalStatus?: string;
  isAvailableForBooking?: boolean;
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
  description?: string | null;
  displayOrder: number;
  status: string;
}

export interface UpsertBuildingRequest {
  buildingCode: string;
  buildingName: string;
  description?: string | null;
  displayOrder: number;
  status?: string | null;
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
  maxAdults: number;
  maxChildren: number;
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
  maxAdults: number;
  maxChildren: number;
  baseRate?: number | null;
  displayOrder: number;
  status?: string | null;
}

export interface RoomMaster {
  roomId: string;
  hotelId: string;
  hotelName: string;
  buildingId: number;
  buildingName: string;
  floorId: number;
  floorName: string;
  roomTypeId: string;
  roomTypeName: string;
  roomNumber: string;
  roomName?: string | null;
  roomDisplayName?: string | null;
  roomDescription?: string | null;
  bedTypeId?: number | null;
  bedTypeName?: string | null;
  roomViewTypeId?: number | null;
  roomViewTypeName?: string | null;
  phoneExtension?: string | null;
  keyCardNumber?: string | null;
  areaSqFt?: number | null;
  areaSqMtr?: number | null;
  smokingAllowed: boolean;
  extraBedAllowed: boolean;
  maxExtraBeds: number;
  occupancyStatus: string;
  housekeepingStatus: string;
  maintenanceStatus: string;
  operationalStatus: string;
  isAvailableForBooking: boolean;
  isFeatured: boolean;
  displayOrder: number;
  remarks?: string | null;
}

export interface UpsertRoomMasterRequest {
  hotelId?: string | null;
  buildingId: number;
  floorId: number;
  roomTypeId: string;
  roomNumber: string;
  roomName?: string | null;
  roomDisplayName?: string | null;
  roomDescription?: string | null;
  bedTypeId?: number | null;
  roomViewTypeId?: number | null;
  phoneExtension?: string | null;
  keyCardNumber?: string | null;
  areaSqFt?: number | null;
  areaSqMtr?: number | null;
  smokingAllowed: boolean;
  extraBedAllowed: boolean;
  maxExtraBeds: number;
  occupancyStatus: string;
  housekeepingStatus: string;
  maintenanceStatus: string;
  operationalStatus: string;
  isAvailableForBooking: boolean;
  isFeatured: boolean;
  displayOrder: number;
  remarks?: string | null;
}

export interface BulkRoomCreateRequest {
  hotelId?: string | null;
  buildingId: number;
  floorId: number;
  roomTypeId: string;
  bedTypeId?: number | null;
  roomViewTypeId?: number | null;
  roomNumberPrefix?: string | null;
  roomNumberSuffix?: string | null;
  startNumber: number;
  endNumber: number;
  numberPadding: number;
  roomNamePrefix?: string | null;
  roomDisplayNamePrefix?: string | null;
  roomDescription?: string | null;
  phoneExtensionPrefix?: string | null;
  keyCardPrefix?: string | null;
  areaSqFt?: number | null;
  areaSqMtr?: number | null;
  smokingAllowed: boolean;
  extraBedAllowed: boolean;
  maxExtraBeds: number;
  occupancyStatus: string;
  housekeepingStatus: string;
  maintenanceStatus: string;
  operationalStatus: string;
  isAvailableForBooking: boolean;
  isFeatured: boolean;
  displayOrderStart: number;
  remarks?: string | null;
}

export interface BulkRoomCreateResult {
  requestedCount: number;
  createdCount: number;
  skippedCount: number;
  createdRooms: Array<{ roomId: string; roomNumber: string }>;
  skippedRooms: Array<{ roomNumber: string; reason: string }>;
}

export interface BulkRoomPreviewResult {
  batchId: string;
  successCount: number;
  failedCount: number;
  rows: BulkRoomPreviewRow[];
}

export interface BulkRoomPreviewRow {
  rowNumber: number;
  roomNumber: string;
  status: string;
  message?: string | null;
  roomId?: string | null;
}

export interface RoomImportValidateRequest {
  fileName?: string | null;
  content: string;
}

export interface RoomImportValidationResult {
  batchId: string;
  totalRows: number;
  successCount: number;
  failedCount: number;
  rows: RoomImportRowResult[];
}

export interface RoomImportCommitResult {
  batchId: string;
  createdCount: number;
  failedCount: number;
  rows: RoomImportRowResult[];
}

export interface RoomImportRowResult {
  rowNumber: number;
  roomNumber?: string | null;
  status: string;
  message?: string | null;
  roomId?: string | null;
}

export interface RoomStatusUpdateRequest {
  hotelId?: string | null;
  roomIds: string[];
  occupancyStatus?: string | null;
  housekeepingStatus?: string | null;
  maintenanceStatus?: string | null;
  operationalStatus?: string | null;
  isAvailableForBooking?: boolean | null;
  reason?: string | null;
  overrideAllowed: boolean;
}

export interface RoomStatusUpdateResult {
  requestedCount: number;
  updatedCount: number;
  skippedCount: number;
  updatedRooms: Array<{ roomId: string; roomNumber: string }>;
  skippedRooms: Array<{ roomId?: string | null; roomNumber: string; reason: string }>;
}

export interface RoomReportQuery extends RoomSetupListQuery {
  hotelId?: string | null;
  buildingId?: number | null;
  floorId?: number | null;
  roomTypeId?: string | null;
  fromDate?: string | null;
  toDate?: string | null;
  occupancyStatus?: string | null;
  housekeepingStatus?: string | null;
  maintenanceStatus?: string | null;
  operationalStatus?: string | null;
}

export interface RoomReportRow {
  roomId: string;
  hotelId: string;
  hotelName: string;
  buildingId: number;
  buildingName: string;
  floorId: number;
  floorName: string;
  roomTypeId: string;
  roomTypeName: string;
  roomNumber: string;
  roomName?: string | null;
  occupancyStatus: string;
  housekeepingStatus: string;
  maintenanceStatus: string;
  operationalStatus: string;
  isAvailableForBooking: boolean;
}

export interface RoomReportGroupRow {
  groupKey: string;
  groupName: string;
  totalRooms: number;
  availableRooms: number;
  occupiedRooms: number;
  dirtyRooms: number;
  outOfOrderRooms: number;
  outOfServiceRooms: number;
}

export interface RoomMaintenanceHistoryReportRow {
  id: string;
  roomId: string;
  roomNumber: string;
  hotelId?: string | null;
  hotelName: string;
  previousMaintenanceStatus?: string | null;
  newMaintenanceStatus?: string | null;
  reason?: string | null;
  createdBy?: string | null;
  createdOnUtc: string;
}

export interface RoomAssignmentHistoryReportRow {
  bookingRoomId: string;
  bookingId: string;
  roomId: string;
  roomNumber: string;
  hotelId: string;
  hotelName: string;
  roomTypeName: string;
  guestName?: string | null;
  checkInDate: string;
  checkOutDate: string;
  bookingStatus: string;
  pricePerNight: number;
}

export interface RoomStatusChangeRequest {
  occupancyStatus?: string | null;
  housekeepingStatus?: string | null;
  maintenanceStatus?: string | null;
  operationalStatus?: string | null;
  isAvailableForBooking?: boolean | null;
  effectiveFrom?: string | null;
  effectiveTo?: string | null;
  reason?: string | null;
  allowDirtyOverride: boolean;
}

export interface RoomStatusChangeResult {
  roomId: string;
  hotelId: string;
  roomNumber: string;
  occupancyStatus: string;
  housekeepingStatus: string;
  maintenanceStatus: string;
  operationalStatus: string;
  isAvailableForBooking: boolean;
  isAssignmentEligible: boolean;
  assignmentEligibilityReason?: string | null;
}

export interface RoomAssignmentEligibilityRequest {
  allowDirtyOverride: boolean;
}

export interface RoomAssignmentEligibilityResult {
  canAssign: boolean;
  reason?: string | null;
  requiresManagerOverride: boolean;
}

export interface RoomStatusHistoryQuery {
  page?: number;
  size?: number;
}

export interface RoomStatusHistoryResult {
  roomId: string;
  items: RoomStatusHistoryEntry[];
  totalCount: number;
  page: number;
  size: number;
  pageSize: number;
}

export interface RoomStatusHistoryEntry {
  id: string;
  roomId: string;
  previousOccupancyStatus?: string | null;
  newOccupancyStatus?: string | null;
  previousHousekeepingStatus?: string | null;
  newHousekeepingStatus?: string | null;
  previousMaintenanceStatus?: string | null;
  newMaintenanceStatus?: string | null;
  previousOperationalStatus?: string | null;
  newOperationalStatus?: string | null;
  previousIsAvailableForBooking?: boolean | null;
  newIsAvailableForBooking?: boolean | null;
  effectiveFrom?: string | null;
  effectiveTo?: string | null;
  reason?: string | null;
  overrideAllowed: boolean;
  createdBy?: string | null;
  createdOnUtc: string;
}

export interface RoomPhoto {
  id: string;
  roomId: string;
  hotelId: string;
  assetType: string;
  fileName?: string | null;
  fileUrl?: string | null;
  fileStoragePath?: string | null;
  contentType?: string | null;
  fileSizeInBytes?: number | null;
  altText?: string | null;
  displayOrder: number;
  isPrimary: boolean;
  status: string;
  createdOnUtc: string;
  modifiedOnUtc?: string | null;
}

export interface RoomPhotoUpdateRequest {
  altText?: string | null;
  displayOrder?: number | null;
  isPrimary?: boolean | null;
  status?: string | null;
}

export interface RoomAmenityMapping {
  id: string;
  amenityId: number;
  amenityCode: string;
  name: string;
  amenityCategoryId?: number | null;
  amenityCategoryName?: string | null;
  amenityLevel: string;
  icon?: string | null;
  isAvailable: boolean;
  isFree: boolean;
  chargeAmount?: number | null;
  description?: string | null;
  displayOrder: number;
  status: string;
}

export interface RoomAmenityMappingRequest {
  amenityId: number;
  isAvailable: boolean;
  isFree: boolean;
  chargeAmount?: number | null;
  description?: string | null;
  displayOrder?: number | null;
  status?: string | null;
}

export interface UpdateRoomAmenityMappingsRequest {
  amenityIds?: number[];
  amenities?: RoomAmenityMappingRequest[];
}
