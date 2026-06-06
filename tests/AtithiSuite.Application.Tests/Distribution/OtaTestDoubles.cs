using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AtithiSuite.Application.Tests.Distribution;

internal sealed class RecordingAuditLogService : IAuditLogService
{
    public List<AuditLogWriteRequest> Requests { get; } = [];

    public Task<Guid> WriteAsync(AuditLogWriteRequest request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        return Task.FromResult(Guid.NewGuid());
    }

    public Task<PagedResponse<AuditLogDto>> ListAsync(AuditLogListQuery query, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    public Task<AuditLogDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}

internal sealed class RecordingBackgroundJobRepository : IBackgroundJobRepository
{
    public string? LastJobName { get; private set; }
    public string? LastStatus { get; private set; }
    public string? LastMessage { get; private set; }

    public Task UpdateHeartbeatAsync(string jobName, string status, string? message, CancellationToken cancellationToken = default)
    {
        LastJobName = jobName;
        LastStatus = status;
        LastMessage = message;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<BackgroundJobDefinitionRecord>> ListDefinitionsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<PagedResult<BackgroundJobRunRecord>> ListRunsAsync(BackgroundJobRunQuery query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<BackgroundJobRunRecord?> CreateRunAsync(BackgroundJobRunRecord run, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<BackgroundJobRunRecord?> EnqueueScheduledRunAsync(BackgroundJobScheduleRunCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<BackgroundJobRunRecord?> ClaimNextQueuedRunAsync(BackgroundJobClaimCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<BackgroundJobRunRecord?> HeartbeatRunAsync(BackgroundJobHeartbeatCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<int> MarkStaleRunningAsync(BackgroundJobStaleRunCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<BackgroundJobRunRecord?> CompleteRunAsync(Guid runId, string status, string? errorMessage, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<BackgroundJobDefinitionRecord?> SetEnabledAsync(string jobName, bool isEnabled, Guid actorId, string? reason, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}

internal sealed class RecordingOtaBookingImportApplicationService : IOtaBookingImportApplicationService
{
    public List<OtaReservationImportRecord> CreateRequests { get; } = [];
    public List<(OtaReservationImportRecord Import, Guid BookingId)> CancelRequests { get; } = [];
    public OtaBookingImportApplicationResult? CreateResult { get; set; }
    public OtaBookingImportApplicationResult? CancelResult { get; set; }

    public Task<OtaBookingImportApplicationResult> CreateBookingAsync(
        OtaReservationImportRecord import,
        OtaHotelConnectionRecord connection,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        CreateRequests.Add(import);
        var result = CreateResult ?? OtaBookingImportApplicationResult.Created(Guid.NewGuid(), "BKG-OTA", "Confirmed");
        return Task.FromResult(result);
    }

    public Task<OtaBookingImportApplicationResult> CancelBookingAsync(
        OtaReservationImportRecord import,
        OtaHotelConnectionRecord connection,
        Guid bookingId,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        CancelRequests.Add((import, bookingId));
        var result = CancelResult ?? OtaBookingImportApplicationResult.Cancelled(bookingId, "BKG-OTA", "Cancelled");
        return Task.FromResult(result);
    }
}

internal sealed class FakeOtaRepository : IOtaRepository
{
    public OtaHotelConnectionRecord Connection { get; set; } = new()
    {
        OtaConnectionId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OtaChannelId = 1,
        ChannelCode = "BOOKING_COM",
        ChannelName = "Booking.com",
        ExternalHotelCode = "H100",
        Environment = "Sandbox",
        ConnectionName = "Booking.com Sandbox",
        ReservationManagementMode = "BookingNotification",
        CredentialReference = "vault://ota/booking",
        WebhookSecretReference = null,
        IsAriSyncEnabled = true,
        IsReservationImportEnabled = true,
        AutoSyncAvailability = true,
        AutoSyncRates = true,
        AutoSyncRestrictions = true,
        AriSyncDelaySeconds = 30,
        AriSyncHorizonDays = 365,
        AriRetryMaxAttempts = 3,
        RateSyncMode = "SellRate",
        RestrictionSyncMode = "ProviderSupportedOnly",
        AutoConfirmOtaBookings = true,
        AutoCancelOnOtaCancellation = true,
        RetryMaxAttempts = 3,
        Status = "Active",
        CreatedOnUtc = DateTime.UtcNow
    };

    public bool MappingComplete { get; set; } = true;
    public List<OtaHotelConnectionRecord> Connections { get; } = [];
    public List<OtaSyncQueueRecord> Queue { get; } = [];
    public List<OtaReservationImportRecord> Imports { get; } = [];
    public List<OtaBookingReferenceRecord> References { get; } = [];
    public List<OtaCurrentBookingSnapshotRecord> CurrentBookingSnapshots { get; } = [];
    public List<OtaModificationReviewRecord> ModificationReviews { get; } = [];
    public List<OtaModificationChangeRecord> ModificationChanges { get; } = [];
    public List<OtaModificationStatusHistoryRecord> ModificationStatusHistory { get; } = [];
    public List<OtaNeedsReviewRecord> NeedsReview { get; } = [];
    public List<OtaErrorLogRecord> Errors { get; } = [];
    public List<OtaSyncLogRecord> SyncLogs { get; } = [];
    public List<OtaWebhookEventRecord> WebhookEvents { get; } = [];
    public List<OtaReconciliationRunRecord> ReconciliationRuns { get; } = [];
    public List<OtaAriValidationErrorRecord> AriValidationErrors { get; } = [];
    public List<OtaAriMatrixRowRecord> AriMatrixRows { get; } = [];
    public List<ApplyOtaModificationToBookingCommand> AppliedModificationCommands { get; } = [];
    public List<OtaBookingBrandRecord> BookingBrands { get; } =
    [
        new() { OtaBookingBrandId = 10, OtaChannelId = 4, BrandCode = "MAKEMYTRIP", BrandName = "MakeMyTrip", Status = "Active" },
        new() { OtaBookingBrandId = 11, OtaChannelId = 4, BrandCode = "GOIBIBO", BrandName = "Goibibo", Status = "Active" }
    ];
    public List<GoMmtSettlementRecord> GoMmtSettlements { get; } = [];
    public List<GoMmtInvoiceUploadRecord> GoMmtInvoiceUploads { get; } = [];
    public AgodaConnectionSettingsRecord? AgodaSettings { get; set; }
    public ExpediaConnectionSettingsRecord? ExpediaSettings { get; set; }
    public GoMmtConnectionSettingsRecord? GoMmtSettings { get; set; }
    public Dictionary<Guid, GoMmtConnectionSettingsRecord> GoMmtSettingsByConnectionId { get; } = [];
    public OtaProviderTokenCacheRecord? ProviderTokenCache { get; set; }
    public InvalidOperationException? ApplyModificationException { get; set; }

    public Task<IReadOnlyList<OtaChannelRecord>> ListChannelsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaChannelRecord>>([
            new() { OtaChannelId = 1, ChannelCode = "BOOKING_COM", ChannelName = "Booking.com", SupportsAriSync = true, SupportsReservationImport = true, SupportsWebhook = true, Status = "Active" },
            new() { OtaChannelId = 2, ChannelCode = "AGODA", ChannelName = "Agoda", SupportsAriSync = true, SupportsReservationImport = true, SupportsWebhook = true, CertificationStatus = "Sandbox", Status = "Active" },
            new() { OtaChannelId = 3, ChannelCode = "EXPEDIA", ChannelName = "Expedia", SupportsAriSync = true, SupportsReservationImport = true, SupportsWebhook = true, CertificationStatus = "Sandbox", Status = "Active" },
            new() { OtaChannelId = 4, ChannelCode = "GO_MMT", ChannelName = "MakeMyTrip / Goibibo", SupportsAriSync = true, SupportsReservationImport = true, SupportsWebhook = true, CertificationStatus = "Pilot", Status = "Active" }
        ]);

    public Task<PagedResult<OtaHotelConnectionRecord>> ListConnectionsAsync(OtaConnectionQuery query, CancellationToken cancellationToken = default)
    {
        var rows = ConnectionRows().AsEnumerable();
        if (query.HotelId.HasValue)
        {
            rows = rows.Where(item => item.HotelId == query.HotelId.Value);
        }

        if (query.OtaChannelId.HasValue)
        {
            rows = rows.Where(item => item.OtaChannelId == query.OtaChannelId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            rows = rows.Where(item => item.Status.Equals(query.Status, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            rows = rows.Where(item =>
                item.ChannelName.Contains(query.Search, StringComparison.OrdinalIgnoreCase) ||
                item.ConnectionName.Contains(query.Search, StringComparison.OrdinalIgnoreCase) ||
                item.ExternalHotelCode.Contains(query.Search, StringComparison.OrdinalIgnoreCase));
        }

        return Task.FromResult(Page(rows.ToList(), query.PageNumber, query.PageSize));
    }

    public Task<OtaHotelConnectionRecord?> GetConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ConnectionRows().FirstOrDefault(item => item.OtaConnectionId == connectionId));

    public Task<OtaHotelConnectionRecord?> SaveConnectionAsync(SaveOtaConnectionCommand command, CancellationToken cancellationToken = default)
    {
        Connection = new OtaHotelConnectionRecord
        {
            OtaConnectionId = command.OtaConnectionId ?? Connection.OtaConnectionId,
            HotelId = command.HotelId,
            OtaChannelId = command.OtaChannelId,
            ChannelCode = "BOOKING_COM",
            ChannelName = "Booking.com",
            ExternalHotelCode = command.ExternalHotelCode,
            Environment = command.Environment,
            ConnectionName = command.ConnectionName,
            CredentialReference = command.CredentialReference,
            WebhookSecretReference = command.WebhookSecretReference,
            CertificateReference = command.CertificateReference,
            AutoConfirmOtaBookings = command.AutoConfirmOtaBookings,
            AutoApplyOtaModifications = command.AutoApplyOtaModifications,
            AutoCancelOnOtaCancellation = command.AutoCancelOnOtaCancellation,
            IsAriSyncEnabled = command.IsAriSyncEnabled,
            IsReservationImportEnabled = command.IsReservationImportEnabled,
            AutoSyncAvailability = command.AutoSyncAvailability,
            AutoSyncRates = command.AutoSyncRates,
            AutoSyncRestrictions = command.AutoSyncRestrictions,
            AriSyncDelaySeconds = command.AriSyncDelaySeconds,
            AriSyncHorizonDays = command.AriSyncHorizonDays,
            FullRefreshSchedule = command.FullRefreshSchedule,
            AriRetryMaxAttempts = command.AriRetryMaxAttempts,
            RateSyncMode = command.RateSyncMode,
            RestrictionSyncMode = command.RestrictionSyncMode,
            SkipSourceOtaAfterOtaBookingImport = command.SkipSourceOtaAfterOtaBookingImport,
            AutoApplyLowRiskModifications = command.AutoApplyLowRiskModifications,
            AutoApplyMediumRiskModifications = command.AutoApplyMediumRiskModifications,
            AutoApplyHighRiskModifications = command.AutoApplyHighRiskModifications,
            ModificationPriceToleranceAmount = command.ModificationPriceToleranceAmount,
            ModificationPriceTolerancePercentage = command.ModificationPriceTolerancePercentage,
            RequireApprovalForDateChange = command.RequireApprovalForDateChange,
            RequireApprovalForRoomTypeChange = command.RequireApprovalForRoomTypeChange,
            RequireApprovalForPriceChange = command.RequireApprovalForPriceChange,
            RequireApprovalForCheckedInBooking = command.RequireApprovalForCheckedInBooking,
            RetryMaxAttempts = command.RetryMaxAttempts,
            Status = command.Status,
            CreatedOnUtc = DateTime.UtcNow
        };
        return Task.FromResult<OtaHotelConnectionRecord?>(Connection);
    }

    public Task<AgodaConnectionSettingsRecord?> GetAgodaSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        if (connectionId != Connection.OtaConnectionId || !Connection.ChannelCode.Equals("AGODA", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult<AgodaConnectionSettingsRecord?>(null);
        }

        AgodaSettings ??= MapAgodaSettings(Connection);
        return Task.FromResult<AgodaConnectionSettingsRecord?>(AgodaSettings);
    }

    public Task<AgodaConnectionSettingsRecord?> SaveAgodaSettingsAsync(SaveAgodaConnectionSettingsCommand command, CancellationToken cancellationToken = default)
    {
        if (command.OtaConnectionId != Connection.OtaConnectionId || !Connection.ChannelCode.Equals("AGODA", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult<AgodaConnectionSettingsRecord?>(null);
        }

        if (command.ExpectedRowVersion is not null &&
            AgodaSettings?.RowVersion is not null &&
            !command.ExpectedRowVersion.SequenceEqual(AgodaSettings.RowVersion))
        {
            return Task.FromResult<AgodaConnectionSettingsRecord?>(null);
        }

        Connection.ExternalHotelCode = command.ExternalHotelCode;
        Connection.ProviderMode = command.ProviderMode;
        Connection.AgodaApiVersion = command.AgodaApiVersion;
        Connection.ApiBaseUrl = command.ApiBaseUrl;
        Connection.OAuthClientIdReference = command.OAuthClientIdReference;
        Connection.OAuthClientSecretReference = command.OAuthClientSecretReference;
        Connection.AccessTokenCacheKey = command.AccessTokenCacheKey;
        Connection.WhitelistedIpNotes = command.WhitelistedIpNotes;
        Connection.AutoSyncAvailability = command.AvailabilitySyncEnabled;
        Connection.AutoSyncRates = command.RateSyncEnabled;
        Connection.AutoSyncRestrictions = command.RestrictionSyncEnabled;
        Connection.IsAriSyncEnabled = command.AvailabilitySyncEnabled || command.RateSyncEnabled || command.RestrictionSyncEnabled;
        Connection.IsReservationImportEnabled = command.BookingImportEnabled;
        Connection.AutoConfirmOtaBookings = command.AutoConfirmAgodaBookings;
        Connection.AutoCancelOnOtaCancellation = command.AutoCancelOnAgodaCancellation;
        Connection.AutoApplyOtaModifications = command.AutoApplyAgodaModifications;
        Connection.BookingPollingIntervalMinutes = command.BookingPollingIntervalMinutes;
        Connection.MaxRequestsPerHour = command.MaxRequestsPerHour;
        Connection.MaxRequestsPerDay = command.MaxRequestsPerDay;
        Connection.AriBatchSizeLimitBytes = command.AriBatchSizeLimitBytes ?? 1_000_000;
        Connection.RowVersion = BitConverter.GetBytes(DateTime.UtcNow.Ticks);
        AgodaSettings = MapAgodaSettings(Connection);
        return Task.FromResult<AgodaConnectionSettingsRecord?>(AgodaSettings);
    }

    public Task<OtaProviderTokenCacheRecord?> GetProviderTokenCacheAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult(connectionId == Connection.OtaConnectionId ? ProviderTokenCache : null);

    public Task<OtaProviderTokenCacheRecord> SaveProviderTokenCacheAsync(SaveOtaProviderTokenCacheCommand command, CancellationToken cancellationToken = default)
    {
        ProviderTokenCache = new OtaProviderTokenCacheRecord
        {
            OtaProviderTokenCacheId = ProviderTokenCache?.OtaProviderTokenCacheId ?? Guid.NewGuid(),
            OtaConnectionId = command.OtaConnectionId,
            OtaChannelId = command.OtaChannelId,
            TokenType = command.TokenType,
            AccessTokenEncrypted = command.AccessTokenEncrypted,
            ExpiresOnUtc = command.ExpiresOnUtc,
            LastRefreshedOnUtc = DateTime.UtcNow,
            RefreshStatus = command.RefreshStatus,
            LastError = command.LastError
        };
        Connection.AccessTokenExpiresOnUtc = command.ExpiresOnUtc;
        return Task.FromResult(ProviderTokenCache);
    }

    public Task<PagedResult<AgodaHealthSummaryRecord>> ListAgodaHealthAsync(AgodaHealthQuery query, CancellationToken cancellationToken = default)
    {
        var rows = Connection.ChannelCode.Equals("AGODA", StringComparison.OrdinalIgnoreCase)
            ? new List<AgodaHealthSummaryRecord>
            {
                new()
                {
                    OtaConnectionId = Connection.OtaConnectionId,
                    HotelId = Connection.HotelId,
                    ConnectionStatus = Connection.Status,
                    ProviderMode = Connection.ProviderMode ?? "YCS",
                    TokenStatus = ProviderTokenCache is null ? "Missing" : ProviderTokenCache.RefreshStatus,
                    TokenExpiresOnUtc = ProviderTokenCache?.ExpiresOnUtc,
                    IpWhitelistStatus = string.IsNullOrWhiteSpace(Connection.WhitelistedIpNotes) ? "Missing" : "Configured",
                    LastAriSyncOnUtc = Connection.LastSuccessfulSyncOnUtc,
                    LastBookingPollOnUtc = Connection.LastSuccessfulImportOnUtc,
                    PendingSyncCount = Queue.Count(item => item.QueueStatus is "Pending" or "Processing"),
                    FailedSyncCount = Queue.Count(item => item.QueueStatus == "Failed"),
                    BookingsImportedToday = Imports.Count(item => item.CreatedOnUtc.Date == DateTime.UtcNow.Date && item.ImportStatus == "Processed"),
                    NeedsReviewCount = NeedsReview.Count(item => item.ReviewStatus is "Open" or "InProgress")
                }
            }
            : [];

        return Task.FromResult(Page(rows, query.PageNumber, query.PageSize));
    }

    public Task<ExpediaConnectionSettingsRecord?> GetExpediaSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        if (connectionId != Connection.OtaConnectionId || !Connection.ChannelCode.Equals("EXPEDIA", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult<ExpediaConnectionSettingsRecord?>(null);
        }

        ExpediaSettings ??= MapExpediaSettings(Connection);
        return Task.FromResult<ExpediaConnectionSettingsRecord?>(ExpediaSettings);
    }

    public Task<ExpediaConnectionSettingsRecord?> SaveExpediaSettingsAsync(SaveExpediaConnectionSettingsCommand command, CancellationToken cancellationToken = default)
    {
        if (command.OtaConnectionId != Connection.OtaConnectionId || !Connection.ChannelCode.Equals("EXPEDIA", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult<ExpediaConnectionSettingsRecord?>(null);
        }

        if (command.ExpectedRowVersion is not null &&
            ExpediaSettings?.RowVersion is not null &&
            !command.ExpectedRowVersion.SequenceEqual(ExpediaSettings.RowVersion))
        {
            return Task.FromResult<ExpediaConnectionSettingsRecord?>(null);
        }

        Connection.ExternalHotelCode = command.ExternalHotelCode;
        Connection.ProviderMode = command.ProviderMode;
        Connection.ReservationManagementMode = command.ReservationManagementMode;
        Connection.ApiBaseUrl = command.ApiBaseUrl;
        Connection.CredentialReference = command.CredentialReference;
        Connection.WebhookSecretReference = command.WebhookSecretReference;
        Connection.AutoSyncAvailability = command.AvailabilitySyncEnabled;
        Connection.AutoSyncRates = command.RateSyncEnabled;
        Connection.AutoSyncRestrictions = command.RestrictionSyncEnabled;
        Connection.IsAriSyncEnabled = command.AvailabilitySyncEnabled || command.RateSyncEnabled || command.RestrictionSyncEnabled;
        Connection.IsReservationImportEnabled = command.BookingImportEnabled;
        Connection.AutoConfirmOtaBookings = command.AutoConfirmExpediaBookings;
        Connection.AutoCancelOnOtaCancellation = command.AutoCancelOnExpediaCancellation;
        Connection.AutoApplyOtaModifications = command.AutoApplyExpediaModifications;
        Connection.RateSyncMode = command.RateTransmissionType;
        Connection.BookingPollingIntervalMinutes = command.BookingPollingIntervalMinutes;
        Connection.MaxRequestsPerHour = command.MaxRequestsPerHour;
        Connection.MaxRequestsPerDay = command.MaxRequestsPerDay;
        Connection.AriBatchSizeLimitBytes = command.AriBatchSizeLimitBytes ?? 1_000_000;
        Connection.RowVersion = BitConverter.GetBytes(DateTime.UtcNow.Ticks);
        ExpediaSettings = MapExpediaSettings(Connection);
        ExpediaSettings.ReservationManagementMode = command.ReservationManagementMode;
        ExpediaSettings.ProductApiEnabled = command.ProductApiEnabled;
        return Task.FromResult<ExpediaConnectionSettingsRecord?>(ExpediaSettings);
    }

    public Task<PagedResult<ExpediaHealthSummaryRecord>> ListExpediaHealthAsync(ExpediaHealthQuery query, CancellationToken cancellationToken = default)
    {
        var rows = Connection.ChannelCode.Equals("EXPEDIA", StringComparison.OrdinalIgnoreCase)
            ? new List<ExpediaHealthSummaryRecord>
            {
                new()
                {
                    OtaConnectionId = Connection.OtaConnectionId,
                    HotelId = Connection.HotelId,
                    ConnectionStatus = Connection.Status,
                    ProviderMode = Connection.ProviderMode ?? "EXPEDIA_CONNECT",
                    ReservationManagementMode = ExpediaSettings?.ReservationManagementMode ?? "BookingNotification",
                    CredentialStatus = string.IsNullOrWhiteSpace(Connection.CredentialReference) ? "Missing" : "Configured",
                    MappingStatus = MappingComplete ? "Complete" : "Missing",
                    LastAriSyncOnUtc = Connection.LastSuccessfulSyncOnUtc,
                    LastReservationPullOnUtc = Connection.LastSuccessfulImportOnUtc,
                    PendingSyncCount = Queue.Count(item => item.QueueStatus is "Pending" or "Processing"),
                    FailedSyncCount = Queue.Count(item => item.QueueStatus == "Failed"),
                    ReservationsImportedToday = Imports.Count(item => item.CreatedOnUtc.Date == DateTime.UtcNow.Date && item.ImportStatus == "Processed"),
                    ConfirmationFailureCount = Imports.Count(item => item.ProviderConfirmationStatus == "Failed"),
                    NeedsReviewCount = NeedsReview.Count(item => item.ReviewStatus is "Open" or "InProgress")
                }
            }
            : [];

        return Task.FromResult(Page(rows, query.PageNumber, query.PageSize));
    }

    public Task<IReadOnlyList<OtaBookingBrandRecord>> ListBookingBrandsAsync(int? otaChannelId = null, CancellationToken cancellationToken = default)
    {
        var rows = BookingBrands
            .Where(item => !otaChannelId.HasValue || item.OtaChannelId == otaChannelId.Value)
            .ToList();
        return Task.FromResult<IReadOnlyList<OtaBookingBrandRecord>>(rows);
    }

    public Task<GoMmtConnectionSettingsRecord?> GetGoMmtSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        if (GoMmtSettingsByConnectionId.TryGetValue(connectionId, out var configured))
        {
            return Task.FromResult<GoMmtConnectionSettingsRecord?>(configured);
        }

        if (connectionId != Connection.OtaConnectionId || !Connection.ChannelCode.Equals("GO_MMT", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult<GoMmtConnectionSettingsRecord?>(null);
        }

        GoMmtSettings ??= MapGoMmtSettings(Connection);
        return Task.FromResult<GoMmtConnectionSettingsRecord?>(GoMmtSettings);
    }

    public Task<GoMmtConnectionSettingsRecord?> SaveGoMmtSettingsAsync(SaveGoMmtConnectionSettingsCommand command, CancellationToken cancellationToken = default)
    {
        if (command.OtaConnectionId != Connection.OtaConnectionId || !Connection.ChannelCode.Equals("GO_MMT", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult<GoMmtConnectionSettingsRecord?>(null);
        }

        if (command.ExpectedRowVersion is not null &&
            GoMmtSettings?.RowVersion is not null &&
            !command.ExpectedRowVersion.SequenceEqual(GoMmtSettings.RowVersion))
        {
            return Task.FromResult<GoMmtConnectionSettingsRecord?>(null);
        }

        Connection.ExternalHotelCode = command.ExternalHotelCode;
        Connection.ProviderMode = command.ProviderMode;
        Connection.ApiBaseUrl = command.ApiBaseUrl;
        Connection.CredentialReference = command.AccessTokenReference;
        Connection.WebhookSecretReference = command.WebhookSecretReference;
        Connection.AutoSyncAvailability = command.PushAvailabilityEnabled;
        Connection.AutoSyncRates = command.PushRatesEnabled;
        Connection.AutoSyncRestrictions = command.PushRestrictionsEnabled;
        Connection.IsAriSyncEnabled = command.PushAvailabilityEnabled || command.PushRatesEnabled || command.PushRestrictionsEnabled;
        Connection.IsReservationImportEnabled = command.BookingImportEnabled || command.CancellationImportEnabled || command.ModificationImportEnabled;
        Connection.AutoCancelOnOtaCancellation = command.AutoCancelOnOtaCancellation;
        Connection.AutoApplyOtaModifications = command.AutoApplyOtaModifications;
        Connection.BookingPollingIntervalMinutes = command.BookingPollingIntervalMinutes;
        Connection.AriBatchSizeLimitBytes = command.AriBatchSizeLimitBytes ?? 1_000_000;
        Connection.RowVersion = BitConverter.GetBytes(DateTime.UtcNow.Ticks);

        GoMmtSettings = MapGoMmtSettings(Connection);
        GoMmtSettings.BrandMappingMode = command.BrandMappingMode;
        GoMmtSettings.ExternalHotelName = command.ExternalHotelName;
        GoMmtSettings.ApprovedApiContractVersion = command.ApprovedApiContractVersion;
        GoMmtSettings.EnableMakeMyTrip = command.EnableMakeMyTrip;
        GoMmtSettings.EnableGoibibo = command.EnableGoibibo;
        GoMmtSettings.PaymentStatusImportEnabled = command.PaymentStatusImportEnabled;
        GoMmtSettings.SettlementImportEnabled = command.SettlementImportEnabled;
        GoMmtSettings.GstInvoiceUploadEnabled = command.GstInvoiceUploadEnabled;
        GoMmtSettings.ManualGstTrackingEnabled = command.ManualGstTrackingEnabled;
        return Task.FromResult<GoMmtConnectionSettingsRecord?>(GoMmtSettings);
    }

    public async Task<IReadOnlyList<GoMmtProductCandidateRecord>> ListGoMmtProductCandidatesAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var rooms = (await ListRoomTypeMappingsAsync(connectionId, cancellationToken)).Select(item => new GoMmtProductCandidateRecord
        {
            CandidateType = "Room",
            ExternalRoomTypeCode = item.ExternalRoomTypeCode,
            ExternalRoomTypeName = item.ExternalRoomTypeName,
            SuggestedRoomTypeId = item.RoomTypeId,
            IsActive = item.IsActive
        });
        var rates = (await ListRatePlanMappingsAsync(connectionId, cancellationToken)).Select(item => new GoMmtProductCandidateRecord
        {
            CandidateType = string.IsNullOrWhiteSpace(item.ExternalPackageCode) ? "RatePlan" : "Package",
            ExternalRoomTypeCode = item.ExternalRoomTypeCode,
            ExternalRatePlanCode = item.ExternalRatePlanCode,
            ExternalRatePlanName = item.ExternalRatePlanName,
            ExternalPackageCode = item.ExternalPackageCode,
            ExternalPackageName = item.ExternalPackageName,
            ExternalMealPlanCode = item.ExternalMealPlanCode,
            ExternalInclusionCode = item.ExternalInclusionCode,
            IsLinkedRate = item.IsLinkedRate,
            SuggestedRatePlanId = item.RatePlanId,
            IsActive = item.IsActive
        });
        return rooms.Concat(rates).ToList();
    }

    public Task RecordGoMmtBookingPullCheckpointAsync(Guid connectionId, DateTime pulledOnUtc, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = ConnectionRows().FirstOrDefault(item => item.OtaConnectionId == connectionId);
        if (connection is not null) connection.LastSuccessfulImportOnUtc = pulledOnUtc;
        if (GoMmtSettingsByConnectionId.TryGetValue(connectionId, out var settings)) settings.LastSuccessfulImportOnUtc = pulledOnUtc;
        return Task.CompletedTask;
    }

    public Task RecordGoMmtPaymentPullCheckpointAsync(Guid connectionId, DateTime pulledOnUtc, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (GoMmtSettingsByConnectionId.TryGetValue(connectionId, out var configured))
        {
            configured.LastPaymentStatusPullOnUtc = pulledOnUtc;
            return Task.CompletedTask;
        }

        if (connectionId == Connection.OtaConnectionId)
        {
            GoMmtSettings ??= MapGoMmtSettings(Connection);
            GoMmtSettings.LastPaymentStatusPullOnUtc = pulledOnUtc;
        }
        return Task.CompletedTask;
    }

    public Task<PagedResult<GoMmtHealthSummaryRecord>> ListGoMmtHealthAsync(GoMmtHealthQuery query, CancellationToken cancellationToken = default)
    {
        var rows = Connection.ChannelCode.Equals("GO_MMT", StringComparison.OrdinalIgnoreCase)
            ? new List<GoMmtHealthSummaryRecord>
            {
                new()
                {
                    OtaConnectionId = Connection.OtaConnectionId,
                    HotelId = Connection.HotelId,
                    ConnectionStatus = Connection.Status,
                    MakeMyTripEnabled = GoMmtSettings?.EnableMakeMyTrip ?? true,
                    GoibiboEnabled = GoMmtSettings?.EnableGoibibo ?? true,
                    AriPending = Queue.Count(item => item.QueueStatus is "Pending" or "Processing"),
                    AriFailed = Queue.Count(item => item.QueueStatus == "Failed"),
                    BookingsToday = Imports.Count(item => item.CreatedOnUtc.Date == DateTime.UtcNow.Date),
                    MakeMyTripBookingsToday = Imports.Count(item => item.BrandCode == "MAKEMYTRIP" && item.CreatedOnUtc.Date == DateTime.UtcNow.Date),
                    GoibiboBookingsToday = Imports.Count(item => item.BrandCode == "GOIBIBO" && item.CreatedOnUtc.Date == DateTime.UtcNow.Date),
                    PaymentPendingAmount = GoMmtSettlements.Where(item => item.SettlementStatus is "Pending" or "Failed" or "PartiallyProcessed" or "Disputed").Sum(item => item.NetSettlementAmount ?? item.GrossAmount ?? 0),
                    GstInvoicePending = GoMmtInvoiceUploads.Count(item => item.UploadStatus is "Pending" or "Failed" or "Rejected"),
                    NeedsReview = NeedsReview.Count(item => item.ReviewStatus is "Open" or "InProgress"),
                    LastSuccessOnUtc = new[] { Connection.LastSuccessfulSyncOnUtc, Connection.LastSuccessfulImportOnUtc, GoMmtSettings?.LastPaymentStatusPullOnUtc, GoMmtSettings?.LastInvoiceUploadOnUtc }.Max(),
                    LastFailureOnUtc = Errors.Where(item => !item.IsResolved).OrderByDescending(item => item.CreatedOnUtc).FirstOrDefault()?.CreatedOnUtc,
                    LatestErrorCode = Errors.Where(item => !item.IsResolved).OrderByDescending(item => item.CreatedOnUtc).FirstOrDefault()?.ErrorCode
                }
            }
            : [];

        return Task.FromResult(Page(rows, query.PageNumber, query.PageSize));
    }

    public Task<PagedResult<GoMmtSettlementRecord>> ListGoMmtSettlementsAsync(GoMmtSettlementQuery query, CancellationToken cancellationToken = default)
    {
        var rows = GoMmtSettlements.AsEnumerable();
        if (query.HotelId.HasValue) rows = rows.Where(item => item.HotelId == query.HotelId);
        if (query.OtaConnectionId.HasValue) rows = rows.Where(item => item.OtaConnectionId == query.OtaConnectionId);
        if (!string.IsNullOrWhiteSpace(query.BrandCode)) rows = rows.Where(item => string.Equals(item.BrandCode, query.BrandCode, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(query.SettlementStatus)) rows = rows.Where(item => item.SettlementStatus == query.SettlementStatus);
        return Task.FromResult(Page(rows.ToList(), query.PageNumber, query.PageSize));
    }

    public Task<GoMmtSettlementRecord?> ReconcileGoMmtSettlementAsync(ReconcileGoMmtSettlementCommand command, CancellationToken cancellationToken = default)
    {
        var item = GoMmtSettlements.FirstOrDefault(row => row.OtaSettlementRecordId == command.OtaSettlementRecordId);
        if (item is not null)
        {
            item.SettlementStatus = command.Action.Equals("Dispute", StringComparison.OrdinalIgnoreCase) ? "Disputed" : "Reconciled";
            item.NetSettlementAmount = command.SettledAmount ?? item.NetSettlementAmount;
            item.BankReferenceNumber = command.BankReferenceNumber ?? item.BankReferenceNumber;
            item.SettlementDate = command.SettlementDate ?? item.SettlementDate;
            item.ModifiedOnUtc = DateTime.UtcNow;
        }
        return Task.FromResult(item);
    }

    public Task<GoMmtSettlementRecord> UpsertGoMmtSettlementAsync(UpsertGoMmtSettlementCommand command, CancellationToken cancellationToken = default)
    {
        var item = GoMmtSettlements.FirstOrDefault(row => row.OtaConnectionId == command.OtaConnectionId && row.ExternalReservationId == command.ExternalReservationId);
        if (item is null)
        {
            item = new GoMmtSettlementRecord { OtaSettlementRecordId = Guid.NewGuid(), CreatedOnUtc = DateTime.UtcNow };
            GoMmtSettlements.Add(item);
        }

        item.HotelId = command.HotelId;
        item.OtaConnectionId = command.OtaConnectionId;
        item.OtaChannelId = command.OtaChannelId;
        item.OtaBookingBrandId = command.OtaBookingBrandId;
        item.BrandCode = BookingBrands.FirstOrDefault(brand => brand.OtaBookingBrandId == command.OtaBookingBrandId)?.BrandCode;
        item.BookingId = command.BookingId;
        item.ExternalReservationId = command.ExternalReservationId;
        item.PaymentCollectType = command.PaymentCollectType;
        item.GrossAmount = command.GrossAmount;
        item.CommissionAmount = command.CommissionAmount;
        item.TdsAmount = command.TdsAmount;
        item.GstOnCommissionAmount = command.GstOnCommissionAmount;
        item.NetSettlementAmount = command.NetSettlementAmount;
        item.SettlementStatus = command.SettlementStatus;
        item.BankReferenceNumber = command.BankReferenceNumber;
        item.SettlementDate = command.SettlementDate;
        item.RawSettlementJson = command.RawSettlementJson;
        return Task.FromResult(item);
    }

    public Task<PagedResult<GoMmtInvoiceUploadRecord>> ListGoMmtInvoiceUploadsAsync(GoMmtInvoiceUploadQuery query, CancellationToken cancellationToken = default)
    {
        var rows = GoMmtInvoiceUploads.AsEnumerable();
        if (query.HotelId.HasValue) rows = rows.Where(item => item.HotelId == query.HotelId);
        if (query.OtaConnectionId.HasValue) rows = rows.Where(item => item.OtaConnectionId == query.OtaConnectionId);
        if (!string.IsNullOrWhiteSpace(query.BrandCode)) rows = rows.Where(item => string.Equals(item.BrandCode, query.BrandCode, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(query.UploadStatus)) rows = rows.Where(item => item.UploadStatus == query.UploadStatus);
        return Task.FromResult(Page(rows.ToList(), query.PageNumber, query.PageSize));
    }

    public Task<GoMmtInvoiceUploadRecord?> SaveGoMmtInvoiceUploadStatusAsync(SaveGoMmtInvoiceUploadStatusCommand command, CancellationToken cancellationToken = default)
    {
        var item = GoMmtInvoiceUploads.FirstOrDefault(row => row.OtaInvoiceUploadRecordId == command.OtaInvoiceUploadRecordId);
        if (item is not null)
        {
            item.UploadStatus = command.UploadStatus;
            item.InvoiceId = command.InvoiceId ?? item.InvoiceId;
            item.ProviderReferenceNumber = command.ProviderReferenceNumber ?? item.ProviderReferenceNumber;
            item.ErrorMessage = command.ErrorMessage;
            item.RawRequestJson = command.RawRequestJson ?? item.RawRequestJson;
            item.RawResponseJson = command.RawResponseJson ?? item.RawResponseJson;
            if (command.UploadStatus is "Uploaded" or "Manual" or "NotRequired")
            {
                item.UploadedBy = command.ActorId;
                item.UploadedOnUtc = DateTime.UtcNow;
            }
        }
        return Task.FromResult(item);
    }

    public Task<GoMmtInvoiceUploadRecord> UpsertGoMmtInvoiceUploadAsync(UpsertGoMmtInvoiceUploadCommand command, CancellationToken cancellationToken = default)
    {
        var item = GoMmtInvoiceUploads.FirstOrDefault(row => row.BookingId == command.BookingId && row.ExternalReservationId == command.ExternalReservationId);
        if (item is null)
        {
            item = new GoMmtInvoiceUploadRecord { OtaInvoiceUploadRecordId = Guid.NewGuid(), CreatedOnUtc = DateTime.UtcNow };
            GoMmtInvoiceUploads.Add(item);
        }

        item.HotelId = command.HotelId;
        item.OtaConnectionId = command.OtaConnectionId;
        item.OtaChannelId = command.OtaChannelId;
        item.OtaBookingBrandId = command.OtaBookingBrandId;
        item.BrandCode = BookingBrands.FirstOrDefault(brand => brand.OtaBookingBrandId == command.OtaBookingBrandId)?.BrandCode;
        item.BookingId = command.BookingId;
        item.InvoiceId = command.InvoiceId;
        item.ExternalReservationId = command.ExternalReservationId;
        item.UploadStatus = command.UploadStatus;
        item.ProviderReferenceNumber = command.ProviderReferenceNumber;
        item.ErrorMessage = command.ErrorMessage;
        item.RawRequestJson = command.RawRequestJson;
        item.RawResponseJson = command.RawResponseJson;
        item.ManualTracking = item.UploadStatus == "Manual";
        return Task.FromResult(item);
    }

    public Task<IReadOnlyList<OtaRoomTypeMappingRecord>> ListRoomTypeMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaRoomTypeMappingRecord>>(
            MappingComplete
                ? [new() { OtaConnectionId = connectionId, HotelId = Connection.HotelId, ExternalRoomTypeCode = "DLX", RoomTypeId = Guid.Parse("33333333-3333-3333-3333-333333333333"), IsActive = true }]
                : []);

    public Task<IReadOnlyList<OtaRatePlanMappingRecord>> ListRatePlanMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaRatePlanMappingRecord>>(
            MappingComplete
                ? [new() { OtaConnectionId = connectionId, HotelId = Connection.HotelId, ExternalRoomTypeCode = "DLX", ExternalRatePlanCode = "BAR", ExternalPackageCode = "DLX-BAR-BF", ExternalPackageName = "Deluxe BAR Breakfast", ExternalMealPlanCode = "BF", ExternalInclusionCode = "BREAKFAST", RatePlanId = Guid.Parse("44444444-4444-4444-4444-444444444444"), PricingMode = Connection.RateSyncMode, IsActive = true }]
                : []);

    public Task<IReadOnlyList<OtaRoomTypeMappingRecord>> UpsertRoomTypeMappingsAsync(UpsertOtaRoomTypeMappingsCommand command, CancellationToken cancellationToken = default) =>
        ListRoomTypeMappingsAsync(command.OtaConnectionId, cancellationToken);

    public Task<IReadOnlyList<OtaRatePlanMappingRecord>> UpsertRatePlanMappingsAsync(UpsertOtaRatePlanMappingsCommand command, CancellationToken cancellationToken = default) =>
        ListRatePlanMappingsAsync(command.OtaConnectionId, cancellationToken);

    public Task<OtaMappingCompletenessRecord> GetMappingCompletenessAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaMappingCompletenessRecord { OtaConnectionId = connectionId, HasActiveRoomMappings = MappingComplete, HasActiveRateMappings = MappingComplete });

    public Task<OtaAriSettingsRecord?> GetAriSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult(connectionId == Connection.OtaConnectionId ? MapSettings(Connection) : null);

    public Task<OtaAriSettingsRecord?> SaveAriSettingsAsync(SaveOtaAriSettingsCommand command, CancellationToken cancellationToken = default)
    {
        if (command.OtaConnectionId != Connection.OtaConnectionId)
        {
            return Task.FromResult<OtaAriSettingsRecord?>(null);
        }

        Connection.AutoSyncAvailability = command.AutoSyncAvailability;
        Connection.AutoSyncRates = command.AutoSyncRates;
        Connection.AutoSyncRestrictions = command.AutoSyncRestrictions;
        Connection.AriSyncDelaySeconds = command.AriSyncDelaySeconds;
        Connection.AriSyncHorizonDays = command.AriSyncHorizonDays;
        Connection.FullRefreshSchedule = command.FullRefreshSchedule;
        Connection.AriRetryMaxAttempts = command.AriRetryMaxAttempts;
        Connection.RateSyncMode = command.RateSyncMode;
        Connection.RestrictionSyncMode = command.RestrictionSyncMode;
        Connection.SkipSourceOtaAfterOtaBookingImport = command.SkipSourceOtaAfterOtaBookingImport;

        return Task.FromResult<OtaAriSettingsRecord?>(MapSettings(Connection));
    }

    public Task<OtaModificationSettingsRecord?> GetModificationSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult(connectionId == Connection.OtaConnectionId ? MapModificationSettings(Connection) : null);

    public Task<OtaModificationSettingsRecord?> SaveModificationSettingsAsync(SaveOtaModificationSettingsCommand command, CancellationToken cancellationToken = default)
    {
        if (command.OtaConnectionId != Connection.OtaConnectionId)
        {
            return Task.FromResult<OtaModificationSettingsRecord?>(null);
        }

        if (command.ExpectedRowVersion is not null &&
            Connection.RowVersion is not null &&
            !command.ExpectedRowVersion.SequenceEqual(Connection.RowVersion))
        {
            return Task.FromResult<OtaModificationSettingsRecord?>(null);
        }

        Connection.AutoApplyLowRiskModifications = command.AutoApplyLowRiskModifications;
        Connection.AutoApplyMediumRiskModifications = command.AutoApplyMediumRiskModifications;
        Connection.AutoApplyHighRiskModifications = command.AutoApplyHighRiskModifications;
        Connection.ModificationPriceToleranceAmount = command.ModificationPriceToleranceAmount;
        Connection.ModificationPriceTolerancePercentage = command.ModificationPriceTolerancePercentage;
        Connection.RequireApprovalForDateChange = command.RequireApprovalForDateChange;
        Connection.RequireApprovalForRoomTypeChange = command.RequireApprovalForRoomTypeChange;
        Connection.RequireApprovalForPriceChange = command.RequireApprovalForPriceChange;
        Connection.RequireApprovalForCheckedInBooking = command.RequireApprovalForCheckedInBooking;
        Connection.RowVersion = BitConverter.GetBytes(DateTime.UtcNow.Ticks);

        return Task.FromResult<OtaModificationSettingsRecord?>(MapModificationSettings(Connection));
    }

    public Task<OtaSyncQueueRecord> QueueSyncAsync(QueueOtaSyncCommand command, CancellationToken cancellationToken = default)
    {
        var existing = Queue.FirstOrDefault(item => item.PayloadHash == command.PayloadHash && item.SyncType == command.SyncType && item.QueueStatus is "Pending" or "Processing");
        if (existing is not null) return Task.FromResult(existing);
        var item = new OtaSyncQueueRecord
        {
            OtaSyncQueueId = Guid.NewGuid(),
            OtaConnectionId = Connection.OtaConnectionId,
            HotelId = Connection.HotelId,
            OtaChannelId = Connection.OtaChannelId,
            ChannelCode = Connection.ChannelCode,
            SyncType = command.SyncType,
            RoomTypeId = command.RoomTypeId,
            RatePlanId = command.RatePlanId,
            FromDate = command.FromDate,
            ToDate = command.ToDate,
            PayloadHash = command.PayloadHash,
            QueueStatus = "Pending",
            MaxAttempts = 3,
            RelatedEntityType = command.RelatedEntityType,
            RelatedEntityId = command.RelatedEntityId,
            EntityType = command.EntityType,
            EntityId = command.EntityId,
            IdempotencyKey = command.IdempotencyKey,
            PayloadScope = command.PayloadScope,
            DebounceUntilUtc = command.DebounceUntilUtc,
            ScheduledOnUtc = DateTime.UtcNow,
            CreatedOnUtc = DateTime.UtcNow
        };
        Queue.Add(item);
        return Task.FromResult(item);
    }

    public Task<OtaSyncQueueRecord> QueueAriSyncAsync(QueueOtaAriSyncCommand command, CancellationToken cancellationToken = default)
    {
        var existing = Queue.FirstOrDefault(item =>
            item.QueueStatus is "Pending" or "Processing" &&
            item.SyncType.Equals(command.SyncType, StringComparison.OrdinalIgnoreCase) &&
            (!string.IsNullOrWhiteSpace(command.IdempotencyKey)
                ? item.IdempotencyKey == command.IdempotencyKey
                : item.RoomTypeId == command.RoomTypeId && item.RatePlanId == command.RatePlanId && item.FromDate == command.FromDate && item.ToDate == command.ToDate));

        if (existing is not null)
        {
            existing.Priority = Math.Min(existing.Priority, command.Priority);
            existing.PayloadHash = string.IsNullOrWhiteSpace(command.PayloadHash) ? existing.PayloadHash : command.PayloadHash;
            existing.DebounceUntilUtc = command.DebounceUntilUtc ?? existing.DebounceUntilUtc;
            return Task.FromResult(existing);
        }

        var item = new OtaSyncQueueRecord
        {
            OtaSyncQueueId = Guid.NewGuid(),
            OtaConnectionId = command.OtaConnectionId,
            HotelId = Connection.HotelId,
            OtaChannelId = Connection.OtaChannelId,
            ChannelCode = Connection.ChannelCode,
            SyncType = command.SyncType,
            RoomTypeId = command.RoomTypeId,
            RatePlanId = command.RatePlanId,
            FromDate = command.FromDate,
            ToDate = command.ToDate,
            PayloadHash = command.PayloadHash,
            Priority = command.Priority,
            QueueStatus = "Pending",
            MaxAttempts = Connection.AriRetryMaxAttempts,
            RelatedEntityType = command.RelatedEntityType,
            RelatedEntityId = command.RelatedEntityId,
            EntityType = command.EntityType,
            EntityId = command.EntityId,
            IdempotencyKey = command.IdempotencyKey,
            PayloadScope = command.PayloadScope,
            DebounceUntilUtc = command.DebounceUntilUtc,
            ScheduledOnUtc = command.DebounceUntilUtc ?? DateTime.UtcNow,
            CreatedOnUtc = DateTime.UtcNow
        };
        Queue.Add(item);
        return Task.FromResult(item);
    }

    public Task<PagedResult<OtaSyncQueueRecord>> ListSyncQueueAsync(OtaSyncQueueQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult(Page(Queue, query.PageNumber, query.PageSize));

    public Task<OtaSyncQueueRecord?> GetSyncQueueItemAsync(Guid queueId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Queue.FirstOrDefault(item => item.OtaSyncQueueId == queueId));

    public Task<IReadOnlyList<OtaSyncQueueRecord>> ClaimDueSyncQueueAsync(ClaimOtaSyncQueueCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaSyncQueueRecord>>(Queue.Where(item => item.QueueStatus == "Pending").Take(command.BatchSize).ToList());

    public Task<OtaSyncQueueRecord?> RetrySyncQueueItemAsync(Guid queueId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var item = Queue.FirstOrDefault(x => x.OtaSyncQueueId == queueId);
        if (item is not null) item.QueueStatus = "Pending";
        return Task.FromResult(item);
    }

    public Task<OtaSyncQueueRecord?> CancelSyncQueueItemAsync(Guid queueId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var item = Queue.FirstOrDefault(x => x.OtaSyncQueueId == queueId);
        if (item is not null && item.QueueStatus == "Pending")
        {
            item.QueueStatus = "Cancelled";
            item.CompletedOnUtc = DateTime.UtcNow;
        }
        return Task.FromResult(item);
    }

    public Task CompleteSyncQueueItemAsync(CompleteOtaSyncQueueCommand command, CancellationToken cancellationToken = default)
    {
        var item = Queue.FirstOrDefault(x => x.OtaSyncQueueId == command.OtaSyncQueueId);
        if (item is not null)
        {
            item.QueueStatus = "Success";
            item.CompletedOnUtc = DateTime.UtcNow;
            item.LastProviderCorrelationId = command.ProviderCorrelationId;
        }
        return Task.CompletedTask;
    }

    public Task FailSyncQueueItemAsync(FailOtaSyncQueueCommand command, CancellationToken cancellationToken = default)
    {
        var item = Queue.FirstOrDefault(x => x.OtaSyncQueueId == command.OtaSyncQueueId);
        if (item is not null)
        {
            item.QueueStatus = "Failed";
            item.LastErrorCode = command.ErrorCode;
            item.LastErrorMessage = command.ErrorMessage;
            item.CompletedOnUtc = DateTime.UtcNow;
        }
        return Task.CompletedTask;
    }

    public Task<Guid> RecordSyncLogAsync(RecordOtaSyncLogCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        SyncLogs.Add(new OtaSyncLogRecord
        {
            OtaSyncLogId = id,
            OtaSyncQueueId = command.OtaSyncQueueId,
            OtaConnectionId = command.OtaConnectionId,
            HotelId = command.HotelId,
            OtaChannelId = command.OtaChannelId,
            ChannelCode = Connection.ChannelCode,
            AttemptNumber = command.AttemptNumber,
            RequestPayload = command.RequestPayload,
            ResponsePayload = command.ResponsePayload,
            HttpStatusCode = command.HttpStatusCode,
            ProviderErrorCode = command.ProviderErrorCode,
            ProviderErrorMessage = command.ProviderErrorMessage,
            SyncStatus = command.SyncStatus,
            StartedOnUtc = command.StartedOnUtc,
            CompletedOnUtc = command.CompletedOnUtc,
            DurationMs = command.DurationMs,
            CorrelationId = command.CorrelationId
        });
        return Task.FromResult(id);
    }

    public Task<PagedResult<OtaSyncLogRecord>> ListSyncLogsAsync(OtaSyncLogQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult(Page(SyncLogs, query.PageNumber, query.PageSize));

    public Task<OtaWebhookEventRecord> RecordWebhookEventAsync(RecordOtaWebhookEventCommand command, CancellationToken cancellationToken = default)
    {
        var existing = WebhookEvents.FirstOrDefault(item =>
            item.OtaConnectionId == command.OtaConnectionId &&
            ((!string.IsNullOrWhiteSpace(command.EventId) && item.EventId == command.EventId) ||
             (!string.IsNullOrWhiteSpace(command.PayloadHash) && item.PayloadHash == command.PayloadHash)));

        var record = new OtaWebhookEventRecord
        {
            OtaWebhookEventId = Guid.NewGuid(),
            OtaConnectionId = command.OtaConnectionId,
            HotelId = command.HotelId,
            OtaChannelId = command.OtaChannelId,
            EventId = command.EventId,
            EventType = command.EventType,
            ExternalReservationId = command.ExternalReservationId,
            RawPayload = command.RawPayload,
            HeadersJson = command.HeadersJson,
            SignatureHeader = command.SignatureHeader,
            IsSignatureVerified = command.IsSignatureVerified,
            PayloadHash = command.PayloadHash,
            CorrelationId = command.CorrelationId,
            ProcessingStatus = "Received",
            ReceivedOnUtc = DateTime.UtcNow,
            IsDuplicate = existing is not null
        };

        WebhookEvents.Add(record);
        return Task.FromResult(record);
    }

    public Task MarkWebhookEventAsync(MarkOtaWebhookEventCommand command, CancellationToken cancellationToken = default)
    {
        var webhook = WebhookEvents.FirstOrDefault(item => item.OtaWebhookEventId == command.OtaWebhookEventId);
        if (webhook is not null)
        {
            webhook.ProcessingStatus = command.ProcessingStatus;
            webhook.ErrorCode = command.ErrorCode;
            webhook.ErrorMessage = command.ErrorMessage;
            webhook.ProcessedOnUtc = DateTime.UtcNow;
        }

        return Task.CompletedTask;
    }

    public Task<OtaReservationImportRecord> UpsertReservationImportAsync(UpsertOtaReservationImportCommand command, CancellationToken cancellationToken = default)
    {
        var commandMessageId = ExtractJsonString(command.NormalizedPayloadJson, "externalMessageId");
        var existing = Imports.FirstOrDefault(item =>
            item.ExternalReservationId == command.ExternalReservationId &&
            item.ReservationAction == command.ReservationAction &&
            (!command.ReservationAction.Equals("Modify", StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(commandMessageId) &&
                 ExtractJsonString(item.NormalizedPayloadJson, "externalMessageId") == commandMessageId)));
        if (existing is not null) return Task.FromResult(existing);
        var import = new OtaReservationImportRecord
        {
            OtaReservationImportId = Guid.NewGuid(),
            OtaWebhookEventId = command.OtaWebhookEventId,
            OtaConnectionId = command.OtaConnectionId,
            HotelId = command.HotelId,
            OtaChannelId = command.OtaChannelId,
            ChannelCode = Connection.ChannelCode,
            ReservationAction = command.ReservationAction,
            ExternalReservationId = command.ExternalReservationId,
            ExternalReservationCode = command.ExternalReservationCode,
            OtaBookingBrandId = command.OtaBookingBrandId,
            BrandCode = BookingBrands.FirstOrDefault(brand => brand.OtaBookingBrandId == command.OtaBookingBrandId)?.BrandCode,
            ExternalRoomTypeCode = command.ExternalRoomTypeCode,
            ExternalRatePlanCode = command.ExternalRatePlanCode,
            CheckInDate = command.CheckInDate,
            CheckoutDate = command.CheckoutDate,
            GuestName = command.GuestName,
            GuestEmail = command.GuestEmail,
            GuestMobile = command.GuestMobile,
            Adults = command.Adults,
            Children = command.Children,
            TotalAmount = command.TotalAmount,
            CommissionAmount = command.CommissionAmount,
            ReferenceSellAmount = command.ReferenceSellAmount,
            NetInclusiveAmount = command.NetInclusiveAmount,
            AgodaPriceJson = command.AgodaPriceJson,
            GrossAmount = command.GrossAmount,
            NetAmount = command.NetAmount,
            TaxOnCommissionAmount = command.TaxOnCommissionAmount,
            ExpediaBusinessModel = command.ExpediaBusinessModel,
            VirtualCardStatus = command.VirtualCardStatus,
            VirtualCardTokenReference = command.VirtualCardTokenReference,
            MaskedCardNumber = command.MaskedCardNumber,
            VirtualCardActivationDate = command.VirtualCardActivationDate,
            VirtualCardExpiryDate = command.VirtualCardExpiryDate,
            ProviderConfirmationStatus = command.ProviderConfirmationStatus,
            ProviderConfirmationNumber = command.ProviderConfirmationNumber,
            ProviderConfirmedOnUtc = command.ProviderConfirmedOnUtc,
            ProviderConfirmationError = command.ProviderConfirmationError,
            GoMmtBookingVoucherUrl = command.GoMmtBookingVoucherUrl,
            GoMmtPaymentStatus = command.GoMmtPaymentStatus,
            GoMmtCustomerPaymentStatus = command.GoMmtCustomerPaymentStatus,
            GoMmtInvoiceStatus = command.GoMmtInvoiceStatus,
            IsMyBizBooking = command.IsMyBizBooking,
            IsMyPartnerBooking = command.IsMyPartnerBooking,
            GoMmtRawPaymentJson = command.GoMmtRawPaymentJson,
            CurrencyCode = command.CurrencyCode,
            PaymentCollectType = command.PaymentCollectType,
            ImportStatus = command.ImportStatus,
            NeedsReviewReason = command.NeedsReviewReason,
            LinkedBookingId = command.LinkedBookingId,
            RawPayloadJson = command.RawPayloadJson,
            NormalizedPayloadJson = command.NormalizedPayloadJson,
            ErrorMessage = command.ErrorMessage,
            CreatedOnUtc = DateTime.UtcNow
        };
        Imports.Add(import);
        return Task.FromResult(import);
    }

    public Task<OtaReservationImportRecord?> SaveExpediaReservationConfirmationAsync(SaveExpediaReservationConfirmationCommand command, CancellationToken cancellationToken = default)
    {
        var import = Imports.FirstOrDefault(item => item.OtaReservationImportId == command.OtaReservationImportId);
        if (import is not null)
        {
            import.ProviderConfirmationStatus = command.ProviderConfirmationStatus;
            import.ProviderConfirmationNumber = command.ProviderConfirmationNumber;
            import.ProviderConfirmedOnUtc = command.ProviderConfirmedOnUtc;
            import.ProviderConfirmationError = command.ProviderConfirmationError;
            import.ModifiedOnUtc = DateTime.UtcNow;
        }

        return Task.FromResult(import);
    }

    public Task<PagedResult<OtaReservationImportRecord>> ListReservationImportsAsync(OtaReservationImportQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult(Page(Imports, query.PageNumber, query.PageSize));

    public Task<OtaReservationImportRecord?> GetReservationImportAsync(Guid importId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Imports.FirstOrDefault(item => item.OtaReservationImportId == importId));

    public Task MarkReservationImportAsync(MarkOtaReservationImportCommand command, CancellationToken cancellationToken = default)
    {
        var import = Imports.FirstOrDefault(item => item.OtaReservationImportId == command.OtaReservationImportId);
        if (import is not null)
        {
            import.ImportStatus = command.ImportStatus;
            import.NeedsReviewReason = command.NeedsReviewReason;
            import.LinkedBookingId = command.LinkedBookingId ?? import.LinkedBookingId;
            import.ErrorMessage = command.ErrorMessage;
        }

        return Task.CompletedTask;
    }

    public Task<OtaBookingReferenceRecord?> GetBookingReferenceAsync(Guid connectionId, string externalReservationId, CancellationToken cancellationToken = default) =>
        Task.FromResult(References.FirstOrDefault(item => item.OtaConnectionId == connectionId && item.ExternalReservationId == externalReservationId));

    public Task<OtaBookingReferenceRecord?> FindBookingReferenceByBookingSourceAsync(Guid connectionId, string externalReservationId, CancellationToken cancellationToken = default) =>
        GetBookingReferenceAsync(connectionId, externalReservationId, cancellationToken);

    public Task<OtaCurrentBookingSnapshotRecord?> GetCurrentBookingSnapshotAsync(Guid connectionId, Guid bookingId, CancellationToken cancellationToken = default) =>
        Task.FromResult(CurrentBookingSnapshots.FirstOrDefault(item => item.BookingId == bookingId));

    public Task<OtaBookingReferenceRecord> CreateBookingReferenceAsync(CreateOtaBookingReferenceCommand command, CancellationToken cancellationToken = default)
    {
        var reference = new OtaBookingReferenceRecord
        {
            OtaBookingReferenceId = Guid.NewGuid(),
            BookingId = command.BookingId,
            HotelId = command.HotelId,
            OtaConnectionId = command.OtaConnectionId,
            OtaChannelId = command.OtaChannelId,
            OtaBookingBrandId = command.OtaBookingBrandId,
            BrandCode = BookingBrands.FirstOrDefault(brand => brand.OtaBookingBrandId == command.OtaBookingBrandId)?.BrandCode,
            ExternalReservationId = command.ExternalReservationId,
            ExternalReservationCode = command.ExternalReservationCode,
            CreatedOnUtc = DateTime.UtcNow
        };
        References.Add(reference);
        return Task.FromResult(reference);
    }

    public Task UpdateBookingReferenceExternalVersionAsync(UpdateOtaBookingReferenceVersionCommand command, CancellationToken cancellationToken = default)
    {
        var reference = References.FirstOrDefault(item => item.OtaConnectionId == command.OtaConnectionId && item.ExternalReservationId == command.ExternalReservationId);
        if (reference is not null)
        {
            reference.LastExternalModifiedOnUtc = command.LastExternalModifiedOnUtc ?? reference.LastExternalModifiedOnUtc;
            reference.LastExternalMessageId = string.IsNullOrWhiteSpace(command.LastExternalMessageId) ? reference.LastExternalMessageId : command.LastExternalMessageId;
        }

        return Task.CompletedTask;
    }

    public Task<OtaModificationReviewRecord?> GetModificationReviewByMessageAsync(Guid connectionId, string? externalMessageId, string externalReservationId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ModificationReviews.FirstOrDefault(item =>
            item.OtaConnectionId == connectionId &&
            !string.IsNullOrWhiteSpace(externalMessageId) &&
            item.ExternalMessageId == externalMessageId));

    public Task<OtaModificationReviewRecord?> GetModificationReviewByImportAsync(Guid importId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ModificationReviews.FirstOrDefault(item => item.OtaReservationImportId == importId));

    public Task<OtaModificationReviewRecord> UpsertModificationReviewAsync(UpsertOtaModificationReviewCommand command, CancellationToken cancellationToken = default)
    {
        var review = command.OtaModificationReviewId.HasValue
            ? ModificationReviews.FirstOrDefault(item => item.OtaModificationReviewId == command.OtaModificationReviewId.Value)
            : ModificationReviews.FirstOrDefault(item =>
                item.OtaConnectionId == command.OtaConnectionId &&
                !string.IsNullOrWhiteSpace(command.ExternalMessageId) &&
                item.ExternalMessageId == command.ExternalMessageId);

        if (review is null)
        {
            review = new OtaModificationReviewRecord
            {
                OtaModificationReviewId = command.OtaModificationReviewId ?? Guid.NewGuid(),
                OtaConnectionId = command.OtaConnectionId,
                HotelId = command.HotelId,
                OtaChannelId = command.OtaChannelId,
                OtaChannelName = Connection.ChannelName,
                ExternalReservationId = command.ExternalReservationId,
                CreatedOnUtc = DateTime.UtcNow,
                RowVersion = NewRowVersion()
            };
            ModificationReviews.Add(review);
        }

        review.OtaReservationImportId = command.OtaReservationImportId;
        review.BookingId = command.BookingId;
        review.ExternalReservationCode = command.ExternalReservationCode;
        review.ExternalMessageId = command.ExternalMessageId;
        review.ExternalModifiedOnUtc = command.ExternalModifiedOnUtc;
        review.ModificationType = command.ModificationType;
        review.RiskLevel = command.RiskLevel;
        review.ReviewStatus = command.ReviewStatus;
        review.CanAutoApply = command.CanAutoApply;
        review.RequiresApproval = command.RequiresApproval;
        review.CurrentBookingSnapshotJson = command.CurrentBookingSnapshotJson;
        review.OtaModifiedSnapshotJson = command.OtaModifiedSnapshotJson;
        review.ImpactSummaryJson = command.ImpactSummaryJson;
        review.ValidationStatus = command.ValidationStatus;
        review.ValidationErrorsJson = command.ValidationErrorsJson;
        review.RawPayloadJson = command.RawPayloadJson;
        review.ModifiedOnUtc = DateTime.UtcNow;
        review.RowVersion = NewRowVersion();
        return Task.FromResult(review);
    }

    public Task<IReadOnlyList<OtaModificationChangeRecord>> ReplaceModificationChangesAsync(Guid reviewId, IReadOnlyList<OtaModificationChangeRecord> changes, CancellationToken cancellationToken = default)
    {
        ModificationChanges.RemoveAll(item => item.OtaModificationReviewId == reviewId);
        foreach (var change in changes)
        {
            change.OtaModificationReviewId = reviewId;
            if (change.OtaModificationChangeId == Guid.Empty) change.OtaModificationChangeId = Guid.NewGuid();
            change.CreatedOnUtc = change.CreatedOnUtc == default ? DateTime.UtcNow : change.CreatedOnUtc;
            ModificationChanges.Add(change);
        }

        return Task.FromResult<IReadOnlyList<OtaModificationChangeRecord>>(ModificationChanges.Where(item => item.OtaModificationReviewId == reviewId).ToList());
    }

    public Task<OtaModificationStatusHistoryRecord> AddModificationStatusHistoryAsync(AddOtaModificationStatusHistoryCommand command, CancellationToken cancellationToken = default)
    {
        var item = new OtaModificationStatusHistoryRecord
        {
            Id = Guid.NewGuid(),
            OtaModificationReviewId = command.OtaModificationReviewId,
            OldStatus = command.OldStatus,
            NewStatus = command.NewStatus,
            Reason = command.Reason,
            Remarks = command.Remarks,
            ChangedBy = command.ChangedBy,
            ChangedOnUtc = DateTime.UtcNow
        };
        ModificationStatusHistory.Add(item);
        return Task.FromResult(item);
    }

    public Task<PagedResult<OtaModificationReviewRecord>> ListModificationReviewsAsync(OtaModificationReviewQuery query, CancellationToken cancellationToken = default)
    {
        var rows = ModificationReviews.AsEnumerable();
        if (query.HotelId.HasValue) rows = rows.Where(item => item.HotelId == query.HotelId);
        if (query.OtaConnectionId.HasValue) rows = rows.Where(item => item.OtaConnectionId == query.OtaConnectionId);
        if (!string.IsNullOrWhiteSpace(query.ReviewStatus)) rows = rows.Where(item => item.ReviewStatus == query.ReviewStatus);
        if (!string.IsNullOrWhiteSpace(query.RiskLevel)) rows = rows.Where(item => item.RiskLevel == query.RiskLevel);
        return Task.FromResult(Page(rows.ToList(), query.PageNumber, query.PageSize));
    }

    public Task<OtaModificationReviewRecord?> GetModificationReviewAsync(Guid reviewId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ModificationReviews.FirstOrDefault(item => item.OtaModificationReviewId == reviewId));

    public Task<IReadOnlyList<OtaModificationChangeRecord>> ListModificationChangesAsync(Guid reviewId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaModificationChangeRecord>>(ModificationChanges.Where(item => item.OtaModificationReviewId == reviewId).ToList());

    public Task<IReadOnlyList<OtaModificationStatusHistoryRecord>> ListModificationStatusHistoryAsync(Guid reviewId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OtaModificationStatusHistoryRecord>>(ModificationStatusHistory.Where(item => item.OtaModificationReviewId == reviewId).ToList());

    public Task<OtaModificationReviewRecord?> MarkModificationReviewAsync(MarkOtaModificationReviewCommand command, CancellationToken cancellationToken = default)
    {
        var review = ModificationReviews.FirstOrDefault(item => item.OtaModificationReviewId == command.OtaModificationReviewId);
        if (review is not null &&
            command.ExpectedRowVersion is not null &&
            (review.RowVersion is null || !command.ExpectedRowVersion.SequenceEqual(review.RowVersion)))
        {
            return Task.FromResult<OtaModificationReviewRecord?>(null);
        }

        if (review is not null)
        {
            review.ReviewStatus = command.ReviewStatus;
            review.ValidationStatus = command.ValidationStatus ?? review.ValidationStatus;
            review.ValidationErrorsJson = command.ValidationErrorsJson ?? review.ValidationErrorsJson;
            review.ReviewedBy = command.ReviewedBy ?? review.ReviewedBy;
            review.ReviewRemarks = command.ReviewRemarks ?? review.ReviewRemarks;
            review.AppliedBy = command.AppliedBy ?? review.AppliedBy;
            review.ApplyErrorMessage = command.ApplyErrorMessage;
            review.ModifiedOnUtc = DateTime.UtcNow;
            review.RowVersion = NewRowVersion();
            if (command.ReviewedBy.HasValue) review.ReviewedOnUtc = DateTime.UtcNow;
            if (command.AppliedBy.HasValue) review.AppliedOnUtc = DateTime.UtcNow;
        }

        return Task.FromResult(review);
    }

    public Task ApplyModificationToBookingAsync(ApplyOtaModificationToBookingCommand command, CancellationToken cancellationToken = default)
    {
        if (ApplyModificationException is not null)
        {
            throw ApplyModificationException;
        }

        AppliedModificationCommands.Add(command);
        return Task.CompletedTask;
    }

    public Task<OtaNeedsReviewRecord> CreateNeedsReviewAsync(CreateOtaNeedsReviewCommand command, CancellationToken cancellationToken = default)
    {
        var item = new OtaNeedsReviewRecord
        {
            NeedsReviewItemId = Guid.NewGuid(),
            HotelId = command.HotelId,
            OtaConnectionId = command.OtaConnectionId,
            OtaReservationImportId = command.OtaReservationImportId,
            ReviewReason = command.ReviewReason,
            SuggestedAction = command.SuggestedAction,
            ReviewStatus = "Open",
            CreatedOnUtc = DateTime.UtcNow
        };
        NeedsReview.Add(item);
        return Task.FromResult(item);
    }

    public Task<PagedResult<OtaNeedsReviewRecord>> ListNeedsReviewAsync(OtaNeedsReviewQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult(Page(NeedsReview, query.PageNumber, query.PageSize));

    public Task<OtaNeedsReviewRecord?> ResolveNeedsReviewAsync(ResolveOtaNeedsReviewCommand command, CancellationToken cancellationToken = default)
    {
        var item = NeedsReview.FirstOrDefault(x => x.NeedsReviewItemId == command.NeedsReviewItemId || x.OtaReservationImportId == command.OtaReservationImportId);
        if (item is not null)
        {
            item.ReviewStatus = command.ResolutionAction == "Ignore" ? "Ignored" : "Resolved";
            item.ResolutionAction = command.ResolutionAction;
            item.ResolutionNote = command.ResolutionNote;
            item.ResolvedBy = command.ActorId;
            item.ResolvedOnUtc = DateTime.UtcNow;
        }
        return Task.FromResult(item);
    }

    public Task<PagedResult<OtaErrorLogRecord>> ListErrorsAsync(OtaErrorQuery query, CancellationToken cancellationToken = default)
    {
        var rows = Errors.AsEnumerable();
        if (query.HotelId.HasValue) rows = rows.Where(item => item.HotelId == query.HotelId);
        if (query.OtaConnectionId.HasValue) rows = rows.Where(item => item.OtaConnectionId == query.OtaConnectionId);
        if (!string.IsNullOrWhiteSpace(query.ErrorSource)) rows = rows.Where(item => item.ErrorSource.Equals(query.ErrorSource, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(query.ChannelCode)) rows = rows.Where(item => item.ChannelCode?.Equals(query.ChannelCode, StringComparison.OrdinalIgnoreCase) == true);
        if (!string.IsNullOrWhiteSpace(query.Severity)) rows = rows.Where(item => item.Severity.Equals(query.Severity, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            rows = rows.Where(item =>
                item.ErrorSource.Contains(query.Search, StringComparison.OrdinalIgnoreCase) ||
                item.ErrorCode?.Contains(query.Search, StringComparison.OrdinalIgnoreCase) == true ||
                item.ErrorMessage.Contains(query.Search, StringComparison.OrdinalIgnoreCase) ||
                item.RelatedEntityType?.Contains(query.Search, StringComparison.OrdinalIgnoreCase) == true ||
                item.ChannelCode?.Contains(query.Search, StringComparison.OrdinalIgnoreCase) == true);
        }

        return Task.FromResult(Page(rows.ToList(), query.PageNumber, query.PageSize));
    }

    public Task<OtaErrorLogRecord?> GetErrorAsync(Guid errorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Errors.FirstOrDefault(item => item.OtaErrorLogId == errorId));

    public Task<OtaErrorLogRecord?> ResolveErrorAsync(ResolveOtaErrorCommand command, CancellationToken cancellationToken = default)
    {
        var error = Errors.FirstOrDefault(item => item.OtaErrorLogId == command.OtaErrorLogId);
        if (error is not null)
        {
            error.IsResolved = true;
            error.ResolvedBy = command.ActorId;
            error.ResolutionNote = command.ResolutionNote;
        }
        return Task.FromResult(error);
    }

    public Task<OtaDashboardSummaryRecord> GetDashboardSummaryAsync(Guid? hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaDashboardSummaryRecord
        {
            ActiveConnections = 1,
            PendingSyncCount = Queue.Count(item => item.QueueStatus == "Pending"),
            FailedSyncCount = Queue.Count(item => item.QueueStatus == "Failed"),
            NeedsReviewCount = NeedsReview.Count(item => item.ReviewStatus == "Open"),
            OpenErrorCount = Errors.Count(item => !item.IsResolved),
            ModificationNeedsReviewCount = ModificationReviews.Count(item => item.ReviewStatus is "NeedsReview" or "Validated" or "Approved"),
            ModificationFailedCount = ModificationReviews.Count(item => item.ReviewStatus == "Failed"),
            ModificationAutoAppliedCount = ModificationReviews.Count(item => item.ReviewStatus == "AutoApplied"),
            LatestModificationOnUtc = ModificationReviews.OrderByDescending(item => item.ModifiedOnUtc ?? item.CreatedOnUtc).FirstOrDefault()?.ModifiedOnUtc
        });

    public Task<PagedResult<OtaModificationReportRowRecord>> ListModificationReportRowsAsync(OtaModificationReportQuery query, CancellationToken cancellationToken = default)
    {
        var rows = ModificationReviews.AsEnumerable();
        if (query.HotelId.HasValue) rows = rows.Where(item => item.HotelId == query.HotelId);
        if (query.OtaConnectionId.HasValue) rows = rows.Where(item => item.OtaConnectionId == query.OtaConnectionId);
        if (!string.IsNullOrWhiteSpace(query.ReviewStatus)) rows = rows.Where(item => item.ReviewStatus == query.ReviewStatus);
        if (!string.IsNullOrWhiteSpace(query.RiskLevel)) rows = rows.Where(item => item.RiskLevel == query.RiskLevel);
        if (query.AppliedBy.HasValue) rows = rows.Where(item => item.AppliedBy == query.AppliedBy);

        var reportRows = rows.Select(item =>
        {
            var snapshot = DeserializeJson<OtaModificationBookingSnapshotDto>(item.OtaModifiedSnapshotJson);
            var impact = DeserializeJson<OtaModificationImpactSummaryDto>(item.ImpactSummaryJson);
            return new OtaModificationReportRowRecord
        {
            OtaModificationReviewId = item.OtaModificationReviewId,
            OtaReservationImportId = item.OtaReservationImportId,
            HotelId = item.HotelId,
            OtaConnectionId = item.OtaConnectionId,
            OtaChannelId = item.OtaChannelId,
            OtaChannelName = item.OtaChannelName,
            BookingId = item.BookingId,
            BookingNumber = item.BookingNumber,
            ExternalReservationId = item.ExternalReservationId,
            ExternalReservationCode = item.ExternalReservationCode,
            ModificationType = item.ModificationType,
            RiskLevel = item.RiskLevel,
            ReviewStatus = item.ReviewStatus,
            ValidationStatus = item.ValidationStatus,
            GuestName = snapshot?.GuestName,
            CheckInDate = snapshot?.CheckInDate,
            CheckoutDate = snapshot?.CheckoutDate,
            FinancialImpactAmount = impact?.AmountDifference,
            ImpactSummary = impact?.SummaryText,
            AppliedBy = item.AppliedBy,
            AppliedOnUtc = item.AppliedOnUtc,
            CreatedOnUtc = item.CreatedOnUtc
        };
        }).ToList();

        return Task.FromResult(Page(reportRows, query.PageNumber, query.PageSize));
    }

    public Task<OtaReconciliationRunRecord> CreateReconciliationRunAsync(CreateOtaReconciliationRunCommand command, CancellationToken cancellationToken = default)
    {
        var run = new OtaReconciliationRunRecord
        {
            OtaReconciliationRunId = Guid.NewGuid(),
            HotelId = command.HotelId,
            OtaConnectionId = command.OtaConnectionId,
            RunType = command.RunType,
            FromDate = command.FromDate,
            ToDate = command.ToDate,
            RunStatus = "Queued",
            SummaryJson = command.SummaryJson,
            CreatedBy = command.ActorId,
            CreatedOnUtc = DateTime.UtcNow
        };
        ReconciliationRuns.Add(run);
        return Task.FromResult(run);
    }

    public Task<PagedResult<OtaReconciliationRunRecord>> ListReconciliationRunsAsync(OtaReconciliationQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult(Page(ReconciliationRuns, query.PageNumber, query.PageSize));

    public Task<Guid> RecordAriValidationErrorAsync(RecordOtaAriValidationErrorCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        AriValidationErrors.Add(new OtaAriValidationErrorRecord
        {
            OtaAriValidationErrorId = id,
            OtaConnectionId = command.OtaConnectionId,
            HotelId = command.HotelId,
            OtaChannelId = command.OtaChannelId,
            RoomTypeId = command.RoomTypeId,
            RatePlanId = command.RatePlanId,
            FromDate = command.FromDate,
            ToDate = command.ToDate,
            ErrorCode = command.ErrorCode,
            ErrorMessage = command.ErrorMessage,
            ResolutionStatus = "Open",
            CreatedOnUtc = DateTime.UtcNow
        });
        return Task.FromResult(id);
    }

    public Task<PagedResult<OtaAriValidationErrorRecord>> ListAriValidationErrorsAsync(OtaAriValidationErrorQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult(Page(AriValidationErrors, query.PageNumber, query.PageSize));

    public Task<OtaAriValidationErrorRecord?> ResolveAriValidationErrorAsync(ResolveOtaAriValidationErrorCommand command, CancellationToken cancellationToken = default)
    {
        var item = AriValidationErrors.FirstOrDefault(error => error.OtaAriValidationErrorId == command.OtaAriValidationErrorId);
        if (item is not null)
        {
            item.ResolutionStatus = command.ResolutionStatus;
            item.ResolutionRemarks = command.ResolutionRemarks;
            item.ResolvedBy = command.ActorId;
            item.ResolvedOnUtc = DateTime.UtcNow;
        }

        return Task.FromResult(item);
    }

    public Task UpsertAriSyncStateAsync(UpsertOtaAriSyncStateCommand command, CancellationToken cancellationToken = default)
    {
        var existing = AriMatrixRows.FirstOrDefault(row =>
            row.RoomTypeId == command.RoomTypeId &&
            row.RatePlanId == command.RatePlanId &&
            row.Date == command.InventoryDate);
        if (existing is null)
        {
            AriMatrixRows.Add(new OtaAriMatrixRowRecord
            {
                Date = command.InventoryDate,
                RoomTypeId = command.RoomTypeId,
                RoomTypeName = "Deluxe",
                RatePlanId = command.RatePlanId,
                RatePlanName = command.RatePlanId.HasValue ? "BAR" : null,
                LastPushedRoomsToSell = command.LastPushedRoomsToSell,
                LastPushedRateAmount = command.LastPushedRateAmount,
                LastPushedStopSell = command.LastPushedStopSell,
                LastSyncStatus = command.IsSuccess ? "Success" : "Failed",
                LastSyncTimeUtc = DateTime.UtcNow,
                HasMismatch = false
            });
        }
        else
        {
            existing.LastPushedRoomsToSell = command.LastPushedRoomsToSell;
            existing.LastPushedRateAmount = command.LastPushedRateAmount;
            existing.LastPushedStopSell = command.LastPushedStopSell;
            existing.LastSyncStatus = command.IsSuccess ? "Success" : "Failed";
            existing.LastSyncTimeUtc = DateTime.UtcNow;
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<OtaAriMatrixRowRecord>> ListAriMatrixRowsAsync(OtaAriMatrixQuery query, CancellationToken cancellationToken = default)
    {
        var rows = AriMatrixRows
            .Where(row => row.Date >= query.FromDate && row.Date <= query.ToDate)
            .Where(row => !query.RoomTypeId.HasValue || row.RoomTypeId == query.RoomTypeId)
            .Where(row => !query.RatePlanId.HasValue || row.RatePlanId == query.RatePlanId)
            .Where(row => !query.MismatchOnly || row.HasMismatch)
            .ToList();
        return Task.FromResult<IReadOnlyList<OtaAriMatrixRowRecord>>(rows);
    }

    public Task<Guid> RecordErrorAsync(RecordOtaErrorCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        var channelCode = command.OtaChannelId switch
        {
            1 => "BOOKING_COM",
            2 => "AGODA",
            3 => "EXPEDIA",
            4 => "GO_MMT",
            _ => null
        };
        Errors.Add(new OtaErrorLogRecord
        {
            OtaErrorLogId = id,
            HotelId = command.HotelId,
            OtaConnectionId = command.OtaConnectionId,
            OtaChannelId = command.OtaChannelId,
            ChannelCode = channelCode,
            ErrorSource = command.ErrorSource,
            Severity = command.Severity,
            ErrorCode = command.ErrorCode,
            ErrorMessage = command.ErrorMessage,
            RelatedEntityType = command.RelatedEntityType,
            RelatedEntityId = command.RelatedEntityId,
            CreatedOnUtc = DateTime.UtcNow
        });
        return Task.FromResult(id);
    }

    private IReadOnlyList<OtaHotelConnectionRecord> ConnectionRows() =>
        Connections.Count == 0 ? [Connection] : Connections;

    private static PagedResult<T> Page<T>(IReadOnlyList<T> items, int page, int pageSize)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize is < 1 or > 200 ? 25 : pageSize;
        return new PagedResult<T>
        {
            Items = items.Skip((normalizedPage - 1) * normalizedPageSize).Take(normalizedPageSize).ToList(),
            TotalCount = items.Count,
            PageNumber = normalizedPage,
            PageSize = normalizedPageSize
        };
    }

    private static OtaAriSettingsRecord MapSettings(OtaHotelConnectionRecord connection) => new()
    {
        OtaConnectionId = connection.OtaConnectionId,
        HotelId = connection.HotelId,
        OtaChannelId = connection.OtaChannelId,
        ChannelCode = connection.ChannelCode,
        Status = connection.Status,
        IsAriSyncEnabled = connection.IsAriSyncEnabled,
        AutoSyncAvailability = connection.AutoSyncAvailability,
        AutoSyncRates = connection.AutoSyncRates,
        AutoSyncRestrictions = connection.AutoSyncRestrictions,
        AriSyncDelaySeconds = connection.AriSyncDelaySeconds,
        AriSyncHorizonDays = connection.AriSyncHorizonDays,
        FullRefreshSchedule = connection.FullRefreshSchedule,
        AriRetryMaxAttempts = connection.AriRetryMaxAttempts,
        RateSyncMode = connection.RateSyncMode,
        RestrictionSyncMode = connection.RestrictionSyncMode,
        SkipSourceOtaAfterOtaBookingImport = connection.SkipSourceOtaAfterOtaBookingImport,
        LastSuccessfulSyncOnUtc = connection.LastSuccessfulSyncOnUtc
    };

    private static OtaModificationSettingsRecord MapModificationSettings(OtaHotelConnectionRecord connection) => new()
    {
        OtaConnectionId = connection.OtaConnectionId,
        HotelId = connection.HotelId,
        OtaChannelId = connection.OtaChannelId,
        ChannelCode = connection.ChannelCode,
        Status = connection.Status,
        AutoApplyLowRiskModifications = connection.AutoApplyLowRiskModifications,
        AutoApplyMediumRiskModifications = connection.AutoApplyMediumRiskModifications,
        AutoApplyHighRiskModifications = connection.AutoApplyHighRiskModifications,
        ModificationPriceToleranceAmount = connection.ModificationPriceToleranceAmount,
        ModificationPriceTolerancePercentage = connection.ModificationPriceTolerancePercentage,
        RequireApprovalForDateChange = connection.RequireApprovalForDateChange,
        RequireApprovalForRoomTypeChange = connection.RequireApprovalForRoomTypeChange,
        RequireApprovalForPriceChange = connection.RequireApprovalForPriceChange,
        RequireApprovalForCheckedInBooking = connection.RequireApprovalForCheckedInBooking,
        RowVersion = connection.RowVersion ?? BitConverter.GetBytes(1L)
    };

    private static AgodaConnectionSettingsRecord MapAgodaSettings(OtaHotelConnectionRecord connection) => new()
    {
        OtaConnectionId = connection.OtaConnectionId,
        HotelId = connection.HotelId,
        OtaChannelId = connection.OtaChannelId,
        ChannelCode = connection.ChannelCode,
        ExternalHotelCode = connection.ExternalHotelCode,
        ConnectionStatus = connection.Status,
        Environment = connection.Environment,
        ProviderMode = connection.ProviderMode ?? "YCS",
        AgodaApiVersion = connection.AgodaApiVersion ?? "YCS5",
        ApiBaseUrl = connection.ApiBaseUrl,
        OAuthClientIdReference = connection.OAuthClientIdReference,
        OAuthClientSecretReference = connection.OAuthClientSecretReference,
        AccessTokenCacheKey = connection.AccessTokenCacheKey,
        AccessTokenExpiresOnUtc = connection.AccessTokenExpiresOnUtc,
        WhitelistedIpNotes = connection.WhitelistedIpNotes,
        AvailabilitySyncEnabled = connection.AutoSyncAvailability,
        RateSyncEnabled = connection.AutoSyncRates,
        RestrictionSyncEnabled = connection.AutoSyncRestrictions,
        BookingImportEnabled = connection.IsReservationImportEnabled,
        CancellationImportEnabled = connection.IsReservationImportEnabled,
        ModificationImportEnabled = connection.AutoApplyOtaModifications,
        AutoConfirmAgodaBookings = connection.AutoConfirmOtaBookings,
        AutoCancelOnAgodaCancellation = connection.AutoCancelOnOtaCancellation,
        AutoApplyAgodaModifications = connection.AutoApplyOtaModifications,
        BookingPollingIntervalMinutes = connection.BookingPollingIntervalMinutes,
        MaxRequestsPerHour = connection.MaxRequestsPerHour,
        MaxRequestsPerDay = connection.MaxRequestsPerDay,
        AriBatchSizeLimitBytes = connection.AriBatchSizeLimitBytes,
        LastSuccessfulSyncOnUtc = connection.LastSuccessfulSyncOnUtc,
        LastSuccessfulImportOnUtc = connection.LastSuccessfulImportOnUtc,
        RowVersion = connection.RowVersion ?? BitConverter.GetBytes(1L)
    };

    private static ExpediaConnectionSettingsRecord MapExpediaSettings(OtaHotelConnectionRecord connection) => new()
    {
        OtaConnectionId = connection.OtaConnectionId,
        HotelId = connection.HotelId,
        OtaChannelId = connection.OtaChannelId,
        ChannelCode = connection.ChannelCode,
        ExternalHotelCode = connection.ExternalHotelCode,
        ConnectionStatus = connection.Status,
        Environment = connection.Environment,
        ProviderMode = connection.ProviderMode ?? "EXPEDIA_CONNECT",
        ReservationManagementMode = connection.ReservationManagementMode ?? "BookingNotification",
        ApiBaseUrl = connection.ApiBaseUrl,
        CredentialReference = connection.CredentialReference,
        WebhookSecretReference = connection.WebhookSecretReference,
        ProductApiEnabled = true,
        AvailabilitySyncEnabled = connection.AutoSyncAvailability,
        RateSyncEnabled = connection.AutoSyncRates,
        RestrictionSyncEnabled = connection.AutoSyncRestrictions,
        BookingImportEnabled = connection.IsReservationImportEnabled,
        CancellationImportEnabled = connection.IsReservationImportEnabled,
        ModificationImportEnabled = connection.AutoApplyOtaModifications,
        AutoConfirmExpediaBookings = connection.AutoConfirmOtaBookings,
        AutoCancelOnExpediaCancellation = connection.AutoCancelOnOtaCancellation,
        AutoApplyExpediaModifications = connection.AutoApplyOtaModifications,
        RateTransmissionType = connection.RateSyncMode,
        BookingPollingIntervalMinutes = connection.BookingPollingIntervalMinutes,
        MaxRequestsPerHour = connection.MaxRequestsPerHour,
        MaxRequestsPerDay = connection.MaxRequestsPerDay,
        AriBatchSizeLimitBytes = connection.AriBatchSizeLimitBytes,
        LastSuccessfulSyncOnUtc = connection.LastSuccessfulSyncOnUtc,
        LastSuccessfulImportOnUtc = connection.LastSuccessfulImportOnUtc,
        RowVersion = connection.RowVersion ?? BitConverter.GetBytes(1L)
    };

    private static GoMmtConnectionSettingsRecord MapGoMmtSettings(OtaHotelConnectionRecord connection) => new()
    {
        OtaConnectionId = connection.OtaConnectionId,
        HotelId = connection.HotelId,
        OtaChannelId = connection.OtaChannelId,
        ChannelCode = connection.ChannelCode,
        ExternalHotelCode = connection.ExternalHotelCode,
        ConnectionStatus = connection.Status,
        Environment = connection.Environment,
        ProviderMode = connection.ProviderMode ?? "Manual",
        BrandMappingMode = "PayloadBrand",
        ApiBaseUrl = connection.ApiBaseUrl,
        AccessTokenReference = connection.CredentialReference,
        WebhookSecretReference = connection.WebhookSecretReference,
        EnableMakeMyTrip = true,
        EnableGoibibo = true,
        PushAvailabilityEnabled = connection.AutoSyncAvailability,
        PushRatesEnabled = connection.AutoSyncRates,
        PushRestrictionsEnabled = connection.AutoSyncRestrictions,
        BookingImportEnabled = connection.IsReservationImportEnabled,
        CancellationImportEnabled = connection.IsReservationImportEnabled,
        ModificationImportEnabled = connection.AutoApplyOtaModifications,
        PaymentStatusImportEnabled = false,
        SettlementImportEnabled = false,
        GstInvoiceUploadEnabled = false,
        ManualGstTrackingEnabled = true,
        AutoCancelOnOtaCancellation = connection.AutoCancelOnOtaCancellation,
        AutoApplyOtaModifications = connection.AutoApplyOtaModifications,
        BookingPollingIntervalMinutes = connection.BookingPollingIntervalMinutes,
        AriBatchSizeLimitBytes = connection.AriBatchSizeLimitBytes,
        LastSuccessfulSyncOnUtc = connection.LastSuccessfulSyncOnUtc,
        LastSuccessfulImportOnUtc = connection.LastSuccessfulImportOnUtc,
        RowVersion = connection.RowVersion ?? BitConverter.GetBytes(1L)
    };

    private static string? ExtractJsonString(string? json, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.TryGetProperty(propertyName, out var property) ? property.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static T? DeserializeJson<T>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return default;
        try { return JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web)); }
        catch (JsonException) { return default; }
    }

    private static byte[] NewRowVersion() =>
        BitConverter.GetBytes(DateTime.UtcNow.Ticks);
}

internal sealed class FakeOtaProviderFactory : IOtaProviderFactory
{
    public IOtaProviderAdapter Adapter { get; set; } = new FakeOtaProviderAdapter();

    public IOtaProviderAdapter GetAdapter(string otaCode) => Adapter;
    public bool TryGetAdapter(string otaCode, out IOtaProviderAdapter adapter)
    {
        adapter = Adapter;
        return true;
    }
}

internal class FakeOtaProviderAdapter : IOtaProviderAdapter
{
    public string OtaCode => "BOOKING_COM";

    public virtual Task<OtaTestConnectionResult> TestConnectionAsync(OtaConnectionContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaTestConnectionResult { Success = true, Status = "Ready", Message = "Ready" });

    public virtual Task<OtaSyncResult> PushAvailabilityAsync(OtaAvailabilitySyncRequest request, CancellationToken cancellationToken = default) => Sync();
    public virtual Task<OtaSyncResult> PushRatesAsync(OtaRateSyncRequest request, CancellationToken cancellationToken = default) => Sync();
    public virtual Task<OtaSyncResult> PushRestrictionsAsync(OtaRestrictionSyncRequest request, CancellationToken cancellationToken = default) => Sync();

    public virtual Task<OtaReservationPullResult> PullReservationsAsync(OtaReservationPullRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaReservationPullResult());

    public virtual Task<OtaWebhookParseResult> ParseWebhookAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaWebhookParseResult
        {
            Success = true,
            EventId = "evt-1",
            EventType = "Create",
            ExternalReservationId = "res-1",
            NormalizedPayloadJson = """{"reservationAction":"Create","externalReservationId":"res-1","externalRoomTypeCode":"DLX","externalRatePlanCode":"BAR","checkInDate":"2026-06-01","checkoutDate":"2026-06-03","guestName":"Ada Lovelace","adults":1,"children":0,"currencyCode":"INR"}"""
        });

    public virtual Task<OtaWebhookParseResult> ParseReservationModificationAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
        ParseWebhookAsync(request, cancellationToken);

    public virtual Task<OtaAcknowledgementResult> AcknowledgeModificationAsync(OtaModificationAcknowledgementRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaAcknowledgementResult { Success = true, Status = "Acknowledged", ProviderCorrelationId = "fake-mod-ack" });

    private static Task<OtaSyncResult> Sync() =>
        Task.FromResult(new OtaSyncResult { Success = true, SyncStatus = "Success" });
}

internal static class WebhookTestSignatures
{
    public const string SecretEnvironmentVariable = "ATITHI_TEST_OTA_WEBHOOK_SECRET";
    public const string SecretReference = "Env:" + SecretEnvironmentVariable;
    public const string Secret = "test-webhook-secret";

    public static string Hmac(string payload)
    {
        ConfigureSecret();
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(Secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
    }

    public static void ConfigureSecret() =>
        Environment.SetEnvironmentVariable(SecretEnvironmentVariable, Secret);
}
