export const LINEN_CONDITION_STATUSES = ['Clean', 'Dirty', 'InLaundry', 'Damaged', 'Lost', 'Discarded', 'UnderRepair'] as const;
export const LINEN_LOCATION_TYPES = ['MainStore', 'FloorPantry', 'Room', 'HousekeepingCart', 'LaundryVendor', 'DiscardArea'] as const;
export const LINEN_DOCUMENT_TYPES = ['dirty-collections', 'laundry-outwards', 'laundry-inwards', 'issues', 'damage-loss'] as const;
export const LINEN_DOCUMENT_STATUSES = ['Draft', 'Submitted', 'Sent', 'PartiallyReceived', 'Received', 'Approved', 'Rejected', 'Posted', 'GuestChargeCreated', 'Cancelled'] as const;

export type LinenConditionStatus = (typeof LINEN_CONDITION_STATUSES)[number];
export type LinenLocationType = (typeof LINEN_LOCATION_TYPES)[number];
export type LinenDocumentType = (typeof LINEN_DOCUMENT_TYPES)[number];

export interface LinenPagedQuery {
  search?: string | null;
  status?: string | null;
  pageNumber?: number | null;
  pageSize?: number | null;
}

export interface LinenPagedResponse<T> {
  hotelId: string;
  items: T[];
  totalCount: number;
  pageNumber?: number;
  pageSize?: number;
}

export interface LinenApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
}

export interface LinenDashboardQuery {
  businessDate?: string | null;
  locationId?: string | null;
}

export interface LinenDashboardResponse {
  hotelId: string;
  businessDate: string;
  summary: LinenDashboardSummary;
  lowStockItems: LinenStockBalance[];
  pendingLaundry: LinenDocument[];
}

export interface LinenDashboardSummary {
  cleanStock: number;
  dirtyStock: number;
  inLaundryStock: number;
  damagedStock: number;
  lostStock: number;
  pendingOutwards: number;
  pendingInwards: number;
  replacementValue: number;
  laundryChargesMonthToDate: number;
}

export interface LinenCategory {
  linenItemCategoryId: string;
  hotelId: string;
  categoryCode: string;
  categoryName: string;
  description?: string | null;
  status: string;
  rowVersion: string;
}

export interface SaveLinenCategoryRequest {
  categoryCode: string;
  categoryName: string;
  description?: string | null;
  status: string;
}

export interface LinenItemQuery extends LinenPagedQuery {
  categoryId?: string | null;
}

export interface LinenItem {
  linenItemId: string;
  hotelId: string;
  linenItemCategoryId: string;
  categoryName: string;
  itemCode: string;
  itemName: string;
  unitOfMeasure: string;
  standardIssueQty?: number | null;
  replacementCost: number;
  expectedLifeCycles?: number | null;
  reusable: boolean;
  trackSerialNumber: boolean;
  status: string;
  rowVersion: string;
}

export interface SaveLinenItemRequest {
  linenItemCategoryId: string;
  itemCode: string;
  itemName: string;
  unitOfMeasure: string;
  standardIssueQty?: number | null;
  replacementCost: number;
  expectedLifeCycles?: number | null;
  reusable: boolean;
  trackSerialNumber: boolean;
  status: string;
}

export interface LinenLocationQuery extends LinenPagedQuery {
  locationType?: string | null;
  stockHoldingOnly?: boolean | null;
}

export interface LinenLocation {
  linenLocationId: string;
  hotelId: string;
  locationCode: string;
  locationName: string;
  locationType: string;
  roomId?: string | null;
  floorId?: number | null;
  vendorId?: string | null;
  isStockHolding: boolean;
  status: string;
  rowVersion: string;
}

export interface SaveLinenLocationRequest {
  locationCode: string;
  locationName: string;
  locationType: string;
  roomId?: string | null;
  floorId?: number | null;
  vendorId?: string | null;
  isStockHolding: boolean;
  status: string;
}

export interface SaveLinenParLevelRequest {
  linenLocationId: string;
  linenItemId: string;
  minimumStockQty: number;
  maximumStockQty?: number | null;
  reorderQty?: number | null;
  status: string;
}

export interface LinenStockBalanceQuery extends LinenPagedQuery {
  categoryId?: string | null;
  linenItemId?: string | null;
  linenLocationId?: string | null;
  conditionStatus?: string | null;
  lowStockOnly?: boolean | null;
}

export interface LinenStockBalance {
  linenStockBalanceId: string;
  hotelId: string;
  linenItemId: string;
  itemCode: string;
  itemName: string;
  linenLocationId: string;
  locationCode: string;
  locationName: string;
  conditionStatus: string;
  quantityOnHand: number;
  minimumStockQty?: number | null;
  isLowStock: boolean;
  lastMovementOnUtc?: string | null;
}

export interface LinenStockLedgerQuery extends LinenPagedQuery {
  linenItemId?: string | null;
  linenLocationId?: string | null;
  transactionType?: string | null;
  fromDate?: string | null;
  toDate?: string | null;
}

export interface LinenStockLedger {
  linenStockTransactionLineId: string;
  linenStockTransactionHeaderId: string;
  hotelId: string;
  transactionNumber: string;
  transactionType: string;
  sourceDocumentType: string;
  sourceDocumentId: string;
  sourceDocumentNumber: string;
  linenItemId: string;
  itemCode: string;
  itemName: string;
  fromLocationName?: string | null;
  toLocationName?: string | null;
  fromConditionStatus?: string | null;
  toConditionStatus?: string | null;
  quantity: number;
  postedBy: string;
  postedByName?: string | null;
  postedOnUtc: string;
}

export interface LinenDocumentQuery extends LinenPagedQuery {
  documentType?: string | null;
  fromDate?: string | null;
  toDate?: string | null;
  roomId?: string | null;
  locationId?: string | null;
}

export interface LinenDocument {
  documentId: string;
  documentType: string;
  hotelId: string;
  documentNumber: string;
  status: string;
  documentDateTimeUtc: string;
  businessDate?: string | null;
  roomId?: string | null;
  floorId?: number | null;
  bookingId?: string | null;
  roomNumber?: string | null;
  sourceLocationId?: string | null;
  fromLocationId?: string | null;
  toLocationId?: string | null;
  dirtyDestinationLocationId?: string | null;
  cleanDestinationLocationId?: string | null;
  damagedDestinationLocationId?: string | null;
  lostDestinationLocationId?: string | null;
  laundryProviderId?: string | null;
  laundryType?: string | null;
  laundryOutwardId?: string | null;
  expectedReturnDate?: string | null;
  challanNumber?: string | null;
  cleaningChargeAmount: number;
  vendorInvoiceNumber?: string | null;
  housekeepingTaskId?: string | null;
  issueToType?: string | null;
  recordType?: string | null;
  responsibleParty?: string | null;
  approvalRequired: boolean;
  approvedBy?: string | null;
  approvedOnUtc?: string | null;
  guestFolioId?: string | null;
  guestFolioChargeId?: string | null;
  postedTransactionId?: string | null;
  remarks?: string | null;
  lines: LinenDocumentLine[];
  rowVersion: string;
}

export interface LinenDocumentLine {
  lineId: string;
  sourceLineId?: string | null;
  linenItemId: string;
  itemCode: string;
  itemName: string;
  quantity: number;
  dirtyQuantity?: number | null;
  sentQuantity?: number | null;
  receivedCleanQuantity: number;
  damagedQuantity: number;
  lostQuantity: number;
  rejectedQuantity: number;
  replacementCost: number;
  recoveryAmount: number;
  conditionStatus?: string | null;
  direction?: string | null;
  reason?: string | null;
  remarks?: string | null;
}

export interface SaveLinenDocumentRequest {
  roomId?: string | null;
  floorId?: number | null;
  bookingId?: string | null;
  sourceLocationId?: string | null;
  fromLocationId?: string | null;
  toLocationId?: string | null;
  dirtyDestinationLocationId?: string | null;
  cleanDestinationLocationId?: string | null;
  damagedDestinationLocationId?: string | null;
  lostDestinationLocationId?: string | null;
  laundryProviderId?: string | null;
  laundryType?: string | null;
  laundryOutwardId?: string | null;
  documentDateTimeUtc?: string | null;
  businessDate?: string | null;
  expectedReturnDate?: string | null;
  challanNumber?: string | null;
  cleaningChargeAmount: number;
  vendorInvoiceNumber?: string | null;
  housekeepingTaskId?: string | null;
  issueToType?: string | null;
  recordType?: string | null;
  responsibleParty?: string | null;
  approvalRequired: boolean;
  guestFolioId?: string | null;
  remarks?: string | null;
  lines: SaveLinenDocumentLineRequest[];
}

export interface SaveLinenDocumentLineRequest {
  sourceLineId?: string | null;
  linenItemId: string;
  quantity: number;
  dirtyQuantity?: number | null;
  sentQuantity?: number | null;
  receivedCleanQuantity: number;
  damagedQuantity: number;
  lostQuantity: number;
  rejectedQuantity: number;
  replacementCost: number;
  recoveryAmount: number;
  conditionStatus?: string | null;
  direction?: string | null;
  reason?: string | null;
  remarks?: string | null;
}

export interface LinenDocumentActionRequest {
  businessDate?: string | null;
  remarks?: string | null;
}

export interface ApproveLinenDamageLossRequest {
  approved: boolean;
  remarks?: string | null;
}

export interface CreateLinenGuestChargeRequest {
  folioId?: string | null;
  description?: string | null;
}

export interface CreateLinenGuestChargeResponse {
  damageLossId: string;
  guestFolioId?: string | null;
  guestFolioChargeId?: string | null;
  created: boolean;
  message: string;
}

export interface LinenReportQuery extends LinenPagedQuery {
  fromDate?: string | null;
  toDate?: string | null;
  linenItemId?: string | null;
  linenLocationId?: string | null;
}

export interface LinenReportRow {
  hotelId: string;
  reportType: string;
  groupKey: string;
  groupName: string;
  quantity: number;
  amount: number;
  documentCount: number;
}

export interface LinenTaskSummary {
  housekeepingTaskId: string;
  dirtyCollections: LinenDocument[];
  issues: LinenDocument[];
}
