namespace AtithiSuite.Core.Interfaces;

public interface IFinanceReportRepository
{
    Task<IReadOnlyList<TrialBalanceRowRecord>> GetTrialBalanceAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GeneralLedgerRowRecord>> GetGeneralLedgerAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FinanceStatementRowRecord>> GetProfitAndLossAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FinanceStatementRowRecord>> GetBalanceSheetAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GeneralLedgerRowRecord>> GetDayBookAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GeneralLedgerRowRecord>> GetCashBookAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GeneralLedgerRowRecord>> GetBankBookAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default);
}

public sealed class FinanceReportQueryRecord
{
    public Guid HotelId { get; set; }
    public Guid? AccountId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public DateOnly? AsOfDate { get; set; }
}

public sealed class TrialBalanceRowRecord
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

public sealed class GeneralLedgerRowRecord
{
    public DateOnly PostingDate { get; set; }
    public string JournalNumber { get; set; } = string.Empty;
    public string? SourceDocumentNumber { get; set; }
    public string? Description { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public decimal RunningBalance { get; set; }
}

public sealed class FinanceStatementRowRecord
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
