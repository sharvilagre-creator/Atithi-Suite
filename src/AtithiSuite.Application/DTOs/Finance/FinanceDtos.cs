namespace AtithiSuite.Application.DTOs.Finance;

public sealed class FinancePagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class AccountGroupDto
{
    public Guid AccountGroupId { get; set; }
    public string GroupCode { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public Guid? ParentGroupId { get; set; }
    public string AccountClass { get; set; } = "Asset";
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class SaveAccountGroupRequest
{
    public Guid? AccountGroupId { get; set; }
    public string GroupCode { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public Guid? ParentGroupId { get; set; }
    public string AccountClass { get; set; } = "Asset";
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class ChartOfAccountDto
{
    public Guid AccountId { get; set; }
    public Guid? HotelId { get; set; }
    public Guid AccountGroupId { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string AccountType { get; set; } = string.Empty;
    public string NormalBalance { get; set; } = "Debit";
    public bool IsControlAccount { get; set; }
    public bool AllowManualPosting { get; set; } = true;
    public bool IsSystemAccount { get; set; }
    public string Status { get; set; } = "Active";
    public string? RowVersion { get; set; }
}

public sealed class SaveChartOfAccountRequest
{
    public Guid? AccountId { get; set; }
    public Guid? HotelId { get; set; }
    public Guid AccountGroupId { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string AccountType { get; set; } = string.Empty;
    public string NormalBalance { get; set; } = "Debit";
    public bool IsControlAccount { get; set; }
    public bool AllowManualPosting { get; set; } = true;
    public string Status { get; set; } = "Active";
    public string? RowVersion { get; set; }
}

public sealed class LedgerMappingDto
{
    public Guid LedgerMappingId { get; set; }
    public Guid HotelId { get; set; }
    public string MappingType { get; set; } = string.Empty;
    public string SourceKey { get; set; } = string.Empty;
    public string? SourceName { get; set; }
    public Guid AccountId { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public DateOnly? EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class SaveLedgerMappingRequest
{
    public Guid? LedgerMappingId { get; set; }
    public Guid HotelId { get; set; }
    public string MappingType { get; set; } = string.Empty;
    public string SourceKey { get; set; } = string.Empty;
    public string? SourceName { get; set; }
    public Guid AccountId { get; set; }
    public DateOnly? EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class FiscalYearDto
{
    public Guid FiscalYearId { get; set; }
    public Guid HotelId { get; set; }
    public string FiscalYearCode { get; set; } = string.Empty;
    public string FiscalYearName { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsCurrent { get; set; }
    public string FiscalYearStatus { get; set; } = "Open";
}

public sealed class SaveFiscalYearRequest
{
    public Guid? FiscalYearId { get; set; }
    public Guid HotelId { get; set; }
    public string FiscalYearCode { get; set; } = string.Empty;
    public string FiscalYearName { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsCurrent { get; set; }
}

public sealed class AccountingPeriodDto
{
    public Guid AccountingPeriodId { get; set; }
    public Guid FiscalYearId { get; set; }
    public Guid HotelId { get; set; }
    public string PeriodCode { get; set; } = string.Empty;
    public string PeriodName { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string PeriodStatus { get; set; } = "Open";
}

public sealed class SaveAccountingPeriodRequest
{
    public Guid? AccountingPeriodId { get; set; }
    public Guid FiscalYearId { get; set; }
    public Guid HotelId { get; set; }
    public string PeriodCode { get; set; } = string.Empty;
    public string PeriodName { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string PeriodStatus { get; set; } = "Open";
}

public sealed class PostingRuleDto
{
    public Guid PostingRuleId { get; set; }
    public Guid? HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string RuleName { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public string PostingTiming { get; set; } = "OnEvent";
    public bool IsDefault { get; set; }
    public string Status { get; set; } = "Draft";
    public IReadOnlyList<PostingRuleLineDto> Lines { get; set; } = Array.Empty<PostingRuleLineDto>();
}

public sealed class PostingRuleLineDto
{
    public Guid PostingRuleLineId { get; set; }
    public int LineNumber { get; set; }
    public string DebitCredit { get; set; } = "Debit";
    public Guid AccountId { get; set; }
    public string AmountSource { get; set; } = string.Empty;
    public string? DescriptionTemplate { get; set; }
    public string? DimensionSource { get; set; }
    public bool IsTaxLine { get; set; }
    public bool IsReceivableLine { get; set; }
    public bool IsCashBankLine { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class SavePostingRuleRequest
{
    public Guid? PostingRuleId { get; set; }
    public Guid? HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string RuleName { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public string PostingTiming { get; set; } = "OnEvent";
    public bool IsDefault { get; set; }
    public string Status { get; set; } = "Draft";
    public IReadOnlyList<PostingRuleLineDto> Lines { get; set; } = Array.Empty<PostingRuleLineDto>();
}

public sealed class PostingRuleTestRequest
{
    public DateOnly PostingDate { get; set; }
    public Dictionary<string, decimal> Amounts { get; set; } = [];
}

public sealed class PostingRuleTestResponse
{
    public bool IsValid { get; set; }
    public bool Balanced { get; set; }
    public decimal TotalDebit { get; set; }
    public decimal TotalCredit { get; set; }
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
    public IReadOnlyList<JournalEntryLineDto> Lines { get; set; } = Array.Empty<JournalEntryLineDto>();
}

public sealed class PostingQueueItemDto
{
    public Guid AccountingPostingQueueId { get; set; }
    public Guid HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public Guid SourceId { get; set; }
    public string? SourceDocumentNumber { get; set; }
    public DateOnly PostingDate { get; set; }
    public string QueueStatus { get; set; } = "Pending";
    public int AttemptCount { get; set; }
    public string? LastErrorCode { get; set; }
    public string? LastErrorMessage { get; set; }
    public Guid? JournalEntryId { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class SourcePostingRequest
{
    public Guid HotelId { get; set; }
    public Guid SourceId { get; set; }
    public string SourceType { get; set; } = string.Empty;
    public string EventCode { get; set; } = string.Empty;
    public string? SourceDocumentNumber { get; set; }
    public DateOnly PostingDate { get; set; }
    public decimal Amount { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal CashBankAmount { get; set; }
    public string? PartyType { get; set; }
    public Guid? PartyId { get; set; }
    public string? PartyName { get; set; }
    public string? PaymentMethod { get; set; }
    public string? ReferenceNumber { get; set; }
}

public sealed class PostingLogDto
{
    public Guid AccountingPostingLogId { get; set; }
    public Guid AccountingPostingQueueId { get; set; }
    public Guid HotelId { get; set; }
    public int AttemptNumber { get; set; }
    public string LogStatus { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string? ErrorCode { get; set; }
    public DateTime StartedOnUtc { get; set; }
    public DateTime? FinishedOnUtc { get; set; }
    public Guid? JournalEntryId { get; set; }
}

public sealed class JournalEntryDto
{
    public Guid JournalEntryId { get; set; }
    public Guid HotelId { get; set; }
    public string JournalNumber { get; set; } = string.Empty;
    public string JournalType { get; set; } = "System";
    public DateOnly PostingDate { get; set; }
    public string? SourceType { get; set; }
    public Guid? SourceId { get; set; }
    public string? SourceDocumentNumber { get; set; }
    public string? Description { get; set; }
    public decimal TotalDebit { get; set; }
    public decimal TotalCredit { get; set; }
    public string JournalStatus { get; set; } = "Draft";
    public IReadOnlyList<JournalEntryLineDto> Lines { get; set; } = Array.Empty<JournalEntryLineDto>();
}

public sealed class JournalEntryLineDto
{
    public Guid JournalEntryLineId { get; set; }
    public int LineNumber { get; set; }
    public Guid AccountId { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public string? Description { get; set; }
}

public sealed class ManualJournalRequest
{
    public Guid HotelId { get; set; }
    public DateOnly PostingDate { get; set; }
    public string JournalType { get; set; } = "Manual";
    public string Description { get; set; } = string.Empty;
    public IReadOnlyList<ManualJournalLineRequest> Lines { get; set; } = Array.Empty<ManualJournalLineRequest>();
}

public sealed class ManualJournalLineRequest
{
    public Guid AccountId { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public string? Description { get; set; }
}

public sealed class ReceivableEntryDto
{
    public Guid HotelId { get; set; }
    public Guid ReceivableEntryId { get; set; }
    public string PartyType { get; set; } = string.Empty;
    public string? PartyNameSnapshot { get; set; }
    public string? DocumentNumber { get; set; }
    public DateOnly DocumentDate { get; set; }
    public DateOnly? DueDate { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public string ReceivableStatus { get; set; } = "Open";
}

public sealed class ReceivableAgeingBucketDto
{
    public string Bucket { get; set; } = string.Empty;
    public decimal BalanceAmount { get; set; }
    public int DocumentCount { get; set; }
}

public sealed class TaxLedgerEntryDto
{
    public Guid HotelId { get; set; }
    public Guid TaxLedgerEntryId { get; set; }
    public string TaxType { get; set; } = string.Empty;
    public string? TaxName { get; set; }
    public string? GstinSnapshot { get; set; }
    public string? PlaceOfSupply { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxRate { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal TotalTaxAmount { get; set; }
    public string? Irn { get; set; }
    public string? EInvoiceStatus { get; set; }
}

public sealed class CashBankLedgerEntryDto
{
    public Guid HotelId { get; set; }
    public Guid CashBankLedgerEntryId { get; set; }
    public Guid AccountId { get; set; }
    public Guid? BankAccountId { get; set; }
    public string? PaymentMethod { get; set; }
    public DateOnly TransactionDate { get; set; }
    public string? ReferenceNumber { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public string ReconciliationStatus { get; set; } = "Unreconciled";
}

public sealed class OpenCashierShiftRequest
{
    public Guid HotelId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? OutletId { get; set; }
    public decimal OpeningCashAmount { get; set; }
    public string? PlannedStartLocalTime { get; set; }
    public string? PlannedEndLocalTime { get; set; }
    public int? GraceMinutesAfterEnd { get; set; }
}

public sealed class CloseCashierShiftRequest
{
    public decimal CountedCashAmount { get; set; }
    public string? Remarks { get; set; }
}

public sealed class CashierShiftSessionDto
{
    public Guid CashierShiftSessionId { get; set; }
    public Guid HotelId { get; set; }
    public Guid UserId { get; set; }
    public Guid? OutletId { get; set; }
    public string ShiftNumber { get; set; } = string.Empty;
    public decimal OpeningCashAmount { get; set; }
    public decimal ExpectedCashAmount { get; set; }
    public decimal? CountedCashAmount { get; set; }
    public decimal? VarianceAmount { get; set; }
    public string? PlannedStartLocalTime { get; set; }
    public string? PlannedEndLocalTime { get; set; }
    public DateTime? PlannedEndOnUtc { get; set; }
    public int GraceMinutesAfterEnd { get; set; } = 30;
    public bool IsOverdue { get; set; }
    public DateTime? OverdueOnUtc { get; set; }
    public string? OverdueReason { get; set; }
    public string ShiftStatus { get; set; } = "Open";
}

public sealed class BankAccountDto
{
    public Guid BankAccountId { get; set; }
    public Guid HotelId { get; set; }
    public Guid AccountId { get; set; }
    public string BankName { get; set; } = string.Empty;
    public string? AccountNumberMasked { get; set; }
    public string? IfscCode { get; set; }
    public string AccountDisplayName { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

public sealed class SaveBankAccountRequest
{
    public Guid? BankAccountId { get; set; }
    public Guid HotelId { get; set; }
    public Guid AccountId { get; set; }
    public string BankName { get; set; } = string.Empty;
    public string? AccountNumberMasked { get; set; }
    public string? IfscCode { get; set; }
    public string AccountDisplayName { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

public sealed class BankReconciliationLineDto
{
    public Guid BankReconciliationLineId { get; set; }
    public Guid HotelId { get; set; }
    public Guid BankAccountId { get; set; }
    public DateOnly StatementDate { get; set; }
    public string? BankReferenceNumber { get; set; }
    public string? Description { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public Guid? MatchedCashBankLedgerEntryId { get; set; }
    public string MatchStatus { get; set; } = "Unmatched";
}

public sealed class BankReconciliationImportRequest
{
    public Guid HotelId { get; set; }
    public Guid BankAccountId { get; set; }
    public IReadOnlyList<BankReconciliationImportLineRequest> Lines { get; set; } = Array.Empty<BankReconciliationImportLineRequest>();
}

public sealed class BankReconciliationImportLineRequest
{
    public DateOnly StatementDate { get; set; }
    public string? BankReferenceNumber { get; set; }
    public string? Description { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
}

public sealed class BankMatchRequest
{
    public Guid CashBankLedgerEntryId { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public sealed class FinanceReportQuery
{
    public Guid HotelId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public DateOnly? AsOfDate { get; set; }
    public Guid? AccountId { get; set; }
}

public sealed class TrialBalanceRowDto
{
    public Guid AccountId { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public decimal OpeningDebit { get; set; }
    public decimal OpeningCredit { get; set; }
    public decimal PeriodDebit { get; set; }
    public decimal PeriodCredit { get; set; }
    public decimal ClosingDebit { get; set; }
    public decimal ClosingCredit { get; set; }
}

public sealed class GeneralLedgerRowDto
{
    public DateOnly PostingDate { get; set; }
    public string JournalNumber { get; set; } = string.Empty;
    public string? SourceDocumentNumber { get; set; }
    public string? Description { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public decimal RunningBalance { get; set; }
}

public sealed class FinanceStatementRowDto
{
    public string AccountClass { get; set; } = string.Empty;
    public string AccountType { get; set; } = string.Empty;
    public Guid AccountId { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public decimal BalanceAmount { get; set; }
}

public sealed class ReasonRequest
{
    public string Reason { get; set; } = string.Empty;
}
