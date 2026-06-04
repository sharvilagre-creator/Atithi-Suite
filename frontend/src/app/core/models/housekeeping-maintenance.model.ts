export const OCCUPANCY_STATUSES = ['Vacant', 'Occupied', 'Reserved', 'DueIn', 'DueOut', 'CheckedOut'] as const;
export const HOUSEKEEPING_STATUSES = ['Clean', 'Dirty', 'InCleaning', 'Inspected', 'Blocked'] as const;
export const MAINTENANCE_STATUSES = ['None', 'UnderMaintenance', 'OutOfService', 'OutOfOrder'] as const;
export const OPERATIONAL_STATUSES = ['Active', 'Inactive'] as const;
export const HOUSEKEEPING_TASK_TYPES = ['CheckoutCleaning', 'StayoverCleaning', 'DeepCleaning', 'Inspection', 'ReCleaning', 'ManualCleaning'] as const;
export const HOUSEKEEPING_TASK_STATUSES = ['Pending', 'Assigned', 'InProgress', 'Completed', 'InspectionPending', 'Inspected', 'FailedInspection', 'Cancelled'] as const;
export const TASK_PRIORITIES = ['Low', 'Normal', 'High', 'Urgent'] as const;
export const MAINTENANCE_REQUEST_STATUSES = ['Open', 'Assigned', 'InProgress', 'Completed', 'Cancelled', 'Reopened'] as const;
export const ROOM_BLOCK_TYPES = ['OutOfService', 'OutOfOrder', 'Maintenance', 'Renovation', 'DeepCleaning', 'OwnerBlocked'] as const;
export const ROOM_BLOCK_STATUSES = ['Active', 'Released', 'Cancelled', 'Expired'] as const;

export interface HousekeepingApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
}

export interface RoomActionFlags {
  canStartCleaning: boolean;
  canMarkClean: boolean;
  canInspect: boolean;
  canFailInspection: boolean;
  canCreateMaintenanceRequest: boolean;
  canBlockRoom: boolean;
  canReleaseRoom: boolean;
  canViewHistory: boolean;
}

export interface HousekeepingDashboardQuery {
  buildingId?: number | null;
  floorId?: number | null;
  roomTypeId?: string | null;
  occupancyStatus?: string | null;
  housekeepingStatus?: string | null;
  maintenanceStatus?: string | null;
  assignedTo?: string | null;
  date?: string | null;
}

export interface HousekeepingDashboardResponse {
  hotelId: string;
  date: string;
  summary: HousekeepingDashboardSummary;
  items: HousekeepingDashboardRoom[];
}

export interface HousekeepingDashboardSummary {
  dirtyRooms: number;
  inCleaningRooms: number;
  cleanRooms: number;
  inspectedRooms: number;
  occupiedRooms: number;
  outOfServiceRooms: number;
  outOfOrderRooms: number;
  pendingCleaningTasks: number;
}

export interface HousekeepingDashboardRoom {
  roomId: string;
  roomNumber: string;
  roomTypeId?: string | null;
  roomTypeName: string;
  buildingId?: number | null;
  buildingName?: string | null;
  floorId?: number | null;
  floorName?: string | null;
  occupancyStatus: string;
  housekeepingStatus: string;
  maintenanceStatus: string;
  operationalStatus: string;
  assignedStaffId?: string | null;
  assignedStaffName?: string | null;
  currentTaskId?: string | null;
  currentTaskStatus?: string | null;
  lastUpdatedOnUtc?: string | null;
  actions: RoomActionFlags;
}

export interface HousekeepingTaskListQuery {
  taskDate?: string | null;
  taskType?: string | null;
  taskStatus?: string | null;
  priority?: string | null;
  assignedTo?: string | null;
  roomId?: string | null;
  floorId?: number | null;
  roomTypeId?: string | null;
  search?: string | null;
  overdueOnly?: boolean | null;
  pageNumber?: number | null;
  pageSize?: number | null;
}

export interface HousekeepingTaskListResponse {
  hotelId: string;
  items: HousekeepingTask[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export interface HousekeepingStaffWorkloadQuery {
  date?: string | null;
}

export interface HousekeepingStaffWorkloadResponse {
  hotelId: string;
  date: string;
  items: HousekeepingStaffWorkload[];
}

export interface HousekeepingStaffWorkload {
  staffUserId: string;
  staffName: string;
  email?: string | null;
  userType: string;
  department?: string | null;
  activeTasks: number;
  roomCount: number;
  pendingTasks: number;
  assignedTasks: number;
  inProgressTasks: number;
  inspectionPendingTasks: number;
  failedInspectionTasks: number;
  urgentTasks: number;
  lastAssignedOnUtc?: string | null;
}

export interface HousekeepingTask {
  id: string;
  hotelId: string;
  roomId: string;
  taskNumber: string;
  roomNumber: string;
  roomTypeName: string;
  floorName?: string | null;
  bookingId?: string | null;
  checkOutRecordId?: string | null;
  taskType: string;
  priority: string;
  taskStatus: string;
  assignedTo?: string | null;
  assignedStaffName?: string | null;
  scheduledDate?: string | null;
  startedOnUtc?: string | null;
  completedOnUtc?: string | null;
  inspectedBy?: string | null;
  inspectedOnUtc?: string | null;
  failureReason?: string | null;
  remarks?: string | null;
  rowVersion: string;
  actions: RoomActionFlags;
}

export interface CreateHousekeepingTaskRequest {
  hotelId: string;
  roomId: string;
  taskType: string;
  priority: string;
  assignedTo?: string | null;
  scheduledDate?: string | null;
  remarks?: string | null;
  status?: string | null;
  taskStatus?: string | null;
}

export interface AssignHousekeepingTaskRequest {
  assignedTo: string;
  taskRowVersion?: string | null;
  remarks?: string | null;
}

export interface HousekeepingTaskActionRequest {
  taskRowVersion?: string | null;
  remarks?: string | null;
}

export interface FailInspectionRequest extends HousekeepingTaskActionRequest {
  failureReason: string;
  createReCleaningTask?: boolean;
  reCleaningAssignedTo?: string | null;
}

export interface MaintenanceRequestListQuery {
  roomNumber?: string | null;
  issueType?: string | null;
  priority?: string | null;
  requestStatus?: string | null;
  assignedTo?: string | null;
  reportedFrom?: string | null;
  reportedTo?: string | null;
  pageNumber?: number | null;
  pageSize?: number | null;
}

export interface MaintenanceRequest {
  id: string;
  hotelId: string;
  roomId: string;
  requestNumber: string;
  roomNumber: string;
  roomTypeName: string;
  issueType: string;
  priority: string;
  description: string;
  reportedBy?: string | null;
  reportedOnUtc: string;
  assignedTo?: string | null;
  assignedStaffName?: string | null;
  startedOnUtc?: string | null;
  completedOnUtc?: string | null;
  expectedCompletionOnUtc?: string | null;
  resolutionRemarks?: string | null;
  requestStatus: string;
  rowVersion: string;
  actions: RoomActionFlags;
}

export interface MaintenanceRequestListResponse {
  hotelId: string;
  items: MaintenanceRequest[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export interface CreateMaintenanceRequest {
  hotelId: string;
  roomId: string;
  issueType: string;
  priority: string;
  description: string;
  assignedTo?: string | null;
  expectedCompletionOnUtc?: string | null;
  createRoomBlock?: boolean;
  blockType?: string | null;
  fromDate?: string | null;
  toDate?: string | null;
  remarks?: string | null;
}

export interface AssignMaintenanceRequest {
  assignedTo: string;
  requestRowVersion?: string | null;
  remarks?: string | null;
}

export interface MaintenanceActionRequest {
  requestRowVersion?: string | null;
  remarks?: string | null;
  resolutionRemarks?: string | null;
}

export interface RoomBlockListQuery {
  roomNumber?: string | null;
  blockType?: string | null;
  blockStatus?: string | null;
  fromDate?: string | null;
  toDate?: string | null;
  maintenanceRequestId?: string | null;
  pageNumber?: number | null;
  pageSize?: number | null;
}

export interface RoomMaintenanceBlock {
  id: string;
  hotelId: string;
  roomId: string;
  roomNumber: string;
  roomTypeName: string;
  maintenanceRequestId?: string | null;
  blockType: string;
  reason: string;
  fromDate: string;
  toDate: string;
  fromDateTime?: string | null;
  toDateTime?: string | null;
  description?: string | null;
  blockStatus: string;
  releasedOnUtc?: string | null;
  releasedBy?: string | null;
  releaseRemarks?: string | null;
  rowVersion: string;
  actions: RoomActionFlags;
}

export interface RoomBlockListResponse {
  hotelId: string;
  items: RoomMaintenanceBlock[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export interface CreateRoomBlockRequest {
  hotelId: string;
  blockType: string;
  reason: string;
  fromDate: string;
  toDate: string;
  fromDateTime?: string | null;
  toDateTime?: string | null;
  description?: string | null;
  maintenanceRequestId?: string | null;
  roomRowVersion?: string | null;
}

export interface ReleaseRoomBlockRequest {
  blockRowVersion?: string | null;
  releaseRemarks?: string | null;
  remarks?: string | null;
}

export interface RoomStatusBoardQuery {
  buildingId?: number | null;
  floorId?: number | null;
  roomTypeId?: string | null;
  occupancyStatus?: string | null;
  housekeepingStatus?: string | null;
  maintenanceStatus?: string | null;
  operationalStatus?: string | null;
  pageNumber?: number | null;
  pageSize?: number | null;
}

export interface RoomStatusBoardResponse {
  hotelId: string;
  items: RoomStatusBoardRow[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export interface RoomStatusBoardRow {
  roomId: string;
  roomNumber: string;
  roomTypeName: string;
  floorName?: string | null;
  occupancyStatus: string;
  housekeepingStatus: string;
  maintenanceStatus: string;
  operationalStatus: string;
  currentGuest?: string | null;
  currentBookingId?: string | null;
  nextArrivalDate?: string | null;
  nextArrivalGuest?: string | null;
  rowVersion: string;
  actions: RoomActionFlags;
}

export interface RoomStatusHistoryQuery {
  fromDate?: string | null;
  toDate?: string | null;
  statusCategory?: string | null;
  sourceTransactionType?: string | null;
  pageNumber?: number | null;
  pageSize?: number | null;
}

export interface RoomStatusHistoryResponse {
  roomId: string;
  items: RoomStatusHistory[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export interface RoomStatusHistory {
  id: string;
  roomId: string;
  hotelId?: string | null;
  statusCategory: string;
  oldStatus?: string | null;
  newStatus?: string | null;
  reason?: string | null;
  remarks?: string | null;
  sourceTransactionType?: string | null;
  sourceTransactionId?: string | null;
  changedBy?: string | null;
  changedOnUtc: string;
}
