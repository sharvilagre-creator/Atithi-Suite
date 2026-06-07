using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class FinanceRepository : IFinanceRepository
{
    private readonly IDbConnectionFactory _db;

    public FinanceRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IReadOnlyList<AccountGroupRecord>> ListAccountGroupsAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AccountGroupRecord>(new CommandDefinition(
            """
            SELECT AccountGroupId, GroupCode, GroupName, ParentGroupId, AccountClass, DisplayOrder, Status
            FROM dbo.AccountGroups
            ORDER BY DisplayOrder, GroupCode;
            """,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<AccountGroupRecord?> GetAccountGroupByCodeAsync(string groupCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<AccountGroupRecord>(new CommandDefinition(
            """
            SELECT AccountGroupId, GroupCode, GroupName, ParentGroupId, AccountClass, DisplayOrder, Status
            FROM dbo.AccountGroups
            WHERE GroupCode = @GroupCode;
            """,
            new { GroupCode = groupCode },
            cancellationToken: cancellationToken));
    }

    public async Task<AccountGroupRecord> SaveAccountGroupAsync(AccountGroupRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.AccountGroupId = record.AccountGroupId == Guid.Empty ? Guid.NewGuid() : record.AccountGroupId;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            IF EXISTS (SELECT 1 FROM dbo.AccountGroups WHERE AccountGroupId = @AccountGroupId)
            BEGIN
                UPDATE dbo.AccountGroups
                SET GroupCode = @GroupCode, GroupName = @GroupName, ParentGroupId = @ParentGroupId,
                    AccountClass = @AccountClass, DisplayOrder = @DisplayOrder, Status = @Status,
                    ModifiedBy = @ActorId, ModifiedOnUtc = SYSUTCDATETIME()
                WHERE AccountGroupId = @AccountGroupId;
            END
            ELSE
            BEGIN
                INSERT INTO dbo.AccountGroups
                    (AccountGroupId, GroupCode, GroupName, ParentGroupId, AccountClass, DisplayOrder, Status, CreatedBy)
                VALUES
                    (@AccountGroupId, @GroupCode, @GroupName, @ParentGroupId, @AccountClass, @DisplayOrder, @Status, @ActorId);
            END
            """,
            new { record.AccountGroupId, record.GroupCode, record.GroupName, record.ParentGroupId, record.AccountClass, record.DisplayOrder, record.Status, ActorId = actorId },
            cancellationToken: cancellationToken));
        return record;
    }

    public async Task<IReadOnlyList<ChartOfAccountRecord>> ListChartOfAccountsAsync(Guid? hotelId, string? accountType = null, string? status = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<ChartOfAccountRecord>(new CommandDefinition(
            """
            SELECT AccountId, HotelId, AccountGroupId, AccountCode, AccountName, AccountType, NormalBalance,
                   IsControlAccount, AllowManualPosting, IsSystemAccount, Status, RowVersion
            FROM dbo.ChartOfAccounts
            WHERE IsDeleted = 0
              AND (@HotelId IS NULL OR HotelId = @HotelId OR HotelId IS NULL)
              AND (@AccountType IS NULL OR AccountType = @AccountType)
              AND (@Status IS NULL OR Status = @Status)
            ORDER BY AccountCode;
            """,
            new { HotelId = hotelId, AccountType = Normalize(accountType), Status = Normalize(status) },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<ChartOfAccountRecord?> GetChartOfAccountAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<ChartOfAccountRecord>(new CommandDefinition(
            """
            SELECT AccountId, HotelId, AccountGroupId, AccountCode, AccountName, AccountType, NormalBalance,
                   IsControlAccount, AllowManualPosting, IsSystemAccount, Status, RowVersion
            FROM dbo.ChartOfAccounts
            WHERE AccountId = @AccountId AND IsDeleted = 0;
            """,
            new { AccountId = accountId },
            cancellationToken: cancellationToken));
    }

    public async Task<ChartOfAccountRecord> SaveChartOfAccountAsync(ChartOfAccountRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.AccountId = record.AccountId == Guid.Empty ? Guid.NewGuid() : record.AccountId;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            IF EXISTS (SELECT 1 FROM dbo.ChartOfAccounts WHERE AccountId = @AccountId)
            BEGIN
                UPDATE dbo.ChartOfAccounts
                SET HotelId = @HotelId, AccountGroupId = @AccountGroupId, AccountCode = @AccountCode,
                    AccountName = @AccountName, AccountType = @AccountType, NormalBalance = @NormalBalance,
                    IsControlAccount = @IsControlAccount, AllowManualPosting = @AllowManualPosting,
                    Status = @Status, ModifiedBy = @ActorId, ModifiedOnUtc = SYSUTCDATETIME()
                WHERE AccountId = @AccountId AND IsDeleted = 0;
            END
            ELSE
            BEGIN
                INSERT INTO dbo.ChartOfAccounts
                    (AccountId, HotelId, AccountGroupId, AccountCode, AccountName, AccountType, NormalBalance,
                     IsControlAccount, AllowManualPosting, IsSystemAccount, Status, CreatedBy)
                VALUES
                    (@AccountId, @HotelId, @AccountGroupId, @AccountCode, @AccountName, @AccountType, @NormalBalance,
                     @IsControlAccount, @AllowManualPosting, @IsSystemAccount, @Status, @ActorId);
            END
            """,
            new
            {
                record.AccountId,
                record.HotelId,
                record.AccountGroupId,
                record.AccountCode,
                record.AccountName,
                record.AccountType,
                record.NormalBalance,
                record.IsControlAccount,
                record.AllowManualPosting,
                record.IsSystemAccount,
                record.Status,
                ActorId = actorId
            },
            cancellationToken: cancellationToken));
        return await GetChartOfAccountAsync(record.AccountId, cancellationToken) ?? record;
    }

    public async Task<bool> AccountHasLedgerEntriesAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var count = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(1) FROM dbo.GeneralLedgerEntries WHERE AccountId = @AccountId;",
            new { AccountId = accountId },
            cancellationToken: cancellationToken));
        return count > 0;
    }

    public async Task<IReadOnlyList<LedgerMappingRecord>> ListLedgerMappingsAsync(Guid hotelId, string? mappingType = null, string? status = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<LedgerMappingRecord>(new CommandDefinition(
            """
            SELECT lm.LedgerMappingId, lm.HotelId, lm.MappingType, lm.SourceKey, lm.SourceName,
                   lm.AccountId, coa.AccountCode, coa.AccountName, lm.EffectiveFrom, lm.EffectiveTo, lm.Status
            FROM dbo.LedgerMappings lm
            INNER JOIN dbo.ChartOfAccounts coa ON coa.AccountId = lm.AccountId
            WHERE lm.HotelId = @HotelId
              AND (@MappingType IS NULL OR lm.MappingType = @MappingType)
              AND (@Status IS NULL OR lm.Status = @Status)
            ORDER BY lm.MappingType, lm.SourceKey, COALESCE(lm.EffectiveFrom, '19000101') DESC;
            """,
            new { HotelId = hotelId, MappingType = Normalize(mappingType), Status = Normalize(status) },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<LedgerMappingRecord> SaveLedgerMappingAsync(LedgerMappingRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.LedgerMappingId = record.LedgerMappingId == Guid.Empty ? Guid.NewGuid() : record.LedgerMappingId;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            IF EXISTS (SELECT 1 FROM dbo.LedgerMappings WHERE LedgerMappingId = @LedgerMappingId)
            BEGIN
                UPDATE dbo.LedgerMappings
                SET HotelId = @HotelId, MappingType = @MappingType, SourceKey = @SourceKey,
                    SourceName = @SourceName, AccountId = @AccountId, EffectiveFrom = @EffectiveFrom,
                    EffectiveTo = @EffectiveTo, Status = @Status, ModifiedBy = @ActorId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE LedgerMappingId = @LedgerMappingId;
            END
            ELSE
            BEGIN
                INSERT INTO dbo.LedgerMappings
                    (LedgerMappingId, HotelId, MappingType, SourceKey, SourceName, AccountId,
                     EffectiveFrom, EffectiveTo, Status, CreatedBy)
                VALUES
                    (@LedgerMappingId, @HotelId, @MappingType, @SourceKey, @SourceName, @AccountId,
                     @EffectiveFrom, @EffectiveTo, @Status, @ActorId);
            END
            """,
            new
            {
                record.LedgerMappingId,
                record.HotelId,
                record.MappingType,
                record.SourceKey,
                record.SourceName,
                record.AccountId,
                record.EffectiveFrom,
                record.EffectiveTo,
                record.Status,
                ActorId = actorId
            },
            cancellationToken: cancellationToken));

        return await GetLedgerMappingAsync(record.LedgerMappingId, cancellationToken) ?? record;
    }

    public async Task<IReadOnlyList<FiscalYearRecord>> ListFiscalYearsAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<FiscalYearRecord>(new CommandDefinition(
            """
            SELECT FiscalYearId, HotelId, FiscalYearCode, FiscalYearName, StartDate, EndDate, IsCurrent, FiscalYearStatus
            FROM dbo.FiscalYears
            WHERE HotelId = @HotelId
            ORDER BY StartDate DESC;
            """,
            new { HotelId = hotelId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<FiscalYearRecord> SaveFiscalYearAsync(FiscalYearRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.FiscalYearId = record.FiscalYearId == Guid.Empty ? Guid.NewGuid() : record.FiscalYearId;
        if (record.IsCurrent)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "UPDATE dbo.FiscalYears SET IsCurrent = 0 WHERE HotelId = @HotelId AND FiscalYearId <> @FiscalYearId;",
                new { record.HotelId, record.FiscalYearId },
                cancellationToken: cancellationToken));
        }

        await connection.ExecuteAsync(new CommandDefinition(
            """
            IF EXISTS (SELECT 1 FROM dbo.FiscalYears WHERE FiscalYearId = @FiscalYearId)
            BEGIN
                UPDATE dbo.FiscalYears
                SET FiscalYearCode = @FiscalYearCode, FiscalYearName = @FiscalYearName, StartDate = @StartDate,
                    EndDate = @EndDate, IsCurrent = @IsCurrent
                WHERE FiscalYearId = @FiscalYearId;
            END
            ELSE
            BEGIN
                INSERT INTO dbo.FiscalYears
                    (FiscalYearId, HotelId, FiscalYearCode, FiscalYearName, StartDate, EndDate, IsCurrent, FiscalYearStatus, CreatedBy)
                VALUES
                    (@FiscalYearId, @HotelId, @FiscalYearCode, @FiscalYearName, @StartDate, @EndDate, @IsCurrent, @FiscalYearStatus, @ActorId);
            END
            """,
            new { record.FiscalYearId, record.HotelId, record.FiscalYearCode, record.FiscalYearName, record.StartDate, record.EndDate, record.IsCurrent, record.FiscalYearStatus, ActorId = actorId },
            cancellationToken: cancellationToken));
        return record;
    }

    public async Task<IReadOnlyList<AccountingPeriodRecord>> ListAccountingPeriodsAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AccountingPeriodRecord>(new CommandDefinition(
            """
            SELECT AccountingPeriodId, FiscalYearId, HotelId, PeriodCode, PeriodName, StartDate, EndDate, PeriodStatus
            FROM dbo.AccountingPeriods
            WHERE HotelId = @HotelId
            ORDER BY StartDate;
            """,
            new { HotelId = hotelId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<AccountingPeriodRecord?> GetOpenPeriodAsync(Guid hotelId, DateOnly postingDate, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<AccountingPeriodRecord>(new CommandDefinition(
            """
            SELECT TOP 1 AccountingPeriodId, FiscalYearId, HotelId, PeriodCode, PeriodName, StartDate, EndDate, PeriodStatus
            FROM dbo.AccountingPeriods
            WHERE HotelId = @HotelId AND PeriodStatus = 'Open' AND @PostingDate BETWEEN StartDate AND EndDate
            ORDER BY StartDate DESC;
            """,
            new { HotelId = hotelId, PostingDate = postingDate },
            cancellationToken: cancellationToken));
    }

    public async Task<AccountingPeriodRecord?> GetAccountingPeriodAsync(Guid accountingPeriodId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<AccountingPeriodRecord>(new CommandDefinition(
            """
            SELECT AccountingPeriodId, FiscalYearId, HotelId, PeriodCode, PeriodName, StartDate, EndDate, PeriodStatus
            FROM dbo.AccountingPeriods
            WHERE AccountingPeriodId = @AccountingPeriodId;
            """,
            new { AccountingPeriodId = accountingPeriodId },
            cancellationToken: cancellationToken));
    }

    public async Task<AccountingPeriodRecord> SaveAccountingPeriodAsync(AccountingPeriodRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.AccountingPeriodId = record.AccountingPeriodId == Guid.Empty ? Guid.NewGuid() : record.AccountingPeriodId;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            IF EXISTS (SELECT 1 FROM dbo.AccountingPeriods WHERE AccountingPeriodId = @AccountingPeriodId)
            BEGIN
                UPDATE dbo.AccountingPeriods
                SET FiscalYearId = @FiscalYearId, HotelId = @HotelId, PeriodCode = @PeriodCode, PeriodName = @PeriodName,
                    StartDate = @StartDate, EndDate = @EndDate, PeriodStatus = @PeriodStatus
                WHERE AccountingPeriodId = @AccountingPeriodId;
            END
            ELSE
            BEGIN
                INSERT INTO dbo.AccountingPeriods
                    (AccountingPeriodId, FiscalYearId, HotelId, PeriodCode, PeriodName, StartDate, EndDate, PeriodStatus)
                VALUES
                    (@AccountingPeriodId, @FiscalYearId, @HotelId, @PeriodCode, @PeriodName, @StartDate, @EndDate, @PeriodStatus);
            END
            """,
            record,
            cancellationToken: cancellationToken));
        return record;
    }

    public async Task<AccountingPeriodRecord?> SetAccountingPeriodStatusAsync(Guid accountingPeriodId, string status, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.AccountingPeriods
            SET PeriodStatus = @Status, LockedBy = CASE WHEN @Status = 'Locked' THEN @ActorId ELSE LockedBy END,
                LockedOnUtc = CASE WHEN @Status = 'Locked' THEN SYSUTCDATETIME() ELSE LockedOnUtc END
            WHERE AccountingPeriodId = @AccountingPeriodId;
            """,
            new { AccountingPeriodId = accountingPeriodId, Status = status, ActorId = actorId },
            cancellationToken: cancellationToken));
        return await GetAccountingPeriodAsync(accountingPeriodId, cancellationToken);
    }

    public async Task<IReadOnlyList<PostingRuleRecord>> ListPostingRulesAsync(Guid? hotelId, string? eventCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<PostingRuleRecord>(new CommandDefinition(
            """
            SELECT PostingRuleId, HotelId, EventCode, RuleName, SourceType, PostingTiming, IsDefault, Status
            FROM dbo.PostingRules
            WHERE (@HotelId IS NULL OR HotelId = @HotelId OR HotelId IS NULL)
              AND (@EventCode IS NULL OR EventCode = @EventCode)
            ORDER BY EventCode, IsDefault DESC, RuleName;
            """,
            new { HotelId = hotelId, EventCode = Normalize(eventCode) },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<PostingRuleRecord?> GetPostingRuleAsync(Guid postingRuleId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<PostingRuleRecord>(new CommandDefinition(
            """
            SELECT PostingRuleId, HotelId, EventCode, RuleName, SourceType, PostingTiming, IsDefault, Status
            FROM dbo.PostingRules
            WHERE PostingRuleId = @PostingRuleId;
            """,
            new { PostingRuleId = postingRuleId },
            cancellationToken: cancellationToken));
    }

    public async Task<PostingRuleRecord?> GetActivePostingRuleAsync(Guid? hotelId, string eventCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<PostingRuleRecord>(new CommandDefinition(
            """
            SELECT TOP 1 PostingRuleId, HotelId, EventCode, RuleName, SourceType, PostingTiming, IsDefault, Status
            FROM dbo.PostingRules
            WHERE EventCode = @EventCode
              AND Status = 'Active'
              AND (HotelId = @HotelId OR HotelId IS NULL)
            ORDER BY CASE WHEN HotelId = @HotelId THEN 0 ELSE 1 END, IsDefault DESC, CreatedOnUtc DESC;
            """,
            new { HotelId = hotelId, EventCode = eventCode },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<PostingRuleLineRecord>> ListPostingRuleLinesAsync(Guid postingRuleId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<PostingRuleLineRecord>(new CommandDefinition(
            """
            SELECT PostingRuleLineId, PostingRuleId, LineNumber, DebitCredit, AccountId, AmountSource,
                   DescriptionTemplate, DimensionSource, IsTaxLine, IsReceivableLine, IsCashBankLine, Status
            FROM dbo.PostingRuleLines
            WHERE PostingRuleId = @PostingRuleId
            ORDER BY LineNumber;
            """,
            new { PostingRuleId = postingRuleId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<PostingRuleRecord> SavePostingRuleAsync(PostingRuleRecord record, IReadOnlyList<PostingRuleLineRecord> lines, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        connection.Open();
        using var tx = connection.BeginTransaction();
        try
        {
            record.PostingRuleId = record.PostingRuleId == Guid.Empty ? Guid.NewGuid() : record.PostingRuleId;
            await connection.ExecuteAsync(new CommandDefinition(
                """
                IF EXISTS (SELECT 1 FROM dbo.PostingRules WHERE PostingRuleId = @PostingRuleId)
                BEGIN
                    UPDATE dbo.PostingRules
                    SET HotelId = @HotelId, EventCode = @EventCode, RuleName = @RuleName, SourceType = @SourceType,
                        PostingTiming = @PostingTiming, IsDefault = @IsDefault, Status = @Status,
                        ModifiedBy = @ActorId, ModifiedOnUtc = SYSUTCDATETIME()
                    WHERE PostingRuleId = @PostingRuleId;
                END
                ELSE
                BEGIN
                    INSERT INTO dbo.PostingRules
                        (PostingRuleId, HotelId, EventCode, RuleName, SourceType, PostingTiming, IsDefault, Status, CreatedBy)
                    VALUES
                        (@PostingRuleId, @HotelId, @EventCode, @RuleName, @SourceType, @PostingTiming, @IsDefault, @Status, @ActorId);
                END
                """,
                new { record.PostingRuleId, record.HotelId, record.EventCode, record.RuleName, record.SourceType, record.PostingTiming, record.IsDefault, record.Status, ActorId = actorId },
                transaction: tx,
                cancellationToken: cancellationToken));

            await connection.ExecuteAsync(new CommandDefinition(
                "DELETE FROM dbo.PostingRuleLines WHERE PostingRuleId = @PostingRuleId;",
                new { record.PostingRuleId },
                transaction: tx,
                cancellationToken: cancellationToken));

            foreach (var line in lines)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    INSERT INTO dbo.PostingRuleLines
                        (PostingRuleLineId, PostingRuleId, LineNumber, DebitCredit, AccountId, AmountSource,
                         DescriptionTemplate, DimensionSource, IsTaxLine, IsReceivableLine, IsCashBankLine, Status)
                    VALUES
                        (@PostingRuleLineId, @PostingRuleId, @LineNumber, @DebitCredit, @AccountId, @AmountSource,
                         @DescriptionTemplate, @DimensionSource, @IsTaxLine, @IsReceivableLine, @IsCashBankLine, @Status);
                    """,
                    new
                    {
                        PostingRuleLineId = line.PostingRuleLineId == Guid.Empty ? Guid.NewGuid() : line.PostingRuleLineId,
                        record.PostingRuleId,
                        line.LineNumber,
                        line.DebitCredit,
                        line.AccountId,
                        line.AmountSource,
                        line.DescriptionTemplate,
                        line.DimensionSource,
                        line.IsTaxLine,
                        line.IsReceivableLine,
                        line.IsCashBankLine,
                        line.Status
                    },
                    transaction: tx,
                    cancellationToken: cancellationToken));
            }

            tx.Commit();
            return record;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task<IReadOnlyList<BankAccountRecord>> ListBankAccountsAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<BankAccountRecord>(new CommandDefinition(
            """
            SELECT BankAccountId, HotelId, AccountId, BankName, AccountNumberMasked, IfscCode, AccountDisplayName, Status
            FROM dbo.BankAccounts
            WHERE HotelId = @HotelId
            ORDER BY AccountDisplayName;
            """,
            new { HotelId = hotelId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<BankAccountRecord> SaveBankAccountAsync(BankAccountRecord record, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.BankAccountId = record.BankAccountId == Guid.Empty ? Guid.NewGuid() : record.BankAccountId;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            IF EXISTS (SELECT 1 FROM dbo.BankAccounts WHERE BankAccountId = @BankAccountId)
            BEGIN
                UPDATE dbo.BankAccounts
                SET HotelId = @HotelId, AccountId = @AccountId, BankName = @BankName, AccountNumberMasked = @AccountNumberMasked,
                    IfscCode = @IfscCode, AccountDisplayName = @AccountDisplayName, Status = @Status
                WHERE BankAccountId = @BankAccountId;
            END
            ELSE
            BEGIN
                INSERT INTO dbo.BankAccounts
                    (BankAccountId, HotelId, AccountId, BankName, AccountNumberMasked, IfscCode, AccountDisplayName, Status)
                VALUES
                    (@BankAccountId, @HotelId, @AccountId, @BankName, @AccountNumberMasked, @IfscCode, @AccountDisplayName, @Status);
            END
            """,
            record,
            cancellationToken: cancellationToken));
        return record;
    }

    public async Task<IReadOnlyList<ReceivableEntryRecord>> ListReceivablesAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<ReceivableEntryRecord>(new CommandDefinition(
            """
            SELECT ReceivableEntryId, HotelId, PartyType, PartyId, PartyNameSnapshot, DocumentNumber, DocumentDate,
                   DueDate, DebitAmount, CreditAmount, BalanceAmount, ReceivableStatus
            FROM dbo.ReceivableEntries
            WHERE HotelId = @HotelId
              AND (@PartyType IS NULL OR PartyType = @PartyType)
              AND (@Status IS NULL OR ReceivableStatus = @Status)
              AND (@FromDate IS NULL OR DocumentDate >= @FromDate)
              AND (@ToDate IS NULL OR DocumentDate <= @ToDate)
            ORDER BY DocumentDate DESC, DocumentNumber;
            """,
            new { query.HotelId, query.PartyType, query.Status, query.FromDate, query.ToDate },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<CashBankLedgerEntryRecord>> ListCashBankLedgerAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<CashBankLedgerEntryRecord>(new CommandDefinition(
            """
            SELECT CashBankLedgerEntryId, HotelId, AccountId, BankAccountId, PaymentMethod, TransactionDate,
                   ReferenceNumber, Description, DebitAmount, CreditAmount, ReconciliationStatus
            FROM dbo.CashBankLedgerEntries
            WHERE HotelId = @HotelId
              AND (@AccountId IS NULL OR AccountId = @AccountId)
              AND (@BankAccountId IS NULL OR BankAccountId = @BankAccountId)
              AND (@Status IS NULL OR ReconciliationStatus = @Status)
              AND (@FromDate IS NULL OR TransactionDate >= @FromDate)
              AND (@ToDate IS NULL OR TransactionDate <= @ToDate)
            ORDER BY TransactionDate DESC, CreatedOnUtc DESC;
            """,
            new { query.HotelId, query.AccountId, query.BankAccountId, query.Status, query.FromDate, query.ToDate },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<TaxLedgerEntryRecord>> ListTaxLedgerAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<TaxLedgerEntryRecord>(new CommandDefinition(
            """
            SELECT TaxLedgerEntryId, HotelId, TaxType, TaxName, GstinSnapshot, PlaceOfSupply, TaxableAmount, TaxRate,
                   CgstAmount, SgstAmount, IgstAmount, TotalTaxAmount, Irn, EInvoiceStatus
            FROM dbo.TaxLedgerEntries
            WHERE HotelId = @HotelId
              AND (@FromDate IS NULL OR CAST(CreatedOnUtc AS DATE) >= @FromDate)
              AND (@ToDate IS NULL OR CAST(CreatedOnUtc AS DATE) <= @ToDate)
            ORDER BY CreatedOnUtc DESC;
            """,
            new { query.HotelId, query.FromDate, query.ToDate },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<CashierShiftSessionRecord>> ListCashierShiftsAsync(Guid hotelId, string? status, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<CashierShiftSessionRecord>(new CommandDefinition(
            """
            SELECT CashierShiftSessionId, HotelId, UserId, OutletId, ShiftNumber, OpeningCashAmount, ExpectedCashAmount,
                   CountedCashAmount, VarianceAmount, PlannedStartLocalTime, PlannedEndLocalTime, PlannedEndOnUtc,
                   GraceMinutesAfterEnd, StartedOnUtc, ClosedOnUtc, ShiftStatus, IsOverdue, OverdueOnUtc, OverdueReason
            FROM dbo.CashierShiftSessions
            WHERE HotelId = @HotelId AND (@Status IS NULL OR ShiftStatus = @Status)
            ORDER BY StartedOnUtc DESC;
            """,
            new { HotelId = hotelId, Status = Normalize(status) },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<string?> GetHotelTimeZoneCodeAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<string?>(new CommandDefinition(
            """
            SELECT TOP (1) tz.TimeZoneCode
            FROM dbo.Hotels h
            LEFT JOIN dbo.TimeZones tz ON tz.Id = h.TimeZoneId
            WHERE h.HotelId = @HotelId;
            """,
            new { HotelId = hotelId },
            cancellationToken: cancellationToken));
    }

    public async Task<CashierShiftSessionRecord?> GetOpenCashierShiftAsync(Guid hotelId, Guid userId, Guid? outletId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CashierShiftSessionRecord>(new CommandDefinition(
            """
            SELECT TOP 1 CashierShiftSessionId, HotelId, UserId, OutletId, ShiftNumber, OpeningCashAmount, ExpectedCashAmount,
                   CountedCashAmount, VarianceAmount, PlannedStartLocalTime, PlannedEndLocalTime, PlannedEndOnUtc,
                   GraceMinutesAfterEnd, StartedOnUtc, ClosedOnUtc, ShiftStatus, IsOverdue, OverdueOnUtc, OverdueReason
            FROM dbo.CashierShiftSessions
            WHERE HotelId = @HotelId AND UserId = @UserId AND ShiftStatus IN ('Open', 'Overdue')
              AND (@OutletId IS NULL OR OutletId = @OutletId)
            ORDER BY StartedOnUtc DESC;
            """,
            new { HotelId = hotelId, UserId = userId, OutletId = outletId },
            cancellationToken: cancellationToken));
    }

    public async Task<CashierShiftSessionRecord> OpenCashierShiftAsync(CashierShiftSessionRecord record, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.CashierShiftSessionId = record.CashierShiftSessionId == Guid.Empty ? Guid.NewGuid() : record.CashierShiftSessionId;
        record.ShiftNumber = string.IsNullOrWhiteSpace(record.ShiftNumber) ? $"SHIFT-{DateTime.UtcNow:yyyyMMddHHmmss}" : record.ShiftNumber;
        record.StartedOnUtc = record.StartedOnUtc == default ? DateTime.UtcNow : record.StartedOnUtc;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.CashierShiftSessions
                (CashierShiftSessionId, HotelId, UserId, OutletId, ShiftNumber, OpeningCashAmount, ExpectedCashAmount,
                 PlannedStartLocalTime, PlannedEndLocalTime, PlannedEndOnUtc, GraceMinutesAfterEnd, StartedOnUtc, ShiftStatus)
            VALUES
                (@CashierShiftSessionId, @HotelId, @UserId, @OutletId, @ShiftNumber, @OpeningCashAmount, @ExpectedCashAmount,
                 @PlannedStartLocalTime, @PlannedEndLocalTime, @PlannedEndOnUtc, @GraceMinutesAfterEnd, @StartedOnUtc, @ShiftStatus);
            """,
            record,
            cancellationToken: cancellationToken));
        return record;
    }

    public async Task<CashierShiftSessionRecord?> CloseCashierShiftAsync(Guid cashierShiftSessionId, decimal countedCashAmount, string? remarks, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            DECLARE @ClosedOnUtc DATETIME2(7) = SYSUTCDATETIME();

            ;WITH ExpectedCash AS
            (
                SELECT s.CashierShiftSessionId,
                       s.OpeningCashAmount + COALESCE(SUM(c.DebitAmount - c.CreditAmount), 0) AS ExpectedCashAmount
                FROM dbo.CashierShiftSessions s WITH (UPDLOCK)
                LEFT JOIN dbo.CashBankLedgerEntries c ON c.HotelId = s.HotelId
                    AND c.PaymentMethod = 'Cash'
                    AND c.CreatedOnUtc >= s.StartedOnUtc
                    AND c.CreatedOnUtc <= @ClosedOnUtc
                WHERE s.CashierShiftSessionId = @CashierShiftSessionId
                  AND s.ShiftStatus IN ('Open', 'Overdue')
                GROUP BY s.CashierShiftSessionId, s.OpeningCashAmount
            )
            UPDATE s
            SET ExpectedCashAmount = e.ExpectedCashAmount,
                CountedCashAmount = @CountedCashAmount,
                VarianceAmount = @CountedCashAmount - e.ExpectedCashAmount,
                ClosedOnUtc = @ClosedOnUtc,
                ShiftStatus = 'Closed',
                Remarks = @Remarks
            FROM dbo.CashierShiftSessions s
            INNER JOIN ExpectedCash e ON e.CashierShiftSessionId = s.CashierShiftSessionId;
            """,
            new { CashierShiftSessionId = cashierShiftSessionId, CountedCashAmount = countedCashAmount, Remarks = remarks },
            cancellationToken: cancellationToken));
        return await GetCashierShiftAsync(cashierShiftSessionId, cancellationToken);
    }

    public async Task<CashierShiftSessionRecord?> ApproveCashierShiftAsync(Guid cashierShiftSessionId, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.CashierShiftSessions
            SET ShiftStatus = 'Approved', ApprovedBy = @ActorId, ApprovedOnUtc = SYSUTCDATETIME()
            WHERE CashierShiftSessionId = @CashierShiftSessionId AND ShiftStatus = 'Closed';
            """,
            new { CashierShiftSessionId = cashierShiftSessionId, ActorId = actorId },
            cancellationToken: cancellationToken));
        return await GetCashierShiftAsync(cashierShiftSessionId, cancellationToken);
    }

    public async Task<int> FlagOverdueCashierShiftsAsync(int batchSize, DateTime utcNow, string reason, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

            DECLARE @Affected TABLE (CashierShiftSessionId UNIQUEIDENTIFIER NOT NULL);

            ;WITH Due AS
            (
                SELECT TOP (@BatchSize) CashierShiftSessionId
                FROM dbo.CashierShiftSessions WITH (UPDLOCK, READPAST, READCOMMITTEDLOCK, ROWLOCK)
                WHERE ShiftStatus = 'Open'
                  AND PlannedEndOnUtc IS NOT NULL
                  AND DATEADD(MINUTE, GraceMinutesAfterEnd, PlannedEndOnUtc) <= @UtcNow
                ORDER BY PlannedEndOnUtc, StartedOnUtc
            )
            UPDATE s
            SET ShiftStatus = 'Overdue',
                IsOverdue = 1,
                OverdueOnUtc = COALESCE(s.OverdueOnUtc, @UtcNow),
                OverdueReason = @Reason
            OUTPUT inserted.CashierShiftSessionId INTO @Affected
            FROM dbo.CashierShiftSessions s
            INNER JOIN Due d ON d.CashierShiftSessionId = s.CashierShiftSessionId;

            SELECT COUNT(1) FROM @Affected;
            """,
            new { BatchSize = Math.Clamp(batchSize, 1, 500), UtcNow = utcNow, Reason = reason },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<BankReconciliationLineRecord>> ListBankReconciliationLinesAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<BankReconciliationLineRecord>(new CommandDefinition(
            """
            SELECT BankReconciliationLineId, HotelId, BankAccountId, StatementDate, BankReferenceNumber, Description,
                   DebitAmount, CreditAmount, MatchedCashBankLedgerEntryId, MatchStatus
            FROM dbo.BankReconciliationLines
            WHERE HotelId = @HotelId
              AND (@BankAccountId IS NULL OR BankAccountId = @BankAccountId)
              AND (@Status IS NULL OR MatchStatus = @Status)
              AND (@FromDate IS NULL OR StatementDate >= @FromDate)
              AND (@ToDate IS NULL OR StatementDate <= @ToDate)
            ORDER BY StatementDate DESC, CreatedOnUtc DESC;
            """,
            new { query.HotelId, query.BankAccountId, query.Status, query.FromDate, query.ToDate },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<BankReconciliationLineRecord>> ImportBankReconciliationLinesAsync(BankReconciliationImportCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var created = new List<BankReconciliationLineRecord>();
        foreach (var line in command.Lines)
        {
            var id = Guid.NewGuid();
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.BankReconciliationLines
                    (BankReconciliationLineId, HotelId, BankAccountId, StatementDate, BankReferenceNumber, Description, DebitAmount, CreditAmount, MatchStatus)
                VALUES
                    (@BankReconciliationLineId, @HotelId, @BankAccountId, @StatementDate, @BankReferenceNumber, @Description, @DebitAmount, @CreditAmount, 'Unmatched');
                """,
                new
                {
                    BankReconciliationLineId = id,
                    command.HotelId,
                    command.BankAccountId,
                    line.StatementDate,
                    line.BankReferenceNumber,
                    line.Description,
                    line.DebitAmount,
                    line.CreditAmount
                },
                cancellationToken: cancellationToken));
            created.Add(new BankReconciliationLineRecord
            {
                BankReconciliationLineId = id,
                HotelId = command.HotelId,
                BankAccountId = command.BankAccountId,
                StatementDate = line.StatementDate,
                BankReferenceNumber = line.BankReferenceNumber,
                Description = line.Description,
                DebitAmount = line.DebitAmount,
                CreditAmount = line.CreditAmount,
                MatchStatus = "Unmatched"
            });
        }
        return created;
    }

    public async Task<BankReconciliationLineRecord?> MatchBankReconciliationLineAsync(BankReconciliationMatchCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        connection.Open();
        using var tx = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var lineRows = await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.BankReconciliationLines
                SET MatchedCashBankLedgerEntryId = @CashBankLedgerEntryId, MatchStatus = @MatchStatus,
                    MatchReason = @Reason, MatchedBy = @ActorId, MatchedOnUtc = SYSUTCDATETIME()
                WHERE BankReconciliationLineId = @LineId AND MatchStatus = 'Unmatched';
                """,
                command,
                tx,
                cancellationToken: cancellationToken));
            if (lineRows != 1)
            {
                tx.Rollback();
                return null;
            }

            var ledgerRows = await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.CashBankLedgerEntries
                SET ReconciliationStatus = CASE WHEN @MatchStatus = 'Matched' THEN 'Matched' ELSE 'ManuallyMatched' END,
                    ReconciledBy = @ActorId,
                    ReconciledOnUtc = SYSUTCDATETIME()
                WHERE CashBankLedgerEntryId = @CashBankLedgerEntryId
                  AND ReconciliationStatus = 'Unreconciled';
                """,
                command,
                tx,
                cancellationToken: cancellationToken));
            if (ledgerRows != 1)
            {
                tx.Rollback();
                return null;
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }

        return await GetBankReconciliationLineAsync(command.LineId, cancellationToken);
    }

    public async Task<BankReconciliationLineRecord?> IgnoreBankReconciliationLineAsync(Guid lineId, string reason, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.BankReconciliationLines
            SET MatchStatus = 'Ignored', MatchReason = @Reason, MatchedBy = @ActorId, MatchedOnUtc = SYSUTCDATETIME()
            WHERE BankReconciliationLineId = @LineId AND MatchStatus = 'Unmatched';
            """,
            new { LineId = lineId, Reason = reason, ActorId = actorId },
            cancellationToken: cancellationToken));
        return await GetBankReconciliationLineAsync(lineId, cancellationToken);
    }

    public async Task<IReadOnlyList<CashBankLedgerEntryRecord>> ListReconciliationCandidatesAsync(Guid hotelId, Guid bankAccountId, decimal amount, DateOnly statementDate, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<CashBankLedgerEntryRecord>(new CommandDefinition(
            """
            SELECT TOP 20 CashBankLedgerEntryId, HotelId, AccountId, BankAccountId, PaymentMethod, TransactionDate,
                   ReferenceNumber, Description, DebitAmount, CreditAmount, ReconciliationStatus
            FROM dbo.CashBankLedgerEntries
            WHERE HotelId = @HotelId
              AND BankAccountId = @BankAccountId
              AND ReconciliationStatus = 'Unreconciled'
              AND ABS(DATEDIFF(day, TransactionDate, @StatementDate)) <= 3
              AND (DebitAmount = @Amount OR CreditAmount = @Amount)
            ORDER BY ABS(DATEDIFF(day, TransactionDate, @StatementDate)), CreatedOnUtc DESC;
            """,
            new { HotelId = hotelId, BankAccountId = bankAccountId, Amount = amount, StatementDate = statementDate },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<CashierShiftSessionRecord?> GetCashierShiftAsync(Guid cashierShiftSessionId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CashierShiftSessionRecord>(new CommandDefinition(
            """
            SELECT CashierShiftSessionId, HotelId, UserId, OutletId, ShiftNumber, OpeningCashAmount, ExpectedCashAmount,
                   CountedCashAmount, VarianceAmount, PlannedStartLocalTime, PlannedEndLocalTime, PlannedEndOnUtc,
                   GraceMinutesAfterEnd, StartedOnUtc, ClosedOnUtc, ShiftStatus, IsOverdue, OverdueOnUtc, OverdueReason
            FROM dbo.CashierShiftSessions
            WHERE CashierShiftSessionId = @CashierShiftSessionId;
            """,
            new { CashierShiftSessionId = cashierShiftSessionId },
            cancellationToken: cancellationToken));
    }

    public async Task<BankReconciliationLineRecord?> GetBankReconciliationLineAsync(Guid lineId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<BankReconciliationLineRecord>(new CommandDefinition(
            """
            SELECT BankReconciliationLineId, HotelId, BankAccountId, StatementDate, BankReferenceNumber, Description,
                   DebitAmount, CreditAmount, MatchedCashBankLedgerEntryId, MatchStatus
            FROM dbo.BankReconciliationLines
            WHERE BankReconciliationLineId = @LineId;
            """,
            new { LineId = lineId },
            cancellationToken: cancellationToken));
    }

    public async Task<CashBankLedgerEntryRecord?> GetCashBankLedgerEntryAsync(Guid cashBankLedgerEntryId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CashBankLedgerEntryRecord>(new CommandDefinition(
            """
            SELECT CashBankLedgerEntryId, HotelId, AccountId, BankAccountId, PaymentMethod, TransactionDate,
                   ReferenceNumber, Description, DebitAmount, CreditAmount, ReconciliationStatus
            FROM dbo.CashBankLedgerEntries
            WHERE CashBankLedgerEntryId = @CashBankLedgerEntryId;
            """,
            new { CashBankLedgerEntryId = cashBankLedgerEntryId },
            cancellationToken: cancellationToken));
    }

    private async Task<LedgerMappingRecord?> GetLedgerMappingAsync(Guid ledgerMappingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<LedgerMappingRecord>(new CommandDefinition(
            """
            SELECT lm.LedgerMappingId, lm.HotelId, lm.MappingType, lm.SourceKey, lm.SourceName,
                   lm.AccountId, coa.AccountCode, coa.AccountName, lm.EffectiveFrom, lm.EffectiveTo, lm.Status
            FROM dbo.LedgerMappings lm
            INNER JOIN dbo.ChartOfAccounts coa ON coa.AccountId = lm.AccountId
            WHERE lm.LedgerMappingId = @LedgerMappingId;
            """,
            new { LedgerMappingId = ledgerMappingId },
            cancellationToken: cancellationToken));
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
