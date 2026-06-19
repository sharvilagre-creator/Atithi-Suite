export interface RoomMoveOptionsQuery {
  currentRoomAssignmentId?: string | null;
  roomTypeId?: string | null;
  floorId?: number | null;
  search?: string | null;
}

export interface RoomMoveOptions {
  bookingId: string;
  bookingNumber: string;
  hotelId: string;
  guestId?: string | null;
  guestName: string;
  bookingStatus: string;
  checkInDate: string;
  checkoutDate: string;
  rowVersion?: string | null;
  currentAssignment: CurrentRoomMoveAssignment;
  currentAssignments: CurrentRoomMoveAssignment[];
  allowedReasons: string[];
  defaults: RoomMoveDefaults;
  pricingImpact: RoomMovePricingImpact;
  availableRooms: RoomMoveAvailableRoom[];
}

export interface CurrentRoomMoveAssignment {
  assignmentId: string;
  roomId: string;
  roomNumber: string;
  roomTypeId: string;
  roomTypeName: string;
  floorName?: string | null;
  ratePlanId?: string | null;
  ratePlanName?: string | null;
  assignmentStatus: string;
}

export interface RoomMoveDefaults {
  moveDateTimeUtc: string;
  markOldRoomDirty: boolean;
  notifyHousekeeping: boolean;
  createMaintenanceRequest: boolean;
  sameRoomTypeOnly: boolean;
}

export interface RoomMovePricingImpact {
  rateDifferenceAmount: number;
  chargeAmount: number;
  refundAmount: number;
  currencyCode: string;
  postingMode: string;
}

export interface RoomMoveAvailableRoom {
  roomId: string;
  roomNumber: string;
  roomTypeId: string;
  roomTypeName: string;
  floorName?: string | null;
  buildingName?: string | null;
  bedTypeName?: string | null;
  viewTypeName?: string | null;
  occupancyStatus: string;
  housekeepingStatus: string;
  maintenanceStatus: string;
  operationalStatus: string;
  isAvailableForBooking: boolean;
  isEligible: boolean;
  blockedReason?: string | null;
}

export interface RoomMoveRequest {
  currentRoomAssignmentId: string;
  newRoomId: string;
  moveReason: string;
  moveRemarks?: string | null;
  moveDateTimeUtc?: string | null;
  markOldRoomDirty: boolean;
  notifyHousekeeping: boolean;
  createMaintenanceRequest: boolean;
  rateDifferenceAmount: number;
  chargeAmount: number;
  refundAmount: number;
  bookingRowVersion?: string | null;
}

export interface RoomMoveOperationResponse {
  success: boolean;
  message: string;
  data: RoomMoveResult;
}

export interface RoomMoveResult {
  roomMoveHistoryId: string;
  bookingId: string;
  bookingNumber: string;
  bookingStatus: string;
  oldRoomNumber: string;
  newRoomNumber: string;
  oldAssignmentStatus: string;
  newAssignmentStatus: string;
  oldRoomStatusAfterMove: string;
  newRoomStatusAfterMove: string;
  movedOnUtc: string;
  rowVersion?: string | null;
}

export interface RoomMoveHistoryResponse {
  bookingId: string;
  bookingNumber: string;
  items: RoomMoveHistoryItem[];
}

export interface RoomMoveHistoryItem {
  roomMoveHistoryId: string;
  oldRoomNumber: string;
  newRoomNumber: string;
  oldRoomTypeName: string;
  newRoomTypeName: string;
  moveReason: string;
  moveRemarks?: string | null;
  movedOnUtc: string;
  movedByUserName?: string | null;
  oldRoomStatusAfterMove: string;
  newRoomStatusAfterMove: string;
  rateDifferenceAmount: number;
  chargeAmount: number;
  refundAmount: number;
  currencyCode: string;
}
