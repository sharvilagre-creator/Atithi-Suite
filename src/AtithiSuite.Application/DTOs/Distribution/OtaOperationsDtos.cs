namespace AtithiSuite.Application.DTOs.Distribution;

public sealed class OtaDashboardSummaryDto
{
    public int ActiveConnections { get; set; }
    public int PendingSyncCount { get; set; }
    public int FailedSyncCount { get; set; }
    public int NeedsReviewCount { get; set; }
    public int DuplicateEventCount { get; set; }
    public int OpenErrorCount { get; set; }
    public int ModificationNeedsReviewCount { get; set; }
    public int ModificationFailedCount { get; set; }
    public int ModificationAutoAppliedCount { get; set; }
    public DateTime? LatestSyncOnUtc { get; set; }
    public DateTime? LatestImportOnUtc { get; set; }
    public DateTime? LatestModificationOnUtc { get; set; }
}

public sealed class OtaErrorLogDto
{
    public Guid OtaErrorLogId { get; set; }
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public int? OtaChannelId { get; set; }
    public string? ChannelCode { get; set; }
    public string ErrorSource { get; set; } = "Unknown";
    public string Severity { get; set; } = "Error";
    public string? ErrorCode { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public string? ErrorCategory { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string? RelatedLink { get; set; }
    public string? RelatedActionLabel { get; set; }
    public string? SuggestedRetryAction { get; set; }
    public bool IsResolved { get; set; }
    public Guid? ResolvedBy { get; set; }
    public DateTime? ResolvedOnUtc { get; set; }
    public string? ResolutionNote { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class OtaReconciliationRunDto
{
    public Guid OtaReconciliationRunId { get; set; }
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public string RunType { get; set; } = "BookingReference";
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string RunStatus { get; set; } = "Queued";
    public DateTime? StartedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }
    public string? SummaryJson { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class OtaReconciliationRunRequest
{
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public string RunType { get; set; } = "BookingReference";
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public sealed class OtaModificationReportQueryDto : OtaListQueryDto
{
    public string? RiskLevel { get; set; }
    public string? ReviewStatus { get; set; }
    public Guid? AppliedBy { get; set; }
    public new string? ChannelCode { get; set; }
    public string? ExpediaIssueType { get; set; }
    public string? PaymentModel { get; set; }
    public string? CommissionStatus { get; set; }
    public string? CancellationOutcome { get; set; }
    public string? ModificationOutcome { get; set; }
    public string? NeedsReviewStatus { get; set; }
}

public sealed class OtaModificationReportRowDto
{
    public Guid OtaModificationReviewId { get; set; }
    public Guid OtaReservationImportId { get; set; }
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public string? OtaChannelName { get; set; }
    public Guid? BookingId { get; set; }
    public string? BookingNumber { get; set; }
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? ExternalReservationCode { get; set; }
    public string ModificationType { get; set; } = "Unknown";
    public string RiskLevel { get; set; } = "Low";
    public string ReviewStatus { get; set; } = "Received";
    public string? ValidationStatus { get; set; }
    public string? ChannelCode { get; set; }
    public string? GuestName { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckoutDate { get; set; }
    public decimal? FinancialImpactAmount { get; set; }
    public string? PaymentCollectType { get; set; }
    public string? ExpediaBusinessModel { get; set; }
    public decimal? CommissionAmount { get; set; }
    public string? CancellationOutcome { get; set; }
    public string? ModificationOutcome { get; set; }
    public string? NeedsReviewReason { get; set; }
    public string? ImpactSummary { get; set; }
    public Guid? AppliedBy { get; set; }
    public DateTime? AppliedOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public static class OtaTelemetryNames
{
    public const string SyncSucceeded = "ota.sync.succeeded";
    public const string SyncFailed = "ota.sync.failed";
    public const string ImportSucceeded = "ota.import.succeeded";
    public const string ImportFailed = "ota.import.failed";
    public const string NeedsReviewCreated = "ota.needs_review.created";
    public const string DuplicateEventReceived = "ota.webhook.duplicate";
    public const string SignatureFailed = "ota.webhook.signature_failed";
    public const string RetryExhausted = "ota.retry.exhausted";
    public const string ProviderLatencyMs = "ota.provider.latency_ms";
    public const string AriQueued = "ota.ari.queued";
    public const string AriValidationFailed = "ota.ari.validation_failed";
    public const string AriRetryQueued = "ota.ari.retry_queued";
    public const string AriFullRefreshQueued = "ota.ari.full_refresh_queued";
    public const string AriMatrixMismatch = "ota.ari.matrix_mismatch";
    public const string ExpediaConfirmationFailed = "ota.expedia.confirmation_failed";
    public const string ExpediaPartialSuccess = "ota.expedia.ari.partial_success";
    public const string ExpediaPaymentModelWarning = "ota.expedia.payment_model.warning";
    public const string GoMmtImportSucceeded = "ota.go_mmt.import.succeeded";
    public const string GoMmtSyncSucceeded = "ota.go_mmt.sync.succeeded";
    public const string GoMmtNeedsReviewCreated = "ota.go_mmt.needs_review.created";
    public const string GoMmtDuplicateReceived = "ota.go_mmt.duplicate";
    public const string GoMmtSettlementMismatch = "ota.go_mmt.settlement.mismatch";
    public const string GoMmtInvoicePending = "ota.go_mmt.invoice.pending";
    public const string GoMmtRetryExhausted = "ota.go_mmt.retry.exhausted";
    public const string GoMmtProviderLatencyMs = "ota.go_mmt.provider.latency_ms";
}

public static class OtaMetricKeys
{
    public const string SyncSuccessCount = "ota_sync_success_count";
    public const string SyncFailureCount = "ota_sync_failure_count";
    public const string ImportSuccessCount = "ota_import_success_count";
    public const string ImportFailureCount = "ota_import_failure_count";
    public const string NeedsReviewOpenCount = "ota_needs_review_open_count";
    public const string DuplicateEventCount = "ota_duplicate_event_count";
    public const string SignatureFailureCount = "ota_signature_failure_count";
    public const string ProviderLatencyMilliseconds = "ota_provider_latency_ms";
    public const string AriQueuedCount = "ota_ari_queued_count";
    public const string AriValidationFailureCount = "ota_ari_validation_failure_count";
    public const string AriRetryQueuedCount = "ota_ari_retry_queued_count";
    public const string AriFullRefreshQueuedCount = "ota_ari_full_refresh_queued_count";
    public const string AriMatrixMismatchCount = "ota_ari_matrix_mismatch_count";
    public const string ExpediaConfirmationFailureCount = "ota_expedia_confirmation_failure_count";
    public const string ExpediaPartialSuccessCount = "ota_expedia_partial_success_count";
    public const string ExpediaNeedsReviewCount = "ota_expedia_needs_review_count";
    public const string GoMmtImportSuccessCount = "ota_go_mmt_import_success_count";
    public const string GoMmtSyncSuccessCount = "ota_go_mmt_sync_success_count";
    public const string GoMmtNeedsReviewCount = "ota_go_mmt_needs_review_count";
    public const string GoMmtDuplicateCount = "ota_go_mmt_duplicate_count";
    public const string GoMmtSettlementMismatchCount = "ota_go_mmt_settlement_mismatch_count";
    public const string GoMmtInvoicePendingCount = "ota_go_mmt_invoice_pending_count";
    public const string GoMmtRetryExhaustedCount = "ota_go_mmt_retry_exhausted_count";
    public const string GoMmtProviderLatencyMilliseconds = "ota_go_mmt_provider_latency_ms";
}
