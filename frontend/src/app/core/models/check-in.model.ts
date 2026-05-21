export interface CheckInListQuery {
  hotelId?: string | null;
  date?: string | null;
  status?: string | null;
  arrivalDate?: string | null;
  bookingStatus?: string | null;
  paymentStatus?: string | null;
  roomAssigned?: string | null;
  search?: string | null;
  pageNumber?: number | null;
  pageSize?: number | null;
  mode?: 'check-in' | 'assignment' | string | null;
}

export interface ArrivalSummary {
  arrivals: number;
  roomAssigned: number;
  pendingAssignment: number;
  pendingPayment: number;
}

export interface ArrivalListResponse {
  hotelId: string;
  arrivalDate: string;
  summary: ArrivalSummary;
  items: ArrivalBooking[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export interface ArrivalBooking {
  bookingId: string;
  bookingNumber: string;
  hotelId: string;
  hotelName: string;
  bookingStatus: string;
  paymentStatus: string;
  checkInDate: string;
  checkoutDate: string;
  nights: number;
  adults: number;
  children: number;
  totalRooms: number;
  customerName: string;
  customerMobile?: string | null;
  primaryGuestName: string;
  primaryGuestMobile?: string | null;
  roomTypeNames: string;
  assignedRoomNumbers: string;
  requiredRooms: number;
  assignedRooms: number;
  grandTotalAmount: number;
  paidAmount: number;
  balanceAmount: number;
  idProofStatus: string;
  roomAssignmentStatus: string;
  expectedArrivalTime?: string | null;
  canAssignRoom: boolean;
  canCheckIn: boolean;
  canCollectPayment: boolean;
  canPrintRegistrationCard: boolean;
  rowVersion?: string | null;
  confirmedOnUtc?: string | null;
  checkedInOnUtc?: string | null;
}

export interface RoomAssignmentOptions {
  booking: ArrivalBooking;
  roomLines: BookingRoomLineAssignment[];
  rooms: AssignableRoom[];
}

export interface BookingRoomLineAssignment {
  bookingRoomLineId: string;
  lineNumber: number;
  roomTypeId: string;
  roomTypeName: string;
  ratePlanId: string;
  ratePlanName: string;
  numberOfRooms: number;
  assignedRooms: number;
  assignments: AssignedRoom[];
}

export interface AssignedRoom {
  assignmentId: string;
  roomId: string;
  roomNumber: string;
  floorName?: string | null;
  buildingName?: string | null;
  assignmentStatus: string;
  assignedOnUtc: string;
}

export interface AssignableRoom {
  roomId: string;
  roomTypeId: string;
  roomNumber: string;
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

export interface AssignRoomRequest {
  bookingRoomLineId?: string | null;
  roomId: string;
  guestId?: string | null;
  assignedFromDate?: string | null;
  assignedToDate?: string | null;
  replaceExistingAssignment: boolean;
  overrideHousekeeping: boolean;
  remarks?: string | null;
}

export interface ReleaseRoomAssignmentRequest {
  reason?: string | null;
  remarks?: string | null;
}

export interface CheckInRequest {
  bookingRoomLineId?: string | null;
  roomId?: string | null;
  bookingRowVersion?: string | null;
  guestDocumentsVerified: boolean;
  identityVerified?: boolean;
  paymentVerified?: boolean;
  balanceAllowed?: boolean;
  balanceAllowedReason?: string | null;
  vehicleNumber?: string | null;
  guestSignatureUrl?: string | null;
  overrideHousekeeping: boolean;
  remarks?: string | null;
}

export interface RoomAssignmentResponse {
  bookingId: string;
  bookingNumber: string;
  bookingStatus: string;
  assignmentId?: string | null;
  roomNumber: string;
  assignmentStatus: string;
  assignedRooms: number;
  requiredRooms: number;
  message: string;
}

export interface CheckInResponse {
  bookingId: string;
  bookingNumber: string;
  bookingStatus: string;
  checkedInOnUtc: string;
  assignedRoomNumbers: string;
  rowVersion?: string | null;
  registrationCardAvailable: boolean;
  message: string;
}

export interface OperationResponse {
  success: boolean;
  message: string;
}

export interface CheckInReadinessIssue {
  code: string;
  message: string;
  severity: string;
  canOverride: boolean;
  requiredPermission?: string | null;
}

export interface CheckInChecklistItem {
  code: string;
  label: string;
  status: string;
  message?: string | null;
}

export interface CheckInReadiness {
  bookingId: string;
  bookingNumber: string;
  canCheckIn: boolean;
  rowVersion?: string | null;
  issues: CheckInReadinessIssue[];
  warnings: CheckInReadinessIssue[];
  checklist: CheckInChecklistItem[];
}

export interface InHouseGuestsQuery {
  date?: string | null;
  roomTypeId?: string | null;
  floorId?: number | null;
  paymentStatus?: string | null;
  search?: string | null;
  pageNumber?: number | null;
  pageSize?: number | null;
}

export interface InHouseGuest {
  bookingId: string;
  bookingNumber: string;
  guestName: string;
  mobileNumber?: string | null;
  roomNumbers: string;
  roomTypeNames: string;
  floorNames: string;
  actualCheckInOnUtc?: string | null;
  checkInDate: string;
  checkoutDate: string;
  nights: number;
  paymentStatus: string;
  balanceAmount: number;
  folioBalanceAmount?: number | null;
  canCollectPayment: boolean;
  canViewFolio?: boolean;
  canPostCharge?: boolean;
  canRoomMove: boolean;
  canExtendStay: boolean;
  canCheckout: boolean;
}

export interface InHouseGuestsResponse {
  hotelId: string;
  date: string;
  items: InHouseGuest[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export interface RegistrationCard {
  hotelName: string;
  hotelAddress: string;
  bookingNumber: string;
  guestName: string;
  mobileNumber?: string | null;
  email?: string | null;
  documentType?: string | null;
  documentNumber?: string | null;
  roomNumbers: string;
  roomTypeNames: string;
  actualCheckInOnUtc?: string | null;
  checkoutDate: string;
  adults: number;
  children: number;
  grandTotalAmount: number;
  paidAmount: number;
  balanceAmount: number;
  paymentStatus: string;
  currencyCode: string;
  termsAndConditions: string;
}
