using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IOtaSettlementRepository
{
    Task<OtaSettlementDashboardRecord> GetDashboardAsync(OtaSettlementDashboardQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaSettlementChannelSummaryRecord>> ListChannelSummariesAsync(OtaSettlementDashboardQuery query, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaSettlementBatchRecord>> ListBatchesAsync(OtaSettlementBatchQuery query, CancellationToken cancellationToken = default);
    Task<OtaSettlementBatchRecord?> GetBatchAsync(Guid batchId, CancellationToken cancellationToken = default);
    Task<OtaSettlementBatchRecord?> GetBatchByNaturalKeyAsync(Guid hotelId, Guid otaConnectionId, string batchNumber, CancellationToken cancellationToken = default);
    Task<OtaSettlementBatchRecord> CreateBatchAsync(OtaSettlementBatchRecord record, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaSettlementBatchRecord?> UpdateBatchAsync(OtaSettlementBatchRecord record, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaSettlementBatchRecord?> UpdateBatchStatusAsync(Guid batchId, string batchStatus, string? postingStatus, Guid actorId, CancellationToken cancellationToken = default, string? expectedRowVersion = null);
    Task RecalculateBatchTotalsAsync(Guid batchId, CancellationToken cancellationToken = default);

    Task<OtaSettlementImportFileRecord> AddImportFileAsync(OtaSettlementImportFileRecord record, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaSettlementImportFileRecord>> ListImportFilesAsync(Guid batchId, CancellationToken cancellationToken = default);
    Task<bool> IsImportFileHashUsedAsync(Guid hotelId, string fileHash, Guid? exceptBatchId = null, CancellationToken cancellationToken = default);
    Task<bool> IsExternalSettlementIdUsedAsync(Guid hotelId, Guid otaConnectionId, string externalSettlementId, Guid? exceptBatchId = null, CancellationToken cancellationToken = default);
    Task AddLineAsync(OtaSettlementLineRecord record, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaSettlementLineRecord>> ListLinesAsync(OtaSettlementLineQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaSettlementLineRecord>> ListBatchLinesAsync(Guid batchId, CancellationToken cancellationToken = default);
    Task<OtaSettlementLineRecord?> GetLineAsync(Guid lineId, CancellationToken cancellationToken = default);
    Task<OtaSettlementLineRecord?> UpdateLineMatchAsync(UpdateOtaSettlementLineMatchCommand command, CancellationToken cancellationToken = default);
    Task<OtaSettlementBookingMatchRecord?> FindBookingMatchAsync(Guid hotelId, Guid otaConnectionId, string? externalReservationId, string? externalBookingNumber, CancellationToken cancellationToken = default);
    Task<OtaSettlementBookingMatchRecord?> GetBookingMatchByBookingIdAsync(Guid hotelId, Guid otaConnectionId, Guid bookingId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OtaSettlementDeductionRecord>> ListDeductionsAsync(Guid lineId, CancellationToken cancellationToken = default);
    Task AddDeductionAsync(OtaSettlementDeductionRecord record, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaSettlementDisputeRecord>> ListDisputesAsync(OtaSettlementDisputeQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaSettlementDisputeRecord>> ListLineDisputesAsync(Guid lineId, CancellationToken cancellationToken = default);
    Task<OtaSettlementDisputeRecord> CreateDisputeAsync(OtaSettlementDisputeRecord record, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaSettlementDisputeRecord?> UpdateDisputeAsync(UpdateOtaSettlementDisputeCommand command, CancellationToken cancellationToken = default);

    Task<OtaSettlementBankMatchRecord> CreateBankMatchAsync(OtaSettlementBankMatchRecord record, Guid actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaSettlementBankMatchRecord>> ListBankMatchesAsync(Guid batchId, CancellationToken cancellationToken = default);
    Task<bool> IsBankReferenceUsedAsync(Guid hotelId, string bankReferenceNumber, Guid? exceptBatchId, CancellationToken cancellationToken = default);
    Task<OtaSettlementAccountingPostingRecord?> GetLatestPostingAsync(Guid batchId, CancellationToken cancellationToken = default);
    Task<OtaSettlementAccountingPostingRecord> CreateAccountingPostingAsync(OtaSettlementAccountingPostingRecord record, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaSettlementAccountingPostingRecord?> UpdateAccountingPostingStatusAsync(Guid accountingPostingId, string postingStatus, Guid? postingQueueId, Guid? journalEntryId, string? errorMessage, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaSettlementAccountingPostingRecord>> ListAccountingPostingsAsync(Guid batchId, CancellationToken cancellationToken = default);

    Task AddStatusHistoryAsync(OtaSettlementStatusHistoryRecord record, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaSettlementStatusHistoryRecord>> ListStatusHistoryAsync(Guid? batchId, Guid? lineId, Guid? disputeId, CancellationToken cancellationToken = default);
}

public sealed class OtaSettlementDashboardQuery
{
    public Guid? HotelId { get; set; }
    public int? OtaChannelId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public sealed class OtaSettlementBatchQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public int? OtaChannelId { get; set; }
    public string? BatchStatus { get; set; }
    public string? BatchNumber { get; set; }
    public string? Search { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public sealed class OtaSettlementLineQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? BatchId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public int? OtaChannelId { get; set; }
    public string? MatchStatus { get; set; }
    public string? PaymentCollectType { get; set; }
    public string? Search { get; set; }
    public bool? HasDifference { get; set; }
    public bool UnresolvedOnly { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public sealed class OtaSettlementDisputeQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? BatchId { get; set; }
    public Guid? LineId { get; set; }
    public string? DisputeStatus { get; set; }
    public string? Search { get; set; }
}

public class OtaSettlementBatchRecord
{
    public Guid BatchId { get; set; }
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public string? ChannelCode { get; set; }
    public string? ChannelName { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public string? ExternalSettlementId { get; set; }
    public DateOnly SettlementPeriodFrom { get; set; }
    public DateOnly SettlementPeriodTo { get; set; }
    public DateOnly? SettlementDate { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public decimal GrossAmount { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TdsAmount { get; set; }
    public decimal NetAmount { get; set; }
    public decimal BankMatchedAmount { get; set; }
    public decimal DifferenceAmount { get; set; }
    public int LineCount { get; set; }
    public int MatchedLineCount { get; set; }
    public int UnmatchedLineCount { get; set; }
    public int DisputedLineCount { get; set; }
    public string BatchStatus { get; set; } = "Draft";
    public string PostingStatus { get; set; } = "NotReady";
    public Guid? AccountingPostingQueueId { get; set; }
    public Guid? JournalEntryId { get; set; }
    public string? RowVersion { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? UpdatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class OtaSettlementImportFileRecord
{
    public Guid ImportFileId { get; set; }
    public Guid BatchId { get; set; }
    public Guid HotelId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "text/csv";
    public long FileSizeBytes { get; set; }
    public string FileHash { get; set; } = string.Empty;
    public string ImportStatus { get; set; } = "Received";
    public int ParsedLineCount { get; set; }
    public int FailedLineCount { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public class OtaSettlementLineRecord
{
    public Guid LineId { get; set; }
    public Guid BatchId { get; set; }
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int LineNumber { get; set; }
    public string? ExternalReservationId { get; set; }
    public string? ExternalBookingNumber { get; set; }
    public string? BookingNumber { get; set; }
    public Guid? BookingId { get; set; }
    public string? GuestName { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckOutDate { get; set; }
    public string? PaymentCollectType { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TdsAmount { get; set; }
    public decimal NetAmount { get; set; }
    public decimal PmsExpectedAmount { get; set; }
    public decimal DifferenceAmount { get; set; }
    public string MatchStatus { get; set; } = "Imported";
    public string? SuggestedAction { get; set; }
    public string? MatchConfidence { get; set; }
    public string? MatchMethod { get; set; }
    public string? RawSourceJson { get; set; }
    public string? RowVersion { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class UpdateOtaSettlementLineMatchCommand
{
    public Guid LineId { get; set; }
    public Guid? BookingId { get; set; }
    public string? BookingNumber { get; set; }
    public decimal? PmsExpectedAmount { get; set; }
    public string MatchStatus { get; set; } = "Matched";
    public string? SuggestedAction { get; set; }
    public string? MatchConfidence { get; set; }
    public string? MatchMethod { get; set; }
    public Guid ActorId { get; set; }
    public string? ExpectedRowVersion { get; set; }
}

public sealed class OtaSettlementBookingMatchRecord
{
    public Guid BookingId { get; set; }
    public string? BookingNumber { get; set; }
    public decimal ExpectedAmount { get; set; }
    public string MatchMethod { get; set; } = string.Empty;
}

public sealed class OtaSettlementDeductionRecord
{
    public Guid DeductionId { get; set; }
    public Guid LineId { get; set; }
    public Guid BatchId { get; set; }
    public string DeductionType { get; set; } = string.Empty;
    public string DeductionLabel { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? TaxTreatment { get; set; }
    public string? AccountMappingKey { get; set; }
}

public sealed class OtaSettlementDisputeRecord
{
    public Guid DisputeId { get; set; }
    public Guid LineId { get; set; }
    public Guid BatchId { get; set; }
    public Guid HotelId { get; set; }
    public string DisputeType { get; set; } = "AmountMismatch";
    public decimal DisputeAmount { get; set; }
    public string DisputeStatus { get; set; } = "Open";
    public string Reason { get; set; } = string.Empty;
    public string? OtaTicketReference { get; set; }
    public string? ResolutionNote { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ResolvedBy { get; set; }
    public DateTime? ResolvedOnUtc { get; set; }
    public string? RowVersion { get; set; }
    public int TotalCount { get; set; }
}

public sealed class UpdateOtaSettlementDisputeCommand
{
    public Guid DisputeId { get; set; }
    public string DisputeStatus { get; set; } = "InProgress";
    public string? ResolutionNote { get; set; }
    public string? OtaTicketReference { get; set; }
    public Guid ActorId { get; set; }
    public string? ExpectedRowVersion { get; set; }
}

public sealed class OtaSettlementBankMatchRecord
{
    public Guid BankMatchId { get; set; }
    public Guid BatchId { get; set; }
    public Guid HotelId { get; set; }
    public Guid? CashBankLedgerEntryId { get; set; }
    public DateOnly BankDate { get; set; }
    public decimal BankAmount { get; set; }
    public decimal DifferenceAmount { get; set; }
    public string BankReferenceNumber { get; set; } = string.Empty;
    public string MatchStatus { get; set; } = "Matched";
    public string? Reason { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class OtaSettlementAccountingPostingRecord
{
    public Guid AccountingPostingId { get; set; }
    public Guid BatchId { get; set; }
    public Guid HotelId { get; set; }
    public Guid? AccountingPostingQueueId { get; set; }
    public Guid? JournalEntryId { get; set; }
    public DateOnly PostingDate { get; set; }
    public string PostingStatus { get; set; } = "Queued";
    public string? ErrorMessage { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class OtaSettlementStatusHistoryRecord
{
    public Guid StatusHistoryId { get; set; }
    public Guid? BatchId { get; set; }
    public Guid? LineId { get; set; }
    public Guid? DisputeId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? Note { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class OtaSettlementDashboardRecord
{
    public decimal ExpectedAmount { get; set; }
    public decimal SettledAmount { get; set; }
    public decimal OpenAmount { get; set; }
    public decimal DisputedAmount { get; set; }
    public int OpenBatchCount { get; set; }
    public int UnmatchedLineCount { get; set; }
    public int PostingPendingCount { get; set; }
}

public sealed class OtaSettlementChannelSummaryRecord
{
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string ChannelName { get; set; } = string.Empty;
    public decimal ExpectedAmount { get; set; }
    public decimal SettledAmount { get; set; }
    public decimal DisputedAmount { get; set; }
    public int BatchCount { get; set; }
    public int UnmatchedLineCount { get; set; }
}
