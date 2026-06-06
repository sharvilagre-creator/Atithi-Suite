using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class FinanceReportRepository : IFinanceReportRepository
{
    private readonly IDbConnectionFactory _db;

    public FinanceReportRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IReadOnlyList<TrialBalanceRowRecord>> GetTrialBalanceAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<TrialBalanceRowRecord>(new CommandDefinition(
            """
            SELECT
                a.AccountId,
                a.AccountCode,
                a.AccountName,
                CAST(0 AS DECIMAL(18,2)) AS OpeningDebit,
                CAST(0 AS DECIMAL(18,2)) AS OpeningCredit,
                SUM(ISNULL(gl.DebitAmount, 0)) AS PeriodDebit,
                SUM(ISNULL(gl.CreditAmount, 0)) AS PeriodCredit,
                CASE WHEN SUM(ISNULL(gl.DebitAmount, 0) - ISNULL(gl.CreditAmount, 0)) >= 0 THEN SUM(ISNULL(gl.DebitAmount, 0) - ISNULL(gl.CreditAmount, 0)) ELSE 0 END AS ClosingDebit,
                CASE WHEN SUM(ISNULL(gl.CreditAmount, 0) - ISNULL(gl.DebitAmount, 0)) > 0 THEN SUM(ISNULL(gl.CreditAmount, 0) - ISNULL(gl.DebitAmount, 0)) ELSE 0 END AS ClosingCredit
            FROM dbo.ChartOfAccounts a
            LEFT JOIN dbo.GeneralLedgerEntries gl ON gl.AccountId = a.AccountId
                AND gl.HotelId = @HotelId
                AND (@FromDate IS NULL OR gl.PostingDate >= @FromDate)
                AND (@ToDate IS NULL OR gl.PostingDate <= @ToDate)
            WHERE (a.HotelId = @HotelId OR a.HotelId IS NULL)
              AND ISNULL(a.IsDeleted, 0) = 0
            GROUP BY a.AccountId, a.AccountCode, a.AccountName
            ORDER BY a.AccountCode;
            """,
            new { query.HotelId, query.FromDate, query.ToDate },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<GeneralLedgerRowRecord>> GetGeneralLedgerAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<GeneralLedgerRowRecord>(new CommandDefinition(
            """
            SELECT
                gl.PostingDate,
                j.JournalNumber,
                gl.SourceDocumentNumber,
                gl.Description,
                gl.DebitAmount,
                gl.CreditAmount,
                SUM(gl.DebitAmount - gl.CreditAmount) OVER (ORDER BY gl.PostingDate, j.JournalNumber, gl.GeneralLedgerEntryId) AS RunningBalance
            FROM dbo.GeneralLedgerEntries gl
            INNER JOIN dbo.JournalEntries j ON j.JournalEntryId = gl.JournalEntryId
            WHERE gl.HotelId = @HotelId
              AND (@AccountId IS NULL OR gl.AccountId = @AccountId)
              AND (@FromDate IS NULL OR gl.PostingDate >= @FromDate)
              AND (@ToDate IS NULL OR gl.PostingDate <= @ToDate)
            ORDER BY gl.PostingDate, j.JournalNumber, gl.GeneralLedgerEntryId;
            """,
            new { query.HotelId, query.AccountId, query.FromDate, query.ToDate },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public Task<IReadOnlyList<FinanceStatementRowRecord>> GetProfitAndLossAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default) =>
        GetStatementAsync(query, "('Income','Expense')", cancellationToken);

    public Task<IReadOnlyList<FinanceStatementRowRecord>> GetBalanceSheetAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default) =>
        GetStatementAsync(query, "('Asset','Liability','Equity')", cancellationToken);

    public Task<IReadOnlyList<GeneralLedgerRowRecord>> GetDayBookAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default) =>
        GetGeneralLedgerAsync(new FinanceReportQueryRecord
        {
            HotelId = query.HotelId,
            FromDate = query.FromDate,
            ToDate = query.ToDate
        }, cancellationToken);

    public Task<IReadOnlyList<GeneralLedgerRowRecord>> GetCashBookAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default) =>
        GetBookAsync(query, "Cash", cancellationToken);

    public Task<IReadOnlyList<GeneralLedgerRowRecord>> GetBankBookAsync(FinanceReportQueryRecord query, CancellationToken cancellationToken = default) =>
        GetBookAsync(query, "Bank", cancellationToken);

    private async Task<IReadOnlyList<FinanceStatementRowRecord>> GetStatementAsync(FinanceReportQueryRecord query, string accountClassesSql, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<FinanceStatementRowRecord>(new CommandDefinition(
            $"""
            SELECT
                g.AccountClass,
                a.AccountType,
                a.AccountId,
                a.AccountCode,
                a.AccountName,
                SUM(ISNULL(gl.DebitAmount, 0)) AS DebitAmount,
                SUM(ISNULL(gl.CreditAmount, 0)) AS CreditAmount,
                SUM(ISNULL(gl.DebitAmount, 0) - ISNULL(gl.CreditAmount, 0)) AS BalanceAmount
            FROM dbo.ChartOfAccounts a
            INNER JOIN dbo.AccountGroups g ON g.AccountGroupId = a.AccountGroupId
            LEFT JOIN dbo.GeneralLedgerEntries gl ON gl.AccountId = a.AccountId
                AND gl.HotelId = @HotelId
                AND (@FromDate IS NULL OR gl.PostingDate >= @FromDate)
                AND (@ToDate IS NULL OR gl.PostingDate <= @ToDate)
                AND (@AsOfDate IS NULL OR gl.PostingDate <= @AsOfDate)
            WHERE (a.HotelId = @HotelId OR a.HotelId IS NULL)
              AND g.AccountClass IN {accountClassesSql}
              AND ISNULL(a.IsDeleted, 0) = 0
            GROUP BY g.AccountClass, a.AccountType, a.AccountId, a.AccountCode, a.AccountName
            ORDER BY g.AccountClass, a.AccountCode;
            """,
            new { query.HotelId, query.FromDate, query.ToDate, query.AsOfDate },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    private async Task<IReadOnlyList<GeneralLedgerRowRecord>> GetBookAsync(FinanceReportQueryRecord query, string accountType, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<GeneralLedgerRowRecord>(new CommandDefinition(
            """
            SELECT
                gl.PostingDate,
                j.JournalNumber,
                gl.SourceDocumentNumber,
                gl.Description,
                gl.DebitAmount,
                gl.CreditAmount,
                SUM(gl.DebitAmount - gl.CreditAmount) OVER (ORDER BY gl.PostingDate, j.JournalNumber, gl.GeneralLedgerEntryId) AS RunningBalance
            FROM dbo.GeneralLedgerEntries gl
            INNER JOIN dbo.JournalEntries j ON j.JournalEntryId = gl.JournalEntryId
            INNER JOIN dbo.ChartOfAccounts a ON a.AccountId = gl.AccountId
            WHERE gl.HotelId = @HotelId
              AND a.AccountType = @AccountType
              AND (@FromDate IS NULL OR gl.PostingDate >= @FromDate)
              AND (@ToDate IS NULL OR gl.PostingDate <= @ToDate)
            ORDER BY gl.PostingDate, j.JournalNumber, gl.GeneralLedgerEntryId;
            """,
            new { query.HotelId, query.FromDate, query.ToDate, AccountType = accountType },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }
}
