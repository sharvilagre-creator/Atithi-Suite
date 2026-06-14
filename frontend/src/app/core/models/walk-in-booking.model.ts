export type WalkInBookingAction = 'SaveAsReservation' | 'ConfirmBooking' | 'ConfirmAndCheckIn';
export type WalkInPaymentOption = 'PayNow' | 'PayAtHotel' | 'NoPayment';
export type WalkInPaymentMode = 'Cash' | 'Card' | 'UPI' | 'BankTransfer' | 'PaymentGateway' | 'PayAtHotel';

export interface WalkInAvailabilityRequest {
  hotelId: string;
  checkInDate: string;
  checkoutDate: string;
  adults: number;
  children: number;
  infants: number;
  roomTypeId: string;
  ratePlanId?: string | null;
  roomHoldToken?: string | null;
}

export interface WalkInAvailabilityResponse {
  hotelId: string;
  checkInDate: string;
  checkoutDate: string;
  nights: number;
  roomTypeId: string;
  ratePlanId?: string | null;
  availableRooms: WalkInAssignableRoom[];
  message: string;
}

export interface WalkInAssignableRoom {
  roomId: string;
  roomTypeId: string;
  roomNumber: string;
  roomDisplayName: string;
  roomTypeName: string;
  bedTypeName?: string | null;
  floorName?: string | null;
  buildingName?: string | null;
  occupancyStatus: string;
  housekeepingStatus: string;
  maintenanceStatus: string;
  operationalStatus: string;
  isAvailableForBooking: boolean;
}

export interface WalkInQuoteRequest {
  hotelId: string;
  checkInDate: string;
  checkoutDate: string;
  adults: number;
  children: number;
  infants: number;
  roomTypeId: string;
  ratePlanId: string;
  roomId?: string | null;
  roomHoldId?: string | null;
  roomHoldToken?: string | null;
  roomHolds?: WalkInRoomHoldInput[];
  extraBedRequired: boolean;
  extraBedCount: number;
  roomLines?: WalkInBookingRoomLineInput[];
  paymentOption: WalkInPaymentOption;
}

export interface WalkInQuoteResponse {
  quoteId: string;
  quoteToken: string;
  quoteIssuedOnUtc: string;
  quoteExpiresOnUtc: string;
  roomHoldId?: string | null;
  roomHoldToken?: string | null;
  roomHoldExpiresOnUtc?: string | null;
  roomHolds?: WalkInRoomHold[];
  currencyCode: string;
  roomCharges: number;
  extraAdultCharge: number;
  extraChildCharge: number;
  extraBedCharge: number;
  discount: number;
  tax: number;
  grandTotal: number;
  advanceRequired: number;
  paidAmount: number;
  balanceAmount: number;
  dailyRates: WalkInDailyRate[];
  roomLines?: WalkInQuoteRoomLine[];
}

export interface WalkInRoomHoldInput {
  roomId: string;
  holdId?: string | null;
  holdToken?: string | null;
}

export interface WalkInRoomHold {
  roomId: string;
  holdId: string;
  holdToken: string;
  expiresOnUtc: string;
}

export interface WalkInQuoteRoomLine {
  lineNumber: number;
  roomTypeId: string;
  ratePlanId: string;
  rooms: number;
  adults: number;
  children: number;
  extraBeds: number;
  roomCharges: number;
  extraAdultCharge: number;
  extraChildCharge: number;
  extraBedCharge: number;
  discount: number;
  tax: number;
  lineTotal: number;
  dailyRates: WalkInDailyRate[];
}

export interface WalkInDailyRate {
  stayDate: string;
  roomRate: number;
  taxAmount: number;
  totalAmount: number;
}

export interface WalkInBookingRequest {
  hotelId: string;
  quoteId?: string | null;
  quoteToken?: string | null;
  bookingType: 'WalkIn';
  bookingSourceId: number;
  checkInDate: string;
  checkInTime?: string | null;
  checkoutDate: string;
  adults: number;
  children: number;
  infants: number;
  roomTypeId: string;
  ratePlanId: string;
  roomId?: string | null;
  roomHoldId?: string | null;
  roomHoldToken?: string | null;
  roomHolds?: WalkInRoomHoldInput[];
  extraBedRequired: boolean;
  extraBedCount: number;
  roomLines?: WalkInBookingRoomLineInput[];
  guest: WalkInGuestInput;
  payment: WalkInPaymentInput;
  vehicleNumber?: string | null;
  specialRequest?: string | null;
  action: WalkInBookingAction;
}

export interface WalkInBookingRoomLineInput {
  lineNumber: number;
  roomTypeId: string;
  ratePlanId: string;
  roomId: string;
  adults: number;
  children: number;
  infants: number;
  extraBedRequired: boolean;
  extraBedCount: number;
  roomPreference?: string | null;
}

export interface WalkInGuestInput {
  customerId?: string | null;
  guestId?: string | null;
  customerTypeId: number;
  guestTypeId: number;
  guestCategoryId?: number | null;
  firstName: string;
  lastName?: string | null;
  mobileNumber: string;
  email?: string | null;
  gender?: string | null;
  dateOfBirth?: string | null;
  nationality?: string | null;
  addressLine?: string | null;
  city?: string | null;
  state?: string | null;
  country?: string | null;
  postalCode?: string | null;
  documentTypeId?: number | null;
  documentNumber?: string | null;
  documentFileName?: string | null;
  documentFileUrl?: string | null;
  documentFileStoragePath?: string | null;
  remarks?: string | null;
}

export interface WalkInDocumentUploadResponse {
  fileName: string;
  fileUrl: string;
  fileStoragePath: string;
  contentType: string;
  fileSizeInBytes: number;
}

export interface WalkInPaymentInput {
  paymentOption: WalkInPaymentOption;
  paymentMethodId?: number | null;
  paymentMode: WalkInPaymentMode;
  paymentAmount: number;
  depositAmount: number;
  transactionReference?: string | null;
  remarks?: string | null;
}

export interface WalkInBookingResponse {
  bookingId: string;
  bookingNumber: string;
  hotelId: string;
  guestId: string;
  customerId: string;
  roomId?: string | null;
  roomNumber?: string | null;
  guestName: string;
  checkInDate: string;
  checkoutDate: string;
  nights: number;
  currencyCode: string;
  grandTotal: number;
  paidAmount: number;
  balanceAmount: number;
  paymentStatus: string;
  bookingStatus: string;
  viewUrl: string;
  message: string;
}

export interface WalkInGuestSearchResult {
  customerId?: string | null;
  guestId: string;
  firstName: string;
  lastName?: string | null;
  mobileNumber?: string | null;
  email?: string | null;
  gender?: string | null;
  dateOfBirth?: string | null;
  nationality?: string | null;
  addressLine?: string | null;
  city?: string | null;
  state?: string | null;
  country?: string | null;
  postalCode?: string | null;
  isBlacklisted: boolean;
  blacklistReason?: string | null;
  documents: WalkInGuestDocumentSummary[];
}

export interface WalkInGuestDocumentSummary {
  id: string;
  documentTypeId: number;
  maskedDocumentNumber: string;
  status: string;
}
