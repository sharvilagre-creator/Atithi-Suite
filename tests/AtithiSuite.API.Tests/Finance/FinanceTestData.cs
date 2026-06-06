using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.Finance;

public static class FinanceTestData
{
    public static readonly Guid HotelId = Guid.Parse("10101010-1010-1010-1010-101010101010");
    public static readonly Guid AccountGroupId = Guid.Parse("20202020-2020-2020-2020-202020202020");
    public static readonly Guid CashAccountId = Guid.Parse("30303030-3030-3030-3030-303030303030");
    public static readonly Guid RevenueAccountId = Guid.Parse("40404040-4040-4040-4040-404040404040");

    public static AccountGroupRecord AccountGroup(string code = "ASSET", string name = "Assets") => new()
    {
        AccountGroupId = AccountGroupId,
        GroupCode = code,
        GroupName = name,
        AccountClass = "Asset",
        DisplayOrder = 10,
        Status = "Active"
    };

    public static ChartOfAccountRecord ChartOfAccount(
        Guid? accountId = null,
        string code = "1000",
        string name = "Cash",
        string accountType = "Cash",
        string normalBalance = "Debit") => new()
    {
        AccountId = accountId ?? CashAccountId,
        HotelId = HotelId,
        AccountGroupId = AccountGroupId,
        AccountCode = code,
        AccountName = name,
        AccountType = accountType,
        NormalBalance = normalBalance,
        AllowManualPosting = true,
        Status = "Active",
        RowVersion = [1, 2, 3, 4]
    };

    public static FiscalYearRecord FiscalYear() => new()
    {
        FiscalYearId = Guid.Parse("50505050-5050-5050-5050-505050505050"),
        HotelId = HotelId,
        FiscalYearCode = "FY2026",
        FiscalYearName = "FY 2026",
        StartDate = new DateOnly(2026, 4, 1),
        EndDate = new DateOnly(2027, 3, 31),
        IsCurrent = true,
        FiscalYearStatus = "Open"
    };

    public static AccountingPeriodRecord AccountingPeriod() => new()
    {
        AccountingPeriodId = Guid.Parse("60606060-6060-6060-6060-606060606060"),
        FiscalYearId = FiscalYear().FiscalYearId,
        HotelId = HotelId,
        PeriodCode = "2026-04",
        PeriodName = "April 2026",
        StartDate = new DateOnly(2026, 4, 1),
        EndDate = new DateOnly(2026, 4, 30),
        PeriodStatus = "Open"
    };

    public static PostingRuleRecord PostingRule(string eventCode = "INVOICE_POSTED") => new()
    {
        PostingRuleId = Guid.Parse("70707070-7070-7070-7070-707070707070"),
        HotelId = HotelId,
        EventCode = eventCode,
        RuleName = "Invoice posting",
        SourceType = "Invoice",
        PostingTiming = "OnEvent",
        IsDefault = true,
        Status = "Active"
    };

    public static AccountingPostingQueueRecord PostingQueueItem(string status = "Pending") => new()
    {
        AccountingPostingQueueId = Guid.Parse("80808080-8080-8080-8080-808080808080"),
        HotelId = HotelId,
        EventCode = "INVOICE_POSTED",
        SourceType = "Invoice",
        SourceId = Guid.Parse("90909090-9090-9090-9090-909090909090"),
        SourceDocumentNumber = "INV-1001",
        PostingDate = new DateOnly(2026, 4, 15),
        QueueStatus = status,
        CreatedOnUtc = DateTime.UtcNow
    };

    public static JournalEntryRecord JournalEntry() => new()
    {
        JournalEntryId = Guid.Parse("a0a0a0a0-a0a0-a0a0-a0a0-a0a0a0a0a0a0"),
        HotelId = HotelId,
        JournalNumber = "JV-1001",
        JournalType = "System",
        PostingDate = new DateOnly(2026, 4, 15),
        SourceType = "Invoice",
        SourceId = Guid.Parse("90909090-9090-9090-9090-909090909090"),
        SourceDocumentNumber = "INV-1001",
        Description = "Invoice posting",
        TotalDebit = 1180m,
        TotalCredit = 1180m,
        JournalStatus = "Posted"
    };

    public static ManualJournalRequest BalancedManualJournal() => new()
    {
        HotelId = HotelId,
        PostingDate = new DateOnly(2026, 4, 15),
        JournalType = "Manual",
        Description = "Opening adjustment",
        Lines =
        [
            new() { AccountId = CashAccountId, DebitAmount = 100m, CreditAmount = 0m },
            new() { AccountId = RevenueAccountId, DebitAmount = 0m, CreditAmount = 100m }
        ]
    };
}
