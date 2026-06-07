using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IFinanceRepository
{
    Task<IReadOnlyList<AccountGroupRecord>> ListAccountGroupsAsync(CancellationToken cancellationToken = default);
    Task<AccountGroupRecord?> GetAccountGroupByCodeAsync(string groupCode, CancellationToken cancellationToken = default);
    Task<AccountGroupRecord> SaveAccountGroupAsync(AccountGroupRecord record, Guid actorId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChartOfAccountRecord>> ListChartOfAccountsAsync(Guid? hotelId, string? accountType = null, string? status = null, CancellationToken cancellationToken = default);
    Task<ChartOfAccountRecord?> GetChartOfAccountAsync(Guid accountId, CancellationToken cancellationToken = default);
    Task<ChartOfAccountRecord> SaveChartOfAccountAsync(ChartOfAccountRecord record, Guid actorId, CancellationToken cancellationToken = default);
    Task<bool> AccountHasLedgerEntriesAsync(Guid accountId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LedgerMappingRecord>> ListLedgerMappingsAsync(Guid hotelId, string? mappingType = null, string? status = null, CancellationToken cancellationToken = default);
    Task<LedgerMappingRecord> SaveLedgerMappingAsync(LedgerMappingRecord record, Guid actorId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FiscalYearRecord>> ListFiscalYearsAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<FiscalYearRecord> SaveFiscalYearAsync(FiscalYearRecord record, Guid actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AccountingPeriodRecord>> ListAccountingPeriodsAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<AccountingPeriodRecord?> GetOpenPeriodAsync(Guid hotelId, DateOnly postingDate, CancellationToken cancellationToken = default);
    Task<AccountingPeriodRecord?> GetAccountingPeriodAsync(Guid accountingPeriodId, CancellationToken cancellationToken = default);
    Task<AccountingPeriodRecord> SaveAccountingPeriodAsync(AccountingPeriodRecord record, Guid actorId, CancellationToken cancellationToken = default);
    Task<AccountingPeriodRecord?> SetAccountingPeriodStatusAsync(Guid accountingPeriodId, string status, Guid actorId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PostingRuleRecord>> ListPostingRulesAsync(Guid? hotelId, string? eventCode, CancellationToken cancellationToken = default);
    Task<PostingRuleRecord?> GetPostingRuleAsync(Guid postingRuleId, CancellationToken cancellationToken = default);
    Task<PostingRuleRecord?> GetActivePostingRuleAsync(Guid? hotelId, string eventCode, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PostingRuleLineRecord>> ListPostingRuleLinesAsync(Guid postingRuleId, CancellationToken cancellationToken = default);
    Task<PostingRuleRecord> SavePostingRuleAsync(PostingRuleRecord record, IReadOnlyList<PostingRuleLineRecord> lines, Guid actorId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BankAccountRecord>> ListBankAccountsAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<BankAccountRecord> SaveBankAccountAsync(BankAccountRecord record, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReceivableEntryRecord>> ListReceivablesAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CashBankLedgerEntryRecord>> ListCashBankLedgerAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TaxLedgerEntryRecord>> ListTaxLedgerAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CashierShiftSessionRecord>> ListCashierShiftsAsync(Guid hotelId, string? status, CancellationToken cancellationToken = default);
    Task<string?> GetHotelTimeZoneCodeAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<CashierShiftSessionRecord?> GetCashierShiftAsync(Guid cashierShiftSessionId, CancellationToken cancellationToken = default);
    Task<CashierShiftSessionRecord?> GetOpenCashierShiftAsync(Guid hotelId, Guid userId, Guid? outletId, CancellationToken cancellationToken = default);
    Task<CashierShiftSessionRecord> OpenCashierShiftAsync(CashierShiftSessionRecord record, CancellationToken cancellationToken = default);
    Task<CashierShiftSessionRecord?> CloseCashierShiftAsync(Guid cashierShiftSessionId, decimal countedCashAmount, string? remarks, CancellationToken cancellationToken = default);
    Task<CashierShiftSessionRecord?> ApproveCashierShiftAsync(Guid cashierShiftSessionId, Guid actorId, CancellationToken cancellationToken = default);
    Task<int> FlagOverdueCashierShiftsAsync(int batchSize, DateTime utcNow, string reason, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BankReconciliationLineRecord>> ListBankReconciliationLinesAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default);
    Task<BankReconciliationLineRecord?> GetBankReconciliationLineAsync(Guid lineId, CancellationToken cancellationToken = default);
    Task<CashBankLedgerEntryRecord?> GetCashBankLedgerEntryAsync(Guid cashBankLedgerEntryId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BankReconciliationLineRecord>> ImportBankReconciliationLinesAsync(BankReconciliationImportCommand command, CancellationToken cancellationToken = default);
    Task<BankReconciliationLineRecord?> MatchBankReconciliationLineAsync(BankReconciliationMatchCommand command, CancellationToken cancellationToken = default);
    Task<BankReconciliationLineRecord?> IgnoreBankReconciliationLineAsync(Guid lineId, string reason, Guid actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CashBankLedgerEntryRecord>> ListReconciliationCandidatesAsync(Guid hotelId, Guid bankAccountId, decimal amount, DateOnly statementDate, CancellationToken cancellationToken = default);
}

public sealed class FinanceLedgerQuery : PagedQuery
{
    public Guid HotelId { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? BankAccountId { get; set; }
    public string? Status { get; set; }
    public string? PartyType { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public DateOnly? AsOfDate { get; set; }
}

public sealed class BankReconciliationImportCommand
{
    public Guid HotelId { get; set; }
    public Guid BankAccountId { get; set; }
    public Guid ActorId { get; set; }
    public IReadOnlyList<BankReconciliationImportLineRecord> Lines { get; set; } = Array.Empty<BankReconciliationImportLineRecord>();
}

public sealed class BankReconciliationImportLineRecord
{
    public DateOnly StatementDate { get; set; }
    public string? BankReferenceNumber { get; set; }
    public string? Description { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
}

public sealed class BankReconciliationMatchCommand
{
    public Guid LineId { get; set; }
    public Guid CashBankLedgerEntryId { get; set; }
    public string MatchStatus { get; set; } = "ManuallyMatched";
    public string Reason { get; set; } = string.Empty;
    public Guid ActorId { get; set; }
}

public sealed class AccountGroupRecord
{
    public Guid AccountGroupId { get; set; }
    public string GroupCode { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public Guid? ParentGroupId { get; set; }
    public string AccountClass { get; set; } = "Asset";
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class ChartOfAccountRecord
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
    public byte[] RowVersion { get; set; } = [];
}

public sealed class LedgerMappingRecord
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

public sealed class FiscalYearRecord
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

public sealed class AccountingPeriodRecord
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

public sealed class PostingRuleRecord
{
    public Guid PostingRuleId { get; set; }
    public Guid? HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string RuleName { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public string PostingTiming { get; set; } = "OnEvent";
    public bool IsDefault { get; set; }
    public string Status { get; set; } = "Draft";
}

public sealed class PostingRuleLineRecord
{
    public Guid PostingRuleLineId { get; set; }
    public Guid PostingRuleId { get; set; }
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

public sealed class BankAccountRecord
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

public sealed class ReceivableEntryRecord
{
    public Guid ReceivableEntryId { get; set; }
    public Guid HotelId { get; set; }
    public string PartyType { get; set; } = string.Empty;
    public Guid? PartyId { get; set; }
    public string? PartyNameSnapshot { get; set; }
    public string? DocumentNumber { get; set; }
    public DateOnly DocumentDate { get; set; }
    public DateOnly? DueDate { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public string ReceivableStatus { get; set; } = "Open";
}

public sealed class TaxLedgerEntryRecord
{
    public Guid TaxLedgerEntryId { get; set; }
    public Guid HotelId { get; set; }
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

public sealed class CashBankLedgerEntryRecord
{
    public Guid CashBankLedgerEntryId { get; set; }
    public Guid HotelId { get; set; }
    public Guid AccountId { get; set; }
    public Guid? BankAccountId { get; set; }
    public string? PaymentMethod { get; set; }
    public DateOnly TransactionDate { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Description { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public string ReconciliationStatus { get; set; } = "Unreconciled";
}

public sealed class CashierShiftSessionRecord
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
    public TimeSpan? PlannedStartLocalTime { get; set; }
    public TimeSpan? PlannedEndLocalTime { get; set; }
    public DateTime? PlannedEndOnUtc { get; set; }
    public int GraceMinutesAfterEnd { get; set; } = 30;
    public DateTime StartedOnUtc { get; set; }
    public DateTime? ClosedOnUtc { get; set; }
    public string ShiftStatus { get; set; } = "Open";
    public bool IsOverdue { get; set; }
    public DateTime? OverdueOnUtc { get; set; }
    public string? OverdueReason { get; set; }
}

public sealed class BankReconciliationLineRecord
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
