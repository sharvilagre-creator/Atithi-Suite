using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Finance;

public sealed class FinanceReceivableServiceTests
{
    [Fact]
    public async Task GetAgeing_GroupsOpenBalancesByDueDateBuckets()
    {
        var repository = new FinanceRepositoryStub();
        var hotelId = Guid.NewGuid();
        repository.Receivables.Add(new() { ReceivableEntryId = Guid.NewGuid(), HotelId = hotelId, PartyType = "Guest", DocumentDate = new DateOnly(2026, 5, 1), DueDate = new DateOnly(2026, 5, 30), BalanceAmount = 100, ReceivableStatus = "Open" });
        repository.Receivables.Add(new() { ReceivableEntryId = Guid.NewGuid(), HotelId = hotelId, PartyType = "Corporate", DocumentDate = new DateOnly(2026, 4, 1), DueDate = new DateOnly(2026, 4, 1), BalanceAmount = 500, ReceivableStatus = "Open" });
        var service = new FinanceReceivableService(repository);

        var buckets = await service.GetAgeingAsync(hotelId, new DateOnly(2026, 6, 3));

        Assert.Contains(buckets, bucket => bucket.Bucket == "0-7" && bucket.BalanceAmount == 100);
        Assert.Contains(buckets, bucket => bucket.Bucket == "60+" && bucket.BalanceAmount == 500);
    }

    [Fact]
    public async Task List_ReturnsReceivablesForHotelAndStatus()
    {
        var repository = new FinanceRepositoryStub();
        var hotelId = Guid.NewGuid();
        repository.Receivables.Add(new() { ReceivableEntryId = Guid.NewGuid(), HotelId = hotelId, PartyType = "Guest", DocumentDate = new DateOnly(2026, 6, 1), BalanceAmount = 250, ReceivableStatus = "Open" });

        var rows = await new FinanceReceivableService(repository).ListAsync(new FinanceLedgerQuery { HotelId = hotelId, Status = "Open" });

        Assert.Single(rows);
    }
}
