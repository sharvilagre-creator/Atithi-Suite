export type InvoiceType = 'TaxInvoice' | 'BillOfSupply' | 'Proforma' | string;
export type BillingTo = 'Guest' | 'Corporate' | 'TravelAgent' | 'OTA' | 'Company' | string;

export interface DepartureListQuery {
  departureDate?: string | null;
  bookingStatus?: string | null;
  paymentStatus?: string | null;
  folioStatus?: string | null;
  balanceStatus?: string | null;
  roomTypeId?: string | null;
  floorId?: number | null;
  search?: string | null;
  pageNumber?: number | null;
  pageSize?: number | null;
}

export interface DepartureListResponse {
  hotelId: string;
  departureDate: string;
  items: DepartureListItem[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export interface DepartureListItem {
  bookingId: string;
  bookingNumber: string;
  guestName: string;
  mobileNumber?: string | null;
  roomNumber: string;
  roomTypeName: string;
  bedTypeName: string;
  checkInDate: string;
  checkoutDate: string;
  nights: number;
  folioTotal: number;
  paidAmount: number;
  balanceAmount: number;
  paymentStatus: string;
  folioStatus: string;
  bookingStatus: string;
  currencyCode: string;
  canCheckout: boolean;
  bookingRowVersion: string;
  folioRowVersion: string;
}

export interface CheckoutReadiness {
  bookingId: string;
  bookingNumber: string;
  canCheckout: boolean;
  bookingRowVersion: string;
  folioRowVersion: string;
  issues: CheckoutIssue[];
  warnings: CheckoutIssue[];
  checklist: CheckoutChecklistItem[];
  summary: CheckoutSummary;
}

export interface CheckoutIssue {
  code: string;
  message: string;
  severity: string;
  canOverride: boolean;
  requiredPermission?: string | null;
}

export interface CheckoutChecklistItem {
  code: string;
  label: string;
  status: string;
  message?: string | null;
}

export interface CheckoutSummary {
  folioId: string;
  folioNumber: string;
  folioStatus: string;
  currencyCode: string;
  roomCharges: number;
  extraCharges: number;
  taxAmount: number;
  discountAmount: number;
  totalCharges: number;
  paidAmount: number;
  balanceAmount: number;
  bookingStatus: string;
  paymentStatus: string;
  roomNumbers: string;
  roomTypeNames: string;
  checkInDate: string;
  checkoutDate: string;
  actualCheckInOnUtc?: string | null;
}

export interface InvoiceBillingRequest {
  invoiceType: InvoiceType;
  billingTo: BillingTo;
  billingName: string;
  billingEmail?: string | null;
  billingPhone?: string | null;
  billingAddress?: string | null;
  taxRegistrationNumber?: string | null;
  placeOfSupply?: string | null;
  invoiceDateUtc?: string | null;
  languageCode?: string | null;
  notes?: string | null;
  footerText?: string | null;
}

export interface ConfirmCheckoutRequest extends InvoiceBillingRequest {
  bookingRowVersion?: string | null;
  folioRowVersion?: string | null;
  roomKeysReturned: boolean;
  miniBarChecked: boolean;
  housekeepingNotified: boolean;
  balanceAllowed: boolean;
  balanceAllowedReason?: string | null;
  remarks?: string | null;
}

export interface CheckoutApiResponse<T> {
  success: boolean;
  message: string;
  data?: T | null;
}

export interface CheckoutConfirmation {
  bookingId: string;
  bookingNumber: string;
  bookingStatus: string;
  invoiceId: string;
  invoiceNumber: string;
  invoiceStatus: string;
  folioStatus: string;
  roomStatus: string;
  housekeepingStatus: string;
  checkedOutOnUtc: string;
}

export interface InvoicePreviewResponse {
  invoicePreview: InvoicePreview;
  bookingRowVersion?: string | null;
  folioRowVersion?: string | null;
}

export interface InvoicePreview {
  invoiceId?: string | null;
  invoiceNumber?: string | null;
  invoiceType: InvoiceType;
  billingTo: BillingTo;
  billingName: string;
  billingEmail?: string | null;
  billingPhone?: string | null;
  billingAddress?: string | null;
  taxRegistrationNumber?: string | null;
  placeOfSupply?: string | null;
  invoiceDateUtc: string;
  currencyCode: string;
  languageCode?: string;
  labels?: Record<string, string>;
  subTotalAmount: number;
  discountAmount: number;
  taxableAmount: number;
  taxAmount: number;
  roundOffAmount: number;
  grandTotalAmount: number;
  paidAmount: number;
  balanceAmount: number;
  invoiceStatus: string;
  notes?: string | null;
  footerText?: string | null;
  lines: InvoiceLine[];
  taxBreakdowns: InvoiceTaxBreakdown[];
}

export interface InvoiceLine {
  id?: string | null;
  lineType: string;
  serviceDate?: string | null;
  description: string;
  quantity: number;
  unitAmount: number;
  grossAmount: number;
  discountAmount: number;
  taxProfileId?: number | null;
  taxPercentage: number;
  taxAmount: number;
  netAmount: number;
  displayOrder: number;
}

export interface InvoiceTaxBreakdown {
  taxProfileId?: number | null;
  taxName: string;
  taxPercentage: number;
  taxableAmount: number;
  taxAmount: number;
}

export interface InvoiceListQuery {
  fromDate?: string | null;
  toDate?: string | null;
  invoiceStatus?: string | null;
  billingTo?: string | null;
  search?: string | null;
  pageNumber?: number | null;
  pageSize?: number | null;
}

export interface InvoiceListResponse {
  hotelId: string;
  items: InvoiceListItem[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export interface InvoiceListItem {
  invoiceId: string;
  invoiceNumber: string;
  bookingId: string;
  bookingNumber: string;
  guestName: string;
  billingName: string;
  invoiceDateUtc: string;
  billingTo: string;
  currencyCode: string;
  languageCode?: string;
  grandTotalAmount: number;
  paidAmount: number;
  balanceAmount: number;
  invoiceStatus: string;
}

export interface InvoiceDetail extends InvoicePreview {
  invoiceIdValue: string;
  hotelId: string;
  hotelName: string;
  hotelAddress?: string | null;
  hotelTaxNumber?: string | null;
  bookingId: string;
  bookingNumber: string;
  guestName: string;
  mobileNumber?: string | null;
  roomNumbers?: string | null;
  checkInDate: string;
  checkoutDate: string;
  payments: InvoicePayment[];
}

export interface InvoicePayment {
  paymentId: string;
  receiptNumber?: string | null;
  paymentType: string;
  paymentDirection: string;
  paymentMethodName: string;
  paymentAmount: number;
  paymentStatus: string;
  paidOnUtc?: string | null;
  transactionReference?: string | null;
}
