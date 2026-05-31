export interface PaymentSummary {
  bookingId: string;
  bookingNumber: string;
  hotelId: string;
  hotelName: string;
  guestName: string;
  mobileNumber?: string | null;
  checkInDate: string;
  checkoutDate: string;
  bookingStatus: string;
  paymentStatus: string;
  currencyCode: string;
  grandTotalAmount: number;
  paidAmount: number;
  balanceAmount: number;
  refundDueAmount: number;
  rowVersion: string;
}

export interface CollectPaymentRequest {
  paymentType: 'Advance' | 'BookingPayment' | 'BalancePayment' | 'Deposit' | 'Adjustment';
  paymentMethodId: number;
  paymentMode: PaymentMode;
  paymentAmount: number;
  currencyCode: string;
  transactionReference?: string | null;
  gatewayTransactionId?: string | null;
  paidOnUtc: string;
  languageCode?: string | null;
  remarks?: string | null;
  bookingRowVersion: string;
}

export type PaymentMode =
  | 'Cash'
  | 'Card'
  | 'UPI'
  | 'BankTransfer'
  | 'PaymentGateway'
  | 'PayAtHotel'
  | 'CorporateCredit'
  | 'TravelAgentCredit';

export interface PaymentActionResponse<T> {
  success: boolean;
  message: string;
  data: T;
}

export interface CollectPaymentResponse {
  paymentId: string;
  receiptNumber: string;
  bookingNumber: string;
  languageCode?: string;
  paidAmount: number;
  balanceAmount: number;
  refundDueAmount: number;
  paymentStatus: string;
  rowVersion: string;
}

export interface BookingPaymentsResponse {
  bookingId: string;
  items: BookingPaymentHistoryItem[];
}

export interface BookingPaymentHistoryItem {
  paymentId: string;
  receiptNumber?: string | null;
  paymentType: string;
  paymentDirection: 'In' | 'Out';
  paymentMethodId?: number | null;
  paymentMethodName?: string | null;
  paymentMode: string;
  paymentAmount: number;
  currencyCode: string;
  languageCode?: string;
  paymentStatus: string;
  paidOnUtc?: string | null;
  transactionReference?: string | null;
  gatewayTransactionId?: string | null;
  remarks?: string | null;
  createdByName?: string | null;
}

export interface PaymentReceipt {
  paymentId: string;
  receiptNumber: string;
  receiptType: string;
  bookingNumber: string;
  guestName: string;
  hotelName: string;
  languageCode?: string;
  labels?: Record<string, string>;
  amount: number;
  currencyCode: string;
  paymentType: string;
  paymentDirection: string;
  paymentMode: string;
  paymentMethodName?: string | null;
  transactionReference?: string | null;
  gatewayTransactionId?: string | null;
  paidOnUtc?: string | null;
  remarks?: string | null;
  isTaxInvoice: boolean;
}

export interface BookingPaymentDueFilter {
  bookingStatus?: string | null;
  paymentStatus?: string | null;
  checkInFrom?: string | null;
  checkInTo?: string | null;
  search?: string | null;
  page?: number;
  pageSize?: number;
}

export interface BookingPaymentDueListResponse {
  hotelId: string;
  items: BookingPaymentDueItem[];
  totalCount: number;
}

export interface BookingPaymentDueItem {
  bookingId: string;
  bookingNumber: string;
  guestName: string;
  mobileNumber?: string | null;
  checkInDate: string;
  checkoutDate: string;
  grandTotalAmount: number;
  paidAmount: number;
  balanceAmount: number;
  bookingStatus: string;
  paymentStatus: string;
  rowVersion: string;
}

export interface PaymentHistoryFilter {
  dateFrom?: string | null;
  dateTo?: string | null;
  paymentType?: string | null;
  paymentMethodId?: number | null;
  paymentStatus?: string | null;
  paymentDirection?: string | null;
  bookingNumber?: string | null;
  guestName?: string | null;
  mobileNumber?: string | null;
  receiptNumber?: string | null;
  transactionReference?: string | null;
  page?: number;
  pageSize?: number;
}

export interface PaymentHistoryResponse {
  hotelId: string;
  items: HotelPaymentHistoryItem[];
  totalCount: number;
}

export interface HotelPaymentHistoryItem {
  paymentId: string;
  receiptNumber?: string | null;
  bookingNumber: string;
  guestName: string;
  paymentType: string;
  paymentDirection: string;
  paymentMethodName?: string | null;
  paymentAmount: number;
  currencyCode: string;
  languageCode?: string;
  paymentStatus: string;
  paidOnUtc?: string | null;
  transactionReference?: string | null;
  createdByName?: string | null;
}

export interface RefundDueFilter {
  cancellationFrom?: string | null;
  cancellationTo?: string | null;
  noShowFrom?: string | null;
  noShowTo?: string | null;
  bookingStatus?: string | null;
  search?: string | null;
  page?: number;
  pageSize?: number;
}

export interface RefundDueListResponse {
  hotelId: string;
  items: RefundDueBooking[];
  totalCount: number;
}

export interface RefundDueBooking {
  bookingId: string;
  bookingNumber: string;
  guestName: string;
  mobileNumber?: string | null;
  bookingStatus: string;
  paidAmount: number;
  chargeAmount: number;
  refundDueAmount: number;
  paymentStatus: string;
  rowVersion: string;
}

export interface ProcessRefundRequest {
  refundMethodId: number;
  paymentMode: PaymentMode;
  refundAmount: number;
  currencyCode: string;
  transactionReference?: string | null;
  gatewayTransactionId?: string | null;
  remarks?: string | null;
  bookingRowVersion: string;
}

export interface ProcessRefundResponse {
  paymentId: string;
  refundReceiptNumber: string;
  bookingNumber: string;
  refundDueAmount: number;
  paymentStatus: string;
  rowVersion: string;
}
