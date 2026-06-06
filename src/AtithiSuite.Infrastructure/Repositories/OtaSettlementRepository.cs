using AtithiSuite.Core.Interfaces;
using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class OtaSettlementRepository : IOtaSettlementRepository
{
    private readonly IDbConnectionFactory _db;

    public OtaSettlementRepository(IDbConnectionFactory db) => _db = db;

    public async Task<OtaSettlementDashboardRecord> GetDashboardAsync(OtaSettlementDashboardQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<OtaSettlementDashboardRecord>(new CommandDefinition(
            """
            SELECT
                COALESCE(SUM(NetAmount), 0) AS ExpectedAmount,
                COALESCE(SUM(CASE WHEN BatchStatus IN ('Posted','Closed') THEN NetAmount ELSE BankMatchedAmount END), 0) AS SettledAmount,
                COALESCE(SUM(CASE WHEN BatchStatus NOT IN ('Posted','Closed','Cancelled') THEN NetAmount - BankMatchedAmount ELSE 0 END), 0) AS OpenAmount,
                COALESCE(SUM(CASE WHEN BatchStatus = 'Disputed' THEN ABS(DifferenceAmount) ELSE 0 END), 0) AS DisputedAmount,
                COALESCE(SUM(CASE WHEN BatchStatus NOT IN ('Closed','Cancelled') THEN 1 ELSE 0 END), 0) AS OpenBatchCount,
                COALESCE(SUM(UnmatchedLineCount), 0) AS UnmatchedLineCount,
                COALESCE(SUM(CASE WHEN PostingStatus IN ('NotReady','Ready','Queued','Failed') AND BatchStatus NOT IN ('Closed','Cancelled') THEN 1 ELSE 0 END), 0) AS PostingPendingCount
            FROM dbo.OtaSettlementBatches
            WHERE (@HotelId IS NULL OR HotelId = @HotelId)
              AND (@OtaChannelId IS NULL OR OtaChannelId = @OtaChannelId)
              AND (@FromDate IS NULL OR SettlementPeriodTo >= @FromDate)
              AND (@ToDate IS NULL OR SettlementPeriodFrom <= @ToDate);
            """,
            query,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<OtaSettlementChannelSummaryRecord>> ListChannelSummariesAsync(OtaSettlementDashboardQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<OtaSettlementChannelSummaryRecord>(new CommandDefinition(
            """
            SELECT b.OtaChannelId,
                   COALESCE(ch.ChannelCode, '') AS ChannelCode,
                   COALESCE(ch.ChannelName, '') AS ChannelName,
                   COALESCE(SUM(b.NetAmount), 0) AS ExpectedAmount,
                   COALESCE(SUM(CASE WHEN b.BatchStatus IN ('Posted','Closed') THEN b.NetAmount ELSE b.BankMatchedAmount END), 0) AS SettledAmount,
                   COALESCE(SUM(CASE WHEN b.BatchStatus = 'Disputed' THEN ABS(b.DifferenceAmount) ELSE 0 END), 0) AS DisputedAmount,
                   COUNT(1) AS BatchCount,
                   COALESCE(SUM(b.UnmatchedLineCount), 0) AS UnmatchedLineCount
            FROM dbo.OtaSettlementBatches b
            LEFT JOIN dbo.OtaChannels ch ON ch.OtaChannelId = b.OtaChannelId
            WHERE (@HotelId IS NULL OR b.HotelId = @HotelId)
              AND (@OtaChannelId IS NULL OR b.OtaChannelId = @OtaChannelId)
              AND (@FromDate IS NULL OR b.SettlementPeriodTo >= @FromDate)
              AND (@ToDate IS NULL OR b.SettlementPeriodFrom <= @ToDate)
            GROUP BY b.OtaChannelId, ch.ChannelCode, ch.ChannelName
            ORDER BY ch.ChannelName;
            """,
            query,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<PagedResult<OtaSettlementBatchRecord>> ListBatchesAsync(OtaSettlementBatchQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var page = Math.Max(1, query.PageNumber);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);
        var rows = (await connection.QueryAsync<OtaSettlementBatchRecord>(new CommandDefinition(
            $"""
            WITH BatchRows AS
            (
                {BatchSelect()},
                       COUNT(1) OVER() AS TotalCount
                FROM dbo.OtaSettlementBatches b
                LEFT JOIN dbo.OtaChannels ch ON ch.OtaChannelId = b.OtaChannelId
                WHERE (@HotelId IS NULL OR b.HotelId = @HotelId)
                  AND (@OtaConnectionId IS NULL OR b.OtaConnectionId = @OtaConnectionId)
                  AND (@OtaChannelId IS NULL OR b.OtaChannelId = @OtaChannelId)
                  AND (@BatchStatus IS NULL OR b.BatchStatus = @BatchStatus)
                  AND (@BatchNumber IS NULL OR b.BatchNumber = @BatchNumber)
                  AND (@Search IS NULL OR b.BatchNumber LIKE '%' + @Search + '%' OR b.ExternalSettlementId LIKE '%' + @Search + '%')
                  AND (@FromDate IS NULL OR b.SettlementPeriodTo >= @FromDate)
                  AND (@ToDate IS NULL OR b.SettlementPeriodFrom <= @ToDate)
            )
            SELECT *
            FROM BatchRows
            ORDER BY SettlementPeriodTo DESC, CreatedOnUtc DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """,
            new
            {
                query.HotelId,
                query.OtaConnectionId,
                query.OtaChannelId,
                BatchStatus = Normalize(query.BatchStatus),
                BatchNumber = Normalize(query.BatchNumber),
                Search = Normalize(query.Search),
                query.FromDate,
                query.ToDate,
                Offset = (page - 1) * pageSize,
                PageSize = pageSize
            },
            cancellationToken: cancellationToken))).ToList();

        return new PagedResult<OtaSettlementBatchRecord>
        {
            Items = rows,
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<OtaSettlementBatchRecord?> GetBatchAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaSettlementBatchRecord>(new CommandDefinition(
            $"""
            {BatchSelect()}
            FROM dbo.OtaSettlementBatches b
            LEFT JOIN dbo.OtaChannels ch ON ch.OtaChannelId = b.OtaChannelId
            WHERE b.BatchId = @BatchId;
            """,
            new { BatchId = batchId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaSettlementBatchRecord?> GetBatchByNaturalKeyAsync(Guid hotelId, Guid otaConnectionId, string batchNumber, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaSettlementBatchRecord>(new CommandDefinition(
            $"""
            {BatchSelect()}
            FROM dbo.OtaSettlementBatches b
            LEFT JOIN dbo.OtaChannels ch ON ch.OtaChannelId = b.OtaChannelId
            WHERE b.HotelId = @HotelId AND b.OtaConnectionId = @OtaConnectionId AND b.BatchNumber = @BatchNumber;
            """,
            new { HotelId = hotelId, OtaConnectionId = otaConnectionId, BatchNumber = batchNumber },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaSettlementBatchRecord> CreateBatchAsync(OtaSettlementBatchRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.BatchId = record.BatchId == Guid.Empty ? Guid.NewGuid() : record.BatchId;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaSettlementBatches
                (BatchId, HotelId, OtaConnectionId, OtaChannelId, BatchNumber, ExternalSettlementId,
                 SettlementPeriodFrom, SettlementPeriodTo, SettlementDate, CurrencyCode, GrossAmount,
                 CommissionAmount, TaxAmount, TdsAmount, NetAmount, BatchStatus, PostingStatus, CreatedBy)
            VALUES
                (@BatchId, @HotelId, @OtaConnectionId, @OtaChannelId, @BatchNumber, @ExternalSettlementId,
                 @SettlementPeriodFrom, @SettlementPeriodTo, @SettlementDate, @CurrencyCode, @GrossAmount,
                 @CommissionAmount, @TaxAmount, @TdsAmount, @NetAmount, @BatchStatus, @PostingStatus, @ActorId);
            """,
            new
            {
                record.BatchId,
                record.HotelId,
                record.OtaConnectionId,
                record.OtaChannelId,
                record.BatchNumber,
                record.ExternalSettlementId,
                record.SettlementPeriodFrom,
                record.SettlementPeriodTo,
                record.SettlementDate,
                record.CurrencyCode,
                record.GrossAmount,
                record.CommissionAmount,
                record.TaxAmount,
                record.TdsAmount,
                record.NetAmount,
                record.BatchStatus,
                record.PostingStatus,
                ActorId = actorId
            },
            cancellationToken: cancellationToken));

        return await GetBatchAsync(record.BatchId, cancellationToken) ?? record;
    }

    public async Task<OtaSettlementBatchRecord?> UpdateBatchAsync(OtaSettlementBatchRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaSettlementBatches
            SET BatchNumber = @BatchNumber,
                ExternalSettlementId = @ExternalSettlementId,
                SettlementPeriodFrom = @SettlementPeriodFrom,
                SettlementPeriodTo = @SettlementPeriodTo,
                SettlementDate = @SettlementDate,
                CurrencyCode = @CurrencyCode,
                GrossAmount = @GrossAmount,
                CommissionAmount = @CommissionAmount,
                TaxAmount = @TaxAmount,
                TdsAmount = @TdsAmount,
                NetAmount = @NetAmount,
                UpdatedBy = @ActorId,
                UpdatedOnUtc = SYSUTCDATETIME()
            WHERE BatchId = @BatchId
              AND (@ExpectedRowVersion IS NULL OR CONVERT(varchar(18), RowVersion, 1) = @ExpectedRowVersion);
            """,
            new
            {
                record.BatchId,
                record.BatchNumber,
                record.ExternalSettlementId,
                record.SettlementPeriodFrom,
                record.SettlementPeriodTo,
                record.SettlementDate,
                record.CurrencyCode,
                record.GrossAmount,
                record.CommissionAmount,
                record.TaxAmount,
                record.TdsAmount,
                record.NetAmount,
                ExpectedRowVersion = Normalize(record.RowVersion),
                ActorId = actorId
            },
            cancellationToken: cancellationToken));
        if (affected == 0)
        {
            return null;
        }

        return await GetBatchAsync(record.BatchId, cancellationToken);
    }

    public async Task<OtaSettlementBatchRecord?> UpdateBatchStatusAsync(Guid batchId, string batchStatus, string? postingStatus, Guid actorId, CancellationToken cancellationToken = default, string? expectedRowVersion = null)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaSettlementBatches
            SET BatchStatus = @BatchStatus,
                PostingStatus = COALESCE(@PostingStatus, PostingStatus),
                UpdatedBy = @ActorId,
                UpdatedOnUtc = SYSUTCDATETIME()
            WHERE BatchId = @BatchId
              AND (@ExpectedRowVersion IS NULL OR CONVERT(varchar(18), RowVersion, 1) = @ExpectedRowVersion);
            """,
            new { BatchId = batchId, BatchStatus = batchStatus, PostingStatus = postingStatus, ActorId = actorId, ExpectedRowVersion = Normalize(expectedRowVersion) },
            cancellationToken: cancellationToken));
        if (affected == 0)
        {
            return null;
        }

        return await GetBatchAsync(batchId, cancellationToken);
    }

    public async Task RecalculateBatchTotalsAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE b
            SET DifferenceAmount = b.NetAmount - COALESCE(t.NetAmount, 0),
                LineCount = COALESCE(t.LineCount, 0),
                MatchedLineCount = COALESCE(t.MatchedLineCount, 0),
                UnmatchedLineCount = COALESCE(t.UnmatchedLineCount, 0),
                DisputedLineCount = COALESCE(t.DisputedLineCount, 0),
                UpdatedOnUtc = SYSUTCDATETIME()
            FROM dbo.OtaSettlementBatches b
            OUTER APPLY
            (
                SELECT SUM(GrossAmount) AS GrossAmount,
                       SUM(CommissionAmount) AS CommissionAmount,
                       SUM(TaxAmount) AS TaxAmount,
                       SUM(TdsAmount) AS TdsAmount,
                       SUM(NetAmount) AS NetAmount,
                       SUM(DifferenceAmount) AS DifferenceAmount,
                       COUNT(1) AS LineCount,
                       SUM(CASE WHEN MatchStatus IN ('Matched','DifferenceAccepted') THEN 1 ELSE 0 END) AS MatchedLineCount,
                       SUM(CASE WHEN MatchStatus IN ('Imported','Unmatched','Mismatched','Duplicate') THEN 1 ELSE 0 END) AS UnmatchedLineCount,
                       SUM(CASE WHEN MatchStatus = 'Disputed' THEN 1 ELSE 0 END) AS DisputedLineCount
                FROM dbo.OtaSettlementBatchLines
                WHERE BatchId = @BatchId
            ) t
            WHERE b.BatchId = @BatchId;
            """,
            new { BatchId = batchId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaSettlementImportFileRecord> AddImportFileAsync(OtaSettlementImportFileRecord record, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.ImportFileId = record.ImportFileId == Guid.Empty ? Guid.NewGuid() : record.ImportFileId;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaSettlementImportFiles
                (ImportFileId, BatchId, HotelId, FileName, ContentType, FileSizeBytes, FileHash,
                 ImportStatus, ParsedLineCount, FailedLineCount, ErrorMessage)
            VALUES
                (@ImportFileId, @BatchId, @HotelId, @FileName, @ContentType, @FileSizeBytes, @FileHash,
                 @ImportStatus, @ParsedLineCount, @FailedLineCount, @ErrorMessage);
            """,
            record,
            cancellationToken: cancellationToken));
        return record;
    }

    public async Task<IReadOnlyList<OtaSettlementImportFileRecord>> ListImportFilesAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<OtaSettlementImportFileRecord>(new CommandDefinition(
            """
            SELECT ImportFileId, BatchId, HotelId, FileName, ContentType, FileSizeBytes, FileHash,
                   ImportStatus, ParsedLineCount, FailedLineCount, ErrorMessage, CreatedOnUtc
            FROM dbo.OtaSettlementImportFiles
            WHERE BatchId = @BatchId
            ORDER BY CreatedOnUtc DESC;
            """,
            new { BatchId = batchId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<bool> IsImportFileHashUsedAsync(Guid hotelId, string fileHash, Guid? exceptBatchId = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT CASE WHEN EXISTS
            (
                SELECT 1
                FROM dbo.OtaSettlementImportFiles
                WHERE HotelId = @HotelId
                  AND FileHash = @FileHash
                  AND (@ExceptBatchId IS NULL OR BatchId <> @ExceptBatchId)
            ) THEN 1 ELSE 0 END;
            """,
            new { HotelId = hotelId, FileHash = fileHash, ExceptBatchId = exceptBatchId },
            cancellationToken: cancellationToken)) == 1;
    }

    public async Task<bool> IsExternalSettlementIdUsedAsync(Guid hotelId, Guid otaConnectionId, string externalSettlementId, Guid? exceptBatchId = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT CASE WHEN EXISTS
            (
                SELECT 1
                FROM dbo.OtaSettlementBatches
                WHERE HotelId = @HotelId
                  AND OtaConnectionId = @OtaConnectionId
                  AND ExternalSettlementId = @ExternalSettlementId
                  AND (@ExceptBatchId IS NULL OR BatchId <> @ExceptBatchId)
            ) THEN 1 ELSE 0 END;
            """,
            new
            {
                HotelId = hotelId,
                OtaConnectionId = otaConnectionId,
                ExternalSettlementId = externalSettlementId,
                ExceptBatchId = exceptBatchId
            },
            cancellationToken: cancellationToken)) == 1;
    }

    public async Task AddLineAsync(OtaSettlementLineRecord record, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.LineId = record.LineId == Guid.Empty ? Guid.NewGuid() : record.LineId;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaSettlementBatchLines
                (LineId, BatchId, HotelId, OtaConnectionId, LineNumber, ExternalReservationId,
                 ExternalBookingNumber, BookingNumber, BookingId, GuestName, CheckInDate, CheckOutDate,
                 PaymentCollectType, GrossAmount, CommissionAmount, TaxAmount, TdsAmount, NetAmount,
                 PmsExpectedAmount, DifferenceAmount, MatchStatus, SuggestedAction, MatchConfidence,
                 MatchMethod, RawSourceJson)
            VALUES
                (@LineId, @BatchId, @HotelId, @OtaConnectionId, @LineNumber, @ExternalReservationId,
                 @ExternalBookingNumber, @BookingNumber, @BookingId, @GuestName, @CheckInDate, @CheckOutDate,
                 @PaymentCollectType, @GrossAmount, @CommissionAmount, @TaxAmount, @TdsAmount, @NetAmount,
                 @PmsExpectedAmount, @DifferenceAmount, @MatchStatus, @SuggestedAction, @MatchConfidence,
                 @MatchMethod, @RawSourceJson);
            """,
            record,
            cancellationToken: cancellationToken));
    }

    public async Task<PagedResult<OtaSettlementLineRecord>> ListLinesAsync(OtaSettlementLineQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var page = Math.Max(1, query.PageNumber);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);
        var rows = (await connection.QueryAsync<OtaSettlementLineRecord>(new CommandDefinition(
            $"""
            WITH LineRows AS
            (
                {LineSelect()},
                       COUNT(1) OVER() AS TotalCount
                FROM dbo.OtaSettlementBatchLines l
                WHERE (@HotelId IS NULL OR l.HotelId = @HotelId)
                  AND (@BatchId IS NULL OR l.BatchId = @BatchId)
                  AND (@OtaConnectionId IS NULL OR l.OtaConnectionId = @OtaConnectionId)
                  AND (@OtaChannelId IS NULL OR EXISTS (SELECT 1 FROM dbo.OtaSettlementBatches b WHERE b.BatchId = l.BatchId AND b.OtaChannelId = @OtaChannelId))
                  AND (@MatchStatus IS NULL OR l.MatchStatus = @MatchStatus)
                  AND (@UnresolvedOnly = 0 OR l.MatchStatus IN ('Imported','Unmatched','Mismatched','Duplicate'))
                  AND (@PaymentCollectType IS NULL OR l.PaymentCollectType = @PaymentCollectType)
                  AND (@HasDifference IS NULL OR (CASE WHEN l.DifferenceAmount <> 0 THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END) = @HasDifference)
                  AND (@Search IS NULL OR l.ExternalReservationId LIKE '%' + @Search + '%' OR l.ExternalBookingNumber LIKE '%' + @Search + '%' OR l.BookingNumber LIKE '%' + @Search + '%' OR l.GuestName LIKE '%' + @Search + '%')
                  AND (@FromDate IS NULL OR l.CheckInDate >= @FromDate)
                  AND (@ToDate IS NULL OR l.CheckInDate <= @ToDate)
            )
            SELECT *
            FROM LineRows
            ORDER BY CreatedOnUtc DESC, LineNumber
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """,
            new
            {
                query.HotelId,
                query.BatchId,
                query.OtaConnectionId,
                query.OtaChannelId,
                MatchStatus = Normalize(query.MatchStatus),
                query.UnresolvedOnly,
                PaymentCollectType = Normalize(query.PaymentCollectType),
                query.HasDifference,
                Search = Normalize(query.Search),
                query.FromDate,
                query.ToDate,
                Offset = (page - 1) * pageSize,
                PageSize = pageSize
            },
            cancellationToken: cancellationToken))).ToList();

        return new PagedResult<OtaSettlementLineRecord>
        {
            Items = rows,
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<IReadOnlyList<OtaSettlementLineRecord>> ListBatchLinesAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<OtaSettlementLineRecord>(new CommandDefinition(
            $"""
            {LineSelect()}
            FROM dbo.OtaSettlementBatchLines l
            WHERE l.BatchId = @BatchId
            ORDER BY l.LineNumber;
            """,
            new { BatchId = batchId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<OtaSettlementLineRecord?> GetLineAsync(Guid lineId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaSettlementLineRecord>(new CommandDefinition(
            $"""
            {LineSelect()}
            FROM dbo.OtaSettlementBatchLines l
            WHERE l.LineId = @LineId;
            """,
            new { LineId = lineId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaSettlementLineRecord?> UpdateLineMatchAsync(UpdateOtaSettlementLineMatchCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaSettlementBatchLines
            SET BookingId = @BookingId,
                BookingNumber = @BookingNumber,
                PmsExpectedAmount = COALESCE(@PmsExpectedAmount, PmsExpectedAmount),
                DifferenceAmount = CASE WHEN @PmsExpectedAmount IS NULL THEN DifferenceAmount ELSE NetAmount - @PmsExpectedAmount END,
                MatchStatus = @MatchStatus,
                SuggestedAction = @SuggestedAction,
                MatchConfidence = @MatchConfidence,
                MatchMethod = @MatchMethod,
                UpdatedBy = @ActorId,
                UpdatedOnUtc = SYSUTCDATETIME()
            WHERE LineId = @LineId
              AND (@ExpectedRowVersion IS NULL OR CONVERT(varchar(18), RowVersion, 1) = @ExpectedRowVersion);
            """,
            command,
            cancellationToken: cancellationToken));
        if (affected == 0)
        {
            return null;
        }

        return await GetLineAsync(command.LineId, cancellationToken);
    }

    public async Task<OtaSettlementBookingMatchRecord?> FindBookingMatchAsync(Guid hotelId, Guid otaConnectionId, string? externalReservationId, string? externalBookingNumber, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaSettlementBookingMatchRecord>(new CommandDefinition(
            """
            SELECT TOP (1)
                   b.BookingId,
                   b.BookingNumber,
                   COALESCE(invoice.ExpectedAmount, b.GrandTotalAmount, 0) AS ExpectedAmount,
                   CASE
                       WHEN r.ExternalReservationId = @ExternalReservationId THEN 'OtaReference'
                       WHEN b.BookingNumber = @ExternalBookingNumber THEN 'BookingNumber'
                       ELSE 'ExternalReservation'
                   END AS MatchMethod
            FROM dbo.Bookings b
            INNER JOIN dbo.OtaHotelConnections c ON c.OtaConnectionId = @OtaConnectionId AND c.HotelId = @HotelId
            LEFT JOIN dbo.OtaBookingReferences r ON r.BookingId = b.BookingId AND r.OtaConnectionId = @OtaConnectionId
            OUTER APPLY
            (
                SELECT TOP (1) i.GrandTotalAmount AS ExpectedAmount
                FROM dbo.Invoices i
                WHERE i.BookingId = b.BookingId
                  AND i.InvoiceStatus NOT IN ('Cancelled', 'Voided')
                ORDER BY i.InvoiceDateUtc DESC
            ) invoice
            WHERE b.HotelId = @HotelId
              AND ((@ExternalReservationId IS NOT NULL AND r.ExternalReservationId = @ExternalReservationId)
               OR (@ExternalBookingNumber IS NOT NULL AND b.BookingNumber = @ExternalBookingNumber))
            ORDER BY CASE WHEN r.ExternalReservationId = @ExternalReservationId THEN 0 ELSE 1 END, b.CreatedOnUtc DESC;
            """,
            new
            {
                HotelId = hotelId,
                OtaConnectionId = otaConnectionId,
                ExternalReservationId = Normalize(externalReservationId),
                ExternalBookingNumber = Normalize(externalBookingNumber)
            },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaSettlementBookingMatchRecord?> GetBookingMatchByBookingIdAsync(Guid hotelId, Guid otaConnectionId, Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaSettlementBookingMatchRecord>(new CommandDefinition(
            """
            SELECT TOP (1)
                   b.BookingId,
                   b.BookingNumber,
                   COALESCE(invoice.ExpectedAmount, b.GrandTotalAmount, 0) AS ExpectedAmount,
                   'Manual' AS MatchMethod
            FROM dbo.Bookings b
            INNER JOIN dbo.OtaHotelConnections c ON c.OtaConnectionId = @OtaConnectionId AND c.HotelId = @HotelId
            OUTER APPLY
            (
                SELECT TOP (1) i.GrandTotalAmount AS ExpectedAmount
                FROM dbo.Invoices i
                WHERE i.BookingId = b.BookingId
                  AND i.InvoiceStatus NOT IN ('Cancelled', 'Voided')
                ORDER BY i.InvoiceDateUtc DESC
            ) invoice
            WHERE b.BookingId = @BookingId
              AND b.HotelId = @HotelId;
            """,
            new { HotelId = hotelId, OtaConnectionId = otaConnectionId, BookingId = bookingId },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<OtaSettlementDeductionRecord>> ListDeductionsAsync(Guid lineId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<OtaSettlementDeductionRecord>(new CommandDefinition(
            """
            SELECT DeductionId, LineId, BatchId, DeductionType, DeductionLabel, Amount, TaxTreatment, AccountMappingKey
            FROM dbo.OtaSettlementDeductions
            WHERE LineId = @LineId
            ORDER BY DeductionLabel;
            """,
            new { LineId = lineId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task AddDeductionAsync(OtaSettlementDeductionRecord record, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.DeductionId = record.DeductionId == Guid.Empty ? Guid.NewGuid() : record.DeductionId;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaSettlementDeductions
                (DeductionId, LineId, BatchId, DeductionType, DeductionLabel, Amount, TaxTreatment, AccountMappingKey)
            VALUES
                (@DeductionId, @LineId, @BatchId, @DeductionType, @DeductionLabel, @Amount, @TaxTreatment, @AccountMappingKey);
            """,
            record,
            cancellationToken: cancellationToken));
    }

    public async Task<PagedResult<OtaSettlementDisputeRecord>> ListDisputesAsync(OtaSettlementDisputeQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var page = Math.Max(1, query.PageNumber);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);
        var rows = (await connection.QueryAsync<OtaSettlementDisputeRecord>(new CommandDefinition(
            """
            WITH DisputeRows AS
            (
                SELECT d.DisputeId, d.LineId, d.BatchId, d.HotelId, d.DisputeType, d.DisputeAmount,
                       d.DisputeStatus, d.Reason, d.OtaTicketReference, d.ResolutionNote, d.CreatedBy,
                       d.CreatedOnUtc, d.ResolvedBy, d.ResolvedOnUtc, CONVERT(varchar(18), d.RowVersion, 1) AS RowVersion,
                       COUNT(1) OVER() AS TotalCount
                FROM dbo.OtaSettlementDisputes d
                WHERE (@HotelId IS NULL OR d.HotelId = @HotelId)
                  AND (@BatchId IS NULL OR d.BatchId = @BatchId)
                  AND (@LineId IS NULL OR d.LineId = @LineId)
                  AND (@DisputeStatus IS NULL OR d.DisputeStatus = @DisputeStatus)
                  AND (@Search IS NULL OR d.Reason LIKE '%' + @Search + '%' OR d.OtaTicketReference LIKE '%' + @Search + '%')
            )
            SELECT *
            FROM DisputeRows
            ORDER BY CreatedOnUtc DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """,
            new
            {
                query.HotelId,
                query.BatchId,
                query.LineId,
                DisputeStatus = Normalize(query.DisputeStatus),
                Search = Normalize(query.Search),
                Offset = (page - 1) * pageSize,
                PageSize = pageSize
            },
            cancellationToken: cancellationToken))).ToList();
        return new PagedResult<OtaSettlementDisputeRecord>
        {
            Items = rows,
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<IReadOnlyList<OtaSettlementDisputeRecord>> ListLineDisputesAsync(Guid lineId, CancellationToken cancellationToken = default)
    {
        var result = await ListDisputesAsync(new OtaSettlementDisputeQuery { LineId = lineId, PageNumber = 1, PageSize = 200 }, cancellationToken);
        return result.Items;
    }

    public async Task<OtaSettlementDisputeRecord> CreateDisputeAsync(OtaSettlementDisputeRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.DisputeId = record.DisputeId == Guid.Empty ? Guid.NewGuid() : record.DisputeId;
        record.CreatedBy = actorId;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaSettlementDisputes
                (DisputeId, LineId, BatchId, HotelId, DisputeType, DisputeAmount, DisputeStatus,
                 Reason, OtaTicketReference, CreatedBy)
            VALUES
                (@DisputeId, @LineId, @BatchId, @HotelId, @DisputeType, @DisputeAmount, @DisputeStatus,
                 @Reason, @OtaTicketReference, @CreatedBy);
            UPDATE dbo.OtaSettlementBatchLines
            SET MatchStatus = 'Disputed', UpdatedBy = @CreatedBy, UpdatedOnUtc = SYSUTCDATETIME()
            WHERE LineId = @LineId;
            """,
            record,
            cancellationToken: cancellationToken));
        return record;
    }

    public async Task<OtaSettlementDisputeRecord?> UpdateDisputeAsync(UpdateOtaSettlementDisputeCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaSettlementDisputes
            SET DisputeStatus = @DisputeStatus,
                ResolutionNote = @ResolutionNote,
                OtaTicketReference = @OtaTicketReference,
                ResolvedBy = CASE WHEN @DisputeStatus IN ('Resolved','Rejected','Cancelled') THEN @ActorId ELSE ResolvedBy END,
                ResolvedOnUtc = CASE WHEN @DisputeStatus IN ('Resolved','Rejected','Cancelled') THEN SYSUTCDATETIME() ELSE ResolvedOnUtc END
            WHERE DisputeId = @DisputeId
              AND (@ExpectedRowVersion IS NULL OR CONVERT(varchar(18), RowVersion, 1) = @ExpectedRowVersion);
            """,
            command,
            cancellationToken: cancellationToken));
        if (affected == 0)
        {
            return null;
        }

        return (await ListDisputesAsync(new OtaSettlementDisputeQuery { PageNumber = 1, PageSize = 1 }, cancellationToken))
            .Items.FirstOrDefault(item => item.DisputeId == command.DisputeId)
            ?? await connection.QuerySingleOrDefaultAsync<OtaSettlementDisputeRecord>(new CommandDefinition(
                """
                SELECT DisputeId, LineId, BatchId, HotelId, DisputeType, DisputeAmount, DisputeStatus,
                       Reason, OtaTicketReference, ResolutionNote, CreatedBy, CreatedOnUtc, ResolvedBy,
                       ResolvedOnUtc, CONVERT(varchar(18), RowVersion, 1) AS RowVersion
                FROM dbo.OtaSettlementDisputes
                WHERE DisputeId = @DisputeId;
                """,
                new { command.DisputeId },
                cancellationToken: cancellationToken));
    }

    public async Task<OtaSettlementBankMatchRecord> CreateBankMatchAsync(OtaSettlementBankMatchRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.BankMatchId = record.BankMatchId == Guid.Empty ? Guid.NewGuid() : record.BankMatchId;
        record.CreatedBy = actorId;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaSettlementBankMatches
                (BankMatchId, BatchId, HotelId, CashBankLedgerEntryId, BankDate, BankAmount,
                 DifferenceAmount, BankReferenceNumber, MatchStatus, Reason, CreatedBy)
            VALUES
                (@BankMatchId, @BatchId, @HotelId, @CashBankLedgerEntryId, @BankDate, @BankAmount,
                 @DifferenceAmount, @BankReferenceNumber, @MatchStatus, @Reason, @CreatedBy);

            UPDATE dbo.OtaSettlementBatches
            SET BankMatchedAmount = @BankAmount,
                DifferenceAmount = NetAmount - @BankAmount,
                UpdatedBy = @CreatedBy,
                UpdatedOnUtc = SYSUTCDATETIME()
            WHERE BatchId = @BatchId;
            """,
            record,
            cancellationToken: cancellationToken));
        return record;
    }

    public async Task<IReadOnlyList<OtaSettlementBankMatchRecord>> ListBankMatchesAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<OtaSettlementBankMatchRecord>(new CommandDefinition(
            """
            SELECT BankMatchId, BatchId, HotelId, CashBankLedgerEntryId, BankDate, BankAmount,
                   DifferenceAmount, BankReferenceNumber, MatchStatus, Reason, CreatedBy, CreatedOnUtc
            FROM dbo.OtaSettlementBankMatches
            WHERE BatchId = @BatchId
            ORDER BY CreatedOnUtc DESC;
            """,
            new { BatchId = batchId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<bool> IsBankReferenceUsedAsync(Guid hotelId, string bankReferenceNumber, Guid? exceptBatchId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT CASE WHEN EXISTS
            (
                SELECT 1
                FROM dbo.OtaSettlementBankMatches
                WHERE HotelId = @HotelId
                  AND BankReferenceNumber = @BankReferenceNumber
                  AND (@ExceptBatchId IS NULL OR BatchId <> @ExceptBatchId)
            ) THEN 1 ELSE 0 END;
            """,
            new { HotelId = hotelId, BankReferenceNumber = bankReferenceNumber, ExceptBatchId = exceptBatchId },
            cancellationToken: cancellationToken)) == 1;
    }

    public async Task<OtaSettlementAccountingPostingRecord?> GetLatestPostingAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<OtaSettlementAccountingPostingRecord>(new CommandDefinition(
            """
            SELECT TOP (1) AccountingPostingId, BatchId, HotelId, AccountingPostingQueueId, JournalEntryId,
                   PostingDate, PostingStatus, ErrorMessage, CreatedBy, CreatedOnUtc
            FROM dbo.OtaSettlementAccountingPostings
            WHERE BatchId = @BatchId
            ORDER BY CreatedOnUtc DESC;
            """,
            new { BatchId = batchId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaSettlementAccountingPostingRecord> CreateAccountingPostingAsync(OtaSettlementAccountingPostingRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.AccountingPostingId = record.AccountingPostingId == Guid.Empty ? Guid.NewGuid() : record.AccountingPostingId;
        record.CreatedBy = actorId;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaSettlementAccountingPostings
                (AccountingPostingId, BatchId, HotelId, AccountingPostingQueueId, JournalEntryId,
                 PostingDate, PostingStatus, ErrorMessage, CreatedBy)
            VALUES
                (@AccountingPostingId, @BatchId, @HotelId, @AccountingPostingQueueId, @JournalEntryId,
                 @PostingDate, @PostingStatus, @ErrorMessage, @CreatedBy);
            """,
            record,
            cancellationToken: cancellationToken));
        return record;
    }

    public async Task<OtaSettlementAccountingPostingRecord?> UpdateAccountingPostingStatusAsync(Guid accountingPostingId, string postingStatus, Guid? postingQueueId, Guid? journalEntryId, string? errorMessage, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaSettlementAccountingPostings
            SET PostingStatus = @PostingStatus,
                AccountingPostingQueueId = COALESCE(@PostingQueueId, AccountingPostingQueueId),
                JournalEntryId = COALESCE(@JournalEntryId, JournalEntryId),
                ErrorMessage = @ErrorMessage
            WHERE AccountingPostingId = @AccountingPostingId;

            UPDATE b
            SET PostingStatus = @PostingStatus,
                AccountingPostingQueueId = COALESCE(@PostingQueueId, b.AccountingPostingQueueId),
                JournalEntryId = COALESCE(@JournalEntryId, b.JournalEntryId),
                UpdatedOnUtc = SYSUTCDATETIME()
            FROM dbo.OtaSettlementBatches b
            JOIN dbo.OtaSettlementAccountingPostings p ON p.BatchId = b.BatchId
            WHERE p.AccountingPostingId = @AccountingPostingId;
            """,
            new { AccountingPostingId = accountingPostingId, PostingStatus = postingStatus, PostingQueueId = postingQueueId, JournalEntryId = journalEntryId, ErrorMessage = errorMessage },
            cancellationToken: cancellationToken));

        return await connection.QuerySingleOrDefaultAsync<OtaSettlementAccountingPostingRecord>(new CommandDefinition(
            """
            SELECT AccountingPostingId, BatchId, HotelId, AccountingPostingQueueId, JournalEntryId,
                   PostingDate, PostingStatus, ErrorMessage, CreatedBy, CreatedOnUtc
            FROM dbo.OtaSettlementAccountingPostings
            WHERE AccountingPostingId = @AccountingPostingId;
            """,
            new { AccountingPostingId = accountingPostingId },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<OtaSettlementAccountingPostingRecord>> ListAccountingPostingsAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<OtaSettlementAccountingPostingRecord>(new CommandDefinition(
            """
            SELECT AccountingPostingId, BatchId, HotelId, AccountingPostingQueueId, JournalEntryId,
                   PostingDate, PostingStatus, ErrorMessage, CreatedBy, CreatedOnUtc
            FROM dbo.OtaSettlementAccountingPostings
            WHERE BatchId = @BatchId
            ORDER BY CreatedOnUtc DESC;
            """,
            new { BatchId = batchId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task AddStatusHistoryAsync(OtaSettlementStatusHistoryRecord record, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        record.StatusHistoryId = record.StatusHistoryId == Guid.Empty ? Guid.NewGuid() : record.StatusHistoryId;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaSettlementStatusHistories
                (StatusHistoryId, BatchId, LineId, DisputeId, EntityType, FromStatus, ToStatus, Action, Note, CreatedBy)
            VALUES
                (@StatusHistoryId, @BatchId, @LineId, @DisputeId, @EntityType, @FromStatus, @ToStatus, @Action, @Note, @CreatedBy);
            """,
            record,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<OtaSettlementStatusHistoryRecord>> ListStatusHistoryAsync(Guid? batchId, Guid? lineId, Guid? disputeId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<OtaSettlementStatusHistoryRecord>(new CommandDefinition(
            """
            SELECT StatusHistoryId, BatchId, LineId, DisputeId, EntityType, FromStatus, ToStatus, Action, Note, CreatedBy, CreatedOnUtc
            FROM dbo.OtaSettlementStatusHistories
            WHERE (@BatchId IS NULL OR BatchId = @BatchId)
              AND (@LineId IS NULL OR LineId = @LineId)
              AND (@DisputeId IS NULL OR DisputeId = @DisputeId)
            ORDER BY CreatedOnUtc DESC;
            """,
            new { BatchId = batchId, LineId = lineId, DisputeId = disputeId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    private static string BatchSelect() =>
        """
                SELECT b.BatchId, b.HotelId, b.OtaConnectionId, b.OtaChannelId, ch.ChannelCode, ch.ChannelName,
                       b.BatchNumber, b.ExternalSettlementId, b.SettlementPeriodFrom, b.SettlementPeriodTo,
                       b.SettlementDate, b.CurrencyCode, b.GrossAmount, b.CommissionAmount, b.TaxAmount,
                       b.TdsAmount, b.NetAmount, b.BankMatchedAmount, b.DifferenceAmount, b.LineCount,
                       b.MatchedLineCount, b.UnmatchedLineCount, b.DisputedLineCount, b.BatchStatus,
                       b.PostingStatus, b.AccountingPostingQueueId, b.JournalEntryId,
                       CONVERT(varchar(18), b.RowVersion, 1) AS RowVersion, b.CreatedOnUtc, b.UpdatedOnUtc
        """;

    private static string LineSelect() =>
        """
                SELECT l.LineId, l.BatchId, l.HotelId, l.OtaConnectionId, l.LineNumber, l.ExternalReservationId,
                       l.ExternalBookingNumber, l.BookingNumber, l.BookingId, l.GuestName, l.CheckInDate,
                       l.CheckOutDate, l.PaymentCollectType, l.GrossAmount, l.CommissionAmount, l.TaxAmount,
                       l.TdsAmount, l.NetAmount, l.PmsExpectedAmount, l.DifferenceAmount, l.MatchStatus,
                       l.SuggestedAction, l.MatchConfidence, l.MatchMethod, l.RawSourceJson,
                       CONVERT(varchar(18), l.RowVersion, 1) AS RowVersion, l.CreatedOnUtc
        """;

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
