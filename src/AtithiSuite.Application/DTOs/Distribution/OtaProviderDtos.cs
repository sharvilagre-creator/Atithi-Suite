namespace AtithiSuite.Application.DTOs.Distribution;

public sealed class OtaProviderConnectionContextDto
{
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string OtaCode { get; set; } = string.Empty;
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string Environment { get; set; } = "Sandbox";
    public string? CredentialReference { get; set; }
    public string? WebhookSecretReference { get; set; }
    public string? CertificateReference { get; set; }
}

public sealed class OtaProviderTestConnectionResultDto
{
    public bool Success { get; set; }
    public string Status { get; set; } = "Failed";
    public string Message { get; set; } = string.Empty;
    public string? ProviderCorrelationId { get; set; }
    public string? ErrorCode { get; set; }
}

public sealed class OtaProviderSyncResultDto
{
    public bool Success { get; set; }
    public string SyncStatus { get; set; } = "Failed";
    public string? ProviderCorrelationId { get; set; }
    public string? ProviderErrorCode { get; set; }
    public string? ProviderErrorMessage { get; set; }
    public string? RequestPayload { get; set; }
    public string? ResponsePayload { get; set; }
}

public sealed class OtaProviderWebhookParseResultDto
{
    public bool Success { get; set; }
    public string? EventId { get; set; }
    public string EventType { get; set; } = "Unknown";
    public string? ExternalReservationId { get; set; }
    public string? ErrorMessage { get; set; }
    public string? NormalizedPayloadJson { get; set; }
}

public class AgodaConnectionSettingsRequest
{
    public string ProviderMode { get; set; } = "YCS";
    public string AgodaApiVersion { get; set; } = "YCS5";
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string? ApiBaseUrl { get; set; }
    public string OAuthClientIdReference { get; set; } = string.Empty;
    public string OAuthClientSecretReference { get; set; } = string.Empty;
    public string? AccessTokenCacheKey { get; set; }
    public string? WhitelistedIpNotes { get; set; }
    public bool AvailabilitySyncEnabled { get; set; }
    public bool RateSyncEnabled { get; set; }
    public bool RestrictionSyncEnabled { get; set; }
    public bool BookingImportEnabled { get; set; }
    public bool CancellationImportEnabled { get; set; }
    public bool ModificationImportEnabled { get; set; }
    public bool AutoConfirmAgodaBookings { get; set; }
    public bool AutoCancelOnAgodaCancellation { get; set; }
    public bool AutoApplyAgodaModifications { get; set; }
    public int BookingPollingIntervalMinutes { get; set; } = 5;
    public int? MaxRequestsPerHour { get; set; }
    public int? MaxRequestsPerDay { get; set; }
    public int? AriBatchSizeLimitBytes { get; set; } = 1_000_000;
    public string? RowVersion { get; set; }
}

public sealed class AgodaConnectionSettingsResponse : AgodaConnectionSettingsRequest
{
    public Guid ConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = "AGODA";
    public string ConnectionStatus { get; set; } = "Draft";
    public string Environment { get; set; } = "Sandbox";
    public AgodaTokenStatusResponse TokenStatus { get; set; } = new();
    public DateTime? LastSuccessfulSyncOnUtc { get; set; }
    public DateTime? LastSuccessfulImportOnUtc { get; set; }
}

public sealed class AgodaTokenRefreshRequest
{
    public bool ForceRefresh { get; set; }
    public string? Reason { get; set; }
}

public sealed class AgodaTokenStatusResponse
{
    public string Status { get; set; } = "Missing";
    public string? TokenType { get; set; }
    public DateTime? ExpiresOnUtc { get; set; }
    public DateTime? LastRefreshedOnUtc { get; set; }
    public string? LastError { get; set; }
    public bool ReusedExistingToken { get; set; }
}

public sealed class AgodaProductFetchRequest
{
    public bool RefreshFromProvider { get; set; } = true;
    public bool IncludeInactive { get; set; }
}

public sealed class AgodaProductFetchResponse
{
    public string ProviderMode { get; set; } = "YCS";
    public string? ProviderCorrelationId { get; set; }
    public IReadOnlyList<AgodaProductCandidateDto> Items { get; set; } = Array.Empty<AgodaProductCandidateDto>();
}

public sealed class AgodaProductCandidateDto
{
    public string? ExternalHotelCode { get; set; }
    public string? ExternalRoomTypeCode { get; set; }
    public string? ExternalRatePlanCode { get; set; }
    public string ExternalProductCode { get; set; } = string.Empty;
    public string? ExternalProductName { get; set; }
    public bool Sellable { get; set; } = true;
    public string? Status { get; set; }
    public Guid? SuggestedRoomTypeId { get; set; }
    public Guid? SuggestedRatePlanId { get; set; }
}

public sealed class AgodaBookingPullRequest
{
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }
    public bool IncludeDetails { get; set; } = true;
    public string? Reason { get; set; }
}

public sealed class AgodaBookingPullResponse
{
    public bool Queued { get; set; }
    public DateTime PullWindowFromUtc { get; set; }
    public DateTime PullWindowToUtc { get; set; }
    public int FetchedCount { get; set; }
    public IReadOnlyList<Guid> ImportIds { get; set; } = Array.Empty<Guid>();
    public int DuplicateCount { get; set; }
    public int NeedsReviewCount { get; set; }
    public int ErrorCount { get; set; }
    public string? ProviderCorrelationId { get; set; }
}

public sealed class AgodaHealthPage
{
    public IReadOnlyList<AgodaHealthSummaryDto> Items { get; set; } = Array.Empty<AgodaHealthSummaryDto>();
    public int TotalCount { get; set; }
}

public sealed class AgodaHealthSummaryDto
{
    public Guid ConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public string? HotelName { get; set; }
    public string ConnectionStatus { get; set; } = "Draft";
    public string ProviderMode { get; set; } = "YCS";
    public string TokenStatus { get; set; } = "Missing";
    public DateTime? TokenExpiresOnUtc { get; set; }
    public string? IpWhitelistStatus { get; set; }
    public DateTime? LastAriSyncOnUtc { get; set; }
    public DateTime? LastBookingPollOnUtc { get; set; }
    public int PendingSyncCount { get; set; }
    public int FailedSyncCount { get; set; }
    public int BookingsImportedToday { get; set; }
    public int NeedsReviewCount { get; set; }
}

public class ExpediaConnectionSettingsRequest
{
    public string ProviderMode { get; set; } = "EXPEDIA_CONNECT";
    public string ReservationManagementMode { get; set; } = "BookingNotification";
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string? ApiBaseUrl { get; set; }
    public string CredentialReference { get; set; } = string.Empty;
    public string? WebhookSecretReference { get; set; }
    public bool ProductApiEnabled { get; set; } = true;
    public bool AvailabilitySyncEnabled { get; set; } = true;
    public bool RateSyncEnabled { get; set; } = true;
    public bool RestrictionSyncEnabled { get; set; } = true;
    public bool BookingImportEnabled { get; set; } = true;
    public bool CancellationImportEnabled { get; set; } = true;
    public bool ModificationImportEnabled { get; set; } = true;
    public bool AutoConfirmExpediaBookings { get; set; }
    public bool AutoCancelOnExpediaCancellation { get; set; } = true;
    public bool AutoApplyExpediaModifications { get; set; }
    public string RateTransmissionType { get; set; } = "SellRate";
    public int BookingPollingIntervalMinutes { get; set; } = 5;
    public int? MaxRequestsPerHour { get; set; }
    public int? MaxRequestsPerDay { get; set; }
    public int? AriBatchSizeLimitBytes { get; set; } = 1_000_000;
    public string? RowVersion { get; set; }
}

public sealed class ExpediaConnectionSettingsResponse : ExpediaConnectionSettingsRequest
{
    public Guid ConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = "EXPEDIA";
    public string ConnectionStatus { get; set; } = "Draft";
    public string Environment { get; set; } = "Sandbox";
    public ExpediaCredentialStatusResponse CredentialStatus { get; set; } = new();
    public DateTime? LastSuccessfulSyncOnUtc { get; set; }
    public DateTime? LastSuccessfulImportOnUtc { get; set; }
}

public sealed class ExpediaCredentialStatusResponse
{
    public string Status { get; set; } = "Missing";
    public bool CredentialReferenceConfigured { get; set; }
    public bool WebhookSecretConfigured { get; set; }
    public string? LastError { get; set; }
}

public sealed class ExpediaProductFetchRequest
{
    public bool RefreshFromProvider { get; set; } = true;
    public bool IncludeInactive { get; set; }
}

public sealed class ExpediaProductFetchResponse
{
    public string ProviderMode { get; set; } = "EXPEDIA_CONNECT";
    public string ReservationManagementMode { get; set; } = "BookingNotification";
    public string? ProviderCorrelationId { get; set; }
    public IReadOnlyList<ExpediaProductCandidateDto> Items { get; set; } = Array.Empty<ExpediaProductCandidateDto>();
}

public sealed class ExpediaProductCandidateDto
{
    public string? ExternalHotelCode { get; set; }
    public string? ExternalRoomTypeCode { get; set; }
    public string? ExternalRatePlanCode { get; set; }
    public string ExternalProductCode { get; set; } = string.Empty;
    public string? ExternalProductName { get; set; }
    public string RateTransmissionType { get; set; } = "SellRate";
    public bool Sellable { get; set; } = true;
    public string? Status { get; set; }
    public Guid? SuggestedRoomTypeId { get; set; }
    public Guid? SuggestedRatePlanId { get; set; }
}

public sealed class ExpediaReservationPullRequest
{
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }
    public bool IncludeDetails { get; set; } = true;
    public string? Reason { get; set; }
}

public sealed class ExpediaReservationPullResponse
{
    public bool Queued { get; set; }
    public DateTime PullWindowFromUtc { get; set; }
    public DateTime PullWindowToUtc { get; set; }
    public int FetchedCount { get; set; }
    public IReadOnlyList<Guid> ImportIds { get; set; } = Array.Empty<Guid>();
    public int DuplicateCount { get; set; }
    public int NeedsReviewCount { get; set; }
    public int ConfirmationRequiredCount { get; set; }
    public int ErrorCount { get; set; }
    public string? ProviderCorrelationId { get; set; }
}

public sealed class ExpediaReservationConfirmationRequest
{
    public string ConfirmationStatus { get; set; } = "Confirmed";
    public string? ProviderConfirmationNumber { get; set; }
    public string? Reason { get; set; }
}

public sealed class ExpediaReservationConfirmationResponse
{
    public Guid ReservationImportId { get; set; }
    public string ProviderConfirmationStatus { get; set; } = "NotRequired";
    public string? ProviderConfirmationNumber { get; set; }
    public DateTime? ProviderConfirmedOnUtc { get; set; }
    public string? ProviderConfirmationError { get; set; }
    public string? ProviderCorrelationId { get; set; }
}

public sealed class ExpediaHealthPage
{
    public IReadOnlyList<ExpediaHealthSummaryDto> Items { get; set; } = Array.Empty<ExpediaHealthSummaryDto>();
    public int TotalCount { get; set; }
}

public sealed class ExpediaHealthSummaryDto
{
    public Guid ConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public string? HotelName { get; set; }
    public string ConnectionStatus { get; set; } = "Draft";
    public string ProviderMode { get; set; } = "EXPEDIA_CONNECT";
    public string ReservationManagementMode { get; set; } = "BookingNotification";
    public string CredentialStatus { get; set; } = "Missing";
    public string MappingStatus { get; set; } = "Missing";
    public DateTime? LastAriSyncOnUtc { get; set; }
    public DateTime? LastReservationPullOnUtc { get; set; }
    public int PendingSyncCount { get; set; }
    public int FailedSyncCount { get; set; }
    public int ReservationsImportedToday { get; set; }
    public int ConfirmationFailureCount { get; set; }
    public int NeedsReviewCount { get; set; }
}

public class GoMmtConnectionSettingsRequest
{
    public string ProviderMode { get; set; } = "Manual";
    public string BrandMappingMode { get; set; } = "PayloadBrand";
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string? ExternalHotelName { get; set; }
    public string? ApiBaseUrl { get; set; }
    public string AccessTokenReference { get; set; } = string.Empty;
    public string? WebhookSecretReference { get; set; }
    public string? ApprovedApiContractVersion { get; set; }
    public bool EnableMakeMyTrip { get; set; } = true;
    public bool EnableGoibibo { get; set; } = true;
    public bool PushAvailabilityEnabled { get; set; }
    public bool PushRatesEnabled { get; set; }
    public bool PushRestrictionsEnabled { get; set; }
    public bool BookingImportEnabled { get; set; }
    public bool CancellationImportEnabled { get; set; }
    public bool ModificationImportEnabled { get; set; }
    public bool PaymentStatusImportEnabled { get; set; }
    public bool SettlementImportEnabled { get; set; }
    public bool GstInvoiceUploadEnabled { get; set; }
    public bool ManualGstTrackingEnabled { get; set; } = true;
    public bool AutoCancelOnOtaCancellation { get; set; }
    public bool AutoApplyOtaModifications { get; set; }
    public int BookingPollingIntervalMinutes { get; set; } = 5;
    public int? AriBatchSizeLimitBytes { get; set; } = 1_000_000;
    public string? RowVersion { get; set; }
}

public sealed class GoMmtConnectionSettingsResponse : GoMmtConnectionSettingsRequest
{
    public Guid ConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = "GO_MMT";
    public string ConnectionStatus { get; set; } = "Draft";
    public string Environment { get; set; } = "Sandbox";
    public GoMmtTokenValidationResponse TokenValidationStatus { get; set; } = new();
    public DateTime? LastSuccessfulSyncOnUtc { get; set; }
    public DateTime? LastSuccessfulImportOnUtc { get; set; }
    public DateTime? LastPaymentStatusPullOnUtc { get; set; }
    public DateTime? LastInvoiceUploadOnUtc { get; set; }
}

public sealed class GoMmtTokenValidationRequest
{
    public bool ForceRefresh { get; set; }
    public string? Reason { get; set; }
}

public sealed class GoMmtTokenValidationResponse
{
    public string Status { get; set; } = "Unknown";
    public string? ExternalHotelCode { get; set; }
    public string? AccessTokenReference { get; set; }
    public DateTime? ValidatedOnUtc { get; set; }
    public string? ErrorCode { get; set; }
    public string? Message { get; set; }
}

public sealed class GoMmtProductFetchRequest
{
    public bool IncludeRooms { get; set; } = true;
    public bool IncludeRatePlans { get; set; } = true;
    public bool IncludePackages { get; set; } = true;
    public bool RefreshFromProvider { get; set; } = true;
}

public sealed class GoMmtProductFetchResponse
{
    public string Status { get; set; } = "NotSupported";
    public string? ProviderCorrelationId { get; set; }
    public IReadOnlyList<GoMmtRoomCandidateDto> Rooms { get; set; } = Array.Empty<GoMmtRoomCandidateDto>();
    public IReadOnlyList<GoMmtRatePlanCandidateDto> RatePlans { get; set; } = Array.Empty<GoMmtRatePlanCandidateDto>();
    public IReadOnlyList<GoMmtPackageCandidateDto> Packages { get; set; } = Array.Empty<GoMmtPackageCandidateDto>();
    public string? ErrorCode { get; set; }
}

public sealed class GoMmtRoomCandidateDto
{
    public string ExternalRoomTypeCode { get; set; } = string.Empty;
    public string? ExternalRoomTypeName { get; set; }
    public bool Sellable { get; set; } = true;
    public Guid? SuggestedRoomTypeId { get; set; }
}

public sealed class GoMmtRatePlanCandidateDto
{
    public string? ExternalRoomTypeCode { get; set; }
    public string ExternalRatePlanCode { get; set; } = string.Empty;
    public string? ExternalRatePlanName { get; set; }
    public string PricingMode { get; set; } = "SellRate";
    public Guid? SuggestedRatePlanId { get; set; }
}

public sealed class GoMmtPackageCandidateDto
{
    public string ExternalPackageCode { get; set; } = string.Empty;
    public string? ExternalPackageName { get; set; }
    public string? ExternalRatePlanCode { get; set; }
    public string? ExternalMealPlanCode { get; set; }
    public string? ExternalInclusionCode { get; set; }
    public bool LinkedRate { get; set; }
}

public sealed class GoMmtAriSyncRequest
{
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public IReadOnlyList<string> SyncTypes { get; set; } = Array.Empty<string>();
    public IReadOnlyList<Guid> RoomTypeIds { get; set; } = Array.Empty<Guid>();
    public IReadOnlyList<Guid> RatePlanIds { get; set; } = Array.Empty<Guid>();
    public bool SendImmediately { get; set; }
}

public sealed class GoMmtAriSyncResponse
{
    public int QueuedCount { get; set; }
    public int SkippedCount { get; set; }
    public int ValidationErrorCount { get; set; }
    public IReadOnlyList<Guid> SyncQueueIds { get; set; } = Array.Empty<Guid>();
    public IReadOnlyList<string> ErrorCodes { get; set; } = Array.Empty<string>();
}

public sealed class GoMmtBookingPullRequest
{
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }
    public string? Brand { get; set; }
    public bool IncludeCancellations { get; set; } = true;
    public bool IncludeModifications { get; set; } = true;
    public string? Reason { get; set; }
}

public sealed class GoMmtBookingPullResponse
{
    public string Status { get; set; } = "NotSupported";
    public int ReceivedCount { get; set; }
    public int ProcessedCount { get; set; }
    public int DuplicateCount { get; set; }
    public int NeedsReviewCount { get; set; }
    public IReadOnlyList<Guid> ImportIds { get; set; } = Array.Empty<Guid>();
}

public sealed class GoMmtPaymentPullRequest
{
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string? Brand { get; set; }
    public string? ExternalReservationId { get; set; }
}

public sealed class GoMmtPaymentPullResponse
{
    public string Status { get; set; } = "NotSupported";
    public int PaymentRecordsUpdated { get; set; }
    public int SettlementRecordsUpdated { get; set; }
    public int MismatchCount { get; set; }
    public string? ErrorCode { get; set; }
}

public sealed class GoMmtHealthPage
{
    public IReadOnlyList<GoMmtHealthSummaryDto> Items { get; set; } = Array.Empty<GoMmtHealthSummaryDto>();
    public int TotalCount { get; set; }
}

public sealed class GoMmtHealthSummaryDto
{
    public Guid ConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public string? HotelName { get; set; }
    public string ConnectionStatus { get; set; } = "Draft";
    public bool MakeMyTripEnabled { get; set; }
    public bool GoibiboEnabled { get; set; }
    public int AriPending { get; set; }
    public int AriFailed { get; set; }
    public int BookingsToday { get; set; }
    public int MakeMyTripBookingsToday { get; set; }
    public int GoibiboBookingsToday { get; set; }
    public decimal PaymentPendingAmount { get; set; }
    public int GstInvoicePending { get; set; }
    public int NeedsReview { get; set; }
    public DateTime? LastSuccessOnUtc { get; set; }
    public DateTime? LastFailureOnUtc { get; set; }
    public string? LatestErrorCode { get; set; }
}
