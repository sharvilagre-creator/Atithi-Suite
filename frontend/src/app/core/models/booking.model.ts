export type BookingStatus =
  | 'Pending'
  | 'Hold'
  | 'PendingPayment'
  | 'Confirmed'
  | 'Failed'
  | 'Expired'
  | 'Cancelled'
  | 'Refunded';

export interface CreateBookingRequest {
  hotelId: string;
  roomTypeId: string;
  ratePlanId?: string | null;
  checkInDate: string;
  checkOutDate: string;
  adults: number;
  children?: number;
  rooms?: number;
  extraBeds?: number;
  promoCode?: string | null;
  availabilityOptionId?: string | null;
  quoteId?: string | null;
}

export interface BookingDraftRoomLine {
  lineId: string;
  roomTypeId: string;
  roomTypeName: string;
  ratePlanId?: string;
  ratePlanName?: string;
  rooms: number;
  adults: number;
  children?: number;
  extraBeds?: number;
  basePricePerNight: number;
  baseRate?: number;
  roomCharges?: number;
  tax?: number;
  discount?: number;
  totalAmount?: number;
  currencyCode?: string;
  availabilityOptionId?: string;
  quoteId?: string;
  roomImageUrl?: string;
  cancellationPolicySummary?: string;
  noShowPolicySummary?: string;
}

export interface BookingDraft {
  hotelId: string;
  hotelName: string;
  roomTypeId: string;
  roomTypeName: string;
  ratePlanId?: string;
  ratePlanName?: string;
  checkIn: string;
  checkOut: string;
  guestCount: number;
  basePricePerNight: number;
  rooms?: number;
  children?: number;
  baseRate?: number;
  tax?: number;
  discount?: number;
  totalAmount?: number;
  currencyCode?: string;
  promoCode?: string | null;
  availabilityOptionId?: string;
  quoteId?: string;
  extraBeds?: number;
  extraAdultAmount?: number;
  extraChildAmount?: number;
  extraBedAmount?: number;
  roomCharges?: number;
  advanceRequiredAmount?: number;
  balanceAmount?: number;
  cancellationPolicySummary?: string;
  noShowPolicySummary?: string;
  hotelImageUrl?: string;
  roomImageUrl?: string;
  location?: string;
  roomLines?: BookingDraftRoomLine[];
}

export interface BookingSummary {
  bookingId: string;
  bookingReference: string;
  hotelName: string;
  roomTypeName: string;
  checkIn: string;
  checkOut: string;
  totalNights: number;
  baseAmount: number;
  gstRate: number;
  gstAmount: number;
  totalAmount: number;
  status: BookingStatus;
  createdAt: string;
  hotelId?: string;
  roomTypeId?: string;
  hotelImageUrl?: string;
  location?: string;
  guestName?: string;
  guestEmail?: string;
  guestPhone?: string;
  guests?: number;
  rooms?: number;
  paymentMethod?: string;
  cancellationPolicy?: string;
  paymentStatus?: string;
  paymentSessionStatus?: string;
  holdExpiresOnUtc?: string;
  roomLines?: BookingDraftRoomLine[];
}

export interface PaymentInfo {
  paymentId: string;
  provider: string;
  transactionRef: string;
  amount: number;
  status: 'Pending' | 'Success' | 'Failed' | 'Refunded';
  paidAt?: string;
}

export interface BookingDetail extends BookingSummary {
  guestCount: number;
  hotelId: string;
  customerId: string;
  payment?: PaymentInfo;
}
