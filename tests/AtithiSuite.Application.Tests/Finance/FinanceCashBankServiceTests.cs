using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Finance;

public sealed class FinanceCashBankServiceTests
{
    [Fact]
    public async Task List_ReturnsLedgerEntriesWithReconciliationStatus()
    {
        var repository = new FinanceRepositoryStub();
        var hotelId = Guid.NewGuid();
        var bankAccountId = Guid.NewGuid();
        repository.CashBankLedger.Add(new() { CashBankLedgerEntryId = Guid.NewGuid(), HotelId = hotelId, BankAccountId = bankAccountId, AccountId = Guid.NewGuid(), TransactionDate = new DateOnly(2026, 6, 3), ReferenceNumber = "UPI-1", DebitAmount = 1000, ReconciliationStatus = "Unreconciled" });

        var rows = await new FinanceCashBankService(repository).ListAsync(new FinanceLedgerQuery { HotelId = hotelId, BankAccountId = bankAccountId, Status = "Unreconciled" });

        Assert.Single(rows);
        Assert.Equal("UPI-1", rows[0].ReferenceNumber);
    }
}
