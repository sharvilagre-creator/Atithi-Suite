using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IOtaRepository
{
    Task<IReadOnlyList<OtaChannelRecord>> ListChannelsAsync(CancellationToken cancellationToken = default);
    Task<PagedResult<OtaHotelConnectionRecord>> ListConnectionsAsync(OtaConnectionQuery query, CancellationToken cancellationToken = default);
    Task<OtaHotelConnectionRecord?> GetConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaHotelConnectionRecord?> SaveConnectionAsync(SaveOtaConnectionCommand command, CancellationToken cancellationToken = default);
    Task<AgodaConnectionSettingsRecord?> GetAgodaSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<AgodaConnectionSettingsRecord?> SaveAgodaSettingsAsync(SaveAgodaConnectionSettingsCommand command, CancellationToken cancellationToken = default);
    Task<ExpediaConnectionSettingsRecord?> GetExpediaSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<ExpediaConnectionSettingsRecord?> SaveExpediaSettingsAsync(SaveExpediaConnectionSettingsCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaBookingBrandRecord>> ListBookingBrandsAsync(int? otaChannelId = null, CancellationToken cancellationToken = default);
    Task<GoMmtConnectionSettingsRecord?> GetGoMmtSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<GoMmtConnectionSettingsRecord?> SaveGoMmtSettingsAsync(SaveGoMmtConnectionSettingsCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GoMmtProductCandidateRecord>> ListGoMmtProductCandidatesAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task RecordAgodaBookingPullCheckpointAsync(Guid connectionId, DateTime pulledOnUtc, Guid actorId, CancellationToken cancellationToken = default);
    Task RecordExpediaReservationPullCheckpointAsync(Guid connectionId, DateTime pulledOnUtc, Guid actorId, CancellationToken cancellationToken = default);
    Task RecordGoMmtBookingPullCheckpointAsync(Guid connectionId, DateTime pulledOnUtc, Guid actorId, CancellationToken cancellationToken = default);
    Task RecordGoMmtPaymentPullCheckpointAsync(Guid connectionId, DateTime pulledOnUtc, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaProviderTokenCacheRecord?> GetProviderTokenCacheAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaProviderTokenCacheRecord> SaveProviderTokenCacheAsync(SaveOtaProviderTokenCacheCommand command, CancellationToken cancellationToken = default);
    Task<PagedResult<AgodaHealthSummaryRecord>> ListAgodaHealthAsync(AgodaHealthQuery query, CancellationToken cancellationToken = default);
    Task<PagedResult<ExpediaHealthSummaryRecord>> ListExpediaHealthAsync(ExpediaHealthQuery query, CancellationToken cancellationToken = default);
    Task<PagedResult<GoMmtHealthSummaryRecord>> ListGoMmtHealthAsync(GoMmtHealthQuery query, CancellationToken cancellationToken = default);
    Task<PagedResult<GoMmtSettlementRecord>> ListGoMmtSettlementsAsync(GoMmtSettlementQuery query, CancellationToken cancellationToken = default);
    Task<GoMmtSettlementRecord?> ReconcileGoMmtSettlementAsync(ReconcileGoMmtSettlementCommand command, CancellationToken cancellationToken = default);
    Task<GoMmtSettlementRecord> UpsertGoMmtSettlementAsync(UpsertGoMmtSettlementCommand command, CancellationToken cancellationToken = default);
    Task<PagedResult<GoMmtInvoiceUploadRecord>> ListGoMmtInvoiceUploadsAsync(GoMmtInvoiceUploadQuery query, CancellationToken cancellationToken = default);
    Task<GoMmtInvoiceUploadRecord?> SaveGoMmtInvoiceUploadStatusAsync(SaveGoMmtInvoiceUploadStatusCommand command, CancellationToken cancellationToken = default);
    Task<GoMmtInvoiceUploadRecord> UpsertGoMmtInvoiceUploadAsync(UpsertGoMmtInvoiceUploadCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaRoomTypeMappingRecord>> ListRoomTypeMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaRatePlanMappingRecord>> ListRatePlanMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaRoomTypeMappingRecord>> UpsertRoomTypeMappingsAsync(UpsertOtaRoomTypeMappingsCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaRatePlanMappingRecord>> UpsertRatePlanMappingsAsync(UpsertOtaRatePlanMappingsCommand command, CancellationToken cancellationToken = default);
    Task<OtaMappingCompletenessRecord> GetMappingCompletenessAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaAriSettingsRecord?> GetAriSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaAriSettingsRecord?> SaveAriSettingsAsync(SaveOtaAriSettingsCommand command, CancellationToken cancellationToken = default);
    Task<OtaModificationSettingsRecord?> GetModificationSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaModificationSettingsRecord?> SaveModificationSettingsAsync(SaveOtaModificationSettingsCommand command, CancellationToken cancellationToken = default);
    Task<OtaSyncQueueRecord> QueueSyncAsync(QueueOtaSyncCommand command, CancellationToken cancellationToken = default);
    Task<OtaSyncQueueRecord> QueueAriSyncAsync(QueueOtaAriSyncCommand command, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaSyncQueueRecord>> ListSyncQueueAsync(OtaSyncQueueQuery query, CancellationToken cancellationToken = default);
    Task<OtaSyncQueueRecord?> GetSyncQueueItemAsync(Guid queueId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaSyncQueueRecord>> ClaimDueSyncQueueAsync(ClaimOtaSyncQueueCommand command, CancellationToken cancellationToken = default);
    Task<OtaSyncQueueRecord?> RetrySyncQueueItemAsync(Guid queueId, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaSyncQueueRecord?> CancelSyncQueueItemAsync(Guid queueId, Guid actorId, CancellationToken cancellationToken = default);
    Task CompleteSyncQueueItemAsync(CompleteOtaSyncQueueCommand command, CancellationToken cancellationToken = default);
    Task FailSyncQueueItemAsync(FailOtaSyncQueueCommand command, CancellationToken cancellationToken = default);
    Task<Guid> RecordSyncLogAsync(RecordOtaSyncLogCommand command, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaSyncLogRecord>> ListSyncLogsAsync(OtaSyncLogQuery query, CancellationToken cancellationToken = default);
    Task<OtaWebhookEventRecord> RecordWebhookEventAsync(RecordOtaWebhookEventCommand command, CancellationToken cancellationToken = default);
    Task MarkWebhookEventAsync(MarkOtaWebhookEventCommand command, CancellationToken cancellationToken = default);
    Task<OtaReservationImportRecord> UpsertReservationImportAsync(UpsertOtaReservationImportCommand command, CancellationToken cancellationToken = default);
    Task<OtaReservationImportRecord?> SaveExpediaReservationConfirmationAsync(SaveExpediaReservationConfirmationCommand command, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaReservationImportRecord>> ListReservationImportsAsync(OtaReservationImportQuery query, CancellationToken cancellationToken = default);
    Task<OtaReservationImportRecord?> GetReservationImportAsync(Guid importId, CancellationToken cancellationToken = default);
    Task MarkReservationImportAsync(MarkOtaReservationImportCommand command, CancellationToken cancellationToken = default);
    Task<OtaBookingReferenceRecord?> GetBookingReferenceAsync(Guid connectionId, string externalReservationId, CancellationToken cancellationToken = default);
    Task<OtaBookingReferenceRecord?> FindBookingReferenceByBookingSourceAsync(Guid connectionId, string externalReservationId, CancellationToken cancellationToken = default);
    Task<OtaCurrentBookingSnapshotRecord?> GetCurrentBookingSnapshotAsync(Guid connectionId, Guid bookingId, CancellationToken cancellationToken = default);
    Task<OtaBookingReferenceRecord> CreateBookingReferenceAsync(CreateOtaBookingReferenceCommand command, CancellationToken cancellationToken = default);
    Task UpdateBookingReferenceExternalVersionAsync(UpdateOtaBookingReferenceVersionCommand command, CancellationToken cancellationToken = default);
    Task<OtaModificationReviewRecord?> GetModificationReviewByMessageAsync(Guid connectionId, string? externalMessageId, string externalReservationId, CancellationToken cancellationToken = default);
    Task<OtaModificationReviewRecord?> GetModificationReviewByImportAsync(Guid importId, CancellationToken cancellationToken = default);
    Task<OtaModificationReviewRecord> UpsertModificationReviewAsync(UpsertOtaModificationReviewCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaModificationChangeRecord>> ReplaceModificationChangesAsync(Guid reviewId, IReadOnlyList<OtaModificationChangeRecord> changes, CancellationToken cancellationToken = default);
    Task<OtaModificationStatusHistoryRecord> AddModificationStatusHistoryAsync(AddOtaModificationStatusHistoryCommand command, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaModificationReviewRecord>> ListModificationReviewsAsync(OtaModificationReviewQuery query, CancellationToken cancellationToken = default);
    Task<OtaModificationReviewRecord?> GetModificationReviewAsync(Guid reviewId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaModificationChangeRecord>> ListModificationChangesAsync(Guid reviewId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaModificationStatusHistoryRecord>> ListModificationStatusHistoryAsync(Guid reviewId, CancellationToken cancellationToken = default);
    Task<OtaModificationReviewRecord?> MarkModificationReviewAsync(MarkOtaModificationReviewCommand command, CancellationToken cancellationToken = default);
    Task ApplyModificationToBookingAsync(ApplyOtaModificationToBookingCommand command, CancellationToken cancellationToken = default);
    Task<OtaNeedsReviewRecord> CreateNeedsReviewAsync(CreateOtaNeedsReviewCommand command, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaNeedsReviewRecord>> ListNeedsReviewAsync(OtaNeedsReviewQuery query, CancellationToken cancellationToken = default);
    Task<OtaNeedsReviewRecord?> ResolveNeedsReviewAsync(ResolveOtaNeedsReviewCommand command, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaErrorLogRecord>> ListErrorsAsync(OtaErrorQuery query, CancellationToken cancellationToken = default);
    Task<OtaErrorLogRecord?> GetErrorAsync(Guid errorId, CancellationToken cancellationToken = default);
    Task<OtaErrorLogRecord?> ResolveErrorAsync(ResolveOtaErrorCommand command, CancellationToken cancellationToken = default);
    Task<OtaDashboardSummaryRecord> GetDashboardSummaryAsync(Guid? hotelId, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaModificationReportRowRecord>> ListModificationReportRowsAsync(OtaModificationReportQuery query, CancellationToken cancellationToken = default);
    Task<OtaReconciliationRunRecord> CreateReconciliationRunAsync(CreateOtaReconciliationRunCommand command, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaReconciliationRunRecord>> ListReconciliationRunsAsync(OtaReconciliationQuery query, CancellationToken cancellationToken = default);
    Task<Guid> RecordAriValidationErrorAsync(RecordOtaAriValidationErrorCommand command, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaAriValidationErrorRecord>> ListAriValidationErrorsAsync(OtaAriValidationErrorQuery query, CancellationToken cancellationToken = default);
    Task<OtaAriValidationErrorRecord?> ResolveAriValidationErrorAsync(ResolveOtaAriValidationErrorCommand command, CancellationToken cancellationToken = default);
    Task UpsertAriSyncStateAsync(UpsertOtaAriSyncStateCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaAriMatrixRowRecord>> ListAriMatrixRowsAsync(OtaAriMatrixQuery query, CancellationToken cancellationToken = default);
    Task<Guid> RecordErrorAsync(RecordOtaErrorCommand command, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaGoLiveChecklistRecord>> ListGoLiveChecklistsAsync(OtaGoLiveChecklistQuery query, CancellationToken cancellationToken = default);
    Task<OtaGoLiveChecklistRecord?> GetGoLiveChecklistAsync(Guid checklistId, CancellationToken cancellationToken = default);
    Task<OtaGoLiveChecklistRecord?> GetGoLiveChecklistByConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaGoLiveChecklistRecord?> CreateGoLiveChecklistAsync(CreateOtaGoLiveChecklistCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaGoLiveChecklistItemRecord>> ListGoLiveChecklistItemsAsync(Guid checklistId, CancellationToken cancellationToken = default);
    Task<OtaGoLiveChecklistItemRecord> UpsertGoLiveChecklistItemAsync(UpsertOtaGoLiveChecklistItemCommand command, CancellationToken cancellationToken = default);
    Task<OtaGoLiveChecklistRecord?> UpdateGoLiveChecklistStatusAsync(UpdateOtaGoLiveChecklistStatusCommand command, CancellationToken cancellationToken = default);
    Task<OtaGoLiveHistoryRecord> AddGoLiveHistoryAsync(AddOtaGoLiveHistoryCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaGoLiveHistoryRecord>> ListGoLiveHistoryAsync(Guid checklistId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaTestScenarioRecord>> ListTestScenariosAsync(OtaTestScenarioQuery query, CancellationToken cancellationToken = default);
    Task<OtaTestScenarioRecord?> GetTestScenarioAsync(Guid scenarioId, CancellationToken cancellationToken = default);
    Task<OtaTestScenarioRunRecord> CreateTestScenarioRunAsync(CreateOtaTestScenarioRunCommand command, CancellationToken cancellationToken = default);
    Task<OtaTestScenarioRunRecord?> UpdateTestScenarioRunAsync(UpdateOtaTestScenarioRunCommand command, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaTestScenarioRunRecord>> ListTestScenarioRunsAsync(OtaTestScenarioRunQuery query, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaConnectionHealthSnapshotRecord>> ListConnectionHealthSnapshotsAsync(OtaConnectionHealthQuery query, CancellationToken cancellationToken = default);
    Task<OtaConnectionHealthSnapshotRecord?> GetLatestConnectionHealthSnapshotAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaConnectionHealthSnapshotRecord> CreateConnectionHealthSnapshotAsync(CreateOtaConnectionHealthSnapshotCommand command, CancellationToken cancellationToken = default);
    Task<OtaMonitoringDashboardRecord> GetMonitoringDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default);
    Task<PagedResult<OtaOperationalAlertRecord>> ListOperationalAlertsAsync(OtaOperationalAlertQuery query, CancellationToken cancellationToken = default);
    Task<bool> HasActiveOperationalAlertRecipientAsync(Guid hotelId, Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaOperationalAlertRecord> UpsertOperationalAlertAsync(UpsertOtaOperationalAlertCommand command, CancellationToken cancellationToken = default);
    Task<OtaOperationalAlertRecord?> UpdateOperationalAlertStatusAsync(UpdateOtaOperationalAlertStatusCommand command, CancellationToken cancellationToken = default);
    Task<OtaSupportActionRecord> RecordSupportActionAsync(RecordOtaSupportActionCommand command, CancellationToken cancellationToken = default);
    Task<OtaSupportActionRecord?> UpdateSupportActionAsync(UpdateOtaSupportActionCommand command, CancellationToken cancellationToken = default);
}

public sealed class OtaChannelRecord
{
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string ChannelName { get; set; } = string.Empty;
    public string ProviderType { get; set; } = "OTA";
    public bool SupportsAriSync { get; set; }
    public bool SupportsReservationImport { get; set; }
    public bool SupportsWebhook { get; set; }
    public bool SupportsContentSync { get; set; }
    public string CertificationStatus { get; set; } = "Planned";
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class OtaHotelConnectionRecord
{
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string ChannelName { get; set; } = string.Empty;
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string Environment { get; set; } = "Sandbox";
    public string ConnectionName { get; set; } = string.Empty;
    public string? CredentialReference { get; set; }
    public string? WebhookSecretReference { get; set; }
    public string? CertificateReference { get; set; }
    public string? ProviderMode { get; set; }
    public string? ApiBaseUrl { get; set; }
    public string? OAuthClientIdReference { get; set; }
    public string? OAuthClientSecretReference { get; set; }
    public string? AccessTokenCacheKey { get; set; }
    public DateTime? AccessTokenExpiresOnUtc { get; set; }
    public string? AgodaApiVersion { get; set; }
    public string? ReservationManagementMode { get; set; }
    public string? WhitelistedIpNotes { get; set; }
    public int? MaxRequestsPerHour { get; set; }
    public int? MaxRequestsPerDay { get; set; }
    public int BookingPollingIntervalMinutes { get; set; } = 5;
    public int AriBatchSizeLimitBytes { get; set; } = 1_000_000;
    public bool AutoConfirmOtaBookings { get; set; }
    public bool AutoApplyOtaModifications { get; set; }
    public bool AutoCancelOnOtaCancellation { get; set; }
    public bool IsAriSyncEnabled { get; set; }
    public bool IsReservationImportEnabled { get; set; }
    public bool AutoSyncAvailability { get; set; } = true;
    public bool AutoSyncRates { get; set; } = true;
    public bool AutoSyncRestrictions { get; set; } = true;
    public int AriSyncDelaySeconds { get; set; } = 30;
    public int AriSyncHorizonDays { get; set; } = 365;
    public string? FullRefreshSchedule { get; set; }
    public int AriRetryMaxAttempts { get; set; } = 3;
    public string RateSyncMode { get; set; } = "SellRate";
    public string RestrictionSyncMode { get; set; } = "ProviderSupportedOnly";
    public bool SkipSourceOtaAfterOtaBookingImport { get; set; }
    public bool AutoApplyLowRiskModifications { get; set; } = true;
    public bool AutoApplyMediumRiskModifications { get; set; }
    public bool AutoApplyHighRiskModifications { get; set; }
    public decimal? ModificationPriceToleranceAmount { get; set; }
    public decimal? ModificationPriceTolerancePercentage { get; set; }
    public bool RequireApprovalForDateChange { get; set; } = true;
    public bool RequireApprovalForRoomTypeChange { get; set; } = true;
    public bool RequireApprovalForPriceChange { get; set; } = true;
    public bool RequireApprovalForCheckedInBooking { get; set; } = true;
    public int RetryMaxAttempts { get; set; } = 3;
    public string Status { get; set; } = "Draft";
    public DateTime? LastSuccessfulSyncOnUtc { get; set; }
    public DateTime? LastSuccessfulImportOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public byte[]? RowVersion { get; set; }
    public int TotalCount { get; set; }
}

public sealed class OtaConnectionQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public int? OtaChannelId { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
}

public sealed class SaveOtaConnectionCommand
{
    public Guid? OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string Environment { get; set; } = "Sandbox";
    public string ConnectionName { get; set; } = string.Empty;
    public string CredentialReference { get; set; } = string.Empty;
    public string? WebhookSecretReference { get; set; }
    public string? CertificateReference { get; set; }
    public bool AutoConfirmOtaBookings { get; set; }
    public bool AutoApplyOtaModifications { get; set; }
    public bool AutoCancelOnOtaCancellation { get; set; }
    public bool IsAriSyncEnabled { get; set; }
    public bool IsReservationImportEnabled { get; set; }
    public bool AutoSyncAvailability { get; set; } = true;
    public bool AutoSyncRates { get; set; } = true;
    public bool AutoSyncRestrictions { get; set; } = true;
    public int AriSyncDelaySeconds { get; set; } = 30;
    public int AriSyncHorizonDays { get; set; } = 365;
    public string? FullRefreshSchedule { get; set; }
    public int AriRetryMaxAttempts { get; set; } = 3;
    public string RateSyncMode { get; set; } = "SellRate";
    public string RestrictionSyncMode { get; set; } = "ProviderSupportedOnly";
    public bool SkipSourceOtaAfterOtaBookingImport { get; set; }
    public bool AutoApplyLowRiskModifications { get; set; } = true;
    public bool AutoApplyMediumRiskModifications { get; set; }
    public bool AutoApplyHighRiskModifications { get; set; }
    public decimal? ModificationPriceToleranceAmount { get; set; }
    public decimal? ModificationPriceTolerancePercentage { get; set; }
    public bool RequireApprovalForDateChange { get; set; } = true;
    public bool RequireApprovalForRoomTypeChange { get; set; } = true;
    public bool RequireApprovalForPriceChange { get; set; } = true;
    public bool RequireApprovalForCheckedInBooking { get; set; } = true;
    public int RetryMaxAttempts { get; set; } = 3;
    public string Status { get; set; } = "Draft";
    public Guid ActorId { get; set; }
}

public sealed class AgodaConnectionSettingsRecord
{
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string ConnectionStatus { get; set; } = "Draft";
    public string Environment { get; set; } = "Sandbox";
    public string ProviderMode { get; set; } = "YCS";
    public string AgodaApiVersion { get; set; } = "YCS5";
    public string? ApiBaseUrl { get; set; }
    public string? OAuthClientIdReference { get; set; }
    public string? OAuthClientSecretReference { get; set; }
    public string? AccessTokenCacheKey { get; set; }
    public DateTime? AccessTokenExpiresOnUtc { get; set; }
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
    public DateTime? LastSuccessfulSyncOnUtc { get; set; }
    public DateTime? LastSuccessfulImportOnUtc { get; set; }
    public byte[]? RowVersion { get; set; }
}

public sealed class SaveAgodaConnectionSettingsCommand
{
    public Guid OtaConnectionId { get; set; }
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
    public byte[]? ExpectedRowVersion { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class OtaProviderTokenCacheRecord
{
    public Guid OtaProviderTokenCacheId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public string TokenType { get; set; } = "Bearer";
    public string AccessTokenEncrypted { get; set; } = string.Empty;
    public DateTime ExpiresOnUtc { get; set; }
    public DateTime LastRefreshedOnUtc { get; set; }
    public string RefreshStatus { get; set; } = "Active";
    public string? LastError { get; set; }
}

public sealed class SaveOtaProviderTokenCacheCommand
{
    public Guid OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public string TokenType { get; set; } = "Bearer";
    public string AccessTokenEncrypted { get; set; } = string.Empty;
    public DateTime ExpiresOnUtc { get; set; }
    public string RefreshStatus { get; set; } = "Active";
    public string? LastError { get; set; }
}

public sealed class AgodaHealthQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public string? Status { get; set; }
}

public sealed class AgodaHealthSummaryRecord
{
    public Guid OtaConnectionId { get; set; }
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
    public int TotalCount { get; set; }
}

public sealed class ExpediaConnectionSettingsRecord
{
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string ConnectionStatus { get; set; } = "Draft";
    public string Environment { get; set; } = "Sandbox";
    public string ProviderMode { get; set; } = "EXPEDIA_CONNECT";
    public string ReservationManagementMode { get; set; } = "BookingNotification";
    public string? ApiBaseUrl { get; set; }
    public string? CredentialReference { get; set; }
    public string? WebhookSecretReference { get; set; }
    public bool ProductApiEnabled { get; set; } = true;
    public bool AvailabilitySyncEnabled { get; set; }
    public bool RateSyncEnabled { get; set; }
    public bool RestrictionSyncEnabled { get; set; }
    public bool BookingImportEnabled { get; set; }
    public bool CancellationImportEnabled { get; set; }
    public bool ModificationImportEnabled { get; set; }
    public bool AutoConfirmExpediaBookings { get; set; }
    public bool AutoCancelOnExpediaCancellation { get; set; }
    public bool AutoApplyExpediaModifications { get; set; }
    public string RateTransmissionType { get; set; } = "SellRate";
    public int BookingPollingIntervalMinutes { get; set; } = 5;
    public int? MaxRequestsPerHour { get; set; }
    public int? MaxRequestsPerDay { get; set; }
    public int? AriBatchSizeLimitBytes { get; set; } = 1_000_000;
    public DateTime? LastSuccessfulSyncOnUtc { get; set; }
    public DateTime? LastSuccessfulImportOnUtc { get; set; }
    public byte[]? RowVersion { get; set; }
}

public sealed class SaveExpediaConnectionSettingsCommand
{
    public Guid OtaConnectionId { get; set; }
    public string ProviderMode { get; set; } = "EXPEDIA_CONNECT";
    public string ReservationManagementMode { get; set; } = "BookingNotification";
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string? ApiBaseUrl { get; set; }
    public string CredentialReference { get; set; } = string.Empty;
    public string? WebhookSecretReference { get; set; }
    public bool ProductApiEnabled { get; set; } = true;
    public bool AvailabilitySyncEnabled { get; set; }
    public bool RateSyncEnabled { get; set; }
    public bool RestrictionSyncEnabled { get; set; }
    public bool BookingImportEnabled { get; set; }
    public bool CancellationImportEnabled { get; set; }
    public bool ModificationImportEnabled { get; set; }
    public bool AutoConfirmExpediaBookings { get; set; }
    public bool AutoCancelOnExpediaCancellation { get; set; }
    public bool AutoApplyExpediaModifications { get; set; }
    public string RateTransmissionType { get; set; } = "SellRate";
    public int BookingPollingIntervalMinutes { get; set; } = 5;
    public int? MaxRequestsPerHour { get; set; }
    public int? MaxRequestsPerDay { get; set; }
    public int? AriBatchSizeLimitBytes { get; set; } = 1_000_000;
    public byte[]? ExpectedRowVersion { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class ExpediaHealthQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public string? Status { get; set; }
}

public sealed class ExpediaHealthSummaryRecord
{
    public Guid OtaConnectionId { get; set; }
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
    public int TotalCount { get; set; }
}

public sealed class OtaBookingBrandRecord
{
    public int OtaBookingBrandId { get; set; }
    public int OtaChannelId { get; set; }
    public string BrandCode { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

public sealed class GoMmtConnectionSettingsRecord
{
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = "GO_MMT";
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string? ExternalHotelName { get; set; }
    public string ConnectionStatus { get; set; } = "Draft";
    public string Environment { get; set; } = "Sandbox";
    public string ProviderMode { get; set; } = "Manual";
    public string BrandMappingMode { get; set; } = "PayloadBrand";
    public string? ApiBaseUrl { get; set; }
    public string? AccessTokenReference { get; set; }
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
    public DateTime? LastSuccessfulSyncOnUtc { get; set; }
    public DateTime? LastSuccessfulImportOnUtc { get; set; }
    public DateTime? LastPaymentStatusPullOnUtc { get; set; }
    public DateTime? LastInvoiceUploadOnUtc { get; set; }
    public byte[]? RowVersion { get; set; }
}

public sealed class SaveGoMmtConnectionSettingsCommand
{
    public Guid OtaConnectionId { get; set; }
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
    public byte[]? ExpectedRowVersion { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class GoMmtProductCandidateRecord
{
    public string CandidateType { get; set; } = "Room";
    public string? ExternalRoomTypeCode { get; set; }
    public string? ExternalRoomTypeName { get; set; }
    public string? ExternalRatePlanCode { get; set; }
    public string? ExternalRatePlanName { get; set; }
    public string? ExternalPackageCode { get; set; }
    public string? ExternalPackageName { get; set; }
    public string? ExternalMealPlanCode { get; set; }
    public string? ExternalInclusionCode { get; set; }
    public bool IsLinkedRate { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid? SuggestedRoomTypeId { get; set; }
    public Guid? SuggestedRatePlanId { get; set; }
}

public sealed class GoMmtHealthQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public string? Status { get; set; }
}

public sealed class GoMmtHealthSummaryRecord
{
    public Guid OtaConnectionId { get; set; }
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
    public int TotalCount { get; set; }
}

public sealed class GoMmtSettlementQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public string? BrandCode { get; set; }
    public string? SettlementStatus { get; set; }
    public string? Search { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
}

public sealed class GoMmtSettlementRecord
{
    public Guid OtaSettlementRecordId { get; set; }
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public int? OtaBookingBrandId { get; set; }
    public string? BrandCode { get; set; }
    public Guid? BookingId { get; set; }
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? PaymentCollectType { get; set; }
    public decimal? GrossAmount { get; set; }
    public decimal? CommissionAmount { get; set; }
    public decimal? TdsAmount { get; set; }
    public decimal? GstOnCommissionAmount { get; set; }
    public decimal? NetSettlementAmount { get; set; }
    public string SettlementStatus { get; set; } = "Pending";
    public string? BankReferenceNumber { get; set; }
    public DateOnly? SettlementDate { get; set; }
    public string? RawSettlementJson { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public byte[]? RowVersion { get; set; }
    public int TotalCount { get; set; }
}

public sealed class UpsertGoMmtSettlementCommand
{
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public int? OtaBookingBrandId { get; set; }
    public Guid? BookingId { get; set; }
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? PaymentCollectType { get; set; }
    public decimal? GrossAmount { get; set; }
    public decimal? CommissionAmount { get; set; }
    public decimal? TdsAmount { get; set; }
    public decimal? GstOnCommissionAmount { get; set; }
    public decimal? NetSettlementAmount { get; set; }
    public string SettlementStatus { get; set; } = "Pending";
    public string? BankReferenceNumber { get; set; }
    public DateOnly? SettlementDate { get; set; }
    public string? RawSettlementJson { get; set; }
}

public sealed class ReconcileGoMmtSettlementCommand
{
    public Guid OtaSettlementRecordId { get; set; }
    public string Action { get; set; } = "MarkReconciled";
    public decimal? SettledAmount { get; set; }
    public string? BankReferenceNumber { get; set; }
    public DateOnly? SettlementDate { get; set; }
    public string? Note { get; set; }
    public byte[]? ExpectedRowVersion { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class GoMmtInvoiceUploadQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public string? BrandCode { get; set; }
    public string? UploadStatus { get; set; }
    public string? Search { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
}

public sealed class GoMmtInvoiceUploadRecord
{
    public Guid OtaInvoiceUploadRecordId { get; set; }
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public int? OtaBookingBrandId { get; set; }
    public string? BrandCode { get; set; }
    public Guid BookingId { get; set; }
    public Guid? InvoiceId { get; set; }
    public string ExternalReservationId { get; set; } = string.Empty;
    public string UploadStatus { get; set; } = "Pending";
    public DateTime? UploadedOnUtc { get; set; }
    public Guid? UploadedBy { get; set; }
    public string? ProviderReferenceNumber { get; set; }
    public string? ErrorMessage { get; set; }
    public string? RawRequestJson { get; set; }
    public string? RawResponseJson { get; set; }
    public bool ManualTracking { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class UpsertGoMmtInvoiceUploadCommand
{
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public int? OtaBookingBrandId { get; set; }
    public Guid BookingId { get; set; }
    public Guid? InvoiceId { get; set; }
    public string ExternalReservationId { get; set; } = string.Empty;
    public string UploadStatus { get; set; } = "Pending";
    public string? ProviderReferenceNumber { get; set; }
    public string? ErrorMessage { get; set; }
    public string? RawRequestJson { get; set; }
    public string? RawResponseJson { get; set; }
}

public sealed class SaveGoMmtInvoiceUploadStatusCommand
{
    public Guid OtaInvoiceUploadRecordId { get; set; }
    public string UploadStatus { get; set; } = "Pending";
    public Guid? InvoiceId { get; set; }
    public string? ProviderReferenceNumber { get; set; }
    public string? ErrorMessage { get; set; }
    public string? RawRequestJson { get; set; }
    public string? RawResponseJson { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class OtaRoomTypeMappingRecord
{
    public Guid OtaRoomTypeMappingId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public string ExternalRoomTypeCode { get; set; } = string.Empty;
    public string? ExternalRoomTypeName { get; set; }
    public string? ExternalProductCode { get; set; }
    public string? ExternalProductName { get; set; }
    public Guid RoomTypeId { get; set; }
    public string? RoomTypeName { get; set; }
    public bool IsActive { get; set; }
    public DateTime? LastVerifiedOnUtc { get; set; }
}

public sealed class UpsertOtaRoomTypeMappingsCommand
{
    public Guid OtaConnectionId { get; set; }
    public Guid ActorId { get; set; }
    public IReadOnlyList<OtaRoomTypeMappingUpsertRecord> Mappings { get; set; } = Array.Empty<OtaRoomTypeMappingUpsertRecord>();
}

public sealed class OtaRoomTypeMappingUpsertRecord
{
    public string ExternalRoomTypeCode { get; set; } = string.Empty;
    public string? ExternalRoomTypeName { get; set; }
    public string? ExternalProductCode { get; set; }
    public string? ExternalProductName { get; set; }
    public Guid RoomTypeId { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class OtaRatePlanMappingRecord
{
    public Guid OtaRatePlanMappingId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid? OtaRoomTypeMappingId { get; set; }
    public Guid HotelId { get; set; }
    public string? ExternalRoomTypeCode { get; set; }
    public string ExternalRatePlanCode { get; set; } = string.Empty;
    public string? ExternalRatePlanName { get; set; }
    public string? ExternalProductCode { get; set; }
    public string? ExternalProductName { get; set; }
    public string? ExternalPackageCode { get; set; }
    public string? ExternalPackageName { get; set; }
    public string? ExternalMealPlanCode { get; set; }
    public string? ExternalInclusionCode { get; set; }
    public bool IsLinkedRate { get; set; }
    public string? LinkedRateRuleJson { get; set; }
    public Guid RatePlanId { get; set; }
    public string? RatePlanName { get; set; }
    public string? OccupancyCode { get; set; }
    public string PricingMode { get; set; } = "SellRate";
    public bool IsActive { get; set; }
    public DateTime? LastVerifiedOnUtc { get; set; }
}

public sealed class UpsertOtaRatePlanMappingsCommand
{
    public Guid OtaConnectionId { get; set; }
    public Guid ActorId { get; set; }
    public IReadOnlyList<OtaRatePlanMappingUpsertRecord> Mappings { get; set; } = Array.Empty<OtaRatePlanMappingUpsertRecord>();
}

public sealed class OtaRatePlanMappingUpsertRecord
{
    public string? ExternalRoomTypeCode { get; set; }
    public string ExternalRatePlanCode { get; set; } = string.Empty;
    public string? ExternalRatePlanName { get; set; }
    public string? ExternalProductCode { get; set; }
    public string? ExternalProductName { get; set; }
    public string? ExternalPackageCode { get; set; }
    public string? ExternalPackageName { get; set; }
    public string? ExternalMealPlanCode { get; set; }
    public string? ExternalInclusionCode { get; set; }
    public bool IsLinkedRate { get; set; }
    public string? LinkedRateRuleJson { get; set; }
    public Guid RatePlanId { get; set; }
    public string? OccupancyCode { get; set; }
    public string PricingMode { get; set; } = "SellRate";
    public bool IsActive { get; set; } = true;
}

public sealed class OtaMappingCompletenessRecord
{
    public Guid OtaConnectionId { get; set; }
    public bool HasActiveRoomMappings { get; set; }
    public bool HasActiveRateMappings { get; set; }
    public bool IsComplete => HasActiveRoomMappings && HasActiveRateMappings;
}

public sealed class OtaAriSettingsRecord
{
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public bool IsAriSyncEnabled { get; set; }
    public bool AutoSyncAvailability { get; set; } = true;
    public bool AutoSyncRates { get; set; } = true;
    public bool AutoSyncRestrictions { get; set; } = true;
    public int AriSyncDelaySeconds { get; set; } = 30;
    public int AriSyncHorizonDays { get; set; } = 365;
    public string? FullRefreshSchedule { get; set; }
    public int AriRetryMaxAttempts { get; set; } = 3;
    public string RateSyncMode { get; set; } = "SellRate";
    public string RestrictionSyncMode { get; set; } = "ProviderSupportedOnly";
    public bool SkipSourceOtaAfterOtaBookingImport { get; set; }
    public DateTime? LastSuccessfulSyncOnUtc { get; set; }
}

public sealed class SaveOtaAriSettingsCommand
{
    public Guid OtaConnectionId { get; set; }
    public bool AutoSyncAvailability { get; set; } = true;
    public bool AutoSyncRates { get; set; } = true;
    public bool AutoSyncRestrictions { get; set; } = true;
    public int AriSyncDelaySeconds { get; set; } = 30;
    public int AriSyncHorizonDays { get; set; } = 365;
    public string? FullRefreshSchedule { get; set; }
    public int AriRetryMaxAttempts { get; set; } = 3;
    public string RateSyncMode { get; set; } = "SellRate";
    public string RestrictionSyncMode { get; set; } = "ProviderSupportedOnly";
    public bool SkipSourceOtaAfterOtaBookingImport { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class OtaModificationSettingsRecord
{
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public bool AutoApplyLowRiskModifications { get; set; } = true;
    public bool AutoApplyMediumRiskModifications { get; set; }
    public bool AutoApplyHighRiskModifications { get; set; }
    public decimal? ModificationPriceToleranceAmount { get; set; }
    public decimal? ModificationPriceTolerancePercentage { get; set; }
    public bool RequireApprovalForDateChange { get; set; } = true;
    public bool RequireApprovalForRoomTypeChange { get; set; } = true;
    public bool RequireApprovalForPriceChange { get; set; } = true;
    public bool RequireApprovalForCheckedInBooking { get; set; } = true;
    public byte[]? RowVersion { get; set; }
}

public sealed class SaveOtaModificationSettingsCommand
{
    public Guid OtaConnectionId { get; set; }
    public bool AutoApplyLowRiskModifications { get; set; } = true;
    public bool AutoApplyMediumRiskModifications { get; set; }
    public bool AutoApplyHighRiskModifications { get; set; }
    public decimal? ModificationPriceToleranceAmount { get; set; }
    public decimal? ModificationPriceTolerancePercentage { get; set; }
    public bool RequireApprovalForDateChange { get; set; } = true;
    public bool RequireApprovalForRoomTypeChange { get; set; } = true;
    public bool RequireApprovalForPriceChange { get; set; } = true;
    public bool RequireApprovalForCheckedInBooking { get; set; } = true;
    public byte[]? ExpectedRowVersion { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class OtaSyncQueueRecord
{
    public Guid OtaSyncQueueId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string SyncType { get; set; } = "FullAri";
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string PayloadHash { get; set; } = string.Empty;
    public int Priority { get; set; } = 100;
    public string QueueStatus { get; set; } = "Pending";
    public int AttemptCount { get; set; }
    public int MaxAttempts { get; set; } = 3;
    public DateTime ScheduledOnUtc { get; set; }
    public DateTime? ProcessingStartedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }
    public string? LastErrorCode { get; set; }
    public string? LastErrorMessage { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public string? IdempotencyKey { get; set; }
    public string? PayloadScope { get; set; }
    public DateTime? DebounceUntilUtc { get; set; }
    public string? LockedBy { get; set; }
    public DateTime? LockExpiresOnUtc { get; set; }
    public string? ProviderBatchKey { get; set; }
    public string? LastProviderCorrelationId { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class QueueOtaSyncCommand
{
    public Guid OtaConnectionId { get; set; }
    public string SyncType { get; set; } = "FullAri";
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string PayloadHash { get; set; } = string.Empty;
    public int Priority { get; set; } = 100;
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public string? IdempotencyKey { get; set; }
    public string? PayloadScope { get; set; }
    public DateTime? DebounceUntilUtc { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class QueueOtaAriSyncCommand
{
    public Guid OtaConnectionId { get; set; }
    public string SyncType { get; set; } = "Availability";
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string PayloadHash { get; set; } = string.Empty;
    public int Priority { get; set; } = 100;
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public string? IdempotencyKey { get; set; }
    public string? PayloadScope { get; set; }
    public DateTime? DebounceUntilUtc { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class OtaSyncQueueQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public string? QueueStatus { get; set; }
    public string? SyncType { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
}

public sealed class ClaimOtaSyncQueueCommand
{
    public int BatchSize { get; set; } = 10;
    public DateTime NowUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CompleteOtaSyncQueueCommand
{
    public Guid OtaSyncQueueId { get; set; }
    public string SyncStatus { get; set; } = "Success";
    public string? ProviderCorrelationId { get; set; }
}

public sealed class FailOtaSyncQueueCommand
{
    public Guid OtaSyncQueueId { get; set; }
    public string ErrorCode { get; set; } = "OTA_SYNC_FAILED";
    public string ErrorMessage { get; set; } = string.Empty;
    public bool Retryable { get; set; } = true;
    public DateTime NowUtc { get; set; } = DateTime.UtcNow;
}

public sealed class RecordOtaSyncLogCommand
{
    public Guid? OtaSyncQueueId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public int AttemptNumber { get; set; }
    public string? RequestPayload { get; set; }
    public string? ResponsePayload { get; set; }
    public int? HttpStatusCode { get; set; }
    public string? ProviderErrorCode { get; set; }
    public string? ProviderErrorMessage { get; set; }
    public string SyncStatus { get; set; } = "Skipped";
    public DateTime StartedOnUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedOnUtc { get; set; }
    public int? DurationMs { get; set; }
    public string? CorrelationId { get; set; }
}

public sealed class OtaSyncLogRecord
{
    public Guid OtaSyncLogId { get; set; }
    public Guid? OtaSyncQueueId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public int AttemptNumber { get; set; }
    public string? RequestPayload { get; set; }
    public string? ResponsePayload { get; set; }
    public int? HttpStatusCode { get; set; }
    public string? ProviderErrorCode { get; set; }
    public string? ProviderErrorMessage { get; set; }
    public string SyncStatus { get; set; } = "Skipped";
    public DateTime StartedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }
    public int? DurationMs { get; set; }
    public string? CorrelationId { get; set; }
    public int TotalCount { get; set; }
}

public sealed class OtaSyncLogQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public string? SyncStatus { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
}

public sealed class OtaWebhookEventRecord
{
    public Guid OtaWebhookEventId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public Guid? HotelId { get; set; }
    public string? EventId { get; set; }
    public string EventType { get; set; } = "Unknown";
    public string? ExternalReservationId { get; set; }
    public string RawPayload { get; set; } = string.Empty;
    public string? HeadersJson { get; set; }
    public string? SignatureHeader { get; set; }
    public bool IsSignatureVerified { get; set; }
    public string ProcessingStatus { get; set; } = "Received";
    public DateTime ReceivedOnUtc { get; set; }
    public DateTime? ProcessedOnUtc { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public string? PayloadHash { get; set; }
    public string? CorrelationId { get; set; }
    public bool IsDuplicate { get; set; }
}

public sealed class RecordOtaWebhookEventCommand
{
    public Guid? OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public Guid? HotelId { get; set; }
    public string? EventId { get; set; }
    public string EventType { get; set; } = "Unknown";
    public string? ExternalReservationId { get; set; }
    public string RawPayload { get; set; } = string.Empty;
    public string? HeadersJson { get; set; }
    public string? SignatureHeader { get; set; }
    public bool IsSignatureVerified { get; set; }
    public string PayloadHash { get; set; } = string.Empty;
    public string? CorrelationId { get; set; }
}

public sealed class MarkOtaWebhookEventCommand
{
    public Guid OtaWebhookEventId { get; set; }
    public string ProcessingStatus { get; set; } = "Processed";
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class OtaReservationImportRecord
{
    public Guid OtaReservationImportId { get; set; }
    public Guid? OtaWebhookEventId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string ReservationAction { get; set; } = "Create";
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? ExternalReservationCode { get; set; }
    public int? OtaBookingBrandId { get; set; }
    public string? BrandCode { get; set; }
    public string? ExternalRoomTypeCode { get; set; }
    public string? ExternalRatePlanCode { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckoutDate { get; set; }
    public string? GuestName { get; set; }
    public string? GuestEmail { get; set; }
    public string? GuestMobile { get; set; }
    public int? Adults { get; set; }
    public int? Children { get; set; }
    public decimal? TotalAmount { get; set; }
    public decimal? CommissionAmount { get; set; }
    public decimal? ReferenceSellAmount { get; set; }
    public decimal? NetInclusiveAmount { get; set; }
    public string? AgodaPriceJson { get; set; }
    public decimal? GrossAmount { get; set; }
    public decimal? NetAmount { get; set; }
    public decimal? TaxOnCommissionAmount { get; set; }
    public string? ExpediaBusinessModel { get; set; }
    public string? VirtualCardStatus { get; set; }
    public string? VirtualCardTokenReference { get; set; }
    public string? MaskedCardNumber { get; set; }
    public DateTime? VirtualCardActivationDate { get; set; }
    public DateTime? VirtualCardExpiryDate { get; set; }
    public string ProviderConfirmationStatus { get; set; } = "NotRequired";
    public string? ProviderConfirmationNumber { get; set; }
    public DateTime? ProviderConfirmedOnUtc { get; set; }
    public string? ProviderConfirmationError { get; set; }
    public string? GoMmtBookingVoucherUrl { get; set; }
    public string? GoMmtPaymentStatus { get; set; }
    public string? GoMmtCustomerPaymentStatus { get; set; }
    public string? GoMmtInvoiceStatus { get; set; }
    public bool IsMyBizBooking { get; set; }
    public bool IsMyPartnerBooking { get; set; }
    public string? GoMmtRawPaymentJson { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string? PaymentCollectType { get; set; }
    public string ImportStatus { get; set; } = "Received";
    public string? NeedsReviewReason { get; set; }
    public Guid? LinkedBookingId { get; set; }
    public DateTime? ProcessedOnUtc { get; set; }
    public string? RawPayloadJson { get; set; }
    public string? NormalizedPayloadJson { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class UpsertOtaReservationImportCommand
{
    public Guid? OtaWebhookEventId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ReservationAction { get; set; } = "Create";
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? ExternalReservationCode { get; set; }
    public int? OtaBookingBrandId { get; set; }
    public string? ExternalRoomTypeCode { get; set; }
    public string? ExternalRatePlanCode { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckoutDate { get; set; }
    public string? GuestName { get; set; }
    public string? GuestEmail { get; set; }
    public string? GuestMobile { get; set; }
    public int? Adults { get; set; }
    public int? Children { get; set; }
    public decimal? TotalAmount { get; set; }
    public decimal? CommissionAmount { get; set; }
    public decimal? ReferenceSellAmount { get; set; }
    public decimal? NetInclusiveAmount { get; set; }
    public string? AgodaPriceJson { get; set; }
    public decimal? GrossAmount { get; set; }
    public decimal? NetAmount { get; set; }
    public decimal? TaxOnCommissionAmount { get; set; }
    public string? ExpediaBusinessModel { get; set; }
    public string? VirtualCardStatus { get; set; }
    public string? VirtualCardTokenReference { get; set; }
    public string? MaskedCardNumber { get; set; }
    public DateTime? VirtualCardActivationDate { get; set; }
    public DateTime? VirtualCardExpiryDate { get; set; }
    public string ProviderConfirmationStatus { get; set; } = "NotRequired";
    public string? ProviderConfirmationNumber { get; set; }
    public DateTime? ProviderConfirmedOnUtc { get; set; }
    public string? ProviderConfirmationError { get; set; }
    public string? GoMmtBookingVoucherUrl { get; set; }
    public string? GoMmtPaymentStatus { get; set; }
    public string? GoMmtCustomerPaymentStatus { get; set; }
    public string? GoMmtInvoiceStatus { get; set; }
    public bool IsMyBizBooking { get; set; }
    public bool IsMyPartnerBooking { get; set; }
    public string? GoMmtRawPaymentJson { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string? PaymentCollectType { get; set; }
    public string ImportStatus { get; set; } = "Received";
    public string? NeedsReviewReason { get; set; }
    public Guid? LinkedBookingId { get; set; }
    public string? RawPayloadJson { get; set; }
    public string? NormalizedPayloadJson { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class OtaReservationImportQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public string? ImportStatus { get; set; }
    public string? Search { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
}

public sealed class SaveExpediaReservationConfirmationCommand
{
    public Guid OtaReservationImportId { get; set; }
    public string ProviderConfirmationStatus { get; set; } = "Confirmed";
    public string? ProviderConfirmationNumber { get; set; }
    public DateTime? ProviderConfirmedOnUtc { get; set; }
    public string? ProviderConfirmationError { get; set; }
}

public sealed class MarkOtaReservationImportCommand
{
    public Guid OtaReservationImportId { get; set; }
    public string ImportStatus { get; set; } = "Processed";
    public string? NeedsReviewReason { get; set; }
    public Guid? LinkedBookingId { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class OtaBookingReferenceRecord
{
    public Guid OtaBookingReferenceId { get; set; }
    public Guid BookingId { get; set; }
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public int? OtaBookingBrandId { get; set; }
    public string? BrandCode { get; set; }
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? ExternalReservationCode { get; set; }
    public DateTime? LastExternalModifiedOnUtc { get; set; }
    public string? LastExternalMessageId { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class OtaCurrentBookingSnapshotRecord
{
    public Guid BookingId { get; set; }
    public Guid HotelId { get; set; }
    public string? BookingNumber { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckoutDate { get; set; }
    public Guid? RoomTypeId { get; set; }
    public string? RoomTypeName { get; set; }
    public Guid? RatePlanId { get; set; }
    public string? RatePlanName { get; set; }
    public string? ExternalRoomTypeCode { get; set; }
    public string? ExternalRatePlanCode { get; set; }
    public int? Adults { get; set; }
    public int? Children { get; set; }
    public string? GuestName { get; set; }
    public string? GuestEmail { get; set; }
    public string? GuestMobile { get; set; }
    public decimal? TotalAmount { get; set; }
    public decimal? TaxAmount { get; set; }
    public string? CurrencyCode { get; set; }
    public string? PaymentCollectType { get; set; }
    public string? SpecialRequest { get; set; }
    public string? CancellationPolicyCode { get; set; }
    public string? BookingStatus { get; set; }
}

public sealed class CreateOtaBookingReferenceCommand
{
    public Guid BookingId { get; set; }
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public int? OtaBookingBrandId { get; set; }
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? ExternalReservationCode { get; set; }
}

public sealed class UpdateOtaBookingReferenceVersionCommand
{
    public Guid OtaConnectionId { get; set; }
    public string ExternalReservationId { get; set; } = string.Empty;
    public DateTime? LastExternalModifiedOnUtc { get; set; }
    public string? LastExternalMessageId { get; set; }
}

public sealed class OtaModificationReviewQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public string? ReviewStatus { get; set; }
    public string? RiskLevel { get; set; }
    public string? Search { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
}

public sealed class OtaModificationReviewRecord
{
    public Guid OtaModificationReviewId { get; set; }
    public Guid OtaReservationImportId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string? OtaChannelName { get; set; }
    public Guid? BookingId { get; set; }
    public string? BookingNumber { get; set; }
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? ExternalReservationCode { get; set; }
    public string? ExternalMessageId { get; set; }
    public DateTime? ExternalModifiedOnUtc { get; set; }
    public string ModificationType { get; set; } = "Unknown";
    public string RiskLevel { get; set; } = "Low";
    public string ReviewStatus { get; set; } = "Received";
    public bool CanAutoApply { get; set; }
    public bool RequiresApproval { get; set; } = true;
    public string? CurrentBookingSnapshotJson { get; set; }
    public string? OtaModifiedSnapshotJson { get; set; }
    public string? ImpactSummaryJson { get; set; }
    public string? ValidationStatus { get; set; }
    public string? ValidationErrorsJson { get; set; }
    public Guid? ReviewedBy { get; set; }
    public DateTime? ReviewedOnUtc { get; set; }
    public string? ReviewRemarks { get; set; }
    public Guid? AppliedBy { get; set; }
    public DateTime? AppliedOnUtc { get; set; }
    public string? ApplyErrorMessage { get; set; }
    public byte[]? RowVersion { get; set; }
    public string? RawPayloadJson { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class UpsertOtaModificationReviewCommand
{
    public Guid? OtaModificationReviewId { get; set; }
    public Guid OtaReservationImportId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public Guid? BookingId { get; set; }
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? ExternalReservationCode { get; set; }
    public string? ExternalMessageId { get; set; }
    public DateTime? ExternalModifiedOnUtc { get; set; }
    public string ModificationType { get; set; } = "Unknown";
    public string RiskLevel { get; set; } = "Low";
    public string ReviewStatus { get; set; } = "Received";
    public bool CanAutoApply { get; set; }
    public bool RequiresApproval { get; set; } = true;
    public string? CurrentBookingSnapshotJson { get; set; }
    public string? OtaModifiedSnapshotJson { get; set; }
    public string? ImpactSummaryJson { get; set; }
    public string? ValidationStatus { get; set; }
    public string? ValidationErrorsJson { get; set; }
    public string? RawPayloadJson { get; set; }
}

public sealed class OtaModificationChangeRecord
{
    public Guid OtaModificationChangeId { get; set; }
    public Guid OtaModificationReviewId { get; set; }
    public string ChangeGroup { get; set; } = "Other";
    public string FieldName { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string ChangeSeverity { get; set; } = "Low";
    public bool RequiresInventoryRecheck { get; set; }
    public bool RequiresRateRecalculation { get; set; }
    public bool RequiresPaymentUpdate { get; set; }
    public bool RequiresGuestReview { get; set; }
    public string ApplyStatus { get; set; } = "Pending";
    public string? ApplyMessage { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class OtaModificationStatusHistoryRecord
{
    public Guid Id { get; set; }
    public Guid OtaModificationReviewId { get; set; }
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? Remarks { get; set; }
    public Guid? ChangedBy { get; set; }
    public DateTime ChangedOnUtc { get; set; }
}

public sealed class AddOtaModificationStatusHistoryCommand
{
    public Guid OtaModificationReviewId { get; set; }
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? Remarks { get; set; }
    public Guid? ChangedBy { get; set; }
}

public sealed class MarkOtaModificationReviewCommand
{
    public Guid OtaModificationReviewId { get; set; }
    public string ReviewStatus { get; set; } = "Compared";
    public string? ValidationStatus { get; set; }
    public string? ValidationErrorsJson { get; set; }
    public Guid? ReviewedBy { get; set; }
    public string? ReviewRemarks { get; set; }
    public Guid? AppliedBy { get; set; }
    public string? ApplyErrorMessage { get; set; }
    public byte[]? ExpectedRowVersion { get; set; }
}

public sealed class ApplyOtaModificationToBookingCommand
{
    public Guid OtaModificationReviewId { get; set; }
    public Guid BookingId { get; set; }
    public Guid HotelId { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckoutDate { get; set; }
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public int? Adults { get; set; }
    public int? Children { get; set; }
    public decimal? TotalAmount { get; set; }
    public decimal? TaxAmount { get; set; }
    public string? CurrencyCode { get; set; }
    public string? PaymentCollectType { get; set; }
    public string? SpecialRequest { get; set; }
    public string? OldValueJson { get; set; }
    public string? NewValueJson { get; set; }
    public string? Remarks { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class OtaNeedsReviewRecord
{
    public Guid NeedsReviewItemId { get; set; }
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid OtaReservationImportId { get; set; }
    public string ReviewReason { get; set; } = string.Empty;
    public string? SuggestedAction { get; set; }
    public string ReviewStatus { get; set; } = "Open";
    public Guid? AssignedToUserId { get; set; }
    public string? ResolutionAction { get; set; }
    public string? ResolutionNote { get; set; }
    public Guid? ResolvedBy { get; set; }
    public DateTime? ResolvedOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class CreateOtaNeedsReviewCommand
{
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid OtaReservationImportId { get; set; }
    public string ReviewReason { get; set; } = string.Empty;
    public string? SuggestedAction { get; set; }
}

public sealed class OtaNeedsReviewQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public string? ReviewStatus { get; set; }
}

public sealed class ResolveOtaNeedsReviewCommand
{
    public Guid NeedsReviewItemId { get; set; }
    public Guid? OtaReservationImportId { get; set; }
    public string ResolutionAction { get; set; } = "MarkResolved";
    public string? ResolutionNote { get; set; }
    public Guid? BookingId { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class OtaErrorLogRecord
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
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public bool IsResolved { get; set; }
    public Guid? ResolvedBy { get; set; }
    public DateTime? ResolvedOnUtc { get; set; }
    public string? ResolutionNote { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class OtaErrorQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public string? ErrorSource { get; set; }
    public string? ErrorCode { get; set; }
    public string? ChannelCode { get; set; }
    public string? Search { get; set; }
    public string? Severity { get; set; }
    public bool? IsResolved { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
}

public sealed class ResolveOtaErrorCommand
{
    public Guid OtaErrorLogId { get; set; }
    public Guid ActorId { get; set; }
    public string ResolutionNote { get; set; } = string.Empty;
}

public sealed class OtaDashboardSummaryRecord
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

public sealed class OtaModificationReportQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public string? ReviewStatus { get; set; }
    public string? RiskLevel { get; set; }
    public Guid? AppliedBy { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
    public string? Search { get; set; }
}

public sealed class OtaModificationReportRowRecord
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
    public string? GuestName { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckoutDate { get; set; }
    public decimal? FinancialImpactAmount { get; set; }
    public string? ImpactSummary { get; set; }
    public Guid? AppliedBy { get; set; }
    public DateTime? AppliedOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class OtaReconciliationRunRecord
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
    public int TotalCount { get; set; }
}

public sealed class CreateOtaReconciliationRunCommand
{
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public string RunType { get; set; } = "BookingReference";
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? SummaryJson { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class OtaReconciliationQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public string? RunStatus { get; set; }
}

public sealed class RecordOtaErrorCommand
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public int? OtaChannelId { get; set; }
    public string ErrorSource { get; set; } = "Unknown";
    public string Severity { get; set; } = "Error";
    public string? ErrorCode { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
}

public sealed class RecordOtaAriValidationErrorCommand
{
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string ErrorCode { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}

public sealed class OtaAriValidationErrorRecord
{
    public Guid OtaAriValidationErrorId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string ErrorCode { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public string ResolutionStatus { get; set; } = "Open";
    public Guid? ResolvedBy { get; set; }
    public DateTime? ResolvedOnUtc { get; set; }
    public string? ResolutionRemarks { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class OtaAriValidationErrorQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public string? ResolutionStatus { get; set; }
}

public sealed class ResolveOtaAriValidationErrorCommand
{
    public Guid OtaAriValidationErrorId { get; set; }
    public string ResolutionStatus { get; set; } = "Resolved";
    public string? ResolutionRemarks { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class UpsertOtaAriSyncStateCommand
{
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public DateOnly InventoryDate { get; set; }
    public int? LastPushedRoomsToSell { get; set; }
    public decimal? LastPushedRateAmount { get; set; }
    public bool? LastPushedStopSell { get; set; }
    public bool? LastPushedClosedToArrival { get; set; }
    public bool? LastPushedClosedToDeparture { get; set; }
    public int? LastPushedMinimumStay { get; set; }
    public int? LastPushedMaximumStay { get; set; }
    public string? LastPayloadHash { get; set; }
    public bool IsSuccess { get; set; } = true;
    public string? LastError { get; set; }
}

public sealed class OtaAriMatrixQuery
{
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public bool MismatchOnly { get; set; }
}

public sealed class OtaAriMatrixRowRecord
{
    public DateOnly Date { get; set; }
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public Guid? RatePlanId { get; set; }
    public string? RatePlanName { get; set; }
    public int? PmsRoomsToSell { get; set; }
    public int? LastPushedRoomsToSell { get; set; }
    public decimal? PmsRateAmount { get; set; }
    public decimal? LastPushedRateAmount { get; set; }
    public bool? StopSell { get; set; }
    public bool? LastPushedStopSell { get; set; }
    public string? LastSyncStatus { get; set; }
    public DateTime? LastSyncTimeUtc { get; set; }
    public bool HasMismatch { get; set; }
}

public sealed class OtaGoLiveChecklistQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public int? OtaChannelId { get; set; }
    public string? ChannelCode { get; set; }
    public string? Environment { get; set; }
    public string? ChecklistStatus { get; set; }
    public string? Search { get; set; }
}

public sealed class OtaGoLiveChecklistRecord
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
    public int TotalCount { get; set; }
}

public sealed class CreateOtaGoLiveChecklistCommand
{
    public Guid OtaConnectionId { get; set; }
    public string? Notes { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class OtaGoLiveChecklistItemRecord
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

public sealed class UpsertOtaGoLiveChecklistItemCommand
{
    public Guid ChecklistId { get; set; }
    public string ItemCode { get; set; } = string.Empty;
    public string Category { get; set; } = "Configuration";
    public string Requirement { get; set; } = string.Empty;
    public bool IsRequired { get; set; } = true;
    public string ItemStatus { get; set; } = "Pending";
    public string? Evidence { get; set; }
    public string? FailureReason { get; set; }
    public int SortOrder { get; set; } = 100;
}

public sealed class UpdateOtaGoLiveChecklistStatusCommand
{
    public Guid ChecklistId { get; set; }
    public string ChecklistStatus { get; set; } = "Draft";
    public int? ReadinessScore { get; set; }
    public Guid? ApprovedBy { get; set; }
    public DateTime? ApprovedOnUtc { get; set; }
    public DateTime? LiveOnUtc { get; set; }
    public DateTime? SuspendedOnUtc { get; set; }
    public DateTime? DisabledOnUtc { get; set; }
    public string? Notes { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class OtaGoLiveHistoryRecord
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

public sealed class AddOtaGoLiveHistoryCommand
{
    public Guid ChecklistId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? FromStatus { get; set; }
    public string? ToStatus { get; set; }
    public string? Note { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class OtaTestScenarioQuery
{
    public string? ChannelCode { get; set; }
    public string? Category { get; set; }
    public bool ActiveOnly { get; set; } = true;
}

public sealed class OtaTestScenarioRecord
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

public sealed class OtaTestScenarioRunQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public Guid? OtaTestScenarioId { get; set; }
    public string? RunStatus { get; set; }
}

public sealed class OtaTestScenarioRunRecord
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
    public int TotalCount { get; set; }
}

public sealed class CreateOtaTestScenarioRunCommand
{
    public Guid OtaTestScenarioId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public string RunStatus { get; set; } = "Running";
    public string? RequestPayload { get; set; }
    public Guid ExecutedBy { get; set; }
}

public sealed class UpdateOtaTestScenarioRunCommand
{
    public Guid OtaTestScenarioRunId { get; set; }
    public string RunStatus { get; set; } = "Passed";
    public string? ResponsePayload { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ProviderCorrelationId { get; set; }
}

public sealed class OtaConnectionHealthQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public int? OtaChannelId { get; set; }
    public string? ChannelCode { get; set; }
    public string? HealthStatus { get; set; }
    public string? Search { get; set; }
}

public sealed class OtaConnectionHealthSnapshotRecord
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
    public int TotalCount { get; set; }
}

public sealed class CreateOtaConnectionHealthSnapshotCommand
{
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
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
}

public sealed class OtaMonitoringDashboardRecord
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

public sealed class OtaOperationalAlertQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public int? OtaChannelId { get; set; }
    public string? ChannelCode { get; set; }
    public string? AlertStatus { get; set; }
    public string? Severity { get; set; }
    public string? AlertType { get; set; }
    public string? Search { get; set; }
}

public sealed class OtaOperationalAlertRecord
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
    public int TotalCount { get; set; }
}

public sealed class OtaOperationalAlertRecipientRecord
{
    public Guid OtaOperationalAlertRecipientId { get; set; }
    public Guid HotelId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public string RecipientType { get; set; } = "User";
    public Guid? UserId { get; set; }
    public string? RecipientAddress { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class UpsertOtaOperationalAlertCommand
{
    public Guid? OtaOperationalAlertId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public Guid? HotelId { get; set; }
    public int? OtaChannelId { get; set; }
    public string AlertType { get; set; } = "Operational";
    public string Severity { get; set; } = "Warning";
    public string AlertStatus { get; set; } = "Open";
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
}

public sealed class UpdateOtaOperationalAlertStatusCommand
{
    public Guid OtaOperationalAlertId { get; set; }
    public string AlertStatus { get; set; } = "Acknowledged";
    public Guid ActorId { get; set; }
    public string? ResolutionNote { get; set; }
}

public sealed class OtaSupportActionRecord
{
    public Guid OtaSupportActionId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string ActionStatus { get; set; } = "Queued";
    public string? RequestJson { get; set; }
    public string? ResultJson { get; set; }
    public string? ErrorMessage { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }
}

public sealed class RecordOtaSupportActionCommand
{
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string ActionStatus { get; set; } = "Queued";
    public string? RequestJson { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class UpdateOtaSupportActionCommand
{
    public Guid OtaSupportActionId { get; set; }
    public string ActionStatus { get; set; } = "Completed";
    public string? ResultJson { get; set; }
    public string? ErrorMessage { get; set; }
}
