namespace AtithiSuite.Application.DTOs.Distribution;

public class OtaGoLiveChecklistDto
{
    public Guid ChecklistId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string ChannelName { get; set; } = string.Empty;
    public string ConnectionName { get; set; } = string.Empty;
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string Environment { get; set; } = "Sandbox";
    public string ChecklistStatus { get; set; } = "Draft";
    public string ReadinessStatus { get; set; } = "NotReady";
    public int ReadinessScore { get; set; }
    public int TotalItems { get; set; }
    public int PassedItems { get; set; }
    public int FailedItems { get; set; }
    public int BlockedItems { get; set; }
    public int RequiredItems { get; set; }
    public int RequiredPassedItems { get; set; }
    public DateTime? LastValidatedOnUtc { get; set; }
    public Guid? ApprovedBy { get; set; }
    public DateTime? ApprovedOnUtc { get; set; }
    public DateTime? LiveOnUtc { get; set; }
    public DateTime? SuspendedOnUtc { get; set; }
    public DateTime? DisabledOnUtc { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
}

public sealed class OtaGoLiveChecklistItemDto
{
    public Guid ChecklistItemId { get; set; }
    public Guid ChecklistId { get; set; }
    public string ItemCode { get; set; } = string.Empty;
    public string Category { get; set; } = "Configuration";
    public string Requirement { get; set; } = string.Empty;
    public bool IsRequired { get; set; } = true;
    public string ItemStatus { get; set; } = "Pending";
    public string? Evidence { get; set; }
    public DateTime? LastCheckedOnUtc { get; set; }
    public string? FailureReason { get; set; }
    public int SortOrder { get; set; }
}

public sealed class OtaGoLiveChecklistDetailDto : OtaGoLiveChecklistDto
{
    public IReadOnlyList<OtaGoLiveChecklistItemDto> Items { get; set; } = Array.Empty<OtaGoLiveChecklistItemDto>();
    public IReadOnlyList<OtaGoLiveHistoryDto> History { get; set; } = Array.Empty<OtaGoLiveHistoryDto>();
}

public sealed class OtaGoLiveHistoryDto
{
    public Guid OtaGoLiveHistoryId { get; set; }
    public Guid ChecklistId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? FromStatus { get; set; }
    public string? ToStatus { get; set; }
    public string? Note { get; set; }
    public Guid ActorId { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class CreateOtaGoLiveChecklistRequest
{
    public Guid OtaConnectionId { get; set; }
    public string? Notes { get; set; }
}

public sealed class OtaReadinessActionRequest
{
    public string? Note { get; set; }
}

public sealed class OtaReadinessValidationResultDto
{
    public Guid ChecklistId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public string ChecklistStatus { get; set; } = "ValidationFailed";
    public string ReadinessStatus { get; set; } = "NotReady";
    public int ReadinessScore { get; set; }
    public bool CanGoLive { get; set; }
    public IReadOnlyList<OtaReadinessStatusRowDto> Checks { get; set; } = Array.Empty<OtaReadinessStatusRowDto>();
}

public sealed class OtaReadinessStatusRowDto
{
    public string ItemCode { get; set; } = string.Empty;
    public string Category { get; set; } = "Configuration";
    public string Requirement { get; set; } = string.Empty;
    public bool IsRequired { get; set; } = true;
    public string Status { get; set; } = "Pending";
    public string Evidence { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
}

public sealed class OtaTestScenarioDto
{
    public Guid OtaTestScenarioId { get; set; }
    public string ScenarioCode { get; set; } = string.Empty;
    public string ScenarioName { get; set; } = string.Empty;
    public string? ChannelCode { get; set; }
    public string Category { get; set; } = "Certification";
    public bool IsRequired { get; set; } = true;
    public string ExpectedResult { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class RunOtaTestScenarioRequest
{
    public Guid OtaConnectionId { get; set; }
    public string? RequestPayload { get; set; }
    public string? Note { get; set; }
}

public sealed class OtaTestScenarioRunDto
{
    public Guid OtaTestScenarioRunId { get; set; }
    public Guid OtaTestScenarioId { get; set; }
    public string ScenarioCode { get; set; } = string.Empty;
    public string ScenarioName { get; set; } = string.Empty;
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public string RunStatus { get; set; } = "Queued";
    public DateTime StartedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }
    public int? DurationMs { get; set; }
    public string? RequestPayload { get; set; }
    public string? ResponsePayload { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ProviderCorrelationId { get; set; }
    public Guid ExecutedBy { get; set; }
}

public sealed class OtaConnectionHealthSnapshotDto
{
    public Guid OtaConnectionHealthSnapshotId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string ChannelName { get; set; } = string.Empty;
    public string ConnectionName { get; set; } = string.Empty;
    public string HealthStatus { get; set; } = "Unknown";
    public string CredentialStatus { get; set; } = "Unknown";
    public string MappingStatus { get; set; } = "Unknown";
    public string AriStatus { get; set; } = "Unknown";
    public string BookingImportStatus { get; set; } = "Unknown";
    public int AlertCount { get; set; }
    public int FailedSyncCount { get; set; }
    public int PendingSyncCount { get; set; }
    public int NeedsReviewCount { get; set; }
    public DateTime? LastSuccessfulSyncOnUtc { get; set; }
    public DateTime? LastSuccessfulImportOnUtc { get; set; }
    public DateTime? LastFailureOnUtc { get; set; }
    public string? LatestErrorCode { get; set; }
    public string? LatestErrorMessage { get; set; }
    public DateTime CapturedOnUtc { get; set; }
}

public sealed class OtaMonitoringDashboardDto
{
    public int TotalConnections { get; set; }
    public int HealthyConnections { get; set; }
    public int DegradedConnections { get; set; }
    public int DownConnections { get; set; }
    public int OpenAlerts { get; set; }
    public int CriticalAlerts { get; set; }
    public int FailedSyncCount { get; set; }
    public int PendingSyncCount { get; set; }
    public DateTime? LastCapturedOnUtc { get; set; }
}

public sealed class OtaOperationalAlertDto
{
    public Guid OtaOperationalAlertId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public Guid? HotelId { get; set; }
    public int? OtaChannelId { get; set; }
    public string? ChannelCode { get; set; }
    public string AlertType { get; set; } = "Operational";
    public string Severity { get; set; } = "Warning";
    public string AlertStatus { get; set; } = "Open";
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? AcknowledgedBy { get; set; }
    public DateTime? AcknowledgedOnUtc { get; set; }
    public Guid? ResolvedBy { get; set; }
    public DateTime? ResolvedOnUtc { get; set; }
    public string? ResolutionNote { get; set; }
}

public sealed class OtaSupportActionRequest
{
    public string? Reason { get; set; }
    public string? Note { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public IReadOnlyList<string> SyncTypes { get; set; } = Array.Empty<string>();
    public Guid? RelatedEntityId { get; set; }
    public Guid? ReservationImportId { get; set; }
    public Guid? BookingId { get; set; }
    public string? ExternalReservationId { get; set; }
    public string? CredentialReference { get; set; }
}

public sealed class OtaSupportActionResultDto
{
    public Guid OtaSupportActionId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string ActionStatus { get; set; } = "Queued";
    public string Message { get; set; } = string.Empty;
    public string? ResultJson { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }
}
