using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Tests.Finance;

internal sealed class FinanceRepositoryStub : IFinanceRepository
{
    public List<AccountGroupRecord> AccountGroups { get; } = [];
    public List<ChartOfAccountRecord> ChartOfAccounts { get; } = [];
    public List<LedgerMappingRecord> LedgerMappings { get; } = [];
    public HashSet<Guid> AccountsWithLedgerEntries { get; } = [];
    public List<FiscalYearRecord> FiscalYears { get; } = [];
    public List<AccountingPeriodRecord> AccountingPeriods { get; } = [];
    public List<PostingRuleRecord> PostingRules { get; } = [];
    public List<PostingRuleLineRecord> PostingRuleLines { get; } = [];
    public List<BankAccountRecord> BankAccounts { get; } = [];
    public List<ReceivableEntryRecord> Receivables { get; } = [];
    public List<CashBankLedgerEntryRecord> CashBankLedger { get; } = [];
    public List<TaxLedgerEntryRecord> TaxLedger { get; } = [];
    public List<CashierShiftSessionRecord> CashierShifts { get; } = [];
    public Dictionary<Guid, string?> HotelTimeZoneCodes { get; } = [];
    public List<BankReconciliationLineRecord> BankReconciliationLines { get; } = [];
    public int? LastOverdueBatchSize { get; private set; }
    public DateTime? LastOverdueUtcNow { get; private set; }
    public string? LastOverdueReason { get; private set; }
    public Exception? FlagOverdueException { get; set; }

    public Task<IReadOnlyList<AccountGroupRecord>> ListAccountGroupsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AccountGroupRecord>>(AccountGroups.OrderBy(item => item.DisplayOrder).ToList());

    public Task<AccountGroupRecord?> GetAccountGroupByCodeAsync(string groupCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(AccountGroups.FirstOrDefault(item => item.GroupCode.Equals(groupCode, StringComparison.OrdinalIgnoreCase)));

    public Task<AccountGroupRecord> SaveAccountGroupAsync(AccountGroupRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        record.AccountGroupId = EnsureId(record.AccountGroupId);
        Upsert(AccountGroups, record, item => item.AccountGroupId == record.AccountGroupId);
        return Task.FromResult(record);
    }

    public Task<IReadOnlyList<ChartOfAccountRecord>> ListChartOfAccountsAsync(Guid? hotelId, string? accountType = null, string? status = null, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ChartOfAccountRecord>>(ChartOfAccounts
            .Where(item => hotelId is null || item.HotelId == hotelId || item.HotelId is null)
            .Where(item => string.IsNullOrWhiteSpace(accountType) || item.AccountType.Equals(accountType, StringComparison.OrdinalIgnoreCase))
            .Where(item => string.IsNullOrWhiteSpace(status) || item.Status.Equals(status, StringComparison.OrdinalIgnoreCase))
            .ToList());

    public Task<ChartOfAccountRecord?> GetChartOfAccountAsync(Guid accountId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ChartOfAccounts.FirstOrDefault(item => item.AccountId == accountId));

    public Task<ChartOfAccountRecord> SaveChartOfAccountAsync(ChartOfAccountRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        record.AccountId = EnsureId(record.AccountId);
        record.RowVersion = record.RowVersion.Length == 0 ? [1] : record.RowVersion;
        Upsert(ChartOfAccounts, record, item => item.AccountId == record.AccountId);
        return Task.FromResult(record);
    }

    public Task<bool> AccountHasLedgerEntriesAsync(Guid accountId, CancellationToken cancellationToken = default) =>
        Task.FromResult(AccountsWithLedgerEntries.Contains(accountId));

    public Task<IReadOnlyList<LedgerMappingRecord>> ListLedgerMappingsAsync(Guid hotelId, string? mappingType = null, string? status = null, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<LedgerMappingRecord>>(LedgerMappings
            .Where(item => item.HotelId == hotelId)
            .Where(item => string.IsNullOrWhiteSpace(mappingType) || item.MappingType.Equals(mappingType, StringComparison.OrdinalIgnoreCase))
            .Where(item => string.IsNullOrWhiteSpace(status) || item.Status.Equals(status, StringComparison.OrdinalIgnoreCase))
            .ToList());

    public Task<LedgerMappingRecord> SaveLedgerMappingAsync(LedgerMappingRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        record.LedgerMappingId = EnsureId(record.LedgerMappingId);
        var account = ChartOfAccounts.FirstOrDefault(item => item.AccountId == record.AccountId);
        record.AccountCode = account?.AccountCode ?? record.AccountCode;
        record.AccountName = account?.AccountName ?? record.AccountName;
        Upsert(LedgerMappings, record, item => item.LedgerMappingId == record.LedgerMappingId);
        return Task.FromResult(record);
    }

    public Task<IReadOnlyList<FiscalYearRecord>> ListFiscalYearsAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<FiscalYearRecord>>(FiscalYears.Where(item => item.HotelId == hotelId).ToList());

    public Task<FiscalYearRecord> SaveFiscalYearAsync(FiscalYearRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        record.FiscalYearId = EnsureId(record.FiscalYearId);
        Upsert(FiscalYears, record, item => item.FiscalYearId == record.FiscalYearId);
        return Task.FromResult(record);
    }

    public Task<IReadOnlyList<AccountingPeriodRecord>> ListAccountingPeriodsAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AccountingPeriodRecord>>(AccountingPeriods.Where(item => item.HotelId == hotelId).ToList());

    public Task<AccountingPeriodRecord?> GetOpenPeriodAsync(Guid hotelId, DateOnly postingDate, CancellationToken cancellationToken = default) =>
        Task.FromResult(AccountingPeriods.FirstOrDefault(item =>
            item.HotelId == hotelId &&
            item.PeriodStatus.Equals("Open", StringComparison.OrdinalIgnoreCase) &&
            item.StartDate <= postingDate &&
            item.EndDate >= postingDate));

    public Task<AccountingPeriodRecord?> GetAccountingPeriodAsync(Guid accountingPeriodId, CancellationToken cancellationToken = default) =>
        Task.FromResult(AccountingPeriods.FirstOrDefault(item => item.AccountingPeriodId == accountingPeriodId));

    public Task<AccountingPeriodRecord> SaveAccountingPeriodAsync(AccountingPeriodRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        record.AccountingPeriodId = EnsureId(record.AccountingPeriodId);
        Upsert(AccountingPeriods, record, item => item.AccountingPeriodId == record.AccountingPeriodId);
        return Task.FromResult(record);
    }

    public Task<AccountingPeriodRecord?> SetAccountingPeriodStatusAsync(Guid accountingPeriodId, string status, Guid actorId, CancellationToken cancellationToken = default)
    {
        var period = AccountingPeriods.FirstOrDefault(item => item.AccountingPeriodId == accountingPeriodId);
        if (period is not null)
        {
            period.PeriodStatus = status;
        }

        return Task.FromResult(period);
    }

    public Task<IReadOnlyList<PostingRuleRecord>> ListPostingRulesAsync(Guid? hotelId, string? eventCode, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PostingRuleRecord>>(PostingRules
            .Where(item => hotelId is null || item.HotelId == hotelId || item.HotelId is null)
            .Where(item => string.IsNullOrWhiteSpace(eventCode) || item.EventCode.Equals(eventCode, StringComparison.OrdinalIgnoreCase))
            .ToList());

    public Task<PostingRuleRecord?> GetPostingRuleAsync(Guid postingRuleId, CancellationToken cancellationToken = default) =>
        Task.FromResult(PostingRules.FirstOrDefault(item => item.PostingRuleId == postingRuleId));

    public Task<PostingRuleRecord?> GetActivePostingRuleAsync(Guid? hotelId, string eventCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(PostingRules.FirstOrDefault(item =>
            item.Status.Equals("Active", StringComparison.OrdinalIgnoreCase) &&
            item.EventCode.Equals(eventCode, StringComparison.OrdinalIgnoreCase) &&
            (item.HotelId == hotelId || item.HotelId is null)));

    public Task<IReadOnlyList<PostingRuleLineRecord>> ListPostingRuleLinesAsync(Guid postingRuleId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PostingRuleLineRecord>>(PostingRuleLines.Where(item => item.PostingRuleId == postingRuleId).OrderBy(item => item.LineNumber).ToList());

    public Task<PostingRuleRecord> SavePostingRuleAsync(PostingRuleRecord record, IReadOnlyList<PostingRuleLineRecord> lines, Guid actorId, CancellationToken cancellationToken = default)
    {
        record.PostingRuleId = EnsureId(record.PostingRuleId);
        Upsert(PostingRules, record, item => item.PostingRuleId == record.PostingRuleId);
        PostingRuleLines.RemoveAll(item => item.PostingRuleId == record.PostingRuleId);
        PostingRuleLines.AddRange(lines.Select(line =>
        {
            line.PostingRuleId = record.PostingRuleId;
            line.PostingRuleLineId = EnsureId(line.PostingRuleLineId);
            return line;
        }));
        return Task.FromResult(record);
    }

    public Task<IReadOnlyList<BankAccountRecord>> ListBankAccountsAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<BankAccountRecord>>(BankAccounts.Where(item => item.HotelId == hotelId).ToList());

    public Task<BankAccountRecord> SaveBankAccountAsync(BankAccountRecord record, CancellationToken cancellationToken = default)
    {
        record.BankAccountId = EnsureId(record.BankAccountId);
        Upsert(BankAccounts, record, item => item.BankAccountId == record.BankAccountId);
        return Task.FromResult(record);
    }

    public Task<IReadOnlyList<ReceivableEntryRecord>> ListReceivablesAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ReceivableEntryRecord>>(Receivables
            .Where(item => item.HotelId == query.HotelId)
            .Where(item => string.IsNullOrWhiteSpace(query.Status) || item.ReceivableStatus.Equals(query.Status, StringComparison.OrdinalIgnoreCase))
            .Where(item => string.IsNullOrWhiteSpace(query.PartyType) || item.PartyType.Equals(query.PartyType, StringComparison.OrdinalIgnoreCase))
            .ToList());

    public Task<IReadOnlyList<CashBankLedgerEntryRecord>> ListCashBankLedgerAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CashBankLedgerEntryRecord>>(CashBankLedger
            .Where(item => item.HotelId == query.HotelId)
            .Where(item => query.BankAccountId is null || item.BankAccountId == query.BankAccountId)
            .Where(item => string.IsNullOrWhiteSpace(query.Status) || item.ReconciliationStatus.Equals(query.Status, StringComparison.OrdinalIgnoreCase))
            .ToList());

    public Task<CashBankLedgerEntryRecord?> GetCashBankLedgerEntryAsync(Guid cashBankLedgerEntryId, CancellationToken cancellationToken = default) =>
        Task.FromResult(CashBankLedger.FirstOrDefault(item => item.CashBankLedgerEntryId == cashBankLedgerEntryId));

    public Task<IReadOnlyList<TaxLedgerEntryRecord>> ListTaxLedgerAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TaxLedgerEntryRecord>>(TaxLedger.Where(item => item.HotelId == query.HotelId).ToList());

    public Task<IReadOnlyList<CashierShiftSessionRecord>> ListCashierShiftsAsync(Guid hotelId, string? status, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CashierShiftSessionRecord>>(CashierShifts
            .Where(item => item.HotelId == hotelId)
            .Where(item => string.IsNullOrWhiteSpace(status) || item.ShiftStatus.Equals(status, StringComparison.OrdinalIgnoreCase))
            .ToList());

    public Task<CashierShiftSessionRecord?> GetCashierShiftAsync(Guid cashierShiftSessionId, CancellationToken cancellationToken = default) =>
        Task.FromResult(CashierShifts.FirstOrDefault(item => item.CashierShiftSessionId == cashierShiftSessionId));

    public Task<string?> GetHotelTimeZoneCodeAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult(HotelTimeZoneCodes.TryGetValue(hotelId, out var timeZoneCode) ? timeZoneCode : null);

    public Task<CashierShiftSessionRecord?> GetOpenCashierShiftAsync(Guid hotelId, Guid userId, Guid? outletId, CancellationToken cancellationToken = default) =>
        Task.FromResult(CashierShifts.FirstOrDefault(item =>
            item.HotelId == hotelId &&
            item.UserId == userId &&
            item.OutletId == outletId &&
            (item.ShiftStatus == "Open" || item.ShiftStatus == "Overdue")));

    public Task<CashierShiftSessionRecord> OpenCashierShiftAsync(CashierShiftSessionRecord record, CancellationToken cancellationToken = default)
    {
        record.CashierShiftSessionId = EnsureId(record.CashierShiftSessionId);
        record.ShiftNumber = string.IsNullOrWhiteSpace(record.ShiftNumber) ? $"SHIFT-{CashierShifts.Count + 1:0000}" : record.ShiftNumber;
        record.StartedOnUtc = record.StartedOnUtc == default ? DateTime.UtcNow : record.StartedOnUtc;
        CashierShifts.Add(record);
        return Task.FromResult(record);
    }

    public Task<CashierShiftSessionRecord?> CloseCashierShiftAsync(Guid cashierShiftSessionId, decimal countedCashAmount, string? remarks, CancellationToken cancellationToken = default)
    {
        var shift = CashierShifts.FirstOrDefault(item => item.CashierShiftSessionId == cashierShiftSessionId && (item.ShiftStatus == "Open" || item.ShiftStatus == "Overdue"));
        if (shift is not null)
        {
            var closedOnUtc = DateTime.UtcNow;
            shift.ExpectedCashAmount = shift.OpeningCashAmount + CashBankLedger
                .Where(item => item.HotelId == shift.HotelId)
                .Where(item => item.PaymentMethod?.Equals("Cash", StringComparison.OrdinalIgnoreCase) == true)
                .Where(item => item.TransactionDate >= DateOnly.FromDateTime(shift.StartedOnUtc) && item.TransactionDate <= DateOnly.FromDateTime(closedOnUtc))
                .Sum(item => item.DebitAmount - item.CreditAmount);
            shift.CountedCashAmount = countedCashAmount;
            shift.VarianceAmount = countedCashAmount - shift.ExpectedCashAmount;
            shift.ClosedOnUtc = closedOnUtc;
            shift.ShiftStatus = "Closed";
        }

        return Task.FromResult(shift);
    }

    public Task<int> FlagOverdueCashierShiftsAsync(int batchSize, DateTime utcNow, string reason, CancellationToken cancellationToken = default)
    {
        LastOverdueBatchSize = batchSize;
        LastOverdueUtcNow = utcNow;
        LastOverdueReason = reason;
        if (FlagOverdueException is not null)
        {
            throw FlagOverdueException;
        }

        var rows = CashierShifts
            .Where(item => item.ShiftStatus == "Open")
            .Where(item => item.PlannedEndOnUtc is not null)
            .Where(item => item.PlannedEndOnUtc!.Value.AddMinutes(item.GraceMinutesAfterEnd) <= utcNow)
            .OrderBy(item => item.PlannedEndOnUtc)
            .Take(Math.Clamp(batchSize, 1, 500))
            .ToList();

        foreach (var row in rows)
        {
            row.ShiftStatus = "Overdue";
            row.IsOverdue = true;
            row.OverdueOnUtc ??= utcNow;
            row.OverdueReason = reason;
        }

        return Task.FromResult(rows.Count);
    }

    public Task<CashierShiftSessionRecord?> ApproveCashierShiftAsync(Guid cashierShiftSessionId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var shift = CashierShifts.FirstOrDefault(item => item.CashierShiftSessionId == cashierShiftSessionId && item.ShiftStatus == "Closed");
        if (shift is not null)
        {
            shift.ShiftStatus = "Approved";
        }

        return Task.FromResult(shift);
    }

    public Task<IReadOnlyList<BankReconciliationLineRecord>> ListBankReconciliationLinesAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<BankReconciliationLineRecord>>(BankReconciliationLines
            .Where(item => item.HotelId == query.HotelId)
            .Where(item => query.BankAccountId is null || item.BankAccountId == query.BankAccountId)
            .Where(item => string.IsNullOrWhiteSpace(query.Status) || item.MatchStatus.Equals(query.Status, StringComparison.OrdinalIgnoreCase))
            .ToList());

    public Task<BankReconciliationLineRecord?> GetBankReconciliationLineAsync(Guid lineId, CancellationToken cancellationToken = default) =>
        Task.FromResult(BankReconciliationLines.FirstOrDefault(item => item.BankReconciliationLineId == lineId));

    public Task<IReadOnlyList<BankReconciliationLineRecord>> ImportBankReconciliationLinesAsync(BankReconciliationImportCommand command, CancellationToken cancellationToken = default)
    {
        var created = command.Lines.Select(line => new BankReconciliationLineRecord
        {
            BankReconciliationLineId = Guid.NewGuid(),
            HotelId = command.HotelId,
            BankAccountId = command.BankAccountId,
            StatementDate = line.StatementDate,
            BankReferenceNumber = line.BankReferenceNumber,
            Description = line.Description,
            DebitAmount = line.DebitAmount,
            CreditAmount = line.CreditAmount,
            MatchStatus = "Unmatched"
        }).ToList();
        BankReconciliationLines.AddRange(created);
        return Task.FromResult<IReadOnlyList<BankReconciliationLineRecord>>(created);
    }

    public Task<BankReconciliationLineRecord?> MatchBankReconciliationLineAsync(BankReconciliationMatchCommand command, CancellationToken cancellationToken = default)
    {
        var line = BankReconciliationLines.FirstOrDefault(item => item.BankReconciliationLineId == command.LineId && item.MatchStatus == "Unmatched");
        var ledger = CashBankLedger.FirstOrDefault(item => item.CashBankLedgerEntryId == command.CashBankLedgerEntryId && item.ReconciliationStatus == "Unreconciled");
        if (line is not null && ledger is not null)
        {
            line.MatchedCashBankLedgerEntryId = command.CashBankLedgerEntryId;
            line.MatchStatus = command.MatchStatus;
            ledger.ReconciliationStatus = command.MatchStatus == "Matched" ? "Matched" : "ManuallyMatched";
        }

        return Task.FromResult(line is not null && ledger is not null ? line : null);
    }

    public Task<BankReconciliationLineRecord?> IgnoreBankReconciliationLineAsync(Guid lineId, string reason, Guid actorId, CancellationToken cancellationToken = default)
    {
        var line = BankReconciliationLines.FirstOrDefault(item => item.BankReconciliationLineId == lineId && item.MatchStatus == "Unmatched");
        if (line is not null)
        {
            line.MatchStatus = "Ignored";
        }

        return Task.FromResult(line);
    }

    public Task<IReadOnlyList<CashBankLedgerEntryRecord>> ListReconciliationCandidatesAsync(Guid hotelId, Guid bankAccountId, decimal amount, DateOnly statementDate, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CashBankLedgerEntryRecord>>(CashBankLedger
            .Where(item => item.HotelId == hotelId && item.BankAccountId == bankAccountId)
            .Where(item => item.ReconciliationStatus == "Unreconciled")
            .Where(item => Math.Abs(item.TransactionDate.DayNumber - statementDate.DayNumber) <= 3)
            .Where(item => item.DebitAmount == amount || item.CreditAmount == amount)
            .ToList());

    private static Guid EnsureId(Guid id) => id == Guid.Empty ? Guid.NewGuid() : id;

    private static void Upsert<T>(List<T> rows, T record, Func<T, bool> predicate)
    {
        var index = rows.FindIndex(item => predicate(item));
        if (index >= 0)
        {
            rows[index] = record;
        }
        else
        {
            rows.Add(record);
        }
    }
}

internal sealed class AccountingPostingRepositoryStub : IAccountingPostingRepository
{
    public List<AccountingPostingQueueRecord> QueueItems { get; } = [];
    public List<AccountingPostingLogRecord> Logs { get; } = [];
    public List<JournalEntryRecord> Journals { get; } = [];
    public List<JournalEntryLineRecord> JournalLines { get; } = [];
    public List<SourcePostingSnapshotRecord> SourceSnapshots { get; } = [];
    public int? LastClaimBatchSize { get; private set; }
    public string? LastClaimWorkerId { get; private set; }
    public DateTime? LastClaimUtcNow { get; private set; }

    public Task<PagedResult<AccountingPostingQueueRecord>> ListPostingQueueAsync(AccountingPostingQueueQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult(Page(QueueItems
            .Where(item => query.HotelId is null || item.HotelId == query.HotelId)
            .Where(item => string.IsNullOrWhiteSpace(query.QueueStatus) || item.QueueStatus.Equals(query.QueueStatus, StringComparison.OrdinalIgnoreCase))
            .Where(item => string.IsNullOrWhiteSpace(query.EventCode) || item.EventCode.Equals(query.EventCode, StringComparison.OrdinalIgnoreCase))
            .Where(item => string.IsNullOrWhiteSpace(query.SourceDocumentNumber) || (item.SourceDocumentNumber?.Contains(query.SourceDocumentNumber, StringComparison.OrdinalIgnoreCase) ?? false))
            .ToList(), query.PageNumber, query.PageSize));

    public Task<AccountingPostingQueueRecord?> GetPostingQueueAsync(Guid postingQueueId, CancellationToken cancellationToken = default) =>
        Task.FromResult(QueueItems.FirstOrDefault(item => item.AccountingPostingQueueId == postingQueueId));

    public Task<Guid?> GetPostingQueueHotelIdAsync(Guid postingQueueId, CancellationToken cancellationToken = default) =>
        Task.FromResult(QueueItems.FirstOrDefault(item => item.AccountingPostingQueueId == postingQueueId)?.HotelId);

    public Task<SourcePostingSnapshotRecord?> GetSourcePostingSnapshotAsync(Guid hotelId, string sourceType, Guid sourceId, string eventCode, DateOnly? postingDate, CancellationToken cancellationToken = default) =>
        Task.FromResult(SourceSnapshots.FirstOrDefault(item =>
            item.HotelId == hotelId &&
            item.SourceId == sourceId &&
            item.SourceType.Equals(sourceType, StringComparison.OrdinalIgnoreCase) &&
            item.EventCode.Equals(eventCode, StringComparison.OrdinalIgnoreCase)));

    public Task<AccountingPostingQueueRecord> UpsertPostingQueueAsync(AccountingPostingQueueRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        record.AccountingPostingQueueId = record.AccountingPostingQueueId == Guid.Empty ? Guid.NewGuid() : record.AccountingPostingQueueId;
        record.CreatedOnUtc = record.CreatedOnUtc == default ? DateTime.UtcNow : record.CreatedOnUtc;
        Upsert(QueueItems, record, item => item.AccountingPostingQueueId == record.AccountingPostingQueueId);
        return Task.FromResult(record);
    }

    public Task<IReadOnlyList<AccountingPostingQueueRecord>> ClaimPendingQueueAsync(int batchSize, string workerId, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        LastClaimBatchSize = batchSize;
        LastClaimWorkerId = workerId;
        LastClaimUtcNow = utcNow;
        var rows = QueueItems.Where(item => item.QueueStatus == "Pending").Take(batchSize).ToList();
        foreach (var row in rows)
        {
            row.QueueStatus = "Processing";
            row.AttemptCount++;
        }

        return Task.FromResult<IReadOnlyList<AccountingPostingQueueRecord>>(rows);
    }

    public Task<AccountingPostingQueueRecord?> MarkQueueStatusAsync(Guid postingQueueId, string status, string? errorCode, string? errorMessage, Guid? journalEntryId, CancellationToken cancellationToken = default)
    {
        var row = QueueItems.FirstOrDefault(item => item.AccountingPostingQueueId == postingQueueId);
        if (row is not null)
        {
            row.QueueStatus = status;
            row.LastErrorCode = errorCode;
            row.LastErrorMessage = errorMessage;
            row.JournalEntryId = journalEntryId ?? row.JournalEntryId;
        }

        return Task.FromResult(row);
    }

    public Task<IReadOnlyList<AccountingPostingLogRecord>> ListPostingLogsAsync(Guid? hotelId, Guid? postingQueueId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AccountingPostingLogRecord>>(Logs
            .Where(item => hotelId is null || item.HotelId == hotelId)
            .Where(item => postingQueueId is null || item.AccountingPostingQueueId == postingQueueId)
            .ToList());

    public Task AddPostingLogAsync(AccountingPostingLogRecord record, CancellationToken cancellationToken = default)
    {
        record.AccountingPostingLogId = record.AccountingPostingLogId == Guid.Empty ? Guid.NewGuid() : record.AccountingPostingLogId;
        Logs.Add(record);
        return Task.CompletedTask;
    }

    public Task<PagedResult<JournalEntryRecord>> ListJournalsAsync(JournalListQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult(Page(Journals
            .Where(item => query.HotelId is null || item.HotelId == query.HotelId)
            .Where(item => string.IsNullOrWhiteSpace(query.JournalType) || item.JournalType.Equals(query.JournalType, StringComparison.OrdinalIgnoreCase))
            .Where(item => string.IsNullOrWhiteSpace(query.JournalStatus) || item.JournalStatus.Equals(query.JournalStatus, StringComparison.OrdinalIgnoreCase))
            .ToList(), query.PageNumber, query.PageSize));

    public Task<JournalEntryRecord?> GetJournalAsync(Guid journalEntryId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Journals.FirstOrDefault(item => item.JournalEntryId == journalEntryId));

    public Task<Guid?> GetJournalHotelIdAsync(Guid journalEntryId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Journals.FirstOrDefault(item => item.JournalEntryId == journalEntryId)?.HotelId);

    public Task<IReadOnlyList<JournalEntryLineRecord>> ListJournalLinesAsync(Guid journalEntryId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<JournalEntryLineRecord>>(JournalLines.Where(item => item.JournalEntryId == journalEntryId).ToList());

    public Task<JournalEntryRecord> CreatePostedJournalAsync(JournalCreateRecord record, CancellationToken cancellationToken = default)
    {
        var journal = new JournalEntryRecord
        {
            JournalEntryId = Guid.NewGuid(),
            HotelId = record.HotelId,
            JournalNumber = $"JV-{Journals.Count + 1:000000}",
            JournalType = record.JournalType,
            PostingDate = record.PostingDate,
            AccountingPeriodId = record.AccountingPeriodId,
            SourceType = record.SourceType,
            SourceId = record.SourceId,
            SourceDocumentNumber = record.SourceDocumentNumber,
            Description = record.Description,
            TotalDebit = record.Lines.Sum(item => item.DebitAmount),
            TotalCredit = record.Lines.Sum(item => item.CreditAmount),
            JournalStatus = "Posted",
            ReversalOfJournalEntryId = record.ReversalOfJournalEntryId
        };
        Journals.Add(journal);
        JournalLines.AddRange(record.Lines.Select(line =>
        {
            line.JournalEntryId = journal.JournalEntryId;
            line.JournalEntryLineId = line.JournalEntryLineId == Guid.Empty ? Guid.NewGuid() : line.JournalEntryLineId;
            return line;
        }));
        return Task.FromResult(journal);
    }

    public async Task<JournalEntryRecord> CreatePostedJournalForQueueAsync(Guid postingQueueId, JournalCreateRecord record, CancellationToken cancellationToken = default)
    {
        var existing = Journals.FirstOrDefault(item =>
            item.HotelId == record.HotelId &&
            item.SourceType == record.SourceType &&
            item.SourceId == record.SourceId &&
            item.ReversalOfJournalEntryId is null &&
            item.JournalStatus is "Posted" or "Reversed");
        var journal = existing ?? await CreatePostedJournalAsync(record, cancellationToken);
        var queue = QueueItems.FirstOrDefault(item => item.AccountingPostingQueueId == postingQueueId);
        if (queue is not null)
        {
            queue.QueueStatus = "Posted";
            queue.JournalEntryId = journal.JournalEntryId;
            queue.LastErrorCode = null;
            queue.LastErrorMessage = null;
        }

        return journal;
    }

    public async Task<JournalEntryRecord?> CreateReversalJournalAsync(Guid journalEntryId, string reason, Guid actorId, CancellationToken cancellationToken = default)
    {
        var original = Journals.FirstOrDefault(item => item.JournalEntryId == journalEntryId);
        if (original is null)
        {
            return null;
        }

        var originalLines = JournalLines.Where(item => item.JournalEntryId == journalEntryId).ToList();
        return await CreatePostedJournalAsync(new JournalCreateRecord
        {
            HotelId = original.HotelId,
            JournalType = "Reversal",
            PostingDate = original.PostingDate,
            AccountingPeriodId = original.AccountingPeriodId,
            Description = reason,
            CreatedBy = actorId,
            ReversalOfJournalEntryId = journalEntryId,
            Lines = originalLines.Select(line => new JournalEntryLineRecord
            {
                HotelId = line.HotelId,
                LineNumber = line.LineNumber,
                AccountId = line.AccountId,
                AccountCode = line.AccountCode,
                AccountName = line.AccountName,
                DebitAmount = line.CreditAmount,
                CreditAmount = line.DebitAmount,
                Description = reason,
                PartyType = line.PartyType,
                PartyId = line.PartyId,
                SourceLineType = line.SourceLineType,
                SourceLineId = line.SourceLineId,
                IsReceivableLine = line.IsReceivableLine,
                IsTaxLine = line.IsTaxLine,
                IsCashBankLine = line.IsCashBankLine
            }).ToList()
        }, cancellationToken);
    }

    public Task<bool> HasReversalAsync(Guid journalEntryId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Journals.Any(item => item.ReversalOfJournalEntryId == journalEntryId));

    public Task UpdateSourcePostingStatusAsync(string sourceType, Guid sourceId, Guid postingQueueId, Guid journalEntryId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    private static PagedResult<T> Page<T>(IReadOnlyList<T> items, int pageNumber, int pageSize)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 200);
        return new PagedResult<T>
        {
            Items = items.Skip((page - 1) * size).Take(size).ToList(),
            TotalCount = items.Count,
            PageNumber = page,
            PageSize = size
        };
    }

    private static void Upsert<T>(List<T> rows, T record, Func<T, bool> predicate)
    {
        var index = rows.FindIndex(item => predicate(item));
        if (index >= 0)
        {
            rows[index] = record;
        }
        else
        {
            rows.Add(record);
        }
    }
}

internal sealed class FinanceReportRepositoryStub : IFinanceReportRepository
{
    public List<TrialBalanceRowRecord> TrialBalanceRows { get; } = [];
    public List<GeneralLedgerRowRecord> GeneralLedgerRows { get; } = [];
    public List<FinanceStatementRowRecord> StatementRows { get; } = [];

    public Task<IReadOnlyList<TrialBalanceRowRecord>> GetTrialBalanceAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TrialBalanceRowRecord>>(TrialBalanceRows);

    public Task<IReadOnlyList<GeneralLedgerRowRecord>> GetGeneralLedgerAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<GeneralLedgerRowRecord>>(GeneralLedgerRows);

    public Task<IReadOnlyList<FinanceStatementRowRecord>> GetProfitAndLossAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<FinanceStatementRowRecord>>(StatementRows);

    public Task<IReadOnlyList<FinanceStatementRowRecord>> GetBalanceSheetAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<FinanceStatementRowRecord>>(StatementRows);

    public Task<IReadOnlyList<GeneralLedgerRowRecord>> GetDayBookAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<GeneralLedgerRowRecord>>(GeneralLedgerRows);

    public Task<IReadOnlyList<GeneralLedgerRowRecord>> GetCashBookAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<GeneralLedgerRowRecord>>(GeneralLedgerRows);

    public Task<IReadOnlyList<GeneralLedgerRowRecord>> GetBankBookAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<GeneralLedgerRowRecord>>(GeneralLedgerRows);
}

internal sealed class NoopLogger<T> : ILogger<T>
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => false;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
    }
}
