export type BookingPlannerView = 'today' | 'day' | 'week' | 'month' | 'room-rack' | 'list';

export interface BookingPlannerQuery {
  fromDate: string;
  toDate: string;
  view: BookingPlannerView;
  roomTypeId?: string | null;
  floorId?: number | null;
  bookingStatus?: string | null;
  paymentStatus?: string | null;
  bookingSourceId?: number | null;
  search?: string | null;
}

export interface BookingPlannerResponse {
  hotelId: string;
  fromDate: string;
  toDate: string;
  view: BookingPlannerView;
  rooms: BookingPlannerRoom[];
  bookings: BookingPlannerBooking[];
  roomBlocks: BookingPlannerBlock[];
  maintenanceBlocks: BookingPlannerBlock[];
  dailySummaries: BookingPlannerDailySummary[];
  summary: BookingPlannerSummary;
}

export interface BookingPlannerDaySummaryResponse {
  hotelId: string;
  date: string;
  summary: BookingPlannerSummary;
  arrivals: BookingPlannerBooking[];
  departures: BookingPlannerBooking[];
  inHouseGuests: BookingPlannerBooking[];
  rooms: BookingPlannerRoomStatus[];
}

export interface BookingPlannerMonthSummaryResponse {
  hotelId: string;
  year: number;
  month: number;
  fromDate: string;
  toDate: string;
  summary: BookingPlannerSummary;
  dailySummaries: BookingPlannerDailySummary[];
}

export interface BookingPlannerRoom {
  roomId: string;
  roomNumber: string;
  roomTypeId: string;
  roomTypeName: string;
  bedTypeCode?: string | null;
  buildingId?: number | null;
  buildingName?: string | null;
  floorId?: number | null;
  floorName?: string | null;
  occupancyStatus: string;
  housekeepingStatus: string;
  maintenanceStatus: string;
  operationalStatus: string;
  isAvailableForBooking: boolean;
  canAssign: boolean;
}

export interface BookingPlannerRoomStatus extends BookingPlannerRoom {
  currentBookingId?: string | null;
  currentBookingNumber?: string | null;
  currentGuestName?: string | null;
  currentCheckoutDate?: string | null;
  upcomingBookingId?: string | null;
  upcomingBookingNumber?: string | null;
  upcomingGuestName?: string | null;
  upcomingCheckInDate?: string | null;
}

export interface BookingPlannerBooking {
  bookingId: string;
  bookingRoomLineId?: string | null;
  roomAssignmentId?: string | null;
  bookingNumber: string;
  guestName: string;
  mobileNumber?: string | null;
  roomId?: string | null;
  roomNumber?: string | null;
  roomTypeId?: string | null;
  roomTypeName: string;
  checkInDate: string;
  checkoutDate: string;
  nights: number;
  bookingStatus: string;
  paymentStatus: string;
  grandTotalAmount: number;
  paidAmount: number;
  balanceAmount: number;
  bookingSourceId?: number | null;
  bookingSourceName?: string | null;
  bookingType?: string | null;
  specialRequest?: string | null;
  expectedArrivalTime?: string | null;
  assignmentStatus?: string | null;
  bookingRowVersion?: string | null;
  canDrag?: boolean;
  canResize?: boolean;
  canSplit?: boolean;
  canMerge?: boolean;
}

export interface BookingPlannerBlock {
  id: string;
  roomId: string;
  roomNumber: string;
  blockType: string;
  reason: string;
  description?: string | null;
  fromDate: string;
  toDate: string;
  blockStatus: string;
}

export interface BookingPlannerDailySummary {
  businessDate: string;
  totalBookings: number;
  arrivals: number;
  departures: number;
  inHouse: number;
  availableRooms: number;
  occupancyPercentage: number;
  revenue: number;
}

export interface BookingPlannerSummary {
  arrivals: number;
  departures: number;
  inHouse: number;
  availableRooms: number;
  blockedRooms: number;
  maintenanceRooms: number;
  occupancyPercentage: number;
  revenue: number;
}

export interface BookingPlannerWorkflowError {
  field?: string | null;
  message: string;
}

export interface BookingPlannerMovePreviewRequest {
  hotelId?: string | null;
  bookingId: string;
  roomAssignmentId: string;
  fromRoomId: string;
  toRoomId: string;
  oldCheckInDate: string;
  oldCheckoutDate: string;
  newCheckInDate: string;
  newCheckoutDate: string;
  bookingRowVersion: string;
}

export interface BookingPlannerMoveRequest {
  hotelId?: string | null;
  bookingId: string;
  roomAssignmentId: string;
  toRoomId: string;
  newCheckInDate: string;
  newCheckoutDate: string;
  reason: string;
  bookingRowVersion: string;
  previewToken?: string | null;
}

export interface BookingPlannerMovePreviewResponse {
  canMove: boolean;
  requiresConfirmation: boolean;
  requiresManagerApproval: boolean;
  movementType: 'RoomChange' | 'DateChange' | 'RoomAndDateChange' | string;
  oldTotalAmount: number;
  newTotalAmount: number;
  differenceAmount: number;
  paymentImpact: string;
  inventoryImpact: string;
  warnings: string[];
  errors: string[];
  previewToken?: string | null;
}

export interface BookingPlannerMoveResponse {
  success: boolean;
  message: string;
  data: {
    bookingId: string;
    bookingNumber: string;
    newRoomNumber: string;
    newCheckInDate: string;
    newCheckoutDate: string;
    newGrandTotal: number;
    paymentStatus: string;
    bookingRowVersion: string;
  };
}

export interface BookingPlannerResizePreviewRequest {
  hotelId?: string | null;
  bookingId: string;
  roomAssignmentId: string;
  oldCheckInDate: string;
  oldCheckoutDate: string;
  newCheckInDate: string;
  newCheckoutDate: string;
  bookingRowVersion: string;
}

export interface BookingPlannerResizeRequest {
  hotelId?: string | null;
  bookingId: string;
  roomAssignmentId: string;
  newCheckInDate: string;
  newCheckoutDate: string;
  reason: string;
  bookingRowVersion: string;
  previewToken?: string | null;
}

export interface BookingPlannerResizePreviewResponse {
  canResize: boolean;
  resizeType: 'ExtendStay' | 'ShortenStay' | 'EarlierCheckIn' | 'LaterCheckIn' | 'NoChange' | string;
  oldNights: number;
  newNights: number;
  oldTotalAmount: number;
  newTotalAmount: number;
  differenceAmount: number;
  inventoryAvailable: boolean;
  paymentImpact: string;
  warnings: string[];
  errors: string[];
  previewToken?: string | null;
}

export interface BookingPlannerResizeResponse {
  success: boolean;
  message: string;
  data: {
    bookingId: string;
    bookingNumber: string;
    newCheckInDate: string;
    newCheckoutDate: string;
    newNights: number;
    newGrandTotal: number;
    paymentStatus: string;
    bookingRowVersion: string;
  };
}

export interface BookingPlannerQuickViewResponse {
  bookingId: string;
  bookingNumber: string;
  guestName: string;
  bookingStatus: string;
  paymentStatus: string;
  checkInDate: string;
  checkoutDate: string;
  balanceAmount: number;
  bookingRowVersion: string;
  allowedActions: string[];
}

export interface BookingPlannerModificationHistoryItem {
  id: string;
  hotelId: string;
  bookingId: string;
  actionType: string;
  oldValueJson?: string | null;
  newValueJson?: string | null;
  reason?: string | null;
  modifiedBy?: string | null;
  modifiedByName?: string | null;
  modifiedOnUtc: string;
}

export interface BookingPlannerRoomSegment {
  roomAssignmentId?: string | null;
  roomNumber: string;
  fromDate: string;
  toDate: string;
}

export interface BookingPlannerRoomSplitPreviewRequest {
  hotelId?: string | null;
  currentRoomAssignmentId: string;
  splitDate: string;
  newRoomId: string;
  reason?: string;
  bookingRowVersion: string;
}

export interface BookingPlannerRoomSplitRequest extends BookingPlannerRoomSplitPreviewRequest {
  reason: string;
  previewToken?: string | null;
}

export interface BookingPlannerRoomSplitPreviewResponse {
  canSplit: boolean;
  splitDate: string;
  segments: BookingPlannerRoomSegment[];
  priceImpact: string;
  warnings: string[];
  errors: string[];
  previewToken?: string | null;
}

export interface BookingPlannerRoomSplitResponse {
  success: boolean;
  message: string;
  segments: BookingPlannerRoomSegment[];
}

export interface BookingPlannerRoomMergePreviewRequest {
  hotelId?: string | null;
  assignmentIds: string[];
  targetRoomId: string;
  reason?: string;
  bookingRowVersion: string;
}

export interface BookingPlannerRoomMergeRequest extends BookingPlannerRoomMergePreviewRequest {
  reason: string;
  previewToken?: string | null;
}

export interface BookingPlannerRoomMergePreviewResponse {
  canMerge: boolean;
  mergedFromDate: string;
  mergedToDate: string;
  targetRoomNumber: string;
  availabilityImpact: string;
  priceImpact: string;
  warnings: string[];
  errors: string[];
  previewToken?: string | null;
}

export interface BookingPlannerRoomMergeResponse {
  success: boolean;
  message: string;
  segment: BookingPlannerRoomSegment;
}

export interface BookingPlannerEmptyCellContext {
  roomId: string;
  roomNumber: string;
  roomTypeId: string;
  date: string;
}

export interface BookingPlannerDateHeaderContext {
  date: string;
  arrivals: number;
  departures: number;
  inHouse: number;
  revenue: number;
}
