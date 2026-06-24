export type BookingOperationsDateType = 'CheckIn' | 'Checkout' | 'Created' | 'Stay' | 'Cancelled' | 'NoShow';
export type BookingOperationsSortDirection = 'asc' | 'desc';

export type BookingOperationsBookingStatus =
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

export type BookingOperationsPaymentStatus =
  | 'Unpaid'
  | 'PartiallyPaid'
  | 'Paid'
  | 'RefundDue'
  | 'Refunded'
  | 'Failed';

export interface BookingOperationsListQuery {
  dateType: BookingOperationsDateType;
  fromDate: string;
  toDate: string;
  bookingStatus?: BookingOperationsBookingStatus | string | null;
  paymentStatus?: BookingOperationsPaymentStatus | string | null;
  bookingSourceId?: number | null;
  bookingType?: string | null;
  roomTypeId?: string | null;
  customerTypeId?: number | null;
  search?: string | null;
  pageNumber?: number;
  pageSize?: number;
  sortBy?: string | null;
  sortDirection?: BookingOperationsSortDirection;
}

export interface BookingOperationsPagedResponse {
  items: BookingOperationsListRow[];
  summary: BookingOperationsSummary;
  pageNumber: number;
  pageSize: number;
  totalRecords: number;
}

export interface BookingOperationsListRow {
  bookingId: string;
  bookingNumber: string;
  primaryGuestName: string;
  mobileNumber?: string | null;
  email?: string | null;
  hotelId: string;
  hotelName: string;
  checkInDate: string;
  checkoutDate: string;
  totalNights: number;
  roomSummary: string;
  roomTypeSummary: string;
  roomNumberSummary?: string | null;
  bedTypeSummary?: string | null;
  rooms: number;
  adults: number;
  children: number;
  infants: number;
  roomChargesAmount?: number | null;
  extraChargesAmount?: number | null;
  taxAmount?: number | null;
  grandTotalAmount: number;
  paidAmount: number;
  balanceAmount: number;
  refundDueAmount: number;
  bookingSourceId?: number | null;
  bookingSourceName?: string | null;
  bookingType: string;
  bookingStatus: BookingOperationsBookingStatus | string;
  paymentStatus: BookingOperationsPaymentStatus | string;
  sourceReferenceNumber?: string | null;
  specialRequest?: string | null;
  createdOnUtc: string;
  rowVersion: string;
}

export interface BookingOperationsSummary {
  totalBookings: number;
  confirmed: number;
  checkedIn: number;
  cancelled: number;
  noShow: number;
  unpaid: number;
  partiallyPaid: number;
  totalRevenue: number;
  totalPaid: number;
  totalBalance: number;
}

export interface BookingOperationsDetail {
  booking: BookingOperationsHeader;
  customer?: BookingOperationsCustomer | null;
  primaryGuest?: BookingOperationsPrimaryGuest | null;
  guests: BookingOperationsGuest[];
  roomLines: BookingOperationsRoomLine[];
  roomAssignments: BookingOperationsRoomAssignment[];
  dailyRates: BookingOperationsDailyRate[];
  payments: BookingOperationsPayment[];
  documents: BookingOperationsDocument[];
  statusHistory: BookingOperationsStatusHistory[];
  permissions: BookingOperationsPermissions;
  actions?: BookingOperationsAction[];
}

export interface BookingOperationsHeader extends BookingOperationsListRow {
  subtotalAmount: number;
  discountAmount: number;
  taxAmount: number;
  currencyCode: string;
  expectedArrivalTime?: string | null;
  remarks?: string | null;
  vehicleNumber?: string | null;
  checkInRemarks?: string | null;
  createdByName?: string | null;
  lastModifiedOnUtc?: string | null;
  folioStatus?: string | null;
  invoiceStatus?: string | null;
  hasOtaSource?: boolean;
}

export interface BookingOperationsCustomer {
  customerId: string;
  customerTypeId?: number | null;
  customerTypeName?: string | null;
  customerCode?: string | null;
  firstName?: string | null;
  lastName?: string | null;
  companyName?: string | null;
  mobileNumber?: string | null;
  email?: string | null;
  taxRegistrationNumber?: string | null;
  billingName?: string | null;
  billingAddress?: string | null;
  isVip: boolean;
  isBlacklisted: boolean;
  rowVersion: string;
}

export interface BookingOperationsPrimaryGuest {
  guestId: string;
  guestName: string;
  mobileNumber?: string | null;
  identityVerified: boolean;
}

export interface BookingOperationsGuest {
  bookingGuestId: string;
  guestId: string;
  bookingRoomLineId?: string | null;
  guestTypeId?: number | null;
  guestCategoryId?: number | null;
  guestName: string;
  firstName?: string | null;
  lastName?: string | null;
  gender?: string | null;
  dateOfBirth?: string | null;
  mobileNumber?: string | null;
  email?: string | null;
  nationality?: string | null;
  addressLine?: string | null;
  city?: string | null;
  state?: string | null;
  country?: string | null;
  postalCode?: string | null;
  preferences?: string | null;
  remarks?: string | null;
  isPrimaryGuest: boolean;
  identityVerified: boolean;
  status: string;
}

export interface BookingOperationsRoomLine {
  bookingRoomLineId: string;
  lineNumber: number;
  roomTypeId: string;
  ratePlanId: string;
  roomTypeName: string;
  ratePlanName: string;
  numberOfRooms: number;
  adults: number;
  children: number;
  extraBedRequired: boolean;
  extraBedCount: number;
  roomPreference?: string | null;
  lineTotalAmount: number;
  lineStatus: string;
}

export interface BookingOperationsRoomAssignment {
  assignmentId: string;
  bookingId: string;
  bookingRoomLineId: string;
  roomId: string;
  guestId?: string | null;
  roomNumber: string;
  roomTypeName?: string | null;
  floorName?: string | null;
  guestName?: string | null;
  assignedFromDate?: string | null;
  assignedToDate?: string | null;
  assignmentStatus: string;
  assignedOnUtc: string;
  remarks?: string | null;
}

export interface BookingOperationsDailyRate {
  dailyRateId: string;
  bookingRoomLineId: string;
  stayDate: string;
  roomRate: number;
  extraAdultRate: number;
  extraChildRate: number;
  extraBedRate: number;
  discountAmount: number;
  taxPercentage: number;
  taxAmount: number;
  totalAmount: number;
}

export interface BookingOperationsPayment {
  paymentId: string;
  receiptNumber?: string | null;
  paymentType: string;
  paymentMode: string;
  paymentAmount: number;
  paymentStatus: string;
  transactionReference?: string | null;
  paidOnUtc?: string | null;
  remarks?: string | null;
}

export interface BookingOperationsDocument {
  documentId: string;
  guestId: string;
  documentTypeId?: number | null;
  documentTypeName?: string | null;
  documentNumber?: string | null;
  fileName?: string | null;
  fileUrl?: string | null;
  fileStoragePath?: string | null;
  verified: boolean;
  verifiedOnUtc?: string | null;
  status: string;
}

export interface BookingOperationsStatusHistory {
  id: string;
  oldStatus?: string | null;
  newStatus: string;
  reason?: string | null;
  remarks?: string | null;
  changedBy?: string | null;
  changedOnUtc: string;
  sourceAction?: string | null;
}

export interface BookingOperationsPermissions {
  canEdit: boolean;
  canEditNotes: boolean;
  canModifyStay: boolean;
  canModifyRate: boolean;
  canModifyRoomType?: boolean;
  canChangeRoom?: boolean;
  canAssignRoom?: boolean;
  canModifyGuest: boolean;
  canEditGuestIdentity: boolean;
  canModifyCustomer: boolean;
  canCollectPayment: boolean;
  canCheckIn?: boolean;
  canCheckout?: boolean;
  canCancel?: boolean;
  canMarkNoShow?: boolean;
  canPrintVoucher: boolean;
  canSendConfirmation: boolean;
  canViewFolio?: boolean;
  canViewInvoice?: boolean;
  canAddNote?: boolean;
  canViewHistory?: boolean;
}

export interface BookingOperationsAction {
  key: string;
  label: string;
  visible: boolean;
  enabled: boolean;
  reason?: string | null;
  permissionCode?: string | null;
  targetTab?: string | null;
  targetRoute?: string | null;
}

export interface BookingBasicEditRequest {
  rowVersion: string;
  sourceReferenceNumber?: string | null;
  specialRequest?: string | null;
  remarks?: string | null;
  expectedArrivalTime?: string | null;
}

export interface BookingCustomerEditRequest {
  bookingRowVersion: string;
  customerRowVersion: string;
  customerTypeId?: number | null;
  firstName?: string | null;
  lastName?: string | null;
  companyName?: string | null;
  mobileNumber?: string | null;
  email?: string | null;
  taxRegistrationNumber?: string | null;
  billingName?: string | null;
  billingAddress?: string | null;
  corporateCustomerId?: string | null;
  travelAgentId?: string | null;
  sourceReferenceNumber?: string | null;
}

export interface BookingGuestEditRequest {
  bookingRowVersion: string;
  vehicleNumber?: string | null;
  checkInRemarks?: string | null;
  guests: BookingGuestEditItem[];
}

export interface BookingGuestEditItem {
  bookingGuestId?: string | null;
  guestId?: string | null;
  guestTypeId?: number | null;
  guestCategoryId?: number | null;
  isPrimaryGuest: boolean;
  identityVerified: boolean;
  status: string;
  firstName?: string | null;
  lastName?: string | null;
  gender?: string | null;
  dateOfBirth?: string | null;
  mobileNumber?: string | null;
  email?: string | null;
  nationality?: string | null;
  addressLine?: string | null;
  city?: string | null;
  state?: string | null;
  country?: string | null;
  postalCode?: string | null;
  preferences?: string | null;
  remarks?: string | null;
  documentId?: string | null;
  documentTypeId?: number | null;
  documentNumber?: string | null;
  documentFileName?: string | null;
  documentFileUrl?: string | null;
  documentFileStoragePath?: string | null;
}

export interface BookingModificationQuoteRequest {
  bookingRowVersion: string;
  checkInDate: string;
  checkoutDate: string;
  roomTypeId: string;
  ratePlanId: string;
  numberOfRooms: number;
  adults: number;
  children: number;
  reason?: string | null;
}

export interface BookingModificationQuoteResponse {
  bookingId: string;
  oldStay: BookingModificationStay;
  newStay: BookingModificationStay;
  oldRoomSummary: string;
  newRoomSummary: string;
  oldTotalAmount: number;
  newTotalAmount: number;
  differenceAmount: number;
  taxDifferenceAmount: number;
  balanceDifferenceAmount: number;
  refundDueAmount: number;
  availabilityStatus: string;
  warnings: string[];
  expiresOnUtc: string;
}

export interface BookingModificationApplyResponse {
  bookingId: string;
  bookingNumber: string;
  oldStay: BookingModificationStay;
  newStay: BookingModificationStay;
  oldRoomSummary: string;
  newRoomSummary: string;
  oldTotalAmount: number;
  newTotalAmount: number;
  differenceAmount: number;
  taxDifferenceAmount: number;
  balanceDifferenceAmount: number;
  refundDueAmount: number;
  paymentStatus: string;
  availabilityStatus: string;
  bookingRowVersion: string;
  appliedOnUtc: string;
}

export interface BookingModificationStay {
  checkInDate: string;
  checkoutDate: string;
  totalNights: number;
}
