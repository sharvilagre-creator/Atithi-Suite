import type { PagedResult } from './api.model';

export interface CustomerApiError {
  message: string;
  errors?: Record<string, string[]>;
}

export type CustomerPagedResult<T> = PagedResult<T>;

export interface PublicHotelSearchQuery {
  destination?: string | null;
  checkInDate?: string | null;
  checkoutDate?: string | null;
  adults: number;
  children?: number | null;
  rooms: number;
  minPrice?: number | null;
  maxPrice?: number | null;
  amenities?: string[];
  propertyTypes?: string[];
  sort?: string | null;
  page?: number;
  pageSize?: number;
}

export interface PublicHotelSummary {
  hotelId: string;
  hotelName: string;
  description?: string | null;
  city?: string | null;
  state?: string | null;
  country?: string | null;
  starRating?: number | null;
  currencyCode: string;
  lowestPricePerNight: number;
  imageUrls: string[];
  amenities: string[];
  payAtHotelAvailable: boolean;
  onlinePaymentAvailable: boolean;
}

export interface PublicHotelDetail extends PublicHotelSummary {
  address?: CustomerAddress | null;
  checkInTime: string;
  checkOutTime: string;
  roomTypes: PublicRoomType[];
  policies: string[];
}

export interface CustomerAddress {
  addressLine1?: string | null;
  addressLine2?: string | null;
  city?: string | null;
  state?: string | null;
  country?: string | null;
  postalCode?: string | null;
  latitude?: number | null;
  longitude?: number | null;
}

export interface PublicRoomType {
  roomTypeId: string;
  hotelId: string;
  roomTypeName: string;
  description?: string | null;
  baseOccupancy: number;
  maxOccupancy: number;
  maxAdults: number;
  maxChildren: number;
  baseRate: number;
  availableRooms: number;
  imageUrls: string[];
  amenities: string[];
  ratePlans: PublicRatePlan[];
}

export interface PublicRatePlan {
  ratePlanId: string;
  ratePlanName: string;
  description?: string | null;
  isRefundable: boolean;
  payAtHotelAllowed: boolean;
  onlinePaymentRequired: boolean;
  minimumStayNights?: number | null;
  maximumStayNights?: number | null;
  cancellationPolicy?: CustomerPolicySummary | null;
}

export interface CustomerAvailabilitySearchRequest {
  hotelId: string;
  checkInDate: string;
  checkoutDate: string;
  adults: number;
  children?: number | null;
  rooms: number;
  roomTypeId?: string | null;
  ratePlanId?: string | null;
  promoCode?: string | null;
}

export interface CustomerAvailabilitySearchResponse {
  hotelId: string;
  checkInDate: string;
  checkoutDate: string;
  nights: number;
  roomsRequested: number;
  adults: number;
  children: number;
  currencyCode: string;
  promo?: CustomerPromoSummary | null;
  options: CustomerAvailabilityOption[];
  message: string;
}

export interface CustomerBookingQuoteRequest extends CustomerAvailabilitySearchRequest {
  roomTypeId: string;
  ratePlanId: string;
  extraBeds?: number | null;
  availabilityOptionId?: string | null;
}

export interface CustomerAvailabilityOption {
  optionId: string;
  quoteId: string;
  hotelId: string;
  roomTypeId: string;
  roomTypeName: string;
  ratePlanId: string;
  ratePlanName: string;
  availableRooms: number;
  nights: number;
  rooms: number;
  adults: number;
  children: number;
  extraBeds: number;
  currencyCode: string;
  roomCharges: number;
  discountAmount: number;
  taxAmount: number;
  grandTotalAmount: number;
  advanceRequiredAmount: number;
  balanceAmount: number;
  cancellationPolicy?: CustomerPolicySummary | null;
  noShowPolicy?: CustomerPolicySummary | null;
  promo?: CustomerPromoSummary | null;
}

export interface CustomerPolicySummary {
  policyId?: number | null;
  policyName: string;
  summary: string;
  refundAllowed: boolean;
  freeCancellationBeforeHours: number;
  chargeType: string;
  chargeValue: number;
}

export interface CustomerPromoSummary {
  code: string;
  applied: boolean;
  discountType?: string | null;
  discountValue?: number | null;
  discountAmount: number;
  message: string;
}

export interface CustomerBookingCreateRequest {
  hotelId: string;
  roomTypeId: string;
  ratePlanId: string;
  availabilityOptionId?: string | null;
  quoteToken?: string | null;
  checkInDate: string;
  checkoutDate: string;
  adults: number;
  children?: number | null;
  infants?: number | null;
  rooms: number;
  extraBeds?: number | null;
  promoCode?: string | null;
  paymentOption: 'PayNow' | 'PayAtHotel';
  gatewayProviderCode?: string | null;
  idempotencyKey?: string | null;
  termsAccepted?: boolean;
  guest: CustomerGuestInput;
  additionalGuests?: CustomerAdditionalGuestInput[];
  specialRequests?: string | null;
  sendEmail?: boolean;
  sendSms?: boolean;
  sendWhatsApp?: boolean;
}

export interface CustomerGuestInput {
  firstName: string;
  lastName?: string | null;
  email?: string | null;
  mobileNumber: string;
  idProofType?: string | null;
  idProofNumber?: string | null;
}

export interface CustomerAdditionalGuestInput {
  firstName: string;
  lastName?: string | null;
  age?: number | null;
  gender?: string | null;
  nationality?: string | null;
}

export interface CustomerBookingListQuery {
  status?: string | null;
  fromDate?: string | null;
  toDate?: string | null;
  page?: number;
  pageSize?: number;
}

export interface CustomerBookingSummary {
  bookingId: string;
  bookingNumber: string;
  hotelId: string;
  hotelName: string;
  roomTypeId?: string | null;
  roomTypeName: string;
  checkInDate: string;
  checkoutDate: string;
  nights: number;
  rooms: number;
  guests: number;
  bookingStatus: string;
  paymentStatus: string;
  currencyCode: string;
  grandTotalAmount: number;
  paidAmount: number;
  balanceAmount: number;
  refundDueAmount: number;
  heroImageUrl?: string | null;
  actions: CustomerBookingActionState[];
}

export interface CustomerBookingDetail extends CustomerBookingSummary {
  guestName?: string | null;
  guestEmail?: string | null;
  guestMobileNumber?: string | null;
  specialRequests?: string | null;
  rowVersion: string;
  roomLines: CustomerBookingRoom[];
  payments: CustomerPaymentHistory[];
  documents: CustomerDocument[];
}

export interface CustomerBookingResponse extends CustomerBookingDetail {
  message: string;
  paymentSession?: CustomerPaymentSession | null;
}

export interface CustomerBookingRoom {
  roomTypeId: string;
  roomTypeName: string;
  ratePlanId?: string | null;
  ratePlanName?: string | null;
  rooms: number;
  adults: number;
  children: number;
  lineTotalAmount: number;
}

export interface CustomerBookingActionState {
  action: string;
  allowed: boolean;
  reason?: string | null;
}

export interface CustomerCancellationQuoteRequest {
  cancellationReason?: string | null;
}

export interface CustomerCancellationQuote {
  bookingId: string;
  bookingNumber: string;
  bookingStatus: string;
  paymentStatus: string;
  grandTotalAmount: number;
  paidAmount: number;
  cancellationCharge: number;
  refundDueAmount: number;
  balanceToCollect: number;
  cancellationAllowed: boolean;
  denialReason?: string | null;
  rowVersion: string;
}

export interface CustomerCancelBookingRequest {
  rowVersion: string;
  cancellationReason?: string | null;
  cancellationRemarks?: string | null;
}

export interface CustomerPaymentInitiateRequest {
  paymentPurpose: string;
  gatewayProviderCode?: string | null;
  returnUrl?: string | null;
  cancelUrl?: string | null;
  idempotencyKey?: string | null;
}

export interface CustomerPaymentSession {
  paymentSessionId: string;
  bookingId: string;
  bookingNumber?: string | null;
  provider?: string | null;
  gatewayOrderId?: string | null;
  amountDue: number;
  amountInSubUnits: number;
  currencyCode: string;
  providerName: string;
  status: string;
  expiresOnUtc: string;
  checkoutOptions?: CustomerPaymentCheckoutOptions | null;
}

export interface CustomerPaymentCheckoutOptions {
  key: string;
  orderId: string;
  name: string;
  description: string;
  amount?: number;
  amountInSubUnits?: number;
  currencyCode?: string;
  prefill: CustomerPaymentCheckoutPrefill;
}

export interface CustomerPaymentCheckoutPrefill {
  name?: string | null;
  email?: string | null;
  contact?: string | null;
}

export interface BookingPaymentStatus {
  bookingId: string;
  bookingStatus: string;
  paymentStatus: string;
  paymentSessionId?: string | null;
  paymentSessionStatus?: string | null;
  holdExpiresOnUtc?: string | null;
}

export interface CustomerPaymentConfirmRequest {
  paymentSessionId: string;
  providerPaymentId?: string | null;
  providerOrderId?: string | null;
  providerSignature?: string | null;
}

export interface CustomerPaymentHistory {
  paymentId: string;
  receiptNumber?: string | null;
  paymentType: string;
  paymentMode: string;
  amount: number;
  currencyCode: string;
  paymentStatus: string;
  paidOnUtc?: string | null;
  maskedTransactionReference?: string | null;
}

export interface CustomerDocument {
  documentId?: string | null;
  bookingId?: string | null;
  documentType: string;
  displayName: string;
  status: string;
  downloadUrl?: string | null;
  uploadedOnUtc?: string | null;
}

export interface CustomerInvoice {
  invoiceId: string;
  bookingId: string;
  invoiceNumber: string;
  invoiceDateUtc: string;
  currencyCode: string;
  grandTotalAmount: number;
  paidAmount: number;
  balanceAmount: number;
  invoiceStatus: string;
  downloadUrl?: string | null;
}

export interface CustomerReceipt {
  paymentId: string;
  bookingId: string;
  bookingNumber: string;
  receiptNumber?: string | null;
  amount: number;
  currencyCode: string;
  paymentStatus: string;
  paidOnUtc?: string | null;
}

export interface CustomerProfile {
  customerId?: string | null;
  userId: string;
  firstName?: string | null;
  lastName?: string | null;
  email?: string | null;
  mobileNumber?: string | null;
  preferredCurrency: string;
  address?: CustomerAddress | null;
}

export interface CustomerProfileUpdateRequest {
  firstName?: string | null;
  lastName?: string | null;
  email?: string | null;
  mobileNumber?: string | null;
  preferredCurrency: string;
  address?: CustomerAddress | null;
}

export interface CustomerIdProofUploadResponse {
  documentId: string;
  bookingId: string;
  documentType: string;
  displayName: string;
  status: string;
  uploadedOnUtc: string;
}
