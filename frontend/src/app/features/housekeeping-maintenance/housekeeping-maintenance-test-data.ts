import type {
  HousekeepingDashboardRoom,
  HousekeepingTask,
  MaintenanceRequest,
  RoomMaintenanceBlock,
  RoomStatusBoardRow,
  RoomStatusHistory,
} from '../../core/models/housekeeping-maintenance.model';

const actions = {
  canStartCleaning: true,
  canMarkClean: true,
  canInspect: true,
  canFailInspection: true,
  canCreateMaintenanceRequest: true,
  canBlockRoom: true,
  canReleaseRoom: false,
  canViewHistory: true,
};

export function buildHousekeepingRoom(overrides: Partial<HousekeepingDashboardRoom> = {}): HousekeepingDashboardRoom {
  return {
    roomId: 'room-101',
    roomNumber: '101',
    roomTypeId: 'room-type-deluxe',
    roomTypeName: 'Deluxe Room',
    floorName: 'First Floor',
    occupancyStatus: 'Vacant',
    housekeepingStatus: 'Dirty',
    maintenanceStatus: 'None',
    operationalStatus: 'Active',
    currentTaskId: 'task-101',
    currentTaskStatus: 'Pending',
    actions,
    ...overrides,
  };
}

export function buildHousekeepingTask(overrides: Partial<HousekeepingTask> = {}): HousekeepingTask {
  return {
    id: 'task-101',
    hotelId: 'hotel-1',
    roomId: 'room-101',
    taskNumber: 'HK-20260514-101',
    roomNumber: '101',
    roomTypeName: 'Deluxe Room',
    taskType: 'CheckoutCleaning',
    priority: 'Normal',
    taskStatus: 'Pending',
    rowVersion: 'AAAA',
    actions,
    ...overrides,
  };
}

export function buildMaintenanceRequest(overrides: Partial<MaintenanceRequest> = {}): MaintenanceRequest {
  return {
    id: 'request-101',
    hotelId: 'hotel-1',
    roomId: 'room-101',
    requestNumber: 'MR-20260514-101',
    roomNumber: '101',
    roomTypeName: 'Deluxe Room',
    issueType: 'AC',
    priority: 'High',
    description: 'AC not cooling',
    reportedOnUtc: '2026-05-14T06:00:00Z',
    requestStatus: 'Open',
    rowVersion: 'BBBB',
    actions,
    ...overrides,
  };
}

export function buildRoomBlock(overrides: Partial<RoomMaintenanceBlock> = {}): RoomMaintenanceBlock {
  return {
    id: 'block-101',
    hotelId: 'hotel-1',
    roomId: 'room-101',
    roomNumber: '101',
    roomTypeName: 'Deluxe Room',
    blockType: 'OutOfService',
    reason: 'Deep cleaning',
    fromDate: '2026-05-14',
    toDate: '2026-05-15',
    blockStatus: 'Active',
    rowVersion: 'CCCC',
    actions,
    ...overrides,
  };
}

export function buildRoomStatusRow(overrides: Partial<RoomStatusBoardRow> = {}): RoomStatusBoardRow {
  return {
    roomId: 'room-101',
    roomNumber: '101',
    roomTypeName: 'Deluxe Room',
    floorName: 'First Floor',
    occupancyStatus: 'Vacant',
    housekeepingStatus: 'Clean',
    maintenanceStatus: 'None',
    operationalStatus: 'Active',
    rowVersion: 'DDDD',
    actions,
    ...overrides,
  };
}

export function buildRoomStatusHistory(overrides: Partial<RoomStatusHistory> = {}): RoomStatusHistory {
  return {
    id: 'history-101',
    roomId: 'room-101',
    hotelId: 'hotel-1',
    statusCategory: 'HousekeepingStatus',
    oldStatus: 'Dirty',
    newStatus: 'Clean',
    reason: 'Cleaning completed',
    sourceTransactionType: 'HousekeepingTask',
    sourceTransactionId: 'task-101',
    changedBy: 'user-1',
    changedOnUtc: '2026-05-14T07:00:00Z',
    ...overrides,
  };
}
