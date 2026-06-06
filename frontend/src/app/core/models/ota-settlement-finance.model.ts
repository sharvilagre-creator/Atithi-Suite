export interface OtaSettlementPagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface OtaSettlementApiResponse<T> {
  success: boolean;
  message: string;
  data?: T | null;
}

export interface OtaSettlementListQuery {
  hotelId?: string | null;
  connectionId?: string | null;
  otaConnectionId?: string | null;
  otaChannelId?: number | null;
  batchId?: string | null;
  lineId?: string | null;
  status?: string | null;
  batchStatus?: string | null;
  matchStatus?: string | null;
  disputeStatus?: string | null;
  paymentCollectType?: string | null;
  search?: string | null;
  dateFrom?: string | null;
  dateTo?: string | null;
  hasDifference?: boolean | null;
  unmatchedOnly?: boolean | null;
  page?: number;
  pageSize?: number;
}

export interface OtaSettlementBatch {
  batchId: string;
  hotelId: string;
  otaConnectionId: string;
  otaChannelId: number;
  channelCode?: string | null;
  channelName?: string | null;
  batchNumber: string;
  externalSettlementId?: string | null;
  settlementPeriodFrom: string;
  settlementPeriodTo: string;
  settlementDate?: string | null;
  currencyCode: string;
  grossAmount: number;
  commissionAmount: number;
  taxAmount: number;
  tdsAmount: number;
  netAmount: number;
  bankMatchedAmount: number;
  differenceAmount: number;
  lineCount: number;
  matchedLineCount: number;
  unmatchedLineCount: number;
  disputedLineCount: number;
  batchStatus: string;
  postingStatus: string;
  accountingPostingQueueId?: string | null;
  journalEntryId?: string | null;
  rowVersion?: string | null;
  createdOnUtc: string;
  updatedOnUtc?: string | null;
}

export interface OtaSettlementBatchDetail extends OtaSettlementBatch {
  importFiles: OtaSettlementImportFile[];
  lines: OtaSettlementLine[];
  bankMatches: OtaSettlementBankMatch[];
  accountingPostings: OtaSettlementAccountingPosting[];
  statusHistory: OtaSettlementStatusHistory[];
}

export interface OtaSettlementBatchRequest {
  hotelId: string;
  otaConnectionId: string;
  otaChannelId?: number | null;
  batchNumber: string;
  externalSettlementId?: string | null;
  settlementPeriodFrom: string;
  settlementPeriodTo: string;
  settlementDate?: string | null;
  currencyCode: string;
  grossAmount: number;
  commissionAmount: number;
  taxAmount: number;
  tdsAmount: number;
  netAmount: number;
  note?: string | null;
  rowVersion?: string | null;
}

export interface OtaSettlementImportFile {
  importFileId: string;
  batchId: string;
  hotelId: string;
  fileName: string;
  contentType: string;
  fileSizeBytes: number;
  fileHash: string;
  importStatus: string;
  parsedLineCount: number;
  failedLineCount: number;
  errorMessage?: string | null;
  createdOnUtc: string;
}

export interface OtaSettlementImportResult {
  batch?: OtaSettlementBatchDetail | null;
  importFile?: OtaSettlementImportFile | null;
  validation: OtaSettlementValidationResult;
}

export interface OtaSettlementLine {
  lineId: string;
  batchId: string;
  hotelId: string;
  otaConnectionId: string;
  lineNumber: number;
  externalReservationId?: string | null;
  externalBookingNumber?: string | null;
  bookingNumber?: string | null;
  bookingId?: string | null;
  guestName?: string | null;
  checkInDate?: string | null;
  checkOutDate?: string | null;
  paymentCollectType?: string | null;
  grossAmount: number;
  commissionAmount: number;
  taxAmount: number;
  tdsAmount: number;
  netAmount: number;
  pmsExpectedAmount: number;
  differenceAmount: number;
  matchStatus: string;
  suggestedAction?: string | null;
  matchConfidence?: string | null;
  matchMethod?: string | null;
  rawSourceJson?: string | null;
  rowVersion?: string | null;
  createdOnUtc: string;
}

export interface OtaSettlementLineDetail extends OtaSettlementLine {
  deductions: OtaSettlementDeduction[];
  disputes: OtaSettlementDispute[];
  statusHistory: OtaSettlementStatusHistory[];
}

export interface OtaSettlementDeduction {
  deductionId: string;
  lineId: string;
  batchId: string;
  deductionType: string;
  deductionLabel: string;
  amount: number;
  taxTreatment?: string | null;
  accountMappingKey?: string | null;
}

export interface OtaSettlementManualMatchRequest {
  bookingId: string;
  reason: string;
  pmsExpectedAmount?: number | null;
  rowVersion?: string | null;
}

export interface OtaSettlementUnmatchRequest {
  reason: string;
  rowVersion?: string | null;
}

export interface OtaSettlementAcceptDifferenceRequest {
  reason: string;
  acceptedDifferenceAmount: number;
  rowVersion?: string | null;
}

export interface OtaSettlementDisputeRequest {
  lineId: string;
  disputeType: string;
  disputeAmount: number;
  reason: string;
  otaTicketReference?: string | null;
  rowVersion?: string | null;
}

export interface OtaSettlementDisputeUpdateRequest {
  disputeStatus: string;
  resolutionNote?: string | null;
  otaTicketReference?: string | null;
  rowVersion?: string | null;
}

export interface OtaSettlementDispute {
  disputeId: string;
  lineId: string;
  batchId: string;
  hotelId: string;
  disputeType: string;
  disputeAmount: number;
  disputeStatus: string;
  reason: string;
  otaTicketReference?: string | null;
  resolutionNote?: string | null;
  createdBy: string;
  createdOnUtc: string;
  resolvedBy?: string | null;
  resolvedOnUtc?: string | null;
  rowVersion?: string | null;
}

export interface OtaSettlementBankMatchRequest {
  cashBankLedgerEntryId?: string | null;
  bankDate: string;
  bankAmount: number;
  bankReferenceNumber: string;
  reason?: string | null;
  rowVersion?: string | null;
}

export interface OtaSettlementManualBankMatchRequest extends OtaSettlementBankMatchRequest {
  differenceAmount: number;
}

export interface OtaSettlementBankMatch {
  bankMatchId: string;
  batchId: string;
  hotelId: string;
  cashBankLedgerEntryId?: string | null;
  bankDate: string;
  bankAmount: number;
  differenceAmount: number;
  bankReferenceNumber: string;
  matchStatus: string;
  reason?: string | null;
  createdBy: string;
  createdOnUtc: string;
}

export interface OtaSettlementActionRequest {
  reason?: string | null;
  note?: string | null;
  rowVersion?: string | null;
}

export interface OtaSettlementPostAccountingRequest extends OtaSettlementActionRequest {
  postingDate: string;
  processNow: boolean;
}

export interface OtaSettlementAccountingPosting {
  accountingPostingId: string;
  batchId: string;
  hotelId: string;
  accountingPostingQueueId?: string | null;
  journalEntryId?: string | null;
  postingDate: string;
  postingStatus: string;
  errorMessage?: string | null;
  createdBy: string;
  createdOnUtc: string;
}

export interface OtaSettlementStatusHistory {
  statusHistoryId: string;
  batchId?: string | null;
  lineId?: string | null;
  disputeId?: string | null;
  entityType: string;
  fromStatus?: string | null;
  toStatus: string;
  action: string;
  note?: string | null;
  createdBy: string;
  createdOnUtc: string;
}

export interface OtaSettlementValidationResult {
  isValid: boolean;
  headerNetAmount: number;
  calculatedNetAmount: number;
  differenceAmount: number;
  lineCount: number;
  errorCount: number;
  issues: OtaSettlementValidationIssue[];
}

export interface OtaSettlementValidationIssue {
  lineNumber?: number | null;
  severity: string;
  code: string;
  message: string;
}

export interface OtaSettlementAutoMatchResult {
  batchId: string;
  scannedCount: number;
  matchedCount: number;
  mismatchedCount: number;
  unmatchedCount: number;
  updatedLines: OtaSettlementLine[];
}

export interface OtaSettlementDashboard {
  expectedAmount: number;
  settledAmount: number;
  openAmount: number;
  disputedAmount: number;
  openBatchCount: number;
  unmatchedLineCount: number;
  postingPendingCount: number;
  channelSummaries: OtaSettlementChannelSummary[];
}

export interface OtaSettlementChannelSummary {
  otaChannelId: number;
  channelCode: string;
  channelName: string;
  expectedAmount: number;
  settledAmount: number;
  disputedAmount: number;
  batchCount: number;
  unmatchedLineCount: number;
}

export interface OtaSettlementSummaryReport {
  totals: OtaSettlementDashboard;
  batches: OtaSettlementBatch[];
}
