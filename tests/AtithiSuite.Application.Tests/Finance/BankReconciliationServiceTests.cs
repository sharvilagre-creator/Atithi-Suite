using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Finance;

public sealed class BankReconciliationServiceTests
{
    [Fact]
    public async Task Import_AutoMatchesCandidateByReferenceAmountAndDate()
    {
        var repository = new FinanceRepositoryStub();
        var hotelId = Guid.NewGuid();
        var bankAccountId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        repository.CashBankLedger.Add(new() { CashBankLedgerEntryId = candidateId, HotelId = hotelId, BankAccountId = bankAccountId, AccountId = Guid.NewGuid(), TransactionDate = new DateOnly(2026, 6, 3), ReferenceNumber = "UTR-1", CreditAmount = 1000, ReconciliationStatus = "Unreconciled" });
        var service = new BankReconciliationService(repository);

        var rows = await service.ImportAsync(new BankReconciliationImportRequest
        {
            HotelId = hotelId,
            BankAccountId = bankAccountId,
            Lines = [new() { StatementDate = new DateOnly(2026, 6, 3), BankReferenceNumber = "UTR-1", CreditAmount = 1000 }]
        }, Guid.NewGuid());

        Assert.Single(rows);
        Assert.Equal(candidateId, rows[0].MatchedCashBankLedgerEntryId);
        Assert.Equal("Matched", rows[0].MatchStatus);
    }

    [Fact]
    public async Task Ignore_RequiresReasonAndMarksLineIgnored()
    {
        var repository = new FinanceRepositoryStub();
        var lineId = Guid.NewGuid();
        repository.BankReconciliationLines.Add(new() { BankReconciliationLineId = lineId, HotelId = Guid.NewGuid(), BankAccountId = Guid.NewGuid(), StatementDate = new DateOnly(2026, 6, 3), MatchStatus = "Unmatched" });
        var service = new BankReconciliationService(repository);

        await Assert.ThrowsAsync<FinanceValidationException>(() => service.IgnoreAsync(lineId, "", Guid.NewGuid()));
        var ignored = await service.IgnoreAsync(lineId, "Bank charge", Guid.NewGuid());

        Assert.Equal("Ignored", ignored.MatchStatus);
    }
}
