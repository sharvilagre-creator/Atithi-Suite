using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.Distribution;

internal sealed class FakeOtaConnectionService : IOtaConnectionService
{
    public Guid ConnectionId { get; } = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public bool MissingAriSettings { get; set; }
    public OtaApiResponse<OtaAriSettingsResponse>? SaveAriSettingsResponse { get; set; }
    public bool MissingModificationSettings { get; set; }
    public OtaApiResponse<OtaModificationSettingsResponse>? SaveModificationSettingsResponse { get; set; }
    public OtaProviderTestConnectionResultDto? TestConnectionResult { get; set; }

    public Task<IReadOnlyList<OtaChannelDto>> ListChannelsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaChannelDto>>([new() { OtaChannelId = 1, ChannelCode = "BOOKING_COM", ChannelName = "Booking.com" }]);

    public Task<OtaPagedResult<OtaConnectionDto>> ListConnectionsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaConnectionDto> { Items = [Connection()], TotalCount = 1, Page = 1, PageSize = 25 });

    public Task<OtaConnectionDto?> GetConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<OtaConnectionDto?>(Connection());

    public Task<OtaApiResponse<OtaConnectionDto>> SaveConnectionAsync(Guid? connectionId, OtaConnectionSaveRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<OtaConnectionDto> { Success = true, Message = "Saved", Data = Connection() });

    public Task<OtaProviderTestConnectionResultDto> TestConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult(TestConnectionResult ?? new OtaProviderTestConnectionResultDto { Success = true, Status = "Ready", Message = "Ready" });

    public Task<OtaAriSettingsResponse?> GetAriSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<OtaAriSettingsResponse?>(MissingAriSettings ? null : AriSettings(connectionId));

    public Task<OtaApiResponse<OtaAriSettingsResponse>> SaveAriSettingsAsync(Guid connectionId, OtaAriSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(SaveAriSettingsResponse ?? new OtaApiResponse<OtaAriSettingsResponse> { Success = true, Message = "Saved", Data = AriSettings(connectionId) });

    public Task<OtaModificationSettingsResponse?> GetModificationSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<OtaModificationSettingsResponse?>(MissingModificationSettings ? null : ModificationSettings(connectionId));

    public Task<OtaApiResponse<OtaModificationSettingsResponse>> SaveModificationSettingsAsync(Guid connectionId, OtaModificationSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(SaveModificationSettingsResponse ?? new OtaApiResponse<OtaModificationSettingsResponse> { Success = true, Message = "Saved", Data = ModificationSettings(connectionId) });

    public Task<IReadOnlyList<OtaRoomTypeMappingDto>> ListRoomTypeMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaRoomTypeMappingDto>>([new() { OtaConnectionId = connectionId, ExternalRoomTypeCode = "DLX", RoomTypeId = Guid.NewGuid(), IsActive = true }]);

    public Task<IReadOnlyList<OtaRatePlanMappingDto>> ListRatePlanMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaRatePlanMappingDto>>([new() { OtaConnectionId = connectionId, ExternalRatePlanCode = "BAR", RatePlanId = Guid.NewGuid(), IsActive = true }]);

    public Task<OtaApiResponse<IReadOnlyList<OtaRoomTypeMappingDto>>> UpsertRoomTypeMappingsAsync(Guid connectionId, OtaRoomMappingBatchRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<IReadOnlyList<OtaRoomTypeMappingDto>> { Success = true, Message = "Saved", Data = [new() { OtaConnectionId = connectionId, ExternalRoomTypeCode = "DLX", RoomTypeId = Guid.NewGuid(), IsActive = true }] });

    public Task<OtaApiResponse<IReadOnlyList<OtaRatePlanMappingDto>>> UpsertRatePlanMappingsAsync(Guid connectionId, OtaRateMappingBatchRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<IReadOnlyList<OtaRatePlanMappingDto>> { Success = true, Message = "Saved", Data = [new() { OtaConnectionId = connectionId, ExternalRatePlanCode = "BAR", RatePlanId = Guid.NewGuid(), IsActive = true }] });

    public Task<OtaMappingCompletenessRecord> GetMappingCompletenessAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaMappingCompletenessRecord { OtaConnectionId = connectionId, HasActiveRoomMappings = true, HasActiveRateMappings = true });

    private OtaConnectionDto Connection() => new()
    {
        OtaConnectionId = ConnectionId,
        HotelId = Guid.NewGuid(),
        OtaChannelId = 1,
        ChannelCode = "BOOKING_COM",
        ChannelName = "Booking.com",
        ExternalHotelCode = "H100",
        Environment = "Sandbox",
        ConnectionName = "Booking.com Sandbox",
        Status = "Active",
        RetryMaxAttempts = 3,
        CreatedOnUtc = DateTime.UtcNow
    };

    private static OtaAriSettingsResponse AriSettings(Guid connectionId) => new()
    {
        ConnectionId = connectionId,
        HotelId = Guid.NewGuid(),
        OtaChannelId = 1,
        ChannelCode = "BOOKING_COM",
        Status = "Active",
        AutoSyncAvailability = true,
        AutoSyncRates = true,
        AutoSyncRestrictions = true,
        SyncDelaySeconds = 30,
        SyncHorizonDays = 365,
        RetryMaxAttempts = 3,
        RateSyncMode = "SellRate",
        RestrictionSyncMode = "ProviderSupportedOnly"
    };

    private static OtaModificationSettingsResponse ModificationSettings(Guid connectionId) => new()
    {
        ConnectionId = connectionId,
        HotelId = Guid.NewGuid(),
        OtaChannelId = 1,
        ChannelCode = "BOOKING_COM",
        Status = "Active",
        AutoApplyLowRiskModifications = true,
        AutoApplyMediumRiskModifications = false,
        AutoApplyHighRiskModifications = false,
        RequireApprovalForDateChange = true,
        RequireApprovalForRoomTypeChange = true,
        RequireApprovalForPriceChange = true,
        RequireApprovalForCheckedInBooking = true
    };
}

internal sealed class FakeExpediaIntegrationService : IExpediaIntegrationService
{
    public bool SettingsFound { get; set; } = true;
    public bool SaveSucceeds { get; set; } = true;
    public string SaveMessage { get; set; } = "Saved";
    public bool ProductFetchSucceeds { get; set; } = true;
    public bool PullSucceeds { get; set; } = true;
    public string PullMessage { get; set; } = "Pulled";
    public bool ConfirmSucceeds { get; set; } = true;
    public string ConfirmationStatus { get; set; } = "Confirmed";
    public string ConfirmationMessage { get; set; } = "Confirmed";
    public int DuplicateCount { get; set; }
    public int FetchedCount { get; set; } = 1;

    public Task<ExpediaConnectionSettingsResponse?> GetSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<ExpediaConnectionSettingsResponse?>(SettingsFound ? Settings(connectionId) : null);

    public Task<OtaApiResponse<ExpediaConnectionSettingsResponse>> SaveSettingsAsync(Guid connectionId, ExpediaConnectionSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<ExpediaConnectionSettingsResponse>
        {
            Success = SaveSucceeds,
            Message = SaveSucceeds ? SaveMessage : SaveMessage,
            Data = SaveSucceeds ? Settings(connectionId) : null
        });

    public Task<OtaApiResponse<ExpediaProductFetchResponse>> FetchProductsAsync(Guid connectionId, ExpediaProductFetchRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<ExpediaProductFetchResponse>
        {
            Success = ProductFetchSucceeds,
            Message = ProductFetchSucceeds ? "Fetched" : "Expedia Product API is disabled.",
            Data = ProductFetchSucceeds
                ? new ExpediaProductFetchResponse
                {
                    ProviderCorrelationId = "expedia-product-1",
                    Items = [new() { ExternalProductCode = "EXP100-DLX-BAR", ExternalRoomTypeCode = "DLX", ExternalRatePlanCode = "BAR", RateTransmissionType = "NetRate" }]
                }
                : null
        });

    public Task<OtaApiResponse<ExpediaReservationPullResponse>> PullReservationsAsync(Guid connectionId, ExpediaReservationPullRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<ExpediaReservationPullResponse>
        {
            Success = PullSucceeds,
            Message = PullMessage,
            Data = PullSucceeds
                ? new ExpediaReservationPullResponse
                {
                    FetchedCount = FetchedCount,
                    DuplicateCount = DuplicateCount,
                    PullWindowFromUtc = request.FromUtc,
                    PullWindowToUtc = request.ToUtc,
                    ProviderCorrelationId = "expedia-pull-1"
                }
                : null
        });

    public Task<OtaApiResponse<ExpediaReservationConfirmationResponse>> ConfirmReservationAsync(Guid importId, ExpediaReservationConfirmationRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<ExpediaReservationConfirmationResponse>
        {
            Success = ConfirmSucceeds,
            Message = ConfirmationMessage,
            Data = ConfirmSucceeds
                ? new ExpediaReservationConfirmationResponse
                {
                    ReservationImportId = importId,
                    ProviderConfirmationStatus = ConfirmationStatus,
                    ProviderConfirmationNumber = request.ProviderConfirmationNumber,
                    ProviderConfirmedOnUtc = ConfirmationStatus.Equals("Confirmed", StringComparison.OrdinalIgnoreCase) ? DateTime.UtcNow : null,
                    ProviderConfirmationError = ConfirmationStatus.Equals("Failed", StringComparison.OrdinalIgnoreCase) ? ConfirmationMessage : null,
                    ProviderCorrelationId = "expedia-confirm-1"
                }
                : null
        });

    public Task<ExpediaHealthPage> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new ExpediaHealthPage
        {
            Items =
            [
                new()
                {
                    ConnectionId = Guid.NewGuid(),
                    HotelId = Guid.NewGuid(),
                    ProviderMode = "EXPEDIA_CONNECT",
                    ReservationManagementMode = "BookingNotification",
                    CredentialStatus = "Configured",
                    MappingStatus = "Complete",
                    FailedSyncCount = 1,
                    ConfirmationFailureCount = 1,
                    NeedsReviewCount = 1
                }
            ],
            TotalCount = 1
        });

    private static ExpediaConnectionSettingsResponse Settings(Guid connectionId) => new()
    {
        ConnectionId = connectionId,
        HotelId = Guid.NewGuid(),
        OtaChannelId = 3,
        ChannelCode = "EXPEDIA",
        ProviderMode = "EXPEDIA_CONNECT",
        ReservationManagementMode = "BookingNotification",
        ExternalHotelCode = "EXP100",
        ApiBaseUrl = "https://sandbox.expediaconnect.com",
        CredentialReference = "configured",
        WebhookSecretReference = "configured",
        ProductApiEnabled = true,
        AvailabilitySyncEnabled = true,
        RateSyncEnabled = true,
        RestrictionSyncEnabled = true,
        BookingImportEnabled = true,
        RateTransmissionType = "NetRate",
        BookingPollingIntervalMinutes = 5,
        CredentialStatus = new ExpediaCredentialStatusResponse
        {
            Status = "Configured",
            CredentialReferenceConfigured = true,
            WebhookSecretConfigured = true
        }
    };
}

internal sealed class FakeGoMmtIntegrationService : IGoMmtIntegrationService
{
    public bool SettingsFound { get; set; } = true;
    public bool SaveSucceeds { get; set; } = true;
    public string SaveMessage { get; set; } = "Saved";
    public bool TokenValid { get; set; } = true;
    public bool ProductFetchSucceeds { get; set; } = true;
    public bool AriSyncSucceeds { get; set; } = true;
    public bool BookingPullSucceeds { get; set; } = true;
    public bool PaymentPullSucceeds { get; set; } = true;
    public bool SettlementActionSucceeds { get; set; } = true;
    public bool InvoiceActionSucceeds { get; set; } = true;

    public Task<GoMmtConnectionSettingsResponse?> GetSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<GoMmtConnectionSettingsResponse?>(SettingsFound ? Settings(connectionId) : null);

    public Task<OtaApiResponse<GoMmtConnectionSettingsResponse>> SaveSettingsAsync(Guid connectionId, GoMmtConnectionSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<GoMmtConnectionSettingsResponse>
        {
            Success = SaveSucceeds,
            Message = SaveMessage,
            Data = SaveSucceeds ? Settings(connectionId, request) : null
        });

    public Task<OtaApiResponse<GoMmtTokenValidationResponse>> ValidateTokenAsync(Guid connectionId, GoMmtTokenValidationRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<GoMmtTokenValidationResponse>
        {
            Success = TokenValid,
            Message = TokenValid ? "Validated" : "Invalid token reference",
            Data = new GoMmtTokenValidationResponse
            {
                Status = TokenValid ? "Valid" : "Invalid",
                ExternalHotelCode = "GOMMT100",
                AccessTokenReference = "configured",
                ValidatedOnUtc = TokenValid ? DateTime.UtcNow : null,
                ErrorCode = TokenValid ? null : "GO_MMT_TOKEN_INVALID"
            }
        });

    public Task<OtaApiResponse<GoMmtProductFetchResponse>> FetchProductsAsync(Guid connectionId, GoMmtProductFetchRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<GoMmtProductFetchResponse>
        {
            Success = ProductFetchSucceeds,
            Message = ProductFetchSucceeds ? "Fetched" : "Go-MMT Product API is not approved.",
            Data = ProductFetchSucceeds
                ? new GoMmtProductFetchResponse
                {
                    Status = "Fetched",
                    ProviderCorrelationId = "go-mmt-product-1",
                    Rooms = [new() { ExternalRoomTypeCode = "DLX", ExternalRoomTypeName = "Deluxe" }],
                    RatePlans = [new() { ExternalRoomTypeCode = "DLX", ExternalRatePlanCode = "BAR", ExternalRatePlanName = "Best Available Rate" }],
                    Packages = [new() { ExternalPackageCode = "DLX-BAR-BF", ExternalRatePlanCode = "BAR", ExternalMealPlanCode = "BF", ExternalInclusionCode = "BREAKFAST" }]
                }
                : null
        });

    public Task<OtaApiResponse<GoMmtAriSyncResponse>> QueueAriSyncAsync(Guid connectionId, GoMmtAriSyncRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<GoMmtAriSyncResponse>
        {
            Success = AriSyncSucceeds,
            Message = AriSyncSucceeds ? "Queued" : "Go-MMT ARI sync is not available.",
            Data = AriSyncSucceeds ? new GoMmtAriSyncResponse { QueuedCount = 1, SyncQueueIds = [Guid.NewGuid()] } : null
        });

    public Task<OtaApiResponse<GoMmtBookingPullResponse>> PullBookingsAsync(Guid connectionId, GoMmtBookingPullRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<GoMmtBookingPullResponse>
        {
            Success = BookingPullSucceeds,
            Message = BookingPullSucceeds ? "Pulled" : "Go-MMT booking pull is not available.",
            Data = BookingPullSucceeds ? new GoMmtBookingPullResponse { Status = "Pulled", ReceivedCount = 1, ProcessedCount = 1, ImportIds = [Guid.NewGuid()] } : null
        });

    public Task<OtaApiResponse<GoMmtPaymentPullResponse>> PullPaymentsAsync(Guid connectionId, GoMmtPaymentPullRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<GoMmtPaymentPullResponse>
        {
            Success = PaymentPullSucceeds,
            Message = PaymentPullSucceeds ? "Pulled" : "Go-MMT payment pull is not available.",
            Data = PaymentPullSucceeds ? new GoMmtPaymentPullResponse { Status = "Pulled", PaymentRecordsUpdated = 1, SettlementRecordsUpdated = 1 } : null
        });

    public Task<GoMmtHealthPage> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new GoMmtHealthPage
        {
            Items =
            [
                new()
                {
                    ConnectionId = Guid.NewGuid(),
                    HotelId = Guid.NewGuid(),
                    ConnectionStatus = "Active",
                    MakeMyTripEnabled = true,
                    GoibiboEnabled = true,
                    AriPending = 1,
                    BookingsToday = 1,
                    GstInvoicePending = 1
                }
            ],
            TotalCount = 1
        });

    public Task<GoMmtSettlementPage> ListSettlementsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new GoMmtSettlementPage { Items = [Settlement()], TotalCount = 1 });

    public Task<OtaApiResponse<GoMmtSettlementRecordDto>> ReconcileSettlementAsync(Guid settlementRecordId, GoMmtSettlementReconcileRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<GoMmtSettlementRecordDto>
        {
            Success = SettlementActionSucceeds,
            Message = SettlementActionSucceeds ? "Saved" : "Settlement action failed",
            Data = Settlement(settlementRecordId, request.Action.Equals("Dispute", StringComparison.OrdinalIgnoreCase) ? "Disputed" : "Reconciled")
        });

    public Task<GoMmtInvoiceUploadPage> ListInvoiceUploadsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new GoMmtInvoiceUploadPage { Items = [Invoice()], TotalCount = 1 });

    public Task<OtaApiResponse<GoMmtInvoiceUploadRecordDto>> UploadInvoiceAsync(Guid invoiceUploadRecordId, GoMmtInvoiceUploadRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<GoMmtInvoiceUploadRecordDto>
        {
            Success = InvoiceActionSucceeds,
            Message = InvoiceActionSucceeds ? "Saved" : "Invoice action failed",
            Data = Invoice(invoiceUploadRecordId, request.Action.Equals("Manual", StringComparison.OrdinalIgnoreCase) ? "Manual" : "Uploaded")
        });

    private static GoMmtConnectionSettingsResponse Settings(Guid connectionId, GoMmtConnectionSettingsRequest? request = null) => new()
    {
        ConnectionId = connectionId,
        HotelId = Guid.NewGuid(),
        OtaChannelId = 4,
        ChannelCode = "GO_MMT",
        ConnectionStatus = "Active",
        ProviderMode = request?.ProviderMode ?? "Manual",
        BrandMappingMode = request?.BrandMappingMode ?? "PayloadBrand",
        ExternalHotelCode = request?.ExternalHotelCode ?? "GOMMT100",
        ApiBaseUrl = request?.ApiBaseUrl,
        AccessTokenReference = "configured",
        WebhookSecretReference = request?.WebhookSecretReference is null ? null : "configured",
        EnableMakeMyTrip = request?.EnableMakeMyTrip ?? true,
        EnableGoibibo = request?.EnableGoibibo ?? true,
        PushAvailabilityEnabled = request?.PushAvailabilityEnabled ?? true,
        PushRatesEnabled = request?.PushRatesEnabled ?? true,
        PushRestrictionsEnabled = request?.PushRestrictionsEnabled ?? true,
        BookingImportEnabled = request?.BookingImportEnabled ?? true,
        TokenValidationStatus = new GoMmtTokenValidationResponse { Status = "Valid", AccessTokenReference = "configured" }
    };

    private static GoMmtSettlementRecordDto Settlement(Guid? id = null, string status = "Pending") => new()
    {
        SettlementRecordId = id ?? Guid.NewGuid(),
        HotelId = Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        OtaChannelId = 4,
        BrandCode = "MAKEMYTRIP",
        ExternalReservationId = "MMT-1",
        GrossAmount = 5000,
        NetSettlementAmount = 4500,
        SettlementStatus = status
    };

    private static GoMmtInvoiceUploadRecordDto Invoice(Guid? id = null, string status = "Pending") => new()
    {
        InvoiceUploadRecordId = id ?? Guid.NewGuid(),
        HotelId = Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        OtaChannelId = 4,
        BrandCode = "GOIBIBO",
        BookingId = Guid.NewGuid(),
        ExternalReservationId = "GI-1",
        UploadStatus = status,
        CreatedOnUtc = DateTime.UtcNow
    };
}

internal class FakeOtaAriSyncService : IOtaAriSyncService
{
    public virtual Task<OtaApiResponse<OtaAriSyncQueuedDto>> QueueManualAriSyncAsync(Guid connectionId, OtaAriSyncRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<OtaAriSyncQueuedDto> { Success = true, Message = "Queued", Data = new OtaAriSyncQueuedDto { Items = [QueueItem(connectionId)] } });

    public virtual Task<OtaApiResponse<OtaAriSyncQueuedDto>> QueueFullRefreshAsync(Guid connectionId, OtaAriFullRefreshRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<OtaAriSyncQueuedDto> { Success = true, Message = "Queued", Data = new OtaAriSyncQueuedDto { Items = [QueueItem(connectionId)] } });

    public virtual Task<OtaPagedResult<OtaSyncQueueItemDto>> ListQueueAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaSyncQueueItemDto> { Items = [QueueItem(Guid.NewGuid())], TotalCount = 1, Page = 1, PageSize = 25 });

    public virtual Task<OtaSyncQueueItemDto?> GetQueueItemAsync(Guid queueId, CancellationToken cancellationToken = default) =>
        Task.FromResult<OtaSyncQueueItemDto?>(QueueItem(Guid.NewGuid()));

    public virtual Task<OtaApiResponse<OtaSyncQueueItemDto>> RetryQueueItemAsync(Guid queueId, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<OtaSyncQueueItemDto> { Success = true, Message = "Retried", Data = QueueItem(Guid.NewGuid()) });

    public virtual Task<OtaApiResponse<OtaSyncQueueItemDto>> CancelQueueItemAsync(Guid queueId, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<OtaSyncQueueItemDto> { Success = true, Message = "Cancelled", Data = QueueItem(Guid.NewGuid()) });

    public virtual Task<OtaPagedResult<OtaSyncLogDto>> ListSyncLogsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaSyncLogDto> { Items = [new() { OtaSyncLogId = Guid.NewGuid(), SyncStatus = "Success", StartedOnUtc = DateTime.UtcNow }], TotalCount = 1, Page = 1, PageSize = 25 });

    public virtual Task<int> QueuePostCommitAriSyncAsync(Guid hotelId, string relatedEntityType, Guid relatedEntityId, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(1);

    private static OtaSyncQueueItemDto QueueItem(Guid connectionId) => new()
    {
        OtaSyncQueueId = Guid.NewGuid(),
        OtaConnectionId = connectionId,
        SyncType = "Availability",
        QueueStatus = "Pending",
        ScheduledOnUtc = DateTime.UtcNow
    };
}

internal sealed class FakeOtaReservationImportService : IOtaReservationImportService
{
    public OtaWebhookReceiveResultDto? WebhookResult { get; set; }

    public Task<OtaWebhookReceiveResultDto> ReceiveWebhookAsync(string channelCode, string rawPayload, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken = default) =>
        Task.FromResult(WebhookResult ?? new OtaWebhookReceiveResultDto { Accepted = true, Status = "Processed", Message = "Processed", WebhookEventId = Guid.NewGuid(), ReservationImportId = Guid.NewGuid() });

    public Task<OtaPagedResult<OtaReservationImportDto>> ListImportsAsync(OtaListQueryDto query, bool includeRawPayload = false, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaReservationImportDto> { Items = [Import()], TotalCount = 1, Page = 1, PageSize = 25 });

    public Task<OtaReservationImportDto?> GetImportAsync(Guid importId, bool includeRawPayload, CancellationToken cancellationToken = default) =>
        Task.FromResult<OtaReservationImportDto?>(Import(importId));

    public Task<OtaApiResponse<OtaReservationImportDto>> RetryImportAsync(Guid importId, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<OtaReservationImportDto> { Success = true, Message = "Retried", Data = Import(importId) });

    public Task<OtaApiResponse<OtaReservationImportDto>> ResolveImportAsync(Guid importId, OtaNeedsReviewResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<OtaReservationImportDto> { Success = true, Message = "Resolved", Data = Import(importId) });

    private static OtaReservationImportDto Import(Guid? id = null) => new()
    {
        OtaReservationImportId = id ?? Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        ExternalReservationId = "res-1",
        ReservationAction = "Create",
        ChannelCode = "BOOKING_COM",
        ImportStatus = "Processed",
        CurrencyCode = "INR",
        CreatedOnUtc = DateTime.UtcNow
    };
}

internal sealed class FakeOtaNeedsReviewService : IOtaNeedsReviewService
{
    public string? LastResolutionAction { get; private set; }
    public string? LastResolutionNote { get; private set; }
    public OtaApiResponse<OtaNeedsReviewItemDto>? ResolveResponse { get; set; }

    public Task<OtaPagedResult<OtaNeedsReviewItemDto>> ListAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaNeedsReviewItemDto> { Items = [Item()], TotalCount = 1, Page = 1, PageSize = 25 });

    public Task<OtaApiResponse<OtaNeedsReviewItemDto>> ResolveAsync(Guid needsReviewItemId, OtaNeedsReviewResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        LastResolutionAction = request.ResolutionAction;
        LastResolutionNote = request.Note;
        return Task.FromResult(ResolveResponse ?? new OtaApiResponse<OtaNeedsReviewItemDto> { Success = true, Message = "Resolved", Data = Item(needsReviewItemId) });
    }

    private static OtaNeedsReviewItemDto Item(Guid? id = null) => new()
    {
        NeedsReviewItemId = id ?? Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        OtaReservationImportId = Guid.NewGuid(),
        ReviewReason = "Missing mapping",
        ReviewStatus = "Open",
        AriQueueMessage = "ARI availability queued after NeedsReview resolution.",
        CreatedOnUtc = DateTime.UtcNow
    };
}

internal sealed class FakeOtaModificationReviewService : IOtaModificationReviewService
{
    public OtaApiResponse<OtaModificationValidationResultDto>? ValidateResponse { get; set; }
    public OtaApiResponse<OtaModificationReviewDetailDto>? ApproveResponse { get; set; }
    public OtaApiResponse<OtaModificationApplyResultDto>? ApplyResponse { get; set; }
    public OtaApiResponse<OtaModificationReviewDetailDto>? RejectResponse { get; set; }
    public OtaApiResponse<OtaModificationReviewDetailDto>? IgnoreResponse { get; set; }
    public OtaApiResponse<OtaModificationReviewDetailDto>? RetryResponse { get; set; }

    public Task<OtaPagedResult<OtaModificationReviewSummaryDto>> ListAsync(OtaModificationQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaModificationReviewSummaryDto> { Items = [Summary()], TotalCount = 1, Page = 1, PageSize = 25 });

    public Task<OtaModificationReviewDetailDto?> GetAsync(Guid reviewId, bool includeRawPayload = false, CancellationToken cancellationToken = default) =>
        Task.FromResult<OtaModificationReviewDetailDto?>(Detail(reviewId, includeRawPayload));

    public Task<OtaApiResponse<OtaModificationValidationResultDto>> ValidateAsync(Guid reviewId, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ValidateResponse ?? new OtaApiResponse<OtaModificationValidationResultDto> { Success = true, Message = "Validated", Data = new OtaModificationValidationResultDto { ReviewId = reviewId, ValidationStatus = "Valid" } });

    public Task<OtaApiResponse<OtaModificationReviewDetailDto>> ApproveAsync(Guid reviewId, OtaModificationDecisionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ApproveResponse ?? new OtaApiResponse<OtaModificationReviewDetailDto> { Success = true, Message = "Approved", Data = Detail(reviewId, false) });

    public Task<OtaApiResponse<OtaModificationApplyResultDto>> ApplyAsync(Guid reviewId, OtaModificationApplyRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ApplyResponse ?? new OtaApiResponse<OtaModificationApplyResultDto>
        {
            Success = true,
            Message = "Applied",
            Data = new OtaModificationApplyResultDto
            {
                ReviewId = reviewId,
                ReviewStatus = "Applied",
                AriQueued = true,
                AriQueueIds = [Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")]
            }
        });

    public Task<OtaApiResponse<OtaModificationReviewDetailDto>> RejectAsync(Guid reviewId, OtaModificationDecisionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(RejectResponse ?? new OtaApiResponse<OtaModificationReviewDetailDto> { Success = true, Message = "Rejected", Data = Detail(reviewId, false) });

    public Task<OtaApiResponse<OtaModificationReviewDetailDto>> IgnoreAsync(Guid reviewId, OtaModificationDecisionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(IgnoreResponse ?? new OtaApiResponse<OtaModificationReviewDetailDto> { Success = true, Message = "Ignored", Data = Detail(reviewId, false) });

    public Task<OtaApiResponse<OtaModificationReviewDetailDto>> RetryAsync(Guid reviewId, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(RetryResponse ?? new OtaApiResponse<OtaModificationReviewDetailDto> { Success = true, Message = "Retry", Data = Detail(reviewId, false) });

    private static OtaModificationReviewSummaryDto Summary(Guid? id = null) => new()
    {
        OtaModificationReviewId = id ?? Guid.Parse("33333333-3333-3333-3333-333333333333"),
        OtaReservationImportId = Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        HotelId = Guid.NewGuid(),
        OtaChannelId = 1,
        OtaChannelName = "Booking.com",
        ExternalReservationId = "res-1",
        GuestName = "Ada Lovelace",
        ModificationType = "GuestDetails",
        RiskLevel = "Low",
        ReviewStatus = "NeedsReview",
        CreatedOnUtc = DateTime.UtcNow
    };

    private static OtaModificationReviewDetailDto Detail(Guid id, bool includeRawPayload)
    {
        var summary = Summary(id);
        return new OtaModificationReviewDetailDto
        {
            OtaModificationReviewId = summary.OtaModificationReviewId,
            OtaReservationImportId = summary.OtaReservationImportId,
            OtaConnectionId = summary.OtaConnectionId,
            HotelId = summary.HotelId,
            OtaChannelId = summary.OtaChannelId,
            OtaChannelName = summary.OtaChannelName,
            ExternalReservationId = summary.ExternalReservationId,
            GuestName = summary.GuestName,
            ModificationType = summary.ModificationType,
            RiskLevel = summary.RiskLevel,
            ReviewStatus = summary.ReviewStatus,
            CreatedOnUtc = summary.CreatedOnUtc,
            CanAutoApply = false,
            RequiresApproval = true,
            RawPayloadJson = includeRawPayload ? "{}" : null
        };
    }
}

internal sealed class FakeOtaErrorCenterService : IOtaErrorCenterService
{
    public Task<OtaDashboardSummaryDto> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaDashboardSummaryDto { ActiveConnections = 1, OpenErrorCount = 1 });

    public Task<OtaPagedResult<OtaErrorLogDto>> ListErrorsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaErrorLogDto> { Items = [Error()], TotalCount = 1, Page = 1, PageSize = 25 });

    public Task<OtaErrorLogDto?> GetErrorAsync(Guid errorId, CancellationToken cancellationToken = default) =>
        Task.FromResult<OtaErrorLogDto?>(Error(errorId));

    public Task<OtaApiResponse<OtaErrorLogDto>> ResolveErrorAsync(Guid errorId, OtaErrorResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<OtaErrorLogDto> { Success = true, Message = "Resolved", Data = Error(errorId, resolved: true) });

    public Task<OtaPagedResult<OtaModificationReportRowDto>> ListModificationReportAsync(OtaModificationReportQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaModificationReportRowDto>
        {
            Items =
            [
                new()
                {
                    OtaModificationReviewId = Guid.NewGuid(),
                    OtaReservationImportId = Guid.NewGuid(),
                    HotelId = Guid.NewGuid(),
                    OtaConnectionId = Guid.NewGuid(),
                    OtaChannelId = 1,
                    ExternalReservationId = "res-1",
                    RiskLevel = query.RiskLevel ?? "Low",
                    ReviewStatus = query.ReviewStatus ?? "AutoApplied",
                    FinancialImpactAmount = 125,
                    CreatedOnUtc = DateTime.UtcNow
                }
            ],
            TotalCount = 1,
            Page = 1,
            PageSize = 25
        });

    private static OtaErrorLogDto Error(Guid? id = null, bool resolved = false) => new()
    {
        OtaErrorLogId = id ?? Guid.NewGuid(),
        ErrorSource = "Webhook",
        Severity = "Error",
        ErrorMessage = "Failed",
        IsResolved = resolved,
        CreatedOnUtc = DateTime.UtcNow
    };
}

internal sealed class FakeOtaReconciliationService : IOtaReconciliationService
{
    public Task<OtaApiResponse<OtaReconciliationRunDto>> CreateRunAsync(OtaReconciliationRunRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<OtaReconciliationRunDto> { Success = true, Message = "Queued", Data = Run(request) });

    public Task<OtaPagedResult<OtaReconciliationRunDto>> ListRunsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaReconciliationRunDto> { Items = [Run(new OtaReconciliationRunRequest { HotelId = Guid.NewGuid(), OtaConnectionId = Guid.NewGuid(), RunType = "BookingReference" })], TotalCount = 1, Page = 1, PageSize = 25 });

    public Task<IReadOnlyList<OtaAriMatrixRowDto>> ListAriMatrixRowsAsync(OtaAriMatrixQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaAriMatrixRowDto>>([new() { Date = query.FromDate, RoomTypeId = Guid.NewGuid(), RoomTypeName = "Deluxe", HasMismatch = false }]);

    public Task<OtaApiResponse<OtaReconciliationRunDto>> CreateAriRunAsync(OtaAriReconciliationRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<OtaReconciliationRunDto> { Success = true, Message = "Queued", Data = Run(new OtaReconciliationRunRequest { HotelId = request.HotelId, OtaConnectionId = request.ConnectionId, RunType = "AriMatrix", FromDate = request.FromDate, ToDate = request.ToDate }) });

    private static OtaReconciliationRunDto Run(OtaReconciliationRunRequest request) => new()
    {
        OtaReconciliationRunId = Guid.NewGuid(),
        HotelId = request.HotelId,
        OtaConnectionId = request.OtaConnectionId,
        RunType = request.RunType,
        RunStatus = "Queued",
        CreatedOnUtc = DateTime.UtcNow
    };
}

internal sealed class FakeOtaGoLiveReadinessService : IOtaGoLiveReadinessService
{
    public Guid ChecklistId { get; } = Guid.Parse("77777777-7777-7777-7777-777777777777");
    public Guid ConnectionId { get; } = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public bool ReturnMissingDetail { get; set; }
    public bool ReturnConflict { get; set; }

    public Task<OtaPagedResult<OtaGoLiveChecklistDto>> ListChecklistsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaGoLiveChecklistDto> { Items = [Checklist()], TotalCount = 1, Page = 1, PageSize = 25 });

    public Task<OtaGoLiveChecklistDetailDto?> GetChecklistAsync(Guid checklistId, CancellationToken cancellationToken = default) =>
        Task.FromResult<OtaGoLiveChecklistDetailDto?>(ReturnMissingDetail ? null : Detail(checklistId));

    public Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> CreateChecklistAsync(CreateOtaGoLiveChecklistRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<OtaGoLiveChecklistDetailDto> { Success = true, Message = "Created", Data = Detail(ChecklistId) });

    public Task<OtaApiResponse<OtaReadinessValidationResultDto>> RunValidationAsync(Guid checklistId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ReturnConflict
            ? new OtaApiResponse<OtaReadinessValidationResultDto> { Success = false, Message = "OTA readiness validation found blockers. (OTA_GO_LIVE_BLOCKED)" }
            : new OtaApiResponse<OtaReadinessValidationResultDto>
            {
                Success = true,
                Message = "Ready",
                Data = new OtaReadinessValidationResultDto
                {
                    ChecklistId = checklistId,
                    OtaConnectionId = ConnectionId,
                    ChecklistStatus = "ReadyForApproval",
                    ReadinessStatus = "Ready",
                    ReadinessScore = 100,
                    CanGoLive = true,
                    Checks = [new() { ItemCode = "CONNECTION_ACTIVE", Status = "Passed", Evidence = "Active" }]
                }
            });

    public Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> ApproveAsync(Guid checklistId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Transition(checklistId, "Approved");

    public Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> MarkLiveAsync(Guid checklistId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        ReturnConflict
            ? Task.FromResult(new OtaApiResponse<OtaGoLiveChecklistDetailDto> { Success = false, Message = "Approve the OTA go-live checklist before marking it live. (OTA_GO_LIVE_NOT_APPROVED)" })
            : Transition(checklistId, "Live");

    public Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> SuspendAsync(Guid checklistId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Transition(checklistId, "Suspended");

    public Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> DisableAsync(Guid checklistId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Transition(checklistId, "Disabled");

    private Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> Transition(Guid checklistId, string status) =>
        Task.FromResult(new OtaApiResponse<OtaGoLiveChecklistDetailDto> { Success = true, Message = status, Data = Detail(checklistId, status) });

    private OtaGoLiveChecklistDto Checklist(string status = "ReadyForApproval") => new()
    {
        ChecklistId = ChecklistId,
        OtaConnectionId = ConnectionId,
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OtaChannelId = 1,
        ChannelCode = "BOOKING_COM",
        ChannelName = "Booking.com",
        ConnectionName = "Booking.com Sandbox",
        ExternalHotelCode = "H100",
        Environment = "Sandbox",
        ChecklistStatus = status,
        ReadinessStatus = status == "ValidationFailed" ? "NotReady" : "Ready",
        ReadinessScore = 100,
        TotalItems = 2,
        PassedItems = 2,
        RequiredItems = 2,
        RequiredPassedItems = 2,
        CreatedOnUtc = DateTime.UtcNow
    };

    private OtaGoLiveChecklistDetailDto Detail(Guid checklistId, string status = "ReadyForApproval")
    {
        var row = Checklist(status);
        row.ChecklistId = checklistId;
        return new OtaGoLiveChecklistDetailDto
        {
            ChecklistId = row.ChecklistId,
            OtaConnectionId = row.OtaConnectionId,
            HotelId = row.HotelId,
            OtaChannelId = row.OtaChannelId,
            ChannelCode = row.ChannelCode,
            ChannelName = row.ChannelName,
            ConnectionName = row.ConnectionName,
            ExternalHotelCode = row.ExternalHotelCode,
            Environment = row.Environment,
            ChecklistStatus = row.ChecklistStatus,
            ReadinessStatus = row.ReadinessStatus,
            ReadinessScore = row.ReadinessScore,
            TotalItems = row.TotalItems,
            PassedItems = row.PassedItems,
            RequiredItems = row.RequiredItems,
            RequiredPassedItems = row.RequiredPassedItems,
            CreatedOnUtc = row.CreatedOnUtc,
            Items = [new() { ChecklistId = checklistId, ItemCode = "CONNECTION_ACTIVE", Requirement = "Connection active", ItemStatus = "Passed", Evidence = "Active" }],
            History = [new() { ChecklistId = checklistId, OtaConnectionId = row.OtaConnectionId, Action = "RunValidation", ToStatus = row.ChecklistStatus, ActorId = Guid.Empty, CreatedOnUtc = DateTime.UtcNow }]
        };
    }
}

internal sealed class FakeOtaCertificationScenarioService : IOtaCertificationScenarioService
{
    public Guid ScenarioId { get; } = Guid.Parse("88888888-8888-8888-8888-888888888888");
    public bool ReturnConflict { get; set; }

    public Task<IReadOnlyList<OtaTestScenarioDto>> ListScenariosAsync(string? channelCode, string? category, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaTestScenarioDto>>([new() { OtaTestScenarioId = ScenarioId, ScenarioCode = "CONFIG_CONNECTION_TEST", ScenarioName = "Connection test", Category = "Configuration", IsRequired = true, ExpectedResult = "Pass", Status = "Active" }]);

    public Task<OtaPagedResult<OtaTestScenarioRunDto>> ListRunsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaTestScenarioRunDto> { Items = [Run()], TotalCount = 1, Page = 1, PageSize = 25 });

    public Task<OtaApiResponse<OtaTestScenarioRunDto>> RunScenarioAsync(Guid scenarioId, RunOtaTestScenarioRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ReturnConflict
            ? new OtaApiResponse<OtaTestScenarioRunDto> { Success = false, Message = "Connection prerequisites are not complete. (OTA_TEST_SCENARIO_FAILED)" }
            : new OtaApiResponse<OtaTestScenarioRunDto> { Success = true, Message = "Passed", Data = Run(scenarioId, request.OtaConnectionId) });

    private OtaTestScenarioRunDto Run(Guid? scenarioId = null, Guid? connectionId = null) => new()
    {
        OtaTestScenarioRunId = Guid.NewGuid(),
        OtaTestScenarioId = scenarioId ?? ScenarioId,
        ScenarioCode = "CONFIG_CONNECTION_TEST",
        ScenarioName = "Connection test",
        OtaConnectionId = connectionId ?? Guid.Parse("11111111-1111-1111-1111-111111111111"),
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        RunStatus = "Passed",
        StartedOnUtc = DateTime.UtcNow,
        ExecutedBy = Guid.Empty
    };
}

internal sealed class FakeOtaConnectionHealthService : IOtaConnectionHealthService
{
    public Guid ConnectionId { get; } = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public Task<OtaPagedResult<OtaConnectionHealthSnapshotDto>> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaConnectionHealthSnapshotDto> { Items = [Snapshot(ConnectionId)], TotalCount = 1, Page = 1, PageSize = 25 });

    public Task<OtaConnectionHealthSnapshotDto?> GetLatestAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<OtaConnectionHealthSnapshotDto?>(Snapshot(connectionId));

    public Task<OtaMonitoringDashboardDto> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaMonitoringDashboardDto { TotalConnections = 1, HealthyConnections = 1, OpenAlerts = 1 });

    public Task<OtaConnectionHealthSnapshotDto?> CaptureAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<OtaConnectionHealthSnapshotDto?>(Snapshot(connectionId));

    private static OtaConnectionHealthSnapshotDto Snapshot(Guid connectionId) => new()
    {
        OtaConnectionHealthSnapshotId = Guid.NewGuid(),
        OtaConnectionId = connectionId,
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OtaChannelId = 1,
        ChannelCode = "BOOKING_COM",
        ChannelName = "Booking.com",
        ConnectionName = "Booking.com Sandbox",
        HealthStatus = "Healthy",
        CredentialStatus = "Configured",
        MappingStatus = "Complete",
        AriStatus = "Enabled",
        BookingImportStatus = "Enabled",
        CapturedOnUtc = DateTime.UtcNow
    };
}

internal sealed class FakeOtaOperationalAlertService : IOtaOperationalAlertService
{
    public Guid AlertId { get; } = Guid.Parse("99999999-9999-9999-9999-999999999999");
    public bool ReturnMissing { get; set; }

    public Task<OtaPagedResult<OtaOperationalAlertDto>> ListAlertsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaOperationalAlertDto> { Items = [Alert(AlertId, "Open")], TotalCount = 1, Page = 1, PageSize = 25 });

    public Task<OtaApiResponse<OtaOperationalAlertDto>> AcknowledgeAsync(Guid alertId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Transition(alertId, "Acknowledged");

    public Task<OtaApiResponse<OtaOperationalAlertDto>> ResolveAsync(Guid alertId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Transition(alertId, "Resolved");

    public Task<OtaApiResponse<OtaOperationalAlertDto>> IgnoreAsync(Guid alertId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Transition(alertId, "Dismissed");

    public Task<OtaApiResponse<OtaOperationalAlertDto>> EscalateAsync(Guid alertId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Transition(alertId, "Escalated");

    private Task<OtaApiResponse<OtaOperationalAlertDto>> Transition(Guid alertId, string status) =>
        Task.FromResult(ReturnMissing
            ? new OtaApiResponse<OtaOperationalAlertDto> { Success = false, Message = "OTA operational alert was not found. (OTA_ALERT_NOT_FOUND)" }
            : new OtaApiResponse<OtaOperationalAlertDto> { Success = true, Message = status, Data = Alert(alertId, status) });

    private static OtaOperationalAlertDto Alert(Guid alertId, string status) => new()
    {
        OtaOperationalAlertId = alertId,
        OtaConnectionId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OtaChannelId = 1,
        ChannelCode = "BOOKING_COM",
        AlertType = "Sync",
        Severity = "Critical",
        AlertStatus = status,
        Title = "Failed sync",
        Message = "Sync failed",
        CreatedOnUtc = DateTime.UtcNow
    };
}

internal sealed class FakeOtaSupportActionService : IOtaSupportActionService
{
    public bool ReturnConflict { get; set; }

    public Task<OtaApiResponse<OtaSupportActionResultDto>> TestConnectionAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Action(connectionId, "TestConnection");

    public Task<OtaApiResponse<OtaSupportActionResultDto>> QueueFullAriRefreshAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Action(connectionId, "FullAriRefresh");

    public Task<OtaApiResponse<OtaSupportActionResultDto>> RetryFailedSyncsAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Action(connectionId, "RetryFailedSyncs");

    public Task<OtaApiResponse<OtaSupportActionResultDto>> RunReconciliationAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Action(connectionId, "RunReconciliation");

    public Task<OtaApiResponse<OtaSupportActionResultDto>> RefreshTokenAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Action(connectionId, "RefreshToken");

    public Task<OtaApiResponse<OtaSupportActionResultDto>> RetryBookingImportAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Action(connectionId, "RetryBookingImport");

    public Task<OtaApiResponse<OtaSupportActionResultDto>> RetryCancellationImportAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Action(connectionId, "RetryCancellationImport");

    public Task<OtaApiResponse<OtaSupportActionResultDto>> RetryModificationAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Action(connectionId, "RetryModification");

    public Task<OtaApiResponse<OtaSupportActionResultDto>> LinkBookingAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Action(connectionId, "LinkBooking");

    public Task<OtaApiResponse<OtaSupportActionResultDto>> MarkIssueResolvedAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Action(connectionId, "MarkIssueResolved");

    public Task<OtaApiResponse<OtaSupportActionResultDto>> IgnoreIssueAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Action(connectionId, "IgnoreIssue");

    private Task<OtaApiResponse<OtaSupportActionResultDto>> Action(Guid connectionId, string actionType) =>
        Task.FromResult(ReturnConflict
            ? new OtaApiResponse<OtaSupportActionResultDto> { Success = false, Message = "Support action failed. (OTA_SUPPORT_ACTION_FAILED)" }
            : new OtaApiResponse<OtaSupportActionResultDto>
            {
                Success = true,
                Message = $"{actionType} completed.",
                Data = new OtaSupportActionResultDto
                {
                    OtaSupportActionId = Guid.NewGuid(),
                    OtaConnectionId = connectionId,
                    HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    ActionType = actionType,
                    ActionStatus = "Completed",
                    ResultJson = """{"token":"***MASKED***"}""",
                    CreatedOnUtc = DateTime.UtcNow,
                    CompletedOnUtc = DateTime.UtcNow
                }
            });
}
