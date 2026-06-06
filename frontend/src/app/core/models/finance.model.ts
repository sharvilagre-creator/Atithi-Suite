export type FinanceActiveStatus = 'Active' | 'Inactive';
export type FinanceDebitCredit = 'Debit' | 'Credit';

export interface FinancePagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface AccountGroup {
  accountGroupId: string;
  groupCode: string;
  groupName: string;
  parentGroupId?: string | null;
  accountClass: 'Asset' | 'Liability' | 'Equity' | 'Income' | 'Expense';
  displayOrder: number;
  status: FinanceActiveStatus;
}

export interface SaveAccountGroupRequest {
  accountGroupId?: string | null;
  groupCode: string;
  groupName: string;
  parentGroupId?: string | null;
  accountClass: AccountGroup['accountClass'];
  displayOrder: number;
  status: FinanceActiveStatus;
}

export interface ChartOfAccount {
  accountId: string;
  hotelId?: string | null;
  accountGroupId: string;
  accountCode: string;
  accountName: string;
  accountType: string;
  normalBalance: FinanceDebitCredit;
  isControlAccount: boolean;
  allowManualPosting: boolean;
  isSystemAccount: boolean;
  status: FinanceActiveStatus;
  rowVersion?: string | null;
}

export interface SaveChartOfAccountRequest {
  accountId?: string | null;
  hotelId?: string | null;
  accountGroupId: string;
  accountCode: string;
  accountName: string;
  accountType: string;
  normalBalance: FinanceDebitCredit;
  isControlAccount: boolean;
  allowManualPosting: boolean;
  status: FinanceActiveStatus;
  rowVersion?: string | null;
}

export type LedgerMappingType = 'Revenue' | 'Tax' | 'Payment' | 'Receivable' | 'Discount' | 'Refund' | 'Advance' | 'Deposit' | 'Clearing';

export interface LedgerMapping {
  ledgerMappingId: string;
  hotelId: string;
  mappingType: LedgerMappingType;
  sourceKey: string;
  sourceName?: string | null;
  accountId: string;
  accountCode: string;
  accountName: string;
  effectiveFrom?: string | null;
  effectiveTo?: string | null;
  status: FinanceActiveStatus;
}

export interface SaveLedgerMappingRequest {
  ledgerMappingId?: string | null;
  hotelId: string;
  mappingType: LedgerMappingType;
  sourceKey: string;
  sourceName?: string | null;
  accountId: string;
  effectiveFrom?: string | null;
  effectiveTo?: string | null;
  status: FinanceActiveStatus;
}

export interface FiscalYear {
  fiscalYearId: string;
  hotelId: string;
  fiscalYearCode: string;
  fiscalYearName: string;
  startDate: string;
  endDate: string;
  isCurrent: boolean;
  fiscalYearStatus: 'Open' | 'Closed' | 'Locked';
}

export interface SaveFiscalYearRequest {
  fiscalYearId?: string | null;
  hotelId: string;
  fiscalYearCode: string;
  fiscalYearName: string;
  startDate: string;
  endDate: string;
  isCurrent: boolean;
}

export interface AccountingPeriod {
  accountingPeriodId: string;
  fiscalYearId: string;
  hotelId: string;
  periodCode: string;
  periodName: string;
  startDate: string;
  endDate: string;
  periodStatus: 'Open' | 'Locked' | 'Closed';
}

export interface SaveAccountingPeriodRequest {
  accountingPeriodId?: string | null;
  fiscalYearId: string;
  hotelId: string;
  periodCode: string;
  periodName: string;
  startDate: string;
  endDate: string;
  periodStatus: AccountingPeriod['periodStatus'];
}

export interface PostingRule {
  postingRuleId: string;
  hotelId?: string | null;
  eventCode: string;
  ruleName: string;
  sourceType: string;
  postingTiming: string;
  isDefault: boolean;
  status: 'Draft' | 'Active' | 'Inactive';
  lines: PostingRuleLine[];
}

export interface PostingRuleLine {
  postingRuleLineId?: string | null;
  lineNumber: number;
  debitCredit: FinanceDebitCredit;
  accountId: string;
  amountSource: string;
  descriptionTemplate?: string | null;
  dimensionSource?: string | null;
  isTaxLine: boolean;
  isReceivableLine: boolean;
  isCashBankLine: boolean;
  status: FinanceActiveStatus;
}

export type SavePostingRuleRequest = Omit<PostingRule, 'postingRuleId'> & {
  postingRuleId?: string | null;
};

export interface PostingRuleTestRequest {
  postingDate: string;
  amounts: Record<string, number>;
}

export interface PostingRuleTestResponse {
  isValid: boolean;
  balanced: boolean;
  totalDebit: number;
  totalCredit: number;
  errors: string[];
  lines: JournalEntryLine[];
}

export interface SourcePostingRequest {
  hotelId: string;
  sourceId: string;
  sourceType: string;
  eventCode: string;
  sourceDocumentNumber?: string | null;
  postingDate: string;
  amount: number;
  taxableAmount: number;
  taxAmount: number;
  cashBankAmount: number;
  partyType?: string | null;
  partyId?: string | null;
  partyName?: string | null;
  paymentMethod?: string | null;
  referenceNumber?: string | null;
}

export interface PostingQueueItem {
  accountingPostingQueueId: string;
  hotelId: string;
  eventCode: string;
  sourceType: string;
  sourceId: string;
  sourceDocumentNumber?: string | null;
  postingDate: string;
  queueStatus: 'Pending' | 'Processing' | 'Posted' | 'Failed' | 'Skipped';
  attemptCount: number;
  lastErrorCode?: string | null;
  lastErrorMessage?: string | null;
  journalEntryId?: string | null;
  createdOnUtc: string;
}

export interface PostingLog {
  accountingPostingLogId: string;
  accountingPostingQueueId: string;
  hotelId: string;
  attemptNumber: number;
  logStatus: string;
  message?: string | null;
  errorCode?: string | null;
  startedOnUtc: string;
  finishedOnUtc?: string | null;
  journalEntryId?: string | null;
}

export interface JournalEntry {
  journalEntryId: string;
  hotelId: string;
  journalNumber: string;
  journalType: string;
  postingDate: string;
  sourceType?: string | null;
  sourceId?: string | null;
  sourceDocumentNumber?: string | null;
  description?: string | null;
  totalDebit: number;
  totalCredit: number;
  journalStatus: string;
  lines: JournalEntryLine[];
}

export interface JournalEntryLine {
  journalEntryLineId?: string | null;
  lineNumber: number;
  accountId: string;
  accountCode?: string | null;
  accountName?: string | null;
  debitAmount: number;
  creditAmount: number;
  description?: string | null;
}

export interface ManualJournalRequest {
  hotelId: string;
  postingDate: string;
  journalType: string;
  description: string;
  lines: ManualJournalLineRequest[];
}

export interface ManualJournalLineRequest {
  accountId: string;
  debitAmount: number;
  creditAmount: number;
  description?: string | null;
}

export interface ReceivableEntry {
  receivableEntryId: string;
  hotelId: string;
  partyType: string;
  partyNameSnapshot?: string | null;
  documentNumber?: string | null;
  documentDate: string;
  dueDate?: string | null;
  debitAmount: number;
  creditAmount: number;
  balanceAmount: number;
  receivableStatus: string;
}

export interface ReceivableAgeingBucket {
  bucket: string;
  balanceAmount: number;
  documentCount: number;
}

export interface CashBankLedgerEntry {
  cashBankLedgerEntryId: string;
  hotelId: string;
  accountId: string;
  bankAccountId?: string | null;
  paymentMethod?: string | null;
  transactionDate: string;
  referenceNumber?: string | null;
  description?: string | null;
  debitAmount: number;
  creditAmount: number;
  reconciliationStatus: string;
}

export interface CashierShiftSession {
  cashierShiftSessionId: string;
  hotelId: string;
  userId: string;
  outletId?: string | null;
  shiftNumber: string;
  openingCashAmount: number;
  expectedCashAmount: number;
  countedCashAmount?: number | null;
  varianceAmount?: number | null;
  plannedStartLocalTime?: string | null;
  plannedEndLocalTime?: string | null;
  plannedEndOnUtc?: string | null;
  graceMinutesAfterEnd?: number | null;
  isOverdue?: boolean | null;
  overdueOnUtc?: string | null;
  overdueReason?: string | null;
  shiftStatus: string;
}

export interface OpenCashierShiftRequest {
  hotelId: string;
  userId?: string | null;
  outletId?: string | null;
  openingCashAmount: number;
  plannedStartLocalTime?: string | null;
  plannedEndLocalTime?: string | null;
  graceMinutesAfterEnd?: number | null;
}

export interface CloseCashierShiftRequest {
  countedCashAmount: number;
  remarks?: string | null;
}

export interface BankAccount {
  bankAccountId: string;
  hotelId: string;
  accountId: string;
  bankName: string;
  accountNumberMasked?: string | null;
  ifscCode?: string | null;
  accountDisplayName: string;
  status: FinanceActiveStatus;
}

export interface SaveBankAccountRequest {
  bankAccountId?: string | null;
  hotelId: string;
  accountId: string;
  bankName: string;
  accountNumberMasked?: string | null;
  ifscCode?: string | null;
  accountDisplayName: string;
  status: FinanceActiveStatus;
}

export interface BankReconciliationLine {
  bankReconciliationLineId: string;
  hotelId: string;
  bankAccountId: string;
  statementDate: string;
  bankReferenceNumber?: string | null;
  description?: string | null;
  debitAmount: number;
  creditAmount: number;
  matchedCashBankLedgerEntryId?: string | null;
  matchStatus: string;
}

export interface BankReconciliationImportRequest {
  hotelId: string;
  bankAccountId: string;
  lines: BankReconciliationImportLineRequest[];
}

export interface BankReconciliationImportLineRequest {
  statementDate: string;
  bankReferenceNumber?: string | null;
  description?: string | null;
  debitAmount: number;
  creditAmount: number;
}

export interface BankMatchRequest {
  cashBankLedgerEntryId: string;
  reason: string;
}

export interface TaxLedgerEntry {
  taxLedgerEntryId: string;
  hotelId: string;
  taxType: string;
  taxName?: string | null;
  gstinSnapshot?: string | null;
  placeOfSupply?: string | null;
  taxableAmount: number;
  taxRate: number;
  cgstAmount: number;
  sgstAmount: number;
  igstAmount: number;
  totalTaxAmount: number;
  irn?: string | null;
  eInvoiceStatus?: string | null;
}

export interface FinanceReportQuery {
  hotelId: string;
  fromDate?: string | null;
  toDate?: string | null;
  asOfDate?: string | null;
  accountId?: string | null;
}

export interface TrialBalanceRow {
  accountId: string;
  accountCode: string;
  accountName: string;
  openingDebit: number;
  openingCredit: number;
  periodDebit: number;
  periodCredit: number;
  closingDebit: number;
  closingCredit: number;
}

export interface GeneralLedgerRow {
  postingDate: string;
  journalNumber: string;
  sourceDocumentNumber?: string | null;
  description?: string | null;
  debitAmount: number;
  creditAmount: number;
  runningBalance: number;
}

export interface FinanceStatementRow {
  accountClass: string;
  accountType: string;
  accountId: string;
  accountCode: string;
  accountName: string;
  debitAmount: number;
  creditAmount: number;
  balanceAmount: number;
}

export interface ReasonRequest {
  reason: string;
}
