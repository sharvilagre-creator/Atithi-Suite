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
