export type BookingType =
  | 'Online'
  | 'WalkIn'
  | 'Phone'
  | 'Corporate'
  | 'TravelAgent'
  | 'OTA'
  | 'StaffBooking';

export type BookingStatus =
  | 'Draft'
  | 'PendingPayment'
  | 'Hold'
  | 'Confirmed'
  | 'Cancelled'
  | 'CheckedIn'
  | 'CheckedOut'
  | 'NoShow'
  | 'Failed'
  | 'Expired';

export type BookingPaymentStatus =
  | 'Unpaid'
  | 'PartiallyPaid'
  | 'Paid'
  | 'RefundDue'
  | 'Refunded'
  | 'Failed';

export type BookingPaymentOption =
  | 'PayNow'
  | 'PayAtHotel'
  | 'Hold'
  | 'CorporateCredit'
  | 'TravelAgentCredit'
  | 'NoPayment';

export type BookingPaymentMode =
  | 'Cash'
  | 'Card'
  | 'UPI'
  | 'BankTransfer'
  | 'PaymentGateway'
  | 'PayAtHotel'
  | 'CorporateCredit'
  | 'TravelAgentCredit';

export type BookingAction =
  | 'SaveDraft'
  | 'HoldBooking'
  | 'ConfirmBooking'
  | 'ConfirmAndCheckIn';

export interface NewReservationRequest {
  hotelId: string;
  quoteId?: string | null;
  availabilityOptionId?: string | null;
  bookingType: BookingType;
  bookingSourceId: number;
  corporateCustomerId?: string | null;
  travelAgentId?: string | null;
  sourceReferenceNumber?: string | null;
  roomTypeId: string;
  ratePlanId: string;
  checkInDate: string;
  checkoutDate: string;
  expectedArrivalTime?: string | null;
  adults: number;
  children: number;
  infants: number;
  rooms: number;
  totalRooms: number;
  extraBeds: number;
  currencyCode: string;
  promoCodeId?: string | null;
  promoCode?: string | null;
  cancellationPolicyId?: number | null;
  noShowPolicyId?: number | null;
  paymentOption: BookingPaymentOption;
  customer: NewReservationCustomerInput;
  roomLines: NewReservationRoomLineInput[];
  guests: NewReservationGuestInput[];
  payment?: NewReservationPaymentInput | null;
  specialRequest?: string | null;
  specialRequests?: string | null;
  remarks?: string | null;
  bookingAction: BookingAction;
  confirmBooking: boolean;
  sendEmail: boolean;
  sendSms: boolean;
  sendWhatsApp: boolean;
  holdExpiresOnUtc?: string | null;
  assignedRoomId?: string | null;
}

export interface NewReservationCustomerInput {
  customerId?: string | null;
  customerTypeId: number;
  linkedUserId?: string | null;
  customerCode?: string | null;
  firstName?: string | null;
  lastName?: string | null;
  companyName?: string | null;
  phone?: string | null;
  mobileNumber: string;
  email?: string | null;
  taxRegistrationNumber?: string | null;
  billingName?: string | null;
  billingAddress?: string | null;
  idProofType?: string | null;
  idProofNumber?: string | null;
  isVip: boolean;
}

export interface NewReservationRoomLineInput {
  lineNumber: number;
  roomTypeId: string;
  ratePlanId: string;
  numberOfRooms: number;
  adults: number;
  children: number;
  extraBedRequired: boolean;
  extraBedCount: number;
  roomPreference?: string | null;
}

export interface NewReservationGuestInput {
  guestInputId: number;
  guestId?: string | null;
  guestTypeId: number;
  guestCategoryId?: number | null;
  roomLineIndex?: number;
  roomLineNumber?: number | null;
  firstName: string;
  lastName?: string | null;
  age?: number | null;
  gender?: string | null;
  dateOfBirth?: string | null;
  isPrimary: boolean;
  isPrimaryGuest: boolean;
  isBooker: boolean;
  isPayer: boolean;
  identityVerified: boolean;
  phone?: string | null;
  mobileNumber?: string | null;
  email?: string | null;
  nationality?: string | null;
  addressLine?: string | null;
  city?: string | null;
  state?: string | null;
  country?: string | null;
  postalCode?: string | null;
  isVip: boolean;
  preferences?: string | null;
  remarks?: string | null;
  documents: NewReservationGuestDocumentInput[];
}

export interface NewReservationGuestDocumentInput {
  guestInputId: number;
  guestId?: string | null;
  documentTypeId: number;
  documentNumber: string;
  issuingCountry?: string | null;
  issueDate?: string | null;
  expiryDate?: string | null;
  fileName?: string | null;
  fileUrl?: string | null;
  fileStoragePath?: string | null;
  isVerified: boolean;
  verifiedBy?: string | null;
  verifiedOnUtc?: string | null;
}

export interface NewReservationPaymentInput {
  paymentStatus: 'Pending' | 'Success' | 'Failed' | 'Cancelled' | 'Refunded' | 'Partial' | BookingPaymentStatus;
  paymentMethodId?: number | null;
  amount?: number;
  paymentType: 'Advance' | 'BookingPayment' | 'BalancePayment' | 'Refund' | 'Deposit' | 'Adjustment';
  paymentDirection: 'In' | 'Out';
  paymentAmount: number;
  currencyCode: string;
  paymentMode: BookingPaymentMode;
  receiptNumber?: string | null;
  transactionReference?: string | null;
  gatewayTransactionId?: string | null;
  paidOnUtc?: string | null;
  remarks?: string | null;
}

export interface ConfirmReservationRequest {
  paymentStatus?: BookingPaymentStatus | 'Partial';
  paymentMethodId?: number | null;
  amountPaid?: number;
  transactionReference?: string | null;
  payment?: NewReservationPaymentInput | null;
  remarks?: string | null;
  sourceAction?: string | null;
  confirmAndCheckIn?: boolean;
  assignedRoomId?: string | null;
}

export interface NewReservationResponse {
  bookingId: string;
  bookingNumber: string;
  hotelId: string;
  customerId: string;
  primaryGuestId?: string | null;
  status?: string;
  bookingStatus: BookingStatus | string;
  paymentStatus: BookingPaymentStatus | string;
  checkInDate: string;
  checkoutDate: string;
  nights?: number;
  totalNights: number;
  currencyCode: string;
  subTotalAmount: number;
  roomCharges?: number;
  extraAdultAmount?: number;
  extraChildAmount?: number;
  extraBedAmount?: number;
  discountAmount: number;
  taxAmount: number;
  grandTotalAmount: number;
  advanceRequiredAmount?: number;
  balanceAmount: number;
  amountPaid?: number;
  paidAmount: number;
  refundDueAmount: number;
  roomLines?: NewReservationRoomLineResponse[];
  guests?: NewReservationGuestResponse[];
  payments?: NewReservationPaymentResponse[];
  sendEmail?: boolean;
  sendSms?: boolean;
  sendWhatsApp?: boolean;
  holdExpiresOnUtc?: string | null;
  message: string;
}

export interface NewReservationRoomLineResponse {
  id: string;
  bookingRoomLineId?: string;
  lineNumber: number;
  roomTypeId: string;
  ratePlanId: string;
  numberOfRooms: number;
  lineTotalAmount: number;
}

export interface NewReservationGuestResponse {
  guestId: string;
  firstName: string;
  lastName?: string | null;
  isPrimary?: boolean;
  isPrimaryGuest: boolean;
  roomLineNumber?: number | null;
  documents?: NewReservationGuestDocumentResponse[];
}

export interface NewReservationGuestDocumentResponse {
  id: string;
  documentTypeId: number;
  maskedDocumentNumber: string;
  status: string;
}

export interface NewReservationPaymentResponse {
  id?: string;
  bookingPaymentId?: string;
  paymentStatus: string;
  paymentType?: string;
  paymentMode?: string;
  amount?: number;
  paymentAmount: number;
  transactionReference?: string | null;
}

export interface ConfirmReservationResponse {
  bookingId: string;
  bookingNumber: string;
  status?: string;
  bookingStatus: BookingStatus | string;
  paymentStatus: BookingPaymentStatus | string;
  amountPaid?: number;
  paidAmount: number;
  balanceAmount: number;
  message: string;
}
