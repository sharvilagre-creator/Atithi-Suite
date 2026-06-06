using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class AccountingPostingRepository : IAccountingPostingRepository
{
    private readonly IDbConnectionFactory _db;

    public AccountingPostingRepository(IDbConnectionFactory db) => _db = db;

    public async Task<PagedResult<AccountingPostingQueueRecord>> ListPostingQueueAsync(AccountingPostingQueueQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var page = Math.Max(1, query.PageNumber);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);
        var rows = (await connection.QueryAsync<AccountingPostingQueueRow>(new CommandDefinition(
            """
            WITH QueueRows AS
            (
                SELECT AccountingPostingQueueId, HotelId, EventCode, SourceType, SourceId, SourceDocumentNumber,
                       PostingDate, PayloadJson, PayloadHash, QueueStatus, AttemptCount, LastErrorCode, LastErrorMessage,
                       JournalEntryId, CreatedOnUtc, COUNT(1) OVER() AS TotalCount
                FROM dbo.AccountingPostingQueue
                WHERE (@HotelId IS NULL OR HotelId = @HotelId)
                  AND (@QueueStatus IS NULL OR QueueStatus = @QueueStatus)
                  AND (@EventCode IS NULL OR EventCode = @EventCode)
                  AND (@SourceDocumentNumber IS NULL OR SourceDocumentNumber LIKE '%' + @SourceDocumentNumber + '%')
                  AND (@FromDate IS NULL OR PostingDate >= @FromDate)
                  AND (@ToDate IS NULL OR PostingDate <= @ToDate)
            )
            SELECT *
            FROM QueueRows
            ORDER BY CreatedOnUtc DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """,
            new
            {
                query.HotelId,
                query.QueueStatus,
                query.EventCode,
                query.SourceDocumentNumber,
                query.FromDate,
                query.ToDate,
                Offset = (page - 1) * pageSize,
                PageSize = pageSize
            },
            cancellationToken: cancellationToken))).ToList();

        return new PagedResult<AccountingPostingQueueRecord>
        {
            Items = rows.Select(row => row).ToList(),
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<AccountingPostingQueueRecord?> GetPostingQueueAsync(Guid postingQueueId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<AccountingPostingQueueRecord>(new CommandDefinition(
            """
            SELECT AccountingPostingQueueId, HotelId, EventCode, SourceType, SourceId, SourceDocumentNumber,
                   PostingDate, PayloadJson, PayloadHash, QueueStatus, AttemptCount, LastErrorCode, LastErrorMessage,
                   JournalEntryId, CreatedOnUtc
            FROM dbo.AccountingPostingQueue
            WHERE AccountingPostingQueueId = @PostingQueueId;
            """,
            new { PostingQueueId = postingQueueId },
            cancellationToken: cancellationToken));
    }

    public async Task<Guid?> GetPostingQueueHotelIdAsync(Guid postingQueueId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(
            "SELECT HotelId FROM dbo.AccountingPostingQueue WHERE AccountingPostingQueueId = @PostingQueueId;",
            new { PostingQueueId = postingQueueId },
            cancellationToken: cancellationToken));
    }

    public async Task<SourcePostingSnapshotRecord?> GetSourcePostingSnapshotAsync(Guid hotelId, string sourceType, Guid sourceId, string eventCode, DateOnly? postingDate, CancellationToken cancellationToken = default)
    {
        var normalized = sourceType.Trim().ToLowerInvariant();
        return normalized switch
        {
            "invoice" or "invoices" => await GetInvoiceSnapshotAsync(hotelId, sourceId, eventCode, postingDate, cancellationToken),
            "payment" or "bookingpayment" or "bookingpayments" => await GetPaymentSnapshotAsync(hotelId, sourceId, eventCode, postingDate, cancellationToken),
            "refund" or "paymentgatewayrefund" or "paymentgatewayrefunds" => await GetRefundSnapshotAsync(hotelId, sourceId, eventCode, postingDate, cancellationToken),
            _ => null
        };
    }

    public async Task<AccountingPostingQueueRecord> UpsertPostingQueueAsync(AccountingPostingQueueRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var existing = await connection.QuerySingleOrDefaultAsync<AccountingPostingQueueRecord>(new CommandDefinition(
            """
            SELECT AccountingPostingQueueId, HotelId, EventCode, SourceType, SourceId, SourceDocumentNumber,
                   PostingDate, PayloadJson, PayloadHash, QueueStatus, AttemptCount, LastErrorCode, LastErrorMessage,
                   JournalEntryId, CreatedOnUtc
            FROM dbo.AccountingPostingQueue
            WHERE HotelId = @HotelId AND EventCode = @EventCode AND SourceType = @SourceType AND SourceId = @SourceId
              AND QueueStatus <> 'Cancelled';
            """,
            record,
            cancellationToken: cancellationToken));
        if (existing is not null)
        {
            return existing;
        }

        record.AccountingPostingQueueId = record.AccountingPostingQueueId == Guid.Empty ? Guid.NewGuid() : record.AccountingPostingQueueId;
        record.QueueStatus = string.IsNullOrWhiteSpace(record.QueueStatus) ? "Pending" : record.QueueStatus;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.AccountingPostingQueue
                (AccountingPostingQueueId, HotelId, EventCode, SourceType, SourceId, SourceDocumentNumber,
                 PostingDate, PayloadJson, PayloadHash, QueueStatus, CreatedBy)
            VALUES
                (@AccountingPostingQueueId, @HotelId, @EventCode, @SourceType, @SourceId, @SourceDocumentNumber,
                 @PostingDate, @PayloadJson, @PayloadHash, @QueueStatus, @ActorId);
            """,
            new
            {
                record.AccountingPostingQueueId,
                record.HotelId,
                record.EventCode,
                record.SourceType,
                record.SourceId,
                record.SourceDocumentNumber,
                record.PostingDate,
                record.PayloadJson,
                record.PayloadHash,
                record.QueueStatus,
                ActorId = actorId
            },
            cancellationToken: cancellationToken));

        return await GetPostingQueueAsync(record.AccountingPostingQueueId, cancellationToken) ?? record;
    }

    public async Task<IReadOnlyList<AccountingPostingQueueRecord>> ClaimPendingQueueAsync(int batchSize, string workerId, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AccountingPostingQueueRecord>(new CommandDefinition(
            """
            SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

            ;WITH DueRows AS
            (
                SELECT TOP (@BatchSize) *
                FROM dbo.AccountingPostingQueue WITH (UPDLOCK, READPAST, READCOMMITTEDLOCK, ROWLOCK)
                WHERE QueueStatus = 'Pending'
                  AND (LockedUntilUtc IS NULL OR LockedUntilUtc < @UtcNow)
                ORDER BY CreatedOnUtc
            )
            UPDATE DueRows
            SET QueueStatus = 'Processing',
                AttemptCount = AttemptCount + 1,
                LastAttemptOnUtc = @UtcNow,
                LockedByWorkerId = @WorkerId,
                LockedUntilUtc = DATEADD(minute, 5, @UtcNow)
            OUTPUT inserted.AccountingPostingQueueId, inserted.HotelId, inserted.EventCode, inserted.SourceType,
                   inserted.SourceId, inserted.SourceDocumentNumber, inserted.PostingDate, inserted.PayloadJson,
                   inserted.PayloadHash, inserted.QueueStatus, inserted.AttemptCount, inserted.LastErrorCode,
                   inserted.LastErrorMessage, inserted.JournalEntryId, inserted.CreatedOnUtc;
            """,
            new { BatchSize = Math.Clamp(batchSize, 1, 100), WorkerId = workerId, UtcNow = utcNow },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<AccountingPostingQueueRecord?> MarkQueueStatusAsync(Guid postingQueueId, string status, string? errorCode, string? errorMessage, Guid? journalEntryId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.AccountingPostingQueue
            SET QueueStatus = @Status,
                LastErrorCode = @ErrorCode,
                LastErrorMessage = @ErrorMessage,
                JournalEntryId = COALESCE(@JournalEntryId, JournalEntryId),
                LockedByWorkerId = NULL,
                LockedUntilUtc = NULL
            WHERE AccountingPostingQueueId = @PostingQueueId;
            """,
            new { PostingQueueId = postingQueueId, Status = status, ErrorCode = errorCode, ErrorMessage = errorMessage, JournalEntryId = journalEntryId },
            cancellationToken: cancellationToken));
        return await GetPostingQueueAsync(postingQueueId, cancellationToken);
    }

    public async Task<IReadOnlyList<AccountingPostingLogRecord>> ListPostingLogsAsync(Guid? hotelId, Guid? postingQueueId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AccountingPostingLogRecord>(new CommandDefinition(
            """
            SELECT AccountingPostingLogId, AccountingPostingQueueId, HotelId, AttemptNumber, LogStatus, Message,
                   ErrorCode, ErrorDetailsJson, StartedOnUtc, FinishedOnUtc, WorkerId, JournalEntryId
            FROM dbo.AccountingPostingLogs
            WHERE (@HotelId IS NULL OR HotelId = @HotelId)
              AND (@PostingQueueId IS NULL OR AccountingPostingQueueId = @PostingQueueId)
            ORDER BY StartedOnUtc DESC;
            """,
            new { HotelId = hotelId, PostingQueueId = postingQueueId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task AddPostingLogAsync(AccountingPostingLogRecord record, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.AccountingPostingLogId = record.AccountingPostingLogId == Guid.Empty ? Guid.NewGuid() : record.AccountingPostingLogId;
        record.StartedOnUtc = record.StartedOnUtc == default ? DateTime.UtcNow : record.StartedOnUtc;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.AccountingPostingLogs
                (AccountingPostingLogId, AccountingPostingQueueId, HotelId, AttemptNumber, LogStatus, Message,
                 ErrorCode, ErrorDetailsJson, StartedOnUtc, FinishedOnUtc, WorkerId, JournalEntryId)
            VALUES
                (@AccountingPostingLogId, @AccountingPostingQueueId, @HotelId, @AttemptNumber, @LogStatus, @Message,
                 @ErrorCode, @ErrorDetailsJson, @StartedOnUtc, @FinishedOnUtc, @WorkerId, @JournalEntryId);
            """,
            record,
            cancellationToken: cancellationToken));
    }

    public async Task<PagedResult<JournalEntryRecord>> ListJournalsAsync(JournalListQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var page = Math.Max(1, query.PageNumber);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);
        var rows = (await connection.QueryAsync<JournalEntryRow>(new CommandDefinition(
            """
            WITH JournalRows AS
            (
                SELECT JournalEntryId, HotelId, JournalNumber, JournalType, PostingDate, AccountingPeriodId, SourceType, SourceId,
                       SourceDocumentNumber, Description, TotalDebit, TotalCredit, JournalStatus, ReversalOfJournalEntryId,
                       COUNT(1) OVER() AS TotalCount
                FROM dbo.JournalEntries
                WHERE (@HotelId IS NULL OR HotelId = @HotelId)
                  AND (@JournalType IS NULL OR JournalType = @JournalType)
                  AND (@JournalStatus IS NULL OR JournalStatus = @JournalStatus)
                  AND (@FromDate IS NULL OR PostingDate >= @FromDate)
                  AND (@ToDate IS NULL OR PostingDate <= @ToDate)
            )
            SELECT *
            FROM JournalRows
            ORDER BY PostingDate DESC, JournalNumber DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """,
            new
            {
                query.HotelId,
                query.JournalType,
                query.JournalStatus,
                query.FromDate,
                query.ToDate,
                Offset = (page - 1) * pageSize,
                PageSize = pageSize
            },
            cancellationToken: cancellationToken))).ToList();

        return new PagedResult<JournalEntryRecord>
        {
            Items = rows.Select(row => row).ToList(),
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<JournalEntryRecord?> GetJournalAsync(Guid journalEntryId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<JournalEntryRecord>(new CommandDefinition(
            """
            SELECT JournalEntryId, HotelId, JournalNumber, JournalType, PostingDate, AccountingPeriodId, SourceType, SourceId,
                   SourceDocumentNumber, Description, TotalDebit, TotalCredit, JournalStatus, ReversalOfJournalEntryId
            FROM dbo.JournalEntries
            WHERE JournalEntryId = @JournalEntryId;
            """,
            new { JournalEntryId = journalEntryId },
            cancellationToken: cancellationToken));
    }

    public async Task<Guid?> GetJournalHotelIdAsync(Guid journalEntryId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(
            "SELECT HotelId FROM dbo.JournalEntries WHERE JournalEntryId = @JournalEntryId;",
            new { JournalEntryId = journalEntryId },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<JournalEntryLineRecord>> ListJournalLinesAsync(Guid journalEntryId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await ListJournalLinesAsync(connection, null, journalEntryId, cancellationToken);
        return rows.ToList();
    }

    private static async Task<IReadOnlyList<JournalEntryLineRecord>> ListJournalLinesAsync(IDbConnection connection, IDbTransaction? transaction, Guid journalEntryId, CancellationToken cancellationToken)
    {
        var rows = await connection.QueryAsync<JournalEntryLineRecord>(new CommandDefinition(
            """
            SELECT l.JournalEntryLineId, l.JournalEntryId, l.HotelId, l.LineNumber, l.AccountId,
                   a.AccountCode, a.AccountName, l.DebitAmount, l.CreditAmount, l.Description,
                   l.PartyType, l.PartyId, l.SourceLineType, l.SourceLineId,
                   l.IsReceivableLine, l.IsTaxLine, l.IsCashBankLine
            FROM dbo.JournalEntryLines l
            INNER JOIN dbo.ChartOfAccounts a ON a.AccountId = l.AccountId
            WHERE l.JournalEntryId = @JournalEntryId
            ORDER BY l.LineNumber;
            """,
            new { JournalEntryId = journalEntryId },
            transaction,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<JournalEntryRecord> CreatePostedJournalAsync(JournalCreateRecord record, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        connection.Open();
        using var tx = connection.BeginTransaction();
        try
        {
            var journal = await InsertPostedJournalAsync(connection, tx, record, cancellationToken);
            tx.Commit();
            return journal;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task<JournalEntryRecord> CreatePostedJournalForQueueAsync(Guid postingQueueId, JournalCreateRecord record, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        connection.Open();
        using var tx = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            if (record.SourceId.HasValue && !string.IsNullOrWhiteSpace(record.SourceType))
            {
                var existing = await GetExistingSourceJournalAsync(connection, tx, record.HotelId, record.SourceType, record.SourceId.Value, cancellationToken);
                if (existing is not null)
                {
                    await UpdateSourcePostingStatusAsync(connection, tx, record.SourceType, record.SourceId.Value, postingQueueId, existing.JournalEntryId, cancellationToken);
                    await MarkQueuePostedAsync(connection, tx, postingQueueId, existing.JournalEntryId, cancellationToken);
                    tx.Commit();
                    return existing;
                }
            }

            var journal = await InsertPostedJournalAsync(connection, tx, record, cancellationToken);
            if (record.SourceId.HasValue && !string.IsNullOrWhiteSpace(record.SourceType))
            {
                await UpdateSourcePostingStatusAsync(connection, tx, record.SourceType, record.SourceId.Value, postingQueueId, journal.JournalEntryId, cancellationToken);
            }

            await MarkQueuePostedAsync(connection, tx, postingQueueId, journal.JournalEntryId, cancellationToken);
            tx.Commit();
            return journal;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task<JournalEntryRecord?> CreateReversalJournalAsync(Guid journalEntryId, string reason, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        connection.Open();
        using var tx = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var original = await connection.QuerySingleOrDefaultAsync<JournalEntryRecord>(new CommandDefinition(
                """
                SELECT JournalEntryId, HotelId, JournalNumber, JournalType, PostingDate, AccountingPeriodId, SourceType, SourceId,
                       SourceDocumentNumber, Description, TotalDebit, TotalCredit, JournalStatus, ReversalOfJournalEntryId
                FROM dbo.JournalEntries WITH (UPDLOCK, HOLDLOCK)
                WHERE JournalEntryId = @JournalEntryId;
                """,
                new { JournalEntryId = journalEntryId },
                tx,
                cancellationToken: cancellationToken));
            if (original is null)
            {
                tx.Rollback();
                return null;
            }

            var hasReversal = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
                """
                SELECT COUNT(1)
                FROM dbo.JournalEntries WITH (UPDLOCK, HOLDLOCK)
                WHERE ReversalOfJournalEntryId = @JournalEntryId;
                """,
                new { JournalEntryId = journalEntryId },
                tx,
                cancellationToken: cancellationToken)) > 0;
            if (hasReversal)
            {
                tx.Rollback();
                return null;
            }

            var lines = (await ListJournalLinesAsync(connection, tx, journalEntryId, cancellationToken))
                .Select(line => new JournalEntryLineRecord
                {
                    HotelId = line.HotelId,
                    LineNumber = line.LineNumber,
                    AccountId = line.AccountId,
                    DebitAmount = line.CreditAmount,
                    CreditAmount = line.DebitAmount,
                    Description = $"Reversal: {line.Description}",
                    PartyType = line.PartyType,
                    PartyId = line.PartyId,
                    SourceLineType = line.SourceLineType,
                    SourceLineId = line.SourceLineId,
                    IsReceivableLine = line.IsReceivableLine,
                    IsTaxLine = line.IsTaxLine,
                    IsCashBankLine = line.IsCashBankLine
                })
                .ToList();

            var reversal = await InsertPostedJournalAsync(connection, tx, new JournalCreateRecord
            {
                HotelId = original.HotelId,
                JournalType = "Reversal",
                PostingDate = original.PostingDate,
                AccountingPeriodId = original.AccountingPeriodId,
                SourceType = original.SourceType,
                SourceId = original.SourceId,
                SourceDocumentNumber = original.SourceDocumentNumber,
                Description = $"Reversal of {original.JournalNumber}: {reason}",
                CreatedBy = actorId,
                ReversalOfJournalEntryId = original.JournalEntryId,
                Lines = lines
            }, cancellationToken);

            await connection.ExecuteAsync(new CommandDefinition(
                "UPDATE dbo.JournalEntries SET JournalStatus = 'Reversed' WHERE JournalEntryId = @JournalEntryId;",
                new { JournalEntryId = journalEntryId },
                tx,
                cancellationToken: cancellationToken));
            tx.Commit();
            return reversal;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task<bool> HasReversalAsync(Guid journalEntryId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var count = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(1) FROM dbo.JournalEntries WHERE ReversalOfJournalEntryId = @JournalEntryId;",
            new { JournalEntryId = journalEntryId },
            cancellationToken: cancellationToken));
        return count > 0;
    }

    public async Task UpdateSourcePostingStatusAsync(string sourceType, Guid sourceId, Guid postingQueueId, Guid journalEntryId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await UpdateSourcePostingStatusAsync(connection, null, sourceType, sourceId, postingQueueId, journalEntryId, cancellationToken);
    }

    private async Task<SourcePostingSnapshotRecord?> GetInvoiceSnapshotAsync(Guid hotelId, Guid sourceId, string eventCode, DateOnly? postingDate, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<SourcePostingSnapshotRecord>(new CommandDefinition(
            """
            SELECT i.HotelId,
                   i.InvoiceId AS SourceId,
                   CAST('Invoice' AS nvarchar(100)) AS SourceType,
                   @EventCode AS EventCode,
                   i.InvoiceNumber AS SourceDocumentNumber,
                   COALESCE(@PostingDate, CAST(i.InvoiceDateUtc AS date)) AS PostingDate,
                   i.GrandTotalAmount AS Amount,
                   i.TaxableAmount,
                   i.TaxAmount,
                   CAST(0 AS decimal(18,2)) AS CashBankAmount,
                   CASE
                       WHEN i.BillingTo IN ('Guest','Corporate','TravelAgent','OTA') THEN i.BillingTo
                       WHEN i.BillingTo = 'Company' THEN 'Corporate'
                       ELSE 'Guest'
                   END AS PartyType,
                   CASE
                       WHEN i.BillingTo = 'Guest' THEN b.PrimaryGuestId
                       WHEN i.BillingTo IN ('Corporate','Company') THEN b.CorporateCustomerId
                       WHEN i.BillingTo = 'TravelAgent' THEN b.TravelAgentId
                       ELSE NULL
                   END AS PartyId,
                   COALESCE(NULLIF(i.BillingName, ''), LTRIM(RTRIM(CONCAT(g.FirstName, ' ', g.LastName)))) AS PartyName,
                   CAST(NULL AS nvarchar(50)) AS PaymentMethod,
                   i.InvoiceNumber AS ReferenceNumber
            FROM dbo.Invoices i
            LEFT JOIN dbo.Bookings b ON b.BookingId = i.BookingId
            LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
            WHERE i.HotelId = @HotelId
              AND i.InvoiceId = @SourceId
              AND i.InvoiceStatus NOT IN ('Cancelled','Voided');
            """,
            new { HotelId = hotelId, SourceId = sourceId, EventCode = eventCode, PostingDate = postingDate },
            cancellationToken: cancellationToken));
    }

    private async Task<SourcePostingSnapshotRecord?> GetPaymentSnapshotAsync(Guid hotelId, Guid sourceId, string eventCode, DateOnly? postingDate, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<SourcePostingSnapshotRecord>(new CommandDefinition(
            """
            SELECT bp.HotelId,
                   COALESCE(bp.BookingPaymentId, bp.Id) AS SourceId,
                   CAST('Payment' AS nvarchar(100)) AS SourceType,
                   @EventCode AS EventCode,
                   COALESCE(bp.ReceiptNumber, bp.TransactionReference, bp.GatewayTransactionId, CONVERT(nvarchar(36), COALESCE(bp.BookingPaymentId, bp.Id))) AS SourceDocumentNumber,
                   COALESCE(@PostingDate, CAST(COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc) AS date)) AS PostingDate,
                   COALESCE(bp.PaymentAmount, bp.Amount, 0) AS Amount,
                   CAST(0 AS decimal(18,2)) AS TaxableAmount,
                   CAST(0 AS decimal(18,2)) AS TaxAmount,
                   COALESCE(bp.PaymentAmount, bp.Amount, 0) AS CashBankAmount,
                   CAST('Guest' AS nvarchar(30)) AS PartyType,
                   b.PrimaryGuestId AS PartyId,
                   LTRIM(RTRIM(CONCAT(g.FirstName, ' ', g.LastName))) AS PartyName,
                   bp.PaymentMode AS PaymentMethod,
                   COALESCE(bp.TransactionReference, bp.GatewayTransactionId, bp.ReceiptNumber) AS ReferenceNumber
            FROM dbo.BookingPayments bp
            LEFT JOIN dbo.Bookings b ON b.BookingId = bp.BookingId
            LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
            WHERE bp.HotelId = @HotelId
              AND (bp.Id = @SourceId OR bp.BookingPaymentId = @SourceId)
              AND bp.PaymentStatus IN ('Success','Refunded')
              AND bp.PaymentDirection = 'In';
            """,
            new { HotelId = hotelId, SourceId = sourceId, EventCode = eventCode, PostingDate = postingDate },
            cancellationToken: cancellationToken));
    }

    private async Task<SourcePostingSnapshotRecord?> GetRefundSnapshotAsync(Guid hotelId, Guid sourceId, string eventCode, DateOnly? postingDate, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<SourcePostingSnapshotRecord>(new CommandDefinition(
            """
            SELECT r.HotelId,
                   r.PaymentGatewayRefundId AS SourceId,
                   CAST('Refund' AS nvarchar(100)) AS SourceType,
                   @EventCode AS EventCode,
                   COALESCE(r.GatewayRefundId, CONVERT(nvarchar(36), r.PaymentGatewayRefundId)) AS SourceDocumentNumber,
                   COALESCE(@PostingDate, CAST(COALESCE(r.ProcessedOnUtc, r.RequestedOnUtc) AS date)) AS PostingDate,
                   r.RefundAmount AS Amount,
                   CAST(0 AS decimal(18,2)) AS TaxableAmount,
                   CAST(0 AS decimal(18,2)) AS TaxAmount,
                   r.RefundAmount AS CashBankAmount,
                   CAST('Guest' AS nvarchar(30)) AS PartyType,
                   b.PrimaryGuestId AS PartyId,
                   LTRIM(RTRIM(CONCAT(g.FirstName, ' ', g.LastName))) AS PartyName,
                   CAST('PaymentGateway' AS nvarchar(50)) AS PaymentMethod,
                   COALESCE(r.GatewayRefundId, r.GatewayPaymentId) AS ReferenceNumber
            FROM dbo.PaymentGatewayRefunds r
            LEFT JOIN dbo.Bookings b ON b.BookingId = r.BookingId
            LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
            WHERE r.HotelId = @HotelId
              AND r.PaymentGatewayRefundId = @SourceId
              AND r.RefundStatus = 'Processed';
            """,
            new { HotelId = hotelId, SourceId = sourceId, EventCode = eventCode, PostingDate = postingDate },
            cancellationToken: cancellationToken));
    }

    private static async Task<JournalEntryRecord> InsertPostedJournalAsync(IDbConnection connection, IDbTransaction transaction, JournalCreateRecord record, CancellationToken cancellationToken)
    {
        var journalId = Guid.NewGuid();
        var journalNumber = GenerateJournalNumber();
        var totalDebit = record.Lines.Sum(line => line.DebitAmount);
        var totalCredit = record.Lines.Sum(line => line.CreditAmount);

        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.JournalEntries
                (JournalEntryId, HotelId, JournalNumber, JournalType, PostingDate, AccountingPeriodId, SourceType, SourceId,
                 SourceDocumentNumber, Description, TotalDebit, TotalCredit, JournalStatus, ReversalOfJournalEntryId, PostedBy, PostedOnUtc, CreatedBy)
            VALUES
                (@JournalEntryId, @HotelId, @JournalNumber, @JournalType, @PostingDate, @AccountingPeriodId, @SourceType, @SourceId,
                 @SourceDocumentNumber, @Description, @TotalDebit, @TotalCredit, 'Posted', @ReversalOfJournalEntryId, @CreatedBy, SYSUTCDATETIME(), @CreatedBy);
            """,
            new
            {
                JournalEntryId = journalId,
                record.HotelId,
                JournalNumber = journalNumber,
                record.JournalType,
                record.PostingDate,
                record.AccountingPeriodId,
                record.SourceType,
                record.SourceId,
                record.SourceDocumentNumber,
                record.Description,
                TotalDebit = totalDebit,
                TotalCredit = totalCredit,
                record.ReversalOfJournalEntryId,
                record.CreatedBy
            },
            transaction,
            cancellationToken: cancellationToken));

        foreach (var line in record.Lines.OrderBy(item => item.LineNumber))
        {
            var lineId = line.JournalEntryLineId == Guid.Empty ? Guid.NewGuid() : line.JournalEntryLineId;
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.JournalEntryLines
                    (JournalEntryLineId, JournalEntryId, HotelId, LineNumber, AccountId, DebitAmount, CreditAmount,
                     Description, PartyType, PartyId, SourceLineType, SourceLineId, IsReceivableLine, IsTaxLine, IsCashBankLine)
                VALUES
                    (@JournalEntryLineId, @JournalEntryId, @HotelId, @LineNumber, @AccountId, @DebitAmount, @CreditAmount,
                     @Description, @PartyType, @PartyId, @SourceLineType, @SourceLineId, @IsReceivableLine, @IsTaxLine, @IsCashBankLine);
                """,
                new
                {
                    JournalEntryLineId = lineId,
                    JournalEntryId = journalId,
                    record.HotelId,
                    line.LineNumber,
                    line.AccountId,
                    line.DebitAmount,
                    line.CreditAmount,
                    line.Description,
                    line.PartyType,
                    line.PartyId,
                    line.SourceLineType,
                    line.SourceLineId,
                    line.IsReceivableLine,
                    line.IsTaxLine,
                    line.IsCashBankLine
                },
                transaction,
                cancellationToken: cancellationToken));

            await InsertGeneralLedgerEntryAsync(connection, transaction, record, journalId, lineId, line, cancellationToken);
            if (line.IsReceivableLine)
            {
                await InsertReceivableEntryAsync(connection, transaction, record, journalId, line, cancellationToken);
            }

            if (line.IsTaxLine)
            {
                await InsertTaxLedgerEntryAsync(connection, transaction, record, journalId, line, cancellationToken);
            }

            if (line.IsCashBankLine)
            {
                await InsertCashBankLedgerEntryAsync(connection, transaction, record, journalId, line, cancellationToken);
            }
        }

        return new JournalEntryRecord
        {
            JournalEntryId = journalId,
            HotelId = record.HotelId,
            JournalNumber = journalNumber,
            JournalType = record.JournalType,
            PostingDate = record.PostingDate,
            AccountingPeriodId = record.AccountingPeriodId,
            SourceType = record.SourceType,
            SourceId = record.SourceId,
            SourceDocumentNumber = record.SourceDocumentNumber,
            Description = record.Description,
            TotalDebit = totalDebit,
            TotalCredit = totalCredit,
            JournalStatus = "Posted",
            ReversalOfJournalEntryId = record.ReversalOfJournalEntryId
        };
    }

    private static async Task InsertGeneralLedgerEntryAsync(IDbConnection connection, IDbTransaction transaction, JournalCreateRecord record, Guid journalId, Guid lineId, JournalEntryLineRecord line, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.GeneralLedgerEntries
                (GeneralLedgerEntryId, HotelId, JournalEntryId, JournalEntryLineId, AccountId, PostingDate, AccountingPeriodId,
                 DebitAmount, CreditAmount, BalanceImpact, Description, SourceType, SourceId, SourceDocumentNumber)
            SELECT NEWID(), @HotelId, @JournalEntryId, @JournalEntryLineId, @AccountId, @PostingDate, @AccountingPeriodId,
                   @DebitAmount, @CreditAmount,
                   CASE WHEN a.NormalBalance = 'Debit' THEN @DebitAmount - @CreditAmount ELSE @CreditAmount - @DebitAmount END,
                   @Description, @SourceType, @SourceId, @SourceDocumentNumber
            FROM dbo.ChartOfAccounts a
            WHERE a.AccountId = @AccountId;
            """,
            new
            {
                record.HotelId,
                JournalEntryId = journalId,
                JournalEntryLineId = lineId,
                line.AccountId,
                record.PostingDate,
                record.AccountingPeriodId,
                line.DebitAmount,
                line.CreditAmount,
                line.Description,
                record.SourceType,
                record.SourceId,
                record.SourceDocumentNumber
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task InsertReceivableEntryAsync(IDbConnection connection, IDbTransaction transaction, JournalCreateRecord record, Guid journalId, JournalEntryLineRecord line, CancellationToken cancellationToken)
    {
        var balanceAmount = line.DebitAmount - line.CreditAmount;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.ReceivableEntries
                (ReceivableEntryId, HotelId, PartyType, PartyId, PartyNameSnapshot, InvoiceId, JournalEntryId, AccountId,
                 DocumentType, DocumentNumber, DocumentDate, DebitAmount, CreditAmount, BalanceAmount, ReceivableStatus)
            VALUES
                (NEWID(), @HotelId, @PartyType, @PartyId, NULL, @InvoiceId, @JournalEntryId, @AccountId,
                 @DocumentType, @DocumentNumber, @DocumentDate, @DebitAmount, @CreditAmount, @BalanceAmount, @ReceivableStatus);
            """,
            new
            {
                record.HotelId,
                PartyType = NormalizeReceivablePartyType(line.PartyType),
                line.PartyId,
                InvoiceId = IsSourceType(record.SourceType, "invoice") ? record.SourceId : null,
                JournalEntryId = journalId,
                line.AccountId,
                DocumentType = record.SourceType ?? record.JournalType,
                DocumentNumber = record.SourceDocumentNumber ?? record.Description,
                DocumentDate = record.PostingDate,
                line.DebitAmount,
                line.CreditAmount,
                BalanceAmount = balanceAmount,
                ReceivableStatus = record.ReversalOfJournalEntryId.HasValue ? "Reversed" : balanceAmount == 0 ? "Settled" : "Open"
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task InsertTaxLedgerEntryAsync(IDbConnection connection, IDbTransaction transaction, JournalCreateRecord record, Guid journalId, JournalEntryLineRecord line, CancellationToken cancellationToken)
    {
        var taxAmount = line.CreditAmount - line.DebitAmount;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.TaxLedgerEntries
                (TaxLedgerEntryId, HotelId, JournalEntryId, InvoiceId, SourceType, SourceId, TaxType, TaxName,
                 TaxableAmount, TotalTaxAmount, EInvoiceStatus)
            VALUES
                (NEWID(), @HotelId, @JournalEntryId, @InvoiceId, @SourceType, @SourceId, 'GST', @TaxName,
                 0, @TotalTaxAmount, 'NotApplicable');
            """,
            new
            {
                record.HotelId,
                JournalEntryId = journalId,
                InvoiceId = IsSourceType(record.SourceType, "invoice") ? record.SourceId : null,
                record.SourceType,
                record.SourceId,
                TaxName = line.Description,
                TotalTaxAmount = taxAmount
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task InsertCashBankLedgerEntryAsync(IDbConnection connection, IDbTransaction transaction, JournalCreateRecord record, Guid journalId, JournalEntryLineRecord line, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.CashBankLedgerEntries
                (CashBankLedgerEntryId, HotelId, AccountId, BankAccountId, JournalEntryId, PaymentId, PaymentMethod,
                 TransactionDate, ReferenceNumber, Description, DebitAmount, CreditAmount, ReconciliationStatus)
            SELECT NEWID(), @HotelId, @AccountId,
                   (SELECT TOP 1 BankAccountId FROM dbo.BankAccounts WHERE HotelId = @HotelId AND AccountId = @AccountId AND Status = 'Active'),
                   @JournalEntryId, @PaymentId, @PaymentMethod, @TransactionDate, @ReferenceNumber, @Description,
                   @DebitAmount, @CreditAmount, @ReconciliationStatus;
            """,
            new
            {
                record.HotelId,
                line.AccountId,
                JournalEntryId = journalId,
                PaymentId = IsSourceType(record.SourceType, "payment") || IsSourceType(record.SourceType, "refund") ? record.SourceId : null,
                PaymentMethod = line.SourceLineType,
                TransactionDate = record.PostingDate,
                ReferenceNumber = record.SourceDocumentNumber,
                line.Description,
                line.DebitAmount,
                line.CreditAmount,
                ReconciliationStatus = record.ReversalOfJournalEntryId.HasValue ? "Reversed" : "Unreconciled"
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task<JournalEntryRecord?> GetExistingSourceJournalAsync(IDbConnection connection, IDbTransaction transaction, Guid hotelId, string sourceType, Guid sourceId, CancellationToken cancellationToken)
    {
        return await connection.QuerySingleOrDefaultAsync<JournalEntryRecord>(new CommandDefinition(
            """
            SELECT TOP 1 JournalEntryId, HotelId, JournalNumber, JournalType, PostingDate, AccountingPeriodId, SourceType, SourceId,
                   SourceDocumentNumber, Description, TotalDebit, TotalCredit, JournalStatus, ReversalOfJournalEntryId
            FROM dbo.JournalEntries WITH (UPDLOCK, HOLDLOCK)
            WHERE HotelId = @HotelId
              AND SourceType = @SourceType
              AND SourceId = @SourceId
              AND ReversalOfJournalEntryId IS NULL
              AND JournalStatus IN ('Posted','Reversed')
            ORDER BY CreatedOnUtc;
            """,
            new { HotelId = hotelId, SourceType = sourceType, SourceId = sourceId },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task MarkQueuePostedAsync(IDbConnection connection, IDbTransaction transaction, Guid postingQueueId, Guid journalEntryId, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.AccountingPostingQueue
            SET QueueStatus = 'Posted',
                LastErrorCode = NULL,
                LastErrorMessage = NULL,
                JournalEntryId = @JournalEntryId,
                LockedByWorkerId = NULL,
                LockedUntilUtc = NULL
            WHERE AccountingPostingQueueId = @PostingQueueId;
            """,
            new { PostingQueueId = postingQueueId, JournalEntryId = journalEntryId },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task UpdateSourcePostingStatusAsync(IDbConnection connection, IDbTransaction? transaction, string sourceType, Guid sourceId, Guid postingQueueId, Guid journalEntryId, CancellationToken cancellationToken)
    {
        var tableName = SourceTable(sourceType);
        if (tableName is null)
        {
            return;
        }

        await connection.ExecuteAsync(new CommandDefinition(
            $"""
            IF OBJECT_ID(N'dbo.{tableName}', N'U') IS NOT NULL
            BEGIN
                DECLARE @Sql NVARCHAR(MAX) = N'
                UPDATE dbo.{tableName}
                SET AccountingPosted = 1,
                    AccountingPostedOnUtc = SYSUTCDATETIME(),
                    AccountingJournalEntryId = @JournalEntryId,
                    AccountingPostingQueueId = @PostingQueueId
                WHERE {SourcePredicate(sourceType)};';
                EXEC sp_executesql @Sql,
                    N'@JournalEntryId UNIQUEIDENTIFIER, @PostingQueueId UNIQUEIDENTIFIER, @SourceId UNIQUEIDENTIFIER',
                    @JournalEntryId, @PostingQueueId, @SourceId;
            END
            """,
            new { SourceId = sourceId, PostingQueueId = postingQueueId, JournalEntryId = journalEntryId },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static string GenerateJournalNumber() => $"JRN-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Random.Shared.Next(1000, 9999)}";

    private static string NormalizeReceivablePartyType(string? partyType)
    {
        return partyType?.Trim() switch
        {
            "Corporate" => "Corporate",
            "OTA" => "OTA",
            "TravelAgent" => "TravelAgent",
            _ => "Guest"
        };
    }

    private static bool IsSourceType(string? sourceType, string expected) =>
        sourceType?.Trim().Equals(expected, StringComparison.OrdinalIgnoreCase) == true ||
        sourceType?.Trim().Equals($"{expected}s", StringComparison.OrdinalIgnoreCase) == true;

    private sealed class AccountingPostingQueueRow : AccountingPostingQueueRecord
    {
        public int TotalCount { get; set; }
    }

    private sealed class JournalEntryRow : JournalEntryRecord
    {
        public int TotalCount { get; set; }
    }

    private static string? SourceTable(string sourceType) =>
        sourceType.Trim().ToLowerInvariant() switch
        {
            "invoice" or "invoices" => "Invoices",
            "payment" or "bookingpayment" or "bookingpayments" => "BookingPayments",
            "refund" or "paymentgatewayrefund" or "paymentgatewayrefunds" => "PaymentGatewayRefunds",
            "outletbill" or "outletbills" => "OutletBills",
            "bookingcancellation" or "bookingcancellations" => "BookingCancellations",
            "bookingnoshow" or "bookingnoshows" => "BookingNoShows",
            _ => null
        };

    private static string SourceIdColumn(string sourceType) =>
        sourceType.Trim().ToLowerInvariant() switch
        {
            "invoice" or "invoices" => "InvoiceId",
            "payment" or "bookingpayment" or "bookingpayments" => "BookingPaymentId",
            "refund" or "paymentgatewayrefund" or "paymentgatewayrefunds" => "PaymentGatewayRefundId",
            "outletbill" or "outletbills" => "OutletBillId",
            "bookingcancellation" or "bookingcancellations" => "BookingCancellationId",
            "bookingnoshow" or "bookingnoshows" => "BookingNoShowId",
            _ => "Id"
        };

    private static string SourcePredicate(string sourceType) =>
        sourceType.Trim().ToLowerInvariant() switch
        {
            "payment" or "bookingpayment" or "bookingpayments" => "(BookingPaymentId = @SourceId OR Id = @SourceId)",
            _ => $"{SourceIdColumn(sourceType)} = @SourceId"
        };
}
