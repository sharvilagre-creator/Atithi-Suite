using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Finance;

public sealed class FinanceSetupServiceTests
{
    [Fact]
    public async Task SaveAccountGroupAndChartOfAccount_RoundTripsActiveAccount()
    {
        var repository = new FinanceRepositoryStub();
        var service = new FinanceSetupService(repository);
        var hotelId = Guid.NewGuid();

        var group = await service.SaveAccountGroupAsync(new SaveAccountGroupRequest
        {
            GroupCode = "AST",
            GroupName = "Assets",
            AccountClass = "Asset",
            DisplayOrder = 1,
            Status = "Active"
        }, Guid.NewGuid());

        var account = await service.SaveChartOfAccountAsync(new SaveChartOfAccountRequest
        {
            HotelId = hotelId,
            AccountGroupId = group.AccountGroupId,
            AccountCode = "1000",
            AccountName = "Cash",
            AccountType = "Asset",
            NormalBalance = "Debit",
            AllowManualPosting = true,
            Status = "Active"
        }, Guid.NewGuid());

        var rows = await service.ListChartOfAccountsAsync(hotelId, "Asset", "Active");

        Assert.Equal("Cash", account.AccountName);
        Assert.Single(rows);
    }

    [Fact]
    public async Task SavePostingRule_RejectsInactiveAccounts()
    {
        var repository = new FinanceRepositoryStub();
        var service = new FinanceSetupService(repository);
        var inactiveAccountId = Guid.NewGuid();
        repository.ChartOfAccounts.Add(new() { AccountId = inactiveAccountId, AccountCode = "999", AccountName = "Dormant", AccountType = "Asset", Status = "Inactive" });

        await Assert.ThrowsAsync<FinanceValidationException>(() => service.SavePostingRuleAsync(new SavePostingRuleRequest
        {
            EventCode = "INVOICE_POSTED",
            RuleName = "Invoice",
            SourceType = "Invoice",
            PostingTiming = "OnEvent",
            Status = "Active",
            Lines =
            [
                new() { LineNumber = 1, DebitCredit = "Debit", AccountId = inactiveAccountId, AmountSource = "Amount", Status = "Active" },
                new() { LineNumber = 2, DebitCredit = "Credit", AccountId = inactiveAccountId, AmountSource = "Amount", Status = "Active" }
            ]
        }, Guid.NewGuid()));
    }

    [Fact]
    public async Task SaveLedgerMapping_StoresActiveMappingWithAccountDetails()
    {
        var repository = new FinanceRepositoryStub();
        var service = new FinanceSetupService(repository);
        var hotelId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        repository.ChartOfAccounts.Add(new()
        {
            AccountId = accountId,
            HotelId = hotelId,
            AccountCode = "4100",
            AccountName = "Room Revenue",
            AccountType = "Revenue",
            Status = "Active"
        });

        var saved = await service.SaveLedgerMappingAsync(new SaveLedgerMappingRequest
        {
            HotelId = hotelId,
            MappingType = "Revenue",
            SourceKey = "ROOM",
            SourceName = "Room Revenue",
            AccountId = accountId,
            EffectiveFrom = new DateOnly(2026, 4, 1),
            Status = "Active"
        }, Guid.NewGuid());

        Assert.Equal("4100", saved.AccountCode);
        Assert.Single(await service.ListLedgerMappingsAsync(hotelId, "Revenue", "Active"));
    }

    [Fact]
    public async Task SaveLedgerMapping_RejectsDuplicateActiveSourceKey()
    {
        var repository = new FinanceRepositoryStub();
        var service = new FinanceSetupService(repository);
        var hotelId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        repository.ChartOfAccounts.Add(new()
        {
            AccountId = accountId,
            HotelId = hotelId,
            AccountCode = "1000",
            AccountName = "Cash",
            AccountType = "Cash",
            Status = "Active"
        });
        repository.LedgerMappings.Add(new()
        {
            LedgerMappingId = Guid.NewGuid(),
            HotelId = hotelId,
            MappingType = "Payment",
            SourceKey = "CASH",
            AccountId = accountId,
            Status = "Active"
        });

        await Assert.ThrowsAsync<FinanceConflictException>(() => service.SaveLedgerMappingAsync(new SaveLedgerMappingRequest
        {
            HotelId = hotelId,
            MappingType = "Payment",
            SourceKey = "cash",
            AccountId = accountId,
            Status = "Active"
        }, Guid.NewGuid()));
    }

    [Fact]
    public async Task SaveLedgerMapping_RejectsIncompatibleAccountType()
    {
        var repository = new FinanceRepositoryStub();
        var service = new FinanceSetupService(repository);
        var hotelId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        repository.ChartOfAccounts.Add(new()
        {
            AccountId = accountId,
            HotelId = hotelId,
            AccountCode = "5000",
            AccountName = "Laundry Expense",
            AccountType = "Expense",
            Status = "Active"
        });

        await Assert.ThrowsAsync<FinanceValidationException>(() => service.SaveLedgerMappingAsync(new SaveLedgerMappingRequest
        {
            HotelId = hotelId,
            MappingType = "Revenue",
            SourceKey = "LAUNDRY",
            AccountId = accountId,
            Status = "Active"
        }, Guid.NewGuid()));
    }
}
