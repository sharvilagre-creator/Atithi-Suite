using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Finance;

public sealed class FinanceReportServiceTests
{
    [Fact]
    public async Task TrialBalanceAndGeneralLedger_MapRepositoryRows()
    {
        var finance = new FinanceRepositoryStub();
        var reports = new FinanceReportRepositoryStub();
        var hotelId = Guid.NewGuid();
        reports.TrialBalanceRows.Add(new() { AccountId = Guid.NewGuid(), AccountCode = "1000", AccountName = "Cash", ClosingDebit = 1000 });
        reports.GeneralLedgerRows.Add(new() { PostingDate = new DateOnly(2026, 6, 3), JournalNumber = "JV-1", DebitAmount = 1000, RunningBalance = 1000 });
        var service = new FinanceReportService(reports, finance, new NoopLogger<FinanceReportService>());

        var trialBalance = await service.GetTrialBalanceAsync(new FinanceReportQuery { HotelId = hotelId, FromDate = new DateOnly(2026, 6, 1), ToDate = new DateOnly(2026, 6, 30) });
        var ledger = await service.GetGeneralLedgerAsync(new FinanceReportQuery { HotelId = hotelId, AccountId = reports.TrialBalanceRows[0].AccountId });

        Assert.Single(trialBalance);
        Assert.Single(ledger);
    }

    [Fact]
    public async Task StatementsAndBooks_MapAllReportFamilies()
    {
        var finance = new FinanceRepositoryStub();
        var reports = new FinanceReportRepositoryStub();
        var hotelId = Guid.NewGuid();
        reports.StatementRows.Add(new() { AccountClass = "Income", AccountType = "Revenue", AccountId = Guid.NewGuid(), AccountCode = "4000", AccountName = "Room Revenue", CreditAmount = 1000, BalanceAmount = 1000 });
        reports.GeneralLedgerRows.Add(new() { PostingDate = new DateOnly(2026, 6, 3), JournalNumber = "JV-1", CreditAmount = 1000, RunningBalance = 1000 });
        var service = new FinanceReportService(reports, finance, new NoopLogger<FinanceReportService>());

        Assert.Single(await service.GetProfitAndLossAsync(new FinanceReportQuery { HotelId = hotelId }));
        Assert.Single(await service.GetBalanceSheetAsync(new FinanceReportQuery { HotelId = hotelId }));
        Assert.Single(await service.GetDayBookAsync(new FinanceReportQuery { HotelId = hotelId }));
        Assert.Single(await service.GetCashBookAsync(new FinanceReportQuery { HotelId = hotelId }));
        Assert.Single(await service.GetBankBookAsync(new FinanceReportQuery { HotelId = hotelId }));
    }
}
