using System.Diagnostics;
using Microsoft.Extensions.Logging;
using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IFinanceReportService
{
    Task<IReadOnlyList<TrialBalanceRowDto>> GetTrialBalanceAsync(FinanceReportQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GeneralLedgerRowDto>> GetGeneralLedgerAsync(FinanceReportQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FinanceStatementRowDto>> GetProfitAndLossAsync(FinanceReportQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FinanceStatementRowDto>> GetBalanceSheetAsync(FinanceReportQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GeneralLedgerRowDto>> GetDayBookAsync(FinanceReportQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GeneralLedgerRowDto>> GetCashBookAsync(FinanceReportQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GeneralLedgerRowDto>> GetBankBookAsync(FinanceReportQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TaxLedgerEntryDto>> GetGstOutputRegisterAsync(FinanceReportQuery query, CancellationToken cancellationToken = default);
}

public sealed class FinanceReportService : IFinanceReportService
{
    private readonly IFinanceReportRepository _repository;
    private readonly IFinanceRepository _financeRepository;
    private readonly ILogger<FinanceReportService> _logger;

    public FinanceReportService(
        IFinanceReportRepository repository,
        IFinanceRepository financeRepository,
        ILogger<FinanceReportService> logger)
    {
        _repository = repository;
        _financeRepository = financeRepository;
        _logger = logger;
    }

    public async Task<IReadOnlyList<TrialBalanceRowDto>> GetTrialBalanceAsync(FinanceReportQuery query, CancellationToken cancellationToken = default) =>
        await TimedAsync("trial-balance", query.HotelId, async () =>
            (await _repository.GetTrialBalanceAsync(ToRecord(query), cancellationToken)).Select(Map).ToList());

    public async Task<IReadOnlyList<GeneralLedgerRowDto>> GetGeneralLedgerAsync(FinanceReportQuery query, CancellationToken cancellationToken = default) =>
        await TimedAsync("general-ledger", query.HotelId, async () =>
            (await _repository.GetGeneralLedgerAsync(ToRecord(query), cancellationToken)).Select(Map).ToList());

    public async Task<IReadOnlyList<FinanceStatementRowDto>> GetProfitAndLossAsync(FinanceReportQuery query, CancellationToken cancellationToken = default) =>
        await TimedAsync("profit-loss", query.HotelId, async () =>
            (await _repository.GetProfitAndLossAsync(ToRecord(query), cancellationToken)).Select(Map).ToList());

    public async Task<IReadOnlyList<FinanceStatementRowDto>> GetBalanceSheetAsync(FinanceReportQuery query, CancellationToken cancellationToken = default) =>
        await TimedAsync("balance-sheet", query.HotelId, async () =>
            (await _repository.GetBalanceSheetAsync(ToRecord(query), cancellationToken)).Select(Map).ToList());

    public async Task<IReadOnlyList<GeneralLedgerRowDto>> GetDayBookAsync(FinanceReportQuery query, CancellationToken cancellationToken = default) =>
        await TimedAsync("day-book", query.HotelId, async () =>
            (await _repository.GetDayBookAsync(ToRecord(query), cancellationToken)).Select(Map).ToList());

    public async Task<IReadOnlyList<GeneralLedgerRowDto>> GetCashBookAsync(FinanceReportQuery query, CancellationToken cancellationToken = default) =>
        await TimedAsync("cash-book", query.HotelId, async () =>
            (await _repository.GetCashBookAsync(ToRecord(query), cancellationToken)).Select(Map).ToList());

    public async Task<IReadOnlyList<GeneralLedgerRowDto>> GetBankBookAsync(FinanceReportQuery query, CancellationToken cancellationToken = default) =>
        await TimedAsync("bank-book", query.HotelId, async () =>
            (await _repository.GetBankBookAsync(ToRecord(query), cancellationToken)).Select(Map).ToList());

    public async Task<IReadOnlyList<TaxLedgerEntryDto>> GetGstOutputRegisterAsync(FinanceReportQuery query, CancellationToken cancellationToken = default) =>
        await TimedAsync("gst-output-register", query.HotelId, async () =>
            (await _financeRepository.ListTaxLedgerAsync(new FinanceLedgerQuery
            {
                HotelId = query.HotelId,
                FromDate = query.FromDate,
                ToDate = query.ToDate
            }, cancellationToken)).Select(Map).ToList());

    private async Task<T> TimedAsync<T>(string reportCode, Guid hotelId, Func<Task<T>> action)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            return await action();
        }
        finally
        {
            sw.Stop();
            _logger.LogInformation("Finance report {ReportCode} generated for hotel {HotelId} in {ElapsedMs}ms", reportCode, hotelId, sw.ElapsedMilliseconds);
        }
    }

    private static FinanceReportQueryRecord ToRecord(FinanceReportQuery query) => new()
    {
        HotelId = query.HotelId,
        AccountId = query.AccountId,
        FromDate = query.FromDate,
        ToDate = query.ToDate,
        AsOfDate = query.AsOfDate
    };

    private static TrialBalanceRowDto Map(TrialBalanceRowRecord row) => new()
    {
        AccountId = row.AccountId,
        AccountCode = row.AccountCode,
        AccountName = row.AccountName,
        OpeningDebit = row.OpeningDebit,
        OpeningCredit = row.OpeningCredit,
        PeriodDebit = row.PeriodDebit,
        PeriodCredit = row.PeriodCredit,
        ClosingDebit = row.ClosingDebit,
        ClosingCredit = row.ClosingCredit
    };

    private static GeneralLedgerRowDto Map(GeneralLedgerRowRecord row) => new()
    {
        PostingDate = row.PostingDate,
        JournalNumber = row.JournalNumber,
        SourceDocumentNumber = row.SourceDocumentNumber,
        Description = row.Description,
        DebitAmount = row.DebitAmount,
        CreditAmount = row.CreditAmount,
        RunningBalance = row.RunningBalance
    };

    private static FinanceStatementRowDto Map(FinanceStatementRowRecord row) => new()
    {
        AccountClass = row.AccountClass,
        AccountType = row.AccountType,
        AccountId = row.AccountId,
        AccountCode = row.AccountCode,
        AccountName = row.AccountName,
        DebitAmount = row.DebitAmount,
        CreditAmount = row.CreditAmount,
        BalanceAmount = row.BalanceAmount
    };

    private static TaxLedgerEntryDto Map(TaxLedgerEntryRecord row) => new()
    {
        TaxLedgerEntryId = row.TaxLedgerEntryId,
        HotelId = row.HotelId,
        TaxType = row.TaxType,
        TaxName = row.TaxName,
        GstinSnapshot = row.GstinSnapshot,
        PlaceOfSupply = row.PlaceOfSupply,
        TaxableAmount = row.TaxableAmount,
        TaxRate = row.TaxRate,
        CgstAmount = row.CgstAmount,
        SgstAmount = row.SgstAmount,
        IgstAmount = row.IgstAmount,
        TotalTaxAmount = row.TotalTaxAmount,
        Irn = row.Irn,
        EInvoiceStatus = row.EInvoiceStatus
    };
}
