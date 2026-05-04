export type BookingStatus = 'Pending' | 'Confirmed' | 'Cancelled' | 'Refunded';

export interface CreateBookingRequest {
  roomTypeId: string;
  checkIn: string;
  checkOut: string;
  guestCount: number;
}

export interface BookingDraft {
  hotelId: string;
  hotelName: string;
  roomTypeId: string;
  roomTypeName: string;
  checkIn: string;
  checkOut: string;
  guestCount: number;
  basePricePerNight: number;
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
