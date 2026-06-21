export type ChargeCategory =
  | 'Room'
  | 'FoodAndBeverage'
  | 'Laundry'
  | 'MiniBar'
  | 'Transport'
  | 'Spa'
  | 'Parking'
  | 'Damage'
  | 'Service'
  | 'Adjustment'
  | 'Other';

export type FolioStatus = 'Open' | 'Closed' | 'Voided' | 'Transferred';
export type ChargeStatus = 'Posted' | 'Voided' | 'Reversed' | 'Transferred';
export type ChargeSource = 'Manual' | 'POS' | 'Laundry' | 'MiniBar' | 'Restaurant' | 'RoomService' | 'Spa' | 'Transport' | 'System' | 'NightAudit';

export interface GuestFolioApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
}

export interface ChargeType {
  id: number;
  chargeTypeCode: string;
  chargeTypeName: string;
  chargeCategory: ChargeCategory;
  defaultTaxProfileId?: number | null;
  defaultRate?: number | null;
  isTaxable: boolean;
  allowManualRate: boolean;
  requiresQuantity: boolean;
  isRefundable: boolean;
  displayOrder: number;
  status: 'Active' | 'Inactive';
  description?: string | null;
}

export interface UpsertChargeTypeRequest extends Omit<ChargeType, 'id'> {}

export interface ChargeTypeListResponse {
  hotelId: string;
  items: ChargeType[];
  totalCount?: number;
}

export interface GuestFolioListFilter {
  folioStatus?: FolioStatus | '';
  bookingStatus?: string;
  checkInFrom?: string;
  checkInTo?: string;
  checkoutFrom?: string;
  checkoutTo?: string;
  guestName?: string;
  mobileNumber?: string;
  roomNumber?: string;
  bookingNumber?: string;
  balanceStatus?: 'Due' | 'Settled' | '';
  page?: number;
  pageSize?: number;
}

export interface GuestFolioListResponse {
  hotelId: string;
  items: GuestFolioListItem[];
  totalCount: number;
}

export interface GuestFolioListItem {
  folioId: string;
  bookingId: string;
  folioNumber: string;
  bookingNumber: string;
  guestName: string;
  mobileNumber?: string | null;
  roomNumber?: string | null;
  checkInDate: string;
  checkoutDate: string;
  bookingStatus: string;
  folioStatus: FolioStatus;
  currencyCode: string;
  roomCharges: number;
  extraCharges: number;
  payments: number;
  balance: number;
}

export interface GuestFolioDetail {
  bookingId: string;
  bookingNumber: string;
  folioId: string;
  folioNumber: string;
  folioStatus: FolioStatus;
  hotelId: string;
  hotelName: string;
  guestName: string;
  guestAddress?: string | null;
  mobileNumber?: string | null;
  roomNumber?: string | null;
  roomTypeName?: string | null;
  checkInDate: string;
  checkoutDate: string;
  bookingStatus: string;
  paymentStatus: string;
  currencyCode: string;
  rowVersion: string;
  summary: GuestFolioSummary;
  roomCharges: FolioRoomCharge[];
  charges: FolioCharge[];
  payments: FolioPayment[];
}

export interface GuestFolioSummary {
  roomCharges: number;
  extraCharges: number;
  taxAmount: number;
  discountAmount: number;
  totalCharges: number;
  payments: number;
  balance: number;
}

export interface FolioRoomCharge {
  stayDate: string;
  description: string;
  roomRate: number;
  discountAmount: number;
  taxAmount: number;
  totalAmount: number;
}

export interface FolioCharge {
  chargeId: string;
  chargeDateUtc: string;
  serviceDate?: string | null;
  chargeTypeId: number;
  chargeTypeName: string;
  description: string;
  quantity: number;
  unitAmount: number;
  grossAmount: number;
  discountAmount: number;
  taxPercentage: number;
  taxAmount: number;
  netAmount: number;
  chargeSource: ChargeSource;
  chargeStatus: ChargeStatus;
  sourceReferenceNumber?: string | null;
  postedByName?: string | null;
  rowVersion: string;
}

export interface FolioPayment {
  paymentId: string;
  receiptNumber?: string | null;
  paymentType: string;
  paymentMethod: string;
  paymentDirection: 'In' | 'Out';
  amount: number;
  paymentStatus: string;
  paidOnUtc?: string | null;
  reference?: string | null;
}

export interface PostFolioChargeRequest {
  chargeTypeId: number;
  roomId?: string | null;
  guestId?: string | null;
  serviceDate?: string | null;
  description: string;
  quantity: number;
  unitAmount: number;
  discountAmount: number;
  taxProfileId?: number | null;
  chargeSource: ChargeSource;
  sourceReferenceNumber?: string | null;
  remarks?: string | null;
  folioRowVersion?: string | null;
}

export interface PostFolioChargeResponse {
  chargeId: string;
  grossAmount: number;
  taxAmount: number;
  netAmount: number;
  folioBalance: number;
  folioRowVersion: string;
}

export interface VoidFolioChargeRequest {
  voidReason: string;
  chargeRowVersion?: string | null;
}

export interface VoidFolioChargeResponse {
  chargeId: string;
  chargeStatus: ChargeStatus;
  folioBalance: number;
  folioRowVersion: string;
}

export interface FolioStatement extends GuestFolioDetail {
  statementLabel: string;
  lines: FolioStatementLine[];
}

export interface FolioStatementLine {
  date: string;
  description: string;
  debit: number;
  credit: number;
  balance: number;
}
