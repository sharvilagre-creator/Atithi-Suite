export interface CheckInListQuery {
  hotelId?: string | null;
  date?: string | null;
  status?: string | null;
  search?: string | null;
  mode?: 'check-in' | 'assignment' | string | null;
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
  assignedOnUtc: string;
}

export interface AssignableRoom {
  roomId: string;
  roomTypeId: string;
  roomNumber: string;
  roomTypeName: string;
  floorName?: string | null;
  buildingName?: string | null;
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
  replaceExistingAssignment: boolean;
  overrideHousekeeping: boolean;
  remarks?: string | null;
}

export interface CheckInRequest {
  bookingRoomLineId?: string | null;
  roomId?: string | null;
  guestDocumentsVerified: boolean;
  overrideHousekeeping: boolean;
  remarks?: string | null;
}

export interface RoomAssignmentResponse {
  bookingId: string;
  bookingNumber: string;
  bookingStatus: string;
  roomNumber: string;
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
  message: string;
}
