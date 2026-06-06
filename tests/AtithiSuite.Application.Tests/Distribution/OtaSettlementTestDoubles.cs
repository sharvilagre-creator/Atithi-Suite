using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Application.Tests.Finance;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AtithiSuite.Application.Tests.Distribution;

internal sealed class InMemoryOtaSettlementRepository : IOtaSettlementRepository
{
    private long _rowVersionCounter = 1;

    public List<OtaSettlementBatchRecord> Batches { get; } = [];
    public List<OtaSettlementImportFileRecord> ImportFiles { get; } = [];
    public List<OtaSettlementLineRecord> Lines { get; } = [];
    public List<OtaSettlementDeductionRecord> Deductions { get; } = [];
    public List<OtaSettlementDisputeRecord> Disputes { get; } = [];
    public List<OtaSettlementBankMatchRecord> BankMatches { get; } = [];
    public List<OtaSettlementAccountingPostingRecord> Postings { get; } = [];
    public List<OtaSettlementStatusHistoryRecord> StatusHistory { get; } = [];
    public List<OtaSettlementBookingMatchCandidate> BookingMatches { get; } = [];

    public Task<OtaSettlementDashboardRecord> GetDashboardAsync(OtaSettlementDashboardQuery query, CancellationToken cancellationToken = default)
    {
        var rows = FilterBatches(query);
        return Task.FromResult(new OtaSettlementDashboardRecord
        {
            ExpectedAmount = rows.Sum(row => row.NetAmount),
            SettledAmount = rows.Sum(row => row.BatchStatus is "Posted" or "Closed" ? row.NetAmount : row.BankMatchedAmount),
            OpenAmount = rows.Where(row => row.BatchStatus is not ("Posted" or "Closed" or "Cancelled")).Sum(row => row.NetAmount - row.BankMatchedAmount),
            DisputedAmount = rows.Where(row => row.BatchStatus == "Disputed").Sum(row => Math.Abs(row.DifferenceAmount)),
            OpenBatchCount = rows.Count(row => row.BatchStatus is not ("Closed" or "Cancelled")),
            UnmatchedLineCount = rows.Sum(row => row.UnmatchedLineCount),
            PostingPendingCount = rows.Count(row => row.PostingStatus is "NotReady" or "Ready" or "Queued" or "Failed" && row.BatchStatus is not ("Closed" or "Cancelled"))
        });
    }

    public Task<IReadOnlyList<OtaSettlementChannelSummaryRecord>> ListChannelSummariesAsync(OtaSettlementDashboardQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaSettlementChannelSummaryRecord>>(FilterBatches(query)
            .GroupBy(row => row.OtaChannelId)
            .Select(group => new OtaSettlementChannelSummaryRecord
            {
                OtaChannelId = group.Key,
                ChannelCode = group.First().ChannelCode ?? "BOOKING_COM",
                ChannelName = group.First().ChannelName ?? "Booking.com",
                ExpectedAmount = group.Sum(row => row.NetAmount),
                SettledAmount = group.Sum(row => row.BatchStatus is "Posted" or "Closed" ? row.NetAmount : row.BankMatchedAmount),
                DisputedAmount = group.Where(row => row.BatchStatus == "Disputed").Sum(row => Math.Abs(row.DifferenceAmount)),
                BatchCount = group.Count(),
                UnmatchedLineCount = group.Sum(row => row.UnmatchedLineCount)
            })
            .ToList());

    public Task<PagedResult<OtaSettlementBatchRecord>> ListBatchesAsync(OtaSettlementBatchQuery query, CancellationToken cancellationToken = default)
    {
        var rows = Batches
            .Where(row => query.HotelId is null || row.HotelId == query.HotelId)
            .Where(row => query.OtaConnectionId is null || row.OtaConnectionId == query.OtaConnectionId)
            .Where(row => query.OtaChannelId is null || row.OtaChannelId == query.OtaChannelId)
            .Where(row => string.IsNullOrWhiteSpace(query.BatchStatus) || row.BatchStatus.Equals(query.BatchStatus, StringComparison.OrdinalIgnoreCase))
            .Where(row => string.IsNullOrWhiteSpace(query.Search) || row.BatchNumber.Contains(query.Search, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(row => row.CreatedOnUtc)
            .ToList();
        return Task.FromResult(Page(rows, query.PageNumber, query.PageSize));
    }

    public Task<OtaSettlementBatchRecord?> GetBatchAsync(Guid batchId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Batches.FirstOrDefault(row => row.BatchId == batchId));

    public Task<OtaSettlementBatchRecord?> GetBatchByNaturalKeyAsync(Guid hotelId, Guid otaConnectionId, string batchNumber, CancellationToken cancellationToken = default) =>
        Task.FromResult(Batches.FirstOrDefault(row => row.HotelId == hotelId && row.OtaConnectionId == otaConnectionId && row.BatchNumber.Equals(batchNumber, StringComparison.OrdinalIgnoreCase)));

    public Task<OtaSettlementBatchRecord> CreateBatchAsync(OtaSettlementBatchRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        record.BatchId = EnsureId(record.BatchId);
        record.CreatedOnUtc = DateTime.UtcNow;
        record.RowVersion = NextRowVersion();
        record.ChannelCode ??= "BOOKING_COM";
        record.ChannelName ??= "Booking.com";
        Batches.Add(record);
        return Task.FromResult(record);
    }

    public Task<OtaSettlementBatchRecord?> UpdateBatchAsync(OtaSettlementBatchRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        var existing = Batches.FirstOrDefault(row => row.BatchId == record.BatchId);
        if (existing is null) return Task.FromResult<OtaSettlementBatchRecord?>(null);
        if (!RowVersionMatches(existing.RowVersion, record.RowVersion)) return Task.FromResult<OtaSettlementBatchRecord?>(null);
        var index = Batches.IndexOf(existing);
        record.CreatedOnUtc = existing.CreatedOnUtc;
        record.RowVersion = NextRowVersion();
        record.UpdatedOnUtc = DateTime.UtcNow;
        Batches[index] = record;
        return Task.FromResult<OtaSettlementBatchRecord?>(record);
    }

    public Task<OtaSettlementBatchRecord?> UpdateBatchStatusAsync(Guid batchId, string batchStatus, string? postingStatus, Guid actorId, CancellationToken cancellationToken = default, string? expectedRowVersion = null)
    {
        var batch = Batches.FirstOrDefault(row => row.BatchId == batchId);
        if (batch is not null)
        {
            if (!RowVersionMatches(batch.RowVersion, expectedRowVersion))
            {
                return Task.FromResult<OtaSettlementBatchRecord?>(null);
            }

            batch.BatchStatus = batchStatus;
            if (!string.IsNullOrWhiteSpace(postingStatus)) batch.PostingStatus = postingStatus;
            batch.RowVersion = NextRowVersion();
            batch.UpdatedOnUtc = DateTime.UtcNow;
        }

        return Task.FromResult(batch);
    }

    public Task RecalculateBatchTotalsAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        var batch = Batches.FirstOrDefault(row => row.BatchId == batchId);
        if (batch is null) return Task.CompletedTask;
        var lines = Lines.Where(row => row.BatchId == batchId).ToList();
        batch.DifferenceAmount = batch.NetAmount - lines.Sum(row => row.NetAmount);
        batch.LineCount = lines.Count;
        batch.MatchedLineCount = lines.Count(row => row.MatchStatus is "Matched" or "DifferenceAccepted");
        batch.UnmatchedLineCount = lines.Count(row => row.MatchStatus is "Imported" or "Unmatched" or "Mismatched" or "Duplicate");
        batch.DisputedLineCount = lines.Count(row => row.MatchStatus == "Disputed");
        return Task.CompletedTask;
    }

    public Task<OtaSettlementImportFileRecord> AddImportFileAsync(OtaSettlementImportFileRecord record, CancellationToken cancellationToken = default)
    {
        record.ImportFileId = EnsureId(record.ImportFileId);
        record.CreatedOnUtc = DateTime.UtcNow;
        ImportFiles.Add(record);
        return Task.FromResult(record);
    }

    public Task<IReadOnlyList<OtaSettlementImportFileRecord>> ListImportFilesAsync(Guid batchId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaSettlementImportFileRecord>>(ImportFiles.Where(row => row.BatchId == batchId).ToList());

    public Task<bool> IsImportFileHashUsedAsync(Guid hotelId, string fileHash, Guid? exceptBatchId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(ImportFiles.Any(row => row.HotelId == hotelId && row.FileHash.Equals(fileHash, StringComparison.OrdinalIgnoreCase) && (exceptBatchId is null || row.BatchId != exceptBatchId)));

    public Task<bool> IsExternalSettlementIdUsedAsync(Guid hotelId, Guid otaConnectionId, string externalSettlementId, Guid? exceptBatchId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(Batches.Any(row =>
            row.HotelId == hotelId &&
            row.OtaConnectionId == otaConnectionId &&
            row.ExternalSettlementId is not null &&
            row.ExternalSettlementId.Equals(externalSettlementId, StringComparison.OrdinalIgnoreCase) &&
            (exceptBatchId is null || row.BatchId != exceptBatchId)));

    public Task AddLineAsync(OtaSettlementLineRecord record, CancellationToken cancellationToken = default)
    {
        record.LineId = EnsureId(record.LineId);
        record.CreatedOnUtc = DateTime.UtcNow;
        record.RowVersion = NextRowVersion();
        Lines.Add(record);
        return Task.CompletedTask;
    }

    public Task<PagedResult<OtaSettlementLineRecord>> ListLinesAsync(OtaSettlementLineQuery query, CancellationToken cancellationToken = default)
    {
        var rows = Lines
            .Where(row => query.HotelId is null || row.HotelId == query.HotelId)
            .Where(row => query.BatchId is null || row.BatchId == query.BatchId)
            .Where(row => query.OtaConnectionId is null || row.OtaConnectionId == query.OtaConnectionId)
            .Where(row => query.OtaChannelId is null || Batches.Any(batch => batch.BatchId == row.BatchId && batch.OtaChannelId == query.OtaChannelId))
            .Where(row => string.IsNullOrWhiteSpace(query.MatchStatus) || row.MatchStatus.Equals(query.MatchStatus, StringComparison.OrdinalIgnoreCase))
            .Where(row => !query.UnresolvedOnly || row.MatchStatus is "Imported" or "Unmatched" or "Mismatched" or "Duplicate")
            .Where(row => string.IsNullOrWhiteSpace(query.PaymentCollectType) || string.Equals(row.PaymentCollectType, query.PaymentCollectType, StringComparison.OrdinalIgnoreCase))
            .Where(row => query.HasDifference is null || (row.DifferenceAmount != 0) == query.HasDifference)
            .Where(row => string.IsNullOrWhiteSpace(query.Search) ||
                (row.ExternalReservationId?.Contains(query.Search, StringComparison.OrdinalIgnoreCase) == true) ||
                (row.ExternalBookingNumber?.Contains(query.Search, StringComparison.OrdinalIgnoreCase) == true) ||
                (row.BookingNumber?.Contains(query.Search, StringComparison.OrdinalIgnoreCase) == true) ||
                (row.GuestName?.Contains(query.Search, StringComparison.OrdinalIgnoreCase) == true))
            .ToList();
        return Task.FromResult(Page(rows, query.PageNumber, query.PageSize));
    }

    public Task<IReadOnlyList<OtaSettlementLineRecord>> ListBatchLinesAsync(Guid batchId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaSettlementLineRecord>>(Lines.Where(row => row.BatchId == batchId).OrderBy(row => row.LineNumber).ToList());

    public Task<OtaSettlementLineRecord?> GetLineAsync(Guid lineId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Lines.FirstOrDefault(row => row.LineId == lineId));

    public Task<OtaSettlementLineRecord?> UpdateLineMatchAsync(UpdateOtaSettlementLineMatchCommand command, CancellationToken cancellationToken = default)
    {
        var line = Lines.FirstOrDefault(row => row.LineId == command.LineId);
        if (line is null) return Task.FromResult<OtaSettlementLineRecord?>(null);
        if (!RowVersionMatches(line.RowVersion, command.ExpectedRowVersion)) return Task.FromResult<OtaSettlementLineRecord?>(null);
        line.BookingId = command.BookingId;
        line.BookingNumber = command.BookingNumber;
        if (command.PmsExpectedAmount.HasValue) line.PmsExpectedAmount = command.PmsExpectedAmount.Value;
        line.DifferenceAmount = line.NetAmount - line.PmsExpectedAmount;
        line.MatchStatus = command.MatchStatus;
        line.SuggestedAction = command.SuggestedAction;
        line.MatchConfidence = command.MatchConfidence;
        line.MatchMethod = command.MatchMethod;
        line.RowVersion = NextRowVersion();
        return Task.FromResult<OtaSettlementLineRecord?>(line);
    }

    public Task<OtaSettlementBookingMatchRecord?> FindBookingMatchAsync(Guid hotelId, Guid otaConnectionId, string? externalReservationId, string? externalBookingNumber, CancellationToken cancellationToken = default) =>
        Task.FromResult(BookingMatches.FirstOrDefault(row =>
            row.HotelId == hotelId &&
            row.OtaConnectionId == otaConnectionId &&
            (!string.IsNullOrWhiteSpace(externalReservationId) && row.ExternalReservationId == externalReservationId ||
             !string.IsNullOrWhiteSpace(externalBookingNumber) && row.ExternalBookingNumber == externalBookingNumber))?.Match);

    public Task<OtaSettlementBookingMatchRecord?> GetBookingMatchByBookingIdAsync(Guid hotelId, Guid otaConnectionId, Guid bookingId, CancellationToken cancellationToken = default) =>
        Task.FromResult(BookingMatches.FirstOrDefault(row =>
            row.HotelId == hotelId &&
            row.OtaConnectionId == otaConnectionId &&
            row.Match.BookingId == bookingId)?.Match);

    public Task<IReadOnlyList<OtaSettlementDeductionRecord>> ListDeductionsAsync(Guid lineId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaSettlementDeductionRecord>>(Deductions.Where(row => row.LineId == lineId).ToList());

    public Task AddDeductionAsync(OtaSettlementDeductionRecord record, CancellationToken cancellationToken = default)
    {
        record.DeductionId = EnsureId(record.DeductionId);
        Deductions.Add(record);
        return Task.CompletedTask;
    }

    public Task<PagedResult<OtaSettlementDisputeRecord>> ListDisputesAsync(OtaSettlementDisputeQuery query, CancellationToken cancellationToken = default)
    {
        var rows = Disputes
            .Where(row => query.HotelId is null || row.HotelId == query.HotelId)
            .Where(row => query.BatchId is null || row.BatchId == query.BatchId)
            .Where(row => query.LineId is null || row.LineId == query.LineId)
            .Where(row => string.IsNullOrWhiteSpace(query.DisputeStatus) || row.DisputeStatus.Equals(query.DisputeStatus, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return Task.FromResult(Page(rows, query.PageNumber, query.PageSize));
    }

    public Task<IReadOnlyList<OtaSettlementDisputeRecord>> ListLineDisputesAsync(Guid lineId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaSettlementDisputeRecord>>(Disputes.Where(row => row.LineId == lineId).ToList());

    public Task<OtaSettlementDisputeRecord> CreateDisputeAsync(OtaSettlementDisputeRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        record.DisputeId = EnsureId(record.DisputeId);
        record.CreatedBy = actorId;
        record.CreatedOnUtc = DateTime.UtcNow;
        record.RowVersion = NextRowVersion();
        Disputes.Add(record);
        var line = Lines.FirstOrDefault(row => row.LineId == record.LineId);
        if (line is not null) line.MatchStatus = "Disputed";
        return Task.FromResult(record);
    }

    public Task<OtaSettlementDisputeRecord?> UpdateDisputeAsync(UpdateOtaSettlementDisputeCommand command, CancellationToken cancellationToken = default)
    {
        var dispute = Disputes.FirstOrDefault(row => row.DisputeId == command.DisputeId);
        if (dispute is not null)
        {
            if (!RowVersionMatches(dispute.RowVersion, command.ExpectedRowVersion))
            {
                return Task.FromResult<OtaSettlementDisputeRecord?>(null);
            }

            dispute.DisputeStatus = command.DisputeStatus;
            dispute.OtaTicketReference = command.OtaTicketReference;
            dispute.ResolutionNote = command.ResolutionNote;
            if (command.DisputeStatus is "Resolved" or "Rejected" or "Cancelled")
            {
                dispute.ResolvedBy = command.ActorId;
                dispute.ResolvedOnUtc = DateTime.UtcNow;
            }

            dispute.RowVersion = NextRowVersion();
        }

        return Task.FromResult(dispute);
    }

    public Task<OtaSettlementBankMatchRecord> CreateBankMatchAsync(OtaSettlementBankMatchRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        record.BankMatchId = EnsureId(record.BankMatchId);
        record.CreatedBy = actorId;
        record.CreatedOnUtc = DateTime.UtcNow;
        BankMatches.Add(record);
        var batch = Batches.First(row => row.BatchId == record.BatchId);
        batch.BankMatchedAmount = record.BankAmount;
        batch.DifferenceAmount = batch.NetAmount - record.BankAmount;
        return Task.FromResult(record);
    }

    public Task<IReadOnlyList<OtaSettlementBankMatchRecord>> ListBankMatchesAsync(Guid batchId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaSettlementBankMatchRecord>>(BankMatches.Where(row => row.BatchId == batchId).ToList());

    public Task<bool> IsBankReferenceUsedAsync(Guid hotelId, string bankReferenceNumber, Guid? exceptBatchId, CancellationToken cancellationToken = default) =>
        Task.FromResult(BankMatches.Any(row => row.HotelId == hotelId && row.BankReferenceNumber.Equals(bankReferenceNumber, StringComparison.OrdinalIgnoreCase) && (exceptBatchId is null || row.BatchId != exceptBatchId)));

    public Task<OtaSettlementAccountingPostingRecord?> GetLatestPostingAsync(Guid batchId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Postings.Where(row => row.BatchId == batchId).OrderByDescending(row => row.CreatedOnUtc).FirstOrDefault());

    public Task<OtaSettlementAccountingPostingRecord> CreateAccountingPostingAsync(OtaSettlementAccountingPostingRecord record, Guid actorId, CancellationToken cancellationToken = default)
    {
        record.AccountingPostingId = EnsureId(record.AccountingPostingId);
        record.CreatedBy = actorId;
        record.CreatedOnUtc = DateTime.UtcNow;
        Postings.Add(record);
        return Task.FromResult(record);
    }

    public Task<OtaSettlementAccountingPostingRecord?> UpdateAccountingPostingStatusAsync(Guid accountingPostingId, string postingStatus, Guid? postingQueueId, Guid? journalEntryId, string? errorMessage, CancellationToken cancellationToken = default)
    {
        var posting = Postings.FirstOrDefault(row => row.AccountingPostingId == accountingPostingId);
        if (posting is not null)
        {
            posting.PostingStatus = postingStatus;
            posting.AccountingPostingQueueId = postingQueueId ?? posting.AccountingPostingQueueId;
            posting.JournalEntryId = journalEntryId ?? posting.JournalEntryId;
            posting.ErrorMessage = errorMessage;
        }

        return Task.FromResult(posting);
    }

    public Task<IReadOnlyList<OtaSettlementAccountingPostingRecord>> ListAccountingPostingsAsync(Guid batchId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaSettlementAccountingPostingRecord>>(Postings.Where(row => row.BatchId == batchId).ToList());

    public Task AddStatusHistoryAsync(OtaSettlementStatusHistoryRecord record, CancellationToken cancellationToken = default)
    {
        record.StatusHistoryId = EnsureId(record.StatusHistoryId);
        record.CreatedOnUtc = DateTime.UtcNow;
        StatusHistory.Add(record);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<OtaSettlementStatusHistoryRecord>> ListStatusHistoryAsync(Guid? batchId, Guid? lineId, Guid? disputeId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaSettlementStatusHistoryRecord>>(StatusHistory
            .Where(row => batchId is null || row.BatchId == batchId)
            .Where(row => lineId is null || row.LineId == lineId)
            .Where(row => disputeId is null || row.DisputeId == disputeId)
            .ToList());

    private IReadOnlyList<OtaSettlementBatchRecord> FilterBatches(OtaSettlementDashboardQuery query) =>
        Batches
            .Where(row => query.HotelId is null || row.HotelId == query.HotelId)
            .Where(row => query.OtaChannelId is null || row.OtaChannelId == query.OtaChannelId)
            .Where(row => query.FromDate is null || row.SettlementPeriodTo >= query.FromDate)
            .Where(row => query.ToDate is null || row.SettlementPeriodFrom <= query.ToDate)
            .ToList();

    private static PagedResult<T> Page<T>(IReadOnlyList<T> rows, int pageNumber, int pageSize)
    {
        var page = pageNumber < 1 ? 1 : pageNumber;
        var size = pageSize is < 1 or > 200 ? 25 : pageSize;
        return new PagedResult<T>
        {
            Items = rows.Skip((page - 1) * size).Take(size).ToList(),
            TotalCount = rows.Count,
            PageNumber = page,
            PageSize = size
        };
    }

    private static Guid EnsureId(Guid id) => id == Guid.Empty ? Guid.NewGuid() : id;

    private string NextRowVersion() => $"0x{_rowVersionCounter++:X16}";

    private static bool RowVersionMatches(string? current, string? expected) =>
        string.IsNullOrWhiteSpace(expected) ||
        string.Equals(current, expected.Trim(), StringComparison.OrdinalIgnoreCase);
}

internal sealed class OtaSettlementBookingMatchCandidate
{
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public string? ExternalReservationId { get; set; }
    public string? ExternalBookingNumber { get; set; }
    public OtaSettlementBookingMatchRecord Match { get; set; } = new();
}

internal sealed class RecordingAccountingPostingService : IAccountingPostingService
{
    public List<SourcePostingRequest> SourceRequests { get; } = [];
    public bool FailQueueSource { get; set; }
    public Guid? JournalEntryId { get; set; }

    public Task<PostingQueueItemDto> QueueSourceAsync(SourcePostingRequest request, Guid actorId, bool processNow = true, CancellationToken cancellationToken = default)
    {
        if (FailQueueSource)
        {
            throw new InvalidOperationException("posting failed");
        }

        SourceRequests.Add(request);
        return Task.FromResult(new PostingQueueItemDto
        {
            AccountingPostingQueueId = Guid.NewGuid(),
            HotelId = request.HotelId,
            SourceId = request.SourceId,
            SourceType = request.SourceType,
            EventCode = request.EventCode,
            SourceDocumentNumber = request.SourceDocumentNumber,
            PostingDate = request.PostingDate,
            QueueStatus = JournalEntryId.HasValue ? "Posted" : "Pending",
            JournalEntryId = JournalEntryId,
            CreatedOnUtc = DateTime.UtcNow
        });
    }

    public Task<FinancePagedResult<PostingQueueItemDto>> ListQueueAsync(AccountingPostingQueueQuery query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<PostingQueueItemDto?> GetQueueItemAsync(Guid postingQueueId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<PostingLogDto>> ListLogsAsync(Guid? hotelId, Guid? postingQueueId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<PostingQueueItemDto> QueueInvoiceAsync(Guid hotelId, Guid invoiceId, Guid actorId, DateOnly? postingDate = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<PostingQueueItemDto> QueuePaymentAsync(Guid hotelId, Guid paymentId, Guid actorId, DateOnly? postingDate = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<PostingQueueItemDto> QueueRefundAsync(Guid hotelId, Guid refundId, Guid actorId, DateOnly? postingDate = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<PostingQueueItemDto> RetryAsync(Guid postingQueueId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<PostingQueueItemDto> ProcessQueueItemAsync(Guid postingQueueId, Guid actorId, string workerId = "manual", CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<int> ProcessPendingAsync(int batchSize, string workerId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}

internal sealed class RecordingLogger<T> : ILogger<T>
{
    public List<string> Messages { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Messages.Add(formatter(state, exception));
}

internal static class OtaSettlementServiceFactory
{
    public static OtaSettlementFinanceService Create(
        InMemoryOtaSettlementRepository settlements,
        FakeOtaRepository? ota = null,
        RecordingAccountingPostingService? posting = null,
        FinanceRepositoryStub? finance = null,
        ILogger<OtaSettlementFinanceService>? logger = null)
    {
        ota ??= new FakeOtaRepository();
        finance ??= new FinanceRepositoryStub();
        posting ??= new RecordingAccountingPostingService();
        return new OtaSettlementFinanceService(settlements, ota, posting, finance, logger ?? NullLogger<OtaSettlementFinanceService>.Instance);
    }
}
