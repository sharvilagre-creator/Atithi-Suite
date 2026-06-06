namespace AtithiSuite.Application.DTOs.Distribution;

public static class OtaSettlementStatuses
{
    public static readonly string[] Batch = ["Draft", "Imported", "Validated", "Matched", "Disputed", "ReadyForPosting", "Posted", "Closed", "Failed", "Cancelled"];
    public static readonly string[] Line = ["Imported", "Matched", "Mismatched", "Unmatched", "Duplicate", "DifferenceAccepted", "Disputed", "Ignored"];
    public static readonly string[] Dispute = ["Open", "Submitted", "InProgress", "Resolved", "Rejected", "Cancelled"];
    public static readonly string[] Posting = ["NotReady", "Ready", "Queued", "Posted", "Failed", "Skipped"];
    public static readonly string[] BankMatch = ["Suggested", "Matched", "ManualDifference", "Rejected"];
}

public sealed class OtaSettlementBatchQueryDto : OtaListQueryDto
{
    public Guid? BatchId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public string? BatchNumber { get; set; }
}

public sealed class OtaSettlementDashboardQueryDto : OtaListQueryDto
{
}

public sealed class OtaSettlementLineQueryDto : OtaListQueryDto
{
    public Guid? BatchId { get; set; }
    public Guid? LineId { get; set; }
    public string? MatchStatus { get; set; }
    public string? PaymentCollectType { get; set; }
    public bool? HasDifference { get; set; }
}

public sealed class OtaSettlementDisputeQueryDto : OtaListQueryDto
{
    public Guid? BatchId { get; set; }
    public Guid? LineId { get; set; }
    public string? DisputeStatus { get; set; }
}

public sealed class OtaSettlementReportQueryDto : OtaListQueryDto
{
    public Guid? BatchId { get; set; }
    public string? MatchStatus { get; set; }
    public bool? UnmatchedOnly { get; set; }
}

public class OtaSettlementBatchDto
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
}

public sealed class OtaSettlementBatchDetailDto : OtaSettlementBatchDto
{
    public IReadOnlyList<OtaSettlementImportFileDto> ImportFiles { get; set; } = Array.Empty<OtaSettlementImportFileDto>();
    public IReadOnlyList<OtaSettlementLineDto> Lines { get; set; } = Array.Empty<OtaSettlementLineDto>();
    public IReadOnlyList<OtaSettlementBankMatchDto> BankMatches { get; set; } = Array.Empty<OtaSettlementBankMatchDto>();
    public IReadOnlyList<OtaSettlementAccountingPostingDto> AccountingPostings { get; set; } = Array.Empty<OtaSettlementAccountingPostingDto>();
    public IReadOnlyList<OtaSettlementStatusHistoryDto> StatusHistory { get; set; } = Array.Empty<OtaSettlementStatusHistoryDto>();
}

public class OtaSettlementBatchRequest
{
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int? OtaChannelId { get; set; }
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
    public string? Note { get; set; }
    public string? RowVersion { get; set; }
}

public sealed class OtaSettlementImportRequest : OtaSettlementBatchRequest
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "text/csv";
    public long FileSizeBytes { get; set; }
    public string FileHash { get; set; } = string.Empty;
    public string FileContent { get; set; } = string.Empty;
    public bool HasHeaderRow { get; set; } = true;
}

public sealed class OtaSettlementImportResultDto
{
    public OtaSettlementBatchDetailDto? Batch { get; set; }
    public OtaSettlementImportFileDto? ImportFile { get; set; }
    public OtaSettlementValidationResultDto Validation { get; set; } = new();
}

public sealed class OtaSettlementImportFileDto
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

public class OtaSettlementLineDto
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
}

public sealed class OtaSettlementLineDetailDto : OtaSettlementLineDto
{
    public IReadOnlyList<OtaSettlementDeductionDto> Deductions { get; set; } = Array.Empty<OtaSettlementDeductionDto>();
    public IReadOnlyList<OtaSettlementDisputeDto> Disputes { get; set; } = Array.Empty<OtaSettlementDisputeDto>();
    public IReadOnlyList<OtaSettlementStatusHistoryDto> StatusHistory { get; set; } = Array.Empty<OtaSettlementStatusHistoryDto>();
}

public sealed class OtaSettlementDeductionDto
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

public sealed class OtaSettlementManualMatchRequest
{
    public Guid BookingId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public decimal? PmsExpectedAmount { get; set; }
    public string? RowVersion { get; set; }
}

public sealed class OtaSettlementUnmatchRequest
{
    public string Reason { get; set; } = string.Empty;
    public string? RowVersion { get; set; }
}

public sealed class OtaSettlementAcceptDifferenceRequest
{
    public string Reason { get; set; } = string.Empty;
    public decimal AcceptedDifferenceAmount { get; set; }
    public string? RowVersion { get; set; }
}

public sealed class OtaSettlementDisputeRequest
{
    public Guid LineId { get; set; }
    public string DisputeType { get; set; } = "AmountMismatch";
    public decimal DisputeAmount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? OtaTicketReference { get; set; }
    public string? RowVersion { get; set; }
}

public sealed class OtaSettlementDisputeUpdateRequest
{
    public string DisputeStatus { get; set; } = "InProgress";
    public string? ResolutionNote { get; set; }
    public string? OtaTicketReference { get; set; }
    public string? RowVersion { get; set; }
}

public sealed class OtaSettlementDisputeDto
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
}

public class OtaSettlementBankMatchRequest
{
    public Guid? CashBankLedgerEntryId { get; set; }
    public DateOnly BankDate { get; set; }
    public decimal BankAmount { get; set; }
    public string BankReferenceNumber { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? RowVersion { get; set; }
}

public sealed class OtaSettlementManualBankMatchRequest : OtaSettlementBankMatchRequest
{
    public decimal DifferenceAmount { get; set; }
}

public sealed class OtaSettlementBankMatchDto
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

public class OtaSettlementActionRequest
{
    public string? Reason { get; set; }
    public string? Note { get; set; }
    public string? RowVersion { get; set; }
}

public sealed class OtaSettlementPostAccountingRequest : OtaSettlementActionRequest
{
    public DateOnly PostingDate { get; set; }
    public bool ProcessNow { get; set; } = true;
}

public sealed class OtaSettlementAccountingPostingDto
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

public sealed class OtaSettlementStatusHistoryDto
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

public sealed class OtaSettlementValidationResultDto
{
    public bool IsValid { get; set; }
    public decimal HeaderNetAmount { get; set; }
    public decimal CalculatedNetAmount { get; set; }
    public decimal DifferenceAmount { get; set; }
    public int LineCount { get; set; }
    public int ErrorCount { get; set; }
    public IReadOnlyList<OtaSettlementValidationIssueDto> Issues { get; set; } = Array.Empty<OtaSettlementValidationIssueDto>();
}

public sealed class OtaSettlementValidationIssueDto
{
    public int? LineNumber { get; set; }
    public string Severity { get; set; } = "Error";
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public sealed class OtaSettlementAutoMatchResultDto
{
    public Guid BatchId { get; set; }
    public int ScannedCount { get; set; }
    public int MatchedCount { get; set; }
    public int MismatchedCount { get; set; }
    public int UnmatchedCount { get; set; }
    public IReadOnlyList<OtaSettlementLineDto> UpdatedLines { get; set; } = Array.Empty<OtaSettlementLineDto>();
}

public sealed class OtaSettlementDashboardDto
{
    public decimal ExpectedAmount { get; set; }
    public decimal SettledAmount { get; set; }
    public decimal OpenAmount { get; set; }
    public decimal DisputedAmount { get; set; }
    public int OpenBatchCount { get; set; }
    public int UnmatchedLineCount { get; set; }
    public int PostingPendingCount { get; set; }
    public IReadOnlyList<OtaSettlementChannelSummaryDto> ChannelSummaries { get; set; } = Array.Empty<OtaSettlementChannelSummaryDto>();
}

public sealed class OtaSettlementChannelSummaryDto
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

public sealed class OtaSettlementSummaryReportDto
{
    public OtaSettlementDashboardDto Totals { get; set; } = new();
    public IReadOnlyList<OtaSettlementBatchDto> Batches { get; set; } = Array.Empty<OtaSettlementBatchDto>();
}
