using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaConnectionService
{
    Task<IReadOnlyList<OtaChannelDto>> ListChannelsAsync(CancellationToken cancellationToken = default);
    Task<OtaPagedResult<OtaConnectionDto>> ListConnectionsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaConnectionDto?> GetConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaConnectionDto>> SaveConnectionAsync(Guid? connectionId, OtaConnectionSaveRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaProviderTestConnectionResultDto> TestConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaAriSettingsResponse?> GetAriSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaAriSettingsResponse>> SaveAriSettingsAsync(Guid connectionId, OtaAriSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaModificationSettingsResponse?> GetModificationSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaModificationSettingsResponse>> SaveModificationSettingsAsync(Guid connectionId, OtaModificationSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaRoomTypeMappingDto>> ListRoomTypeMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaRatePlanMappingDto>> ListRatePlanMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<IReadOnlyList<OtaRoomTypeMappingDto>>> UpsertRoomTypeMappingsAsync(Guid connectionId, OtaRoomMappingBatchRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<IReadOnlyList<OtaRatePlanMappingDto>>> UpsertRatePlanMappingsAsync(Guid connectionId, OtaRateMappingBatchRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaMappingCompletenessRecord> GetMappingCompletenessAsync(Guid connectionId, CancellationToken cancellationToken = default);
}

public sealed class OtaConnectionService : IOtaConnectionService
{
    private readonly IOtaRepository _repository;
    private readonly IOtaProviderFactory _providerFactory;
    private readonly IAuditLogService? _auditLogService;

    public OtaConnectionService(IOtaRepository repository, IOtaProviderFactory providerFactory, IAuditLogService? auditLogService = null)
    {
        _repository = repository;
        _providerFactory = providerFactory;
        _auditLogService = auditLogService;
    }

    public async Task<IReadOnlyList<OtaChannelDto>> ListChannelsAsync(CancellationToken cancellationToken = default) =>
        (await _repository.ListChannelsAsync(cancellationToken)).Select(Map).ToList();

    public async Task<OtaPagedResult<OtaConnectionDto>> ListConnectionsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListConnectionsAsync(new OtaConnectionQuery
        {
            HotelId = query.HotelId,
            OtaChannelId = query.OtaChannelId,
            Status = Normalize(query.Status),
            Search = Normalize(query.Search),
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaConnectionDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<OtaConnectionDto?> GetConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var record = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        return record is null ? null : Map(record);
    }

    public async Task<OtaApiResponse<OtaConnectionDto>> SaveConnectionAsync(Guid? connectionId, OtaConnectionSaveRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var status = Normalize(request.Status) ?? "Draft";
        var wantsAutomaticProcessing = request.IsAriSyncEnabled ||
            request.IsReservationImportEnabled ||
            request.AutoConfirmOtaBookings ||
            request.AutoApplyOtaModifications ||
            request.AutoCancelOnOtaCancellation ||
            status.Equals("Active", StringComparison.OrdinalIgnoreCase);

        if (wantsAutomaticProcessing && string.IsNullOrWhiteSpace(request.CredentialReference))
        {
            return Failure<OtaConnectionDto>("OTA credentials must be stored before enabling automatic processing.", "OTA_CREDENTIAL_REFERENCE_REQUIRED");
        }

        if (!connectionId.HasValue && wantsAutomaticProcessing)
        {
            return Failure<OtaConnectionDto>("Create the OTA connection in Draft, save room/rate mappings, then enable automatic processing.", "OTA_MAPPING_REQUIRED_BEFORE_AUTOMATION");
        }

        if (connectionId.HasValue && wantsAutomaticProcessing)
        {
            var completeness = await _repository.GetMappingCompletenessAsync(connectionId.Value, cancellationToken);
            if (!completeness.IsComplete)
            {
                return Failure<OtaConnectionDto>("Active room and rate mappings are required before enabling automatic OTA processing.", "OTA_MAPPING_INCOMPLETE");
            }
        }

        var existing = connectionId.HasValue
            ? await _repository.GetConnectionAsync(connectionId.Value, cancellationToken)
            : null;

        var saved = await _repository.SaveConnectionAsync(new SaveOtaConnectionCommand
        {
            OtaConnectionId = connectionId,
            HotelId = request.HotelId,
            OtaChannelId = request.OtaChannelId,
            ExternalHotelCode = request.ExternalHotelCode.Trim(),
            Environment = Normalize(request.Environment) ?? "Sandbox",
            ConnectionName = request.ConnectionName.Trim(),
            CredentialReference = request.CredentialReference.Trim(),
            WebhookSecretReference = Normalize(request.WebhookSecretReference),
            CertificateReference = Normalize(request.CertificateReference),
            AutoConfirmOtaBookings = request.AutoConfirmOtaBookings,
            AutoApplyOtaModifications = request.AutoApplyOtaModifications,
            AutoCancelOnOtaCancellation = request.AutoCancelOnOtaCancellation,
            IsAriSyncEnabled = request.IsAriSyncEnabled,
            IsReservationImportEnabled = request.IsReservationImportEnabled,
            AutoApplyLowRiskModifications = request.AutoApplyLowRiskModifications,
            AutoApplyMediumRiskModifications = request.AutoApplyMediumRiskModifications,
            AutoApplyHighRiskModifications = request.AutoApplyHighRiskModifications,
            ModificationPriceToleranceAmount = request.ModificationPriceToleranceAmount,
            ModificationPriceTolerancePercentage = request.ModificationPriceTolerancePercentage,
            RequireApprovalForDateChange = request.RequireApprovalForDateChange,
            RequireApprovalForRoomTypeChange = request.RequireApprovalForRoomTypeChange,
            RequireApprovalForPriceChange = request.RequireApprovalForPriceChange,
            RequireApprovalForCheckedInBooking = request.RequireApprovalForCheckedInBooking,
            RetryMaxAttempts = Math.Clamp(request.RetryMaxAttempts, 1, 10),
            Status = status,
            ActorId = actorId
        }, cancellationToken);

        if (saved is null)
        {
            return Failure<OtaConnectionDto>("OTA connection could not be saved.", "OTA_CONNECTION_SAVE_FAILED");
        }

        await AuditLogWriter.WriteAsync(
            _auditLogService,
            "OtaConnection",
            existing is null ? AuditLogWriter.Create : AuditLogWriter.Update,
            actorId,
            saved.HotelId,
            saved.OtaConnectionId,
            oldValue: existing is null ? null : new { existing.Status, existing.ConnectionName, existing.ExternalHotelCode },
            newValue: new { saved.Status, saved.ConnectionName, saved.ExternalHotelCode, saved.IsAriSyncEnabled, saved.IsReservationImportEnabled },
            cancellationToken: cancellationToken);

        return new OtaApiResponse<OtaConnectionDto>
        {
            Success = true,
            Message = existing is null ? "OTA connection created." : "OTA connection updated.",
            Data = Map(saved)
        };
    }

    public async Task<OtaProviderTestConnectionResultDto> TestConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return new OtaProviderTestConnectionResultDto
            {
                Success = false,
                Status = "NotFound",
                Message = "OTA connection was not found.",
                ErrorCode = "OTA_CONNECTION_NOT_FOUND"
            };
        }

        if (!_providerFactory.TryGetAdapter(connection.ChannelCode, out var adapter))
        {
            return new OtaProviderTestConnectionResultDto
            {
                Success = false,
                Status = "NotConfigured",
                Message = $"No provider adapter is registered for {connection.ChannelCode}.",
                ErrorCode = "OTA_PROVIDER_NOT_CONFIGURED"
            };
        }

        var result = await adapter.TestConnectionAsync(new OtaConnectionContext
        {
            OtaConnectionId = connection.OtaConnectionId,
            HotelId = connection.HotelId,
            OtaChannelId = connection.OtaChannelId,
            OtaCode = connection.ChannelCode,
            ExternalHotelCode = connection.ExternalHotelCode,
            Environment = connection.Environment,
            CredentialReference = connection.CredentialReference,
            WebhookSecretReference = connection.WebhookSecretReference,
            CertificateReference = connection.CertificateReference,
            ProviderMode = connection.ProviderMode,
            ApiBaseUrl = connection.ApiBaseUrl,
            OAuthClientIdReference = connection.OAuthClientIdReference,
            OAuthClientSecretReference = connection.OAuthClientSecretReference,
            AccessTokenCacheKey = connection.AccessTokenCacheKey,
            AccessTokenExpiresOnUtc = connection.AccessTokenExpiresOnUtc,
            AgodaApiVersion = connection.AgodaApiVersion,
            WhitelistedIpNotes = connection.WhitelistedIpNotes
        }, cancellationToken);

        return new OtaProviderTestConnectionResultDto
        {
            Success = result.Success,
            Status = result.Status,
            Message = result.Message,
            ProviderCorrelationId = result.ProviderCorrelationId,
            ErrorCode = result.ErrorCode
        };
    }

    public async Task<OtaAriSettingsResponse?> GetAriSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var settings = await _repository.GetAriSettingsAsync(connectionId, cancellationToken);
        return settings is null ? null : Map(settings);
    }

    public async Task<OtaApiResponse<OtaAriSettingsResponse>> SaveAriSettingsAsync(Guid connectionId, OtaAriSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return Failure<OtaAriSettingsResponse>("OTA connection was not found.", "OTA_CONNECTION_NOT_FOUND");
        }

        if (request.SyncHorizonDays is < 1 or > 365 || request.SyncDelaySeconds is < 0 or > 300 || request.RetryMaxAttempts is < 1 or > 10)
        {
            return Failure<OtaAriSettingsResponse>("ARI settings are outside the supported range.", "OTA_ARI_SETTINGS_INVALID");
        }

        var autoSyncAvailability = request.EmergencyDisableAriSync ? false : request.AutoSyncAvailability;
        var autoSyncRates = request.EmergencyDisableAriSync ? false : request.AutoSyncRates;
        var autoSyncRestrictions = request.EmergencyDisableAriSync ? false : request.AutoSyncRestrictions;
        var skipSourceOtaAfterImport = request.SkipSourceOtaAfterOtaBookingImport || request.EmergencyDisableAriSync;

        var wantsAutomaticSync = autoSyncAvailability || autoSyncRates || autoSyncRestrictions;
        if (wantsAutomaticSync)
        {
            var completeness = await _repository.GetMappingCompletenessAsync(connectionId, cancellationToken);
            if (!completeness.IsComplete)
            {
                return Failure<OtaAriSettingsResponse>("Active room and rate mappings are required before enabling automatic ARI sync.", "OTA_MAPPING_INCOMPLETE");
            }
        }

        var existing = await _repository.GetAriSettingsAsync(connectionId, cancellationToken);
        var saved = await _repository.SaveAriSettingsAsync(new SaveOtaAriSettingsCommand
        {
            OtaConnectionId = connectionId,
            AutoSyncAvailability = autoSyncAvailability,
            AutoSyncRates = autoSyncRates,
            AutoSyncRestrictions = autoSyncRestrictions,
            AriSyncDelaySeconds = request.SyncDelaySeconds,
            AriSyncHorizonDays = request.SyncHorizonDays,
            FullRefreshSchedule = Normalize(request.FullRefreshSchedule),
            AriRetryMaxAttempts = request.RetryMaxAttempts,
            RateSyncMode = Normalize(request.RateSyncMode) ?? "SellRate",
            RestrictionSyncMode = Normalize(request.RestrictionSyncMode) ?? "ProviderSupportedOnly",
            SkipSourceOtaAfterOtaBookingImport = skipSourceOtaAfterImport,
            ActorId = actorId
        }, cancellationToken);

        if (saved is null)
        {
            return Failure<OtaAriSettingsResponse>("ARI settings could not be saved.", "OTA_ARI_SETTINGS_SAVE_FAILED");
        }

        await AuditLogWriter.WriteAsync(
            _auditLogService,
            "OtaAriSettings",
            AuditLogWriter.Update,
            actorId,
            connection.HotelId,
            connectionId,
            oldValue: existing,
            newValue: saved,
            cancellationToken: cancellationToken);

        return new OtaApiResponse<OtaAriSettingsResponse>
        {
            Success = true,
            Message = "OTA ARI settings saved.",
            Data = Map(saved)
        };
    }

    public async Task<OtaModificationSettingsResponse?> GetModificationSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var settings = await _repository.GetModificationSettingsAsync(connectionId, cancellationToken);
        return settings is null ? null : Map(settings);
    }

    public async Task<OtaApiResponse<OtaModificationSettingsResponse>> SaveModificationSettingsAsync(Guid connectionId, OtaModificationSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return Failure<OtaModificationSettingsResponse>("OTA connection was not found.", "OTA_CONNECTION_NOT_FOUND");
        }

        if ((request.ModificationPriceToleranceAmount.HasValue && request.ModificationPriceToleranceAmount.Value < 0) ||
            (request.ModificationPriceTolerancePercentage.HasValue && request.ModificationPriceTolerancePercentage.Value is < 0 or > 100))
        {
            return Failure<OtaModificationSettingsResponse>("Modification price tolerance is outside the supported range.", "OTA_MODIFICATION_SETTINGS_INVALID");
        }

        var wantsAutoApply = request.AutoApplyLowRiskModifications ||
            request.AutoApplyMediumRiskModifications ||
            request.AutoApplyHighRiskModifications;
        if (wantsAutoApply)
        {
            var completeness = await _repository.GetMappingCompletenessAsync(connectionId, cancellationToken);
            if (!completeness.IsComplete)
            {
                return Failure<OtaModificationSettingsResponse>("Active room and rate mappings are required before enabling automatic OTA modification processing.", "OTA_MAPPING_INCOMPLETE");
            }
        }

        var existing = await _repository.GetModificationSettingsAsync(connectionId, cancellationToken);
        var expectedRowVersion = DecodeRowVersion(request.RowVersion);
        if (!string.IsNullOrWhiteSpace(request.RowVersion) && expectedRowVersion is null)
        {
            return Failure<OtaModificationSettingsResponse>("Modification settings row version is invalid.", "OTA_MODIFICATION_SETTINGS_ROWVERSION_INVALID");
        }

        var saved = await _repository.SaveModificationSettingsAsync(new SaveOtaModificationSettingsCommand
        {
            OtaConnectionId = connectionId,
            AutoApplyLowRiskModifications = request.AutoApplyLowRiskModifications,
            AutoApplyMediumRiskModifications = request.AutoApplyMediumRiskModifications,
            AutoApplyHighRiskModifications = request.AutoApplyHighRiskModifications,
            ModificationPriceToleranceAmount = request.ModificationPriceToleranceAmount,
            ModificationPriceTolerancePercentage = request.ModificationPriceTolerancePercentage,
            RequireApprovalForDateChange = request.RequireApprovalForDateChange,
            RequireApprovalForRoomTypeChange = request.RequireApprovalForRoomTypeChange,
            RequireApprovalForPriceChange = request.RequireApprovalForPriceChange,
            RequireApprovalForCheckedInBooking = request.RequireApprovalForCheckedInBooking,
            ExpectedRowVersion = expectedRowVersion,
            ActorId = actorId
        }, cancellationToken);

        if (saved is null)
        {
            if (!string.IsNullOrWhiteSpace(request.RowVersion) && existing is not null)
            {
                return Failure<OtaModificationSettingsResponse>("OTA modification settings were changed by another user.", "OTA_MODIFICATION_SETTINGS_CONFLICT");
            }

            return Failure<OtaModificationSettingsResponse>("OTA modification settings could not be saved.", "OTA_MODIFICATION_SETTINGS_SAVE_FAILED");
        }

        await AuditLogWriter.WriteAsync(
            _auditLogService,
            "OtaModificationSettings",
            AuditLogWriter.Update,
            actorId,
            connection.HotelId,
            connectionId,
            oldValue: existing,
            newValue: saved,
            cancellationToken: cancellationToken);

        return new OtaApiResponse<OtaModificationSettingsResponse>
        {
            Success = true,
            Message = "OTA modification settings saved.",
            Data = Map(saved)
        };
    }

    public async Task<IReadOnlyList<OtaRoomTypeMappingDto>> ListRoomTypeMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        (await _repository.ListRoomTypeMappingsAsync(connectionId, cancellationToken)).Select(Map).ToList();

    public async Task<IReadOnlyList<OtaRatePlanMappingDto>> ListRatePlanMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        (await _repository.ListRatePlanMappingsAsync(connectionId, cancellationToken)).Select(Map).ToList();

    public async Task<OtaApiResponse<IReadOnlyList<OtaRoomTypeMappingDto>>> UpsertRoomTypeMappingsAsync(Guid connectionId, OtaRoomMappingBatchRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return Failure<IReadOnlyList<OtaRoomTypeMappingDto>>("OTA connection was not found.", "OTA_CONNECTION_NOT_FOUND");
        }

        var rows = await _repository.UpsertRoomTypeMappingsAsync(new UpsertOtaRoomTypeMappingsCommand
        {
            OtaConnectionId = connectionId,
            ActorId = actorId,
            Mappings = request.Mappings.Select(item => new OtaRoomTypeMappingUpsertRecord
            {
                ExternalRoomTypeCode = item.ExternalRoomTypeCode.Trim(),
                ExternalRoomTypeName = Normalize(item.ExternalRoomTypeName),
                ExternalProductCode = Normalize(item.ExternalProductCode),
                ExternalProductName = Normalize(item.ExternalProductName),
                RoomTypeId = item.RoomTypeId,
                IsActive = item.IsActive
            }).ToList()
        }, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaRoomTypeMapping", AuditLogWriter.Update, actorId, connection.HotelId, connectionId, newValue: new { Count = rows.Count }, cancellationToken: cancellationToken);

        return new OtaApiResponse<IReadOnlyList<OtaRoomTypeMappingDto>>
        {
            Success = true,
            Message = "OTA room mappings saved.",
            Data = rows.Select(Map).ToList()
        };
    }

    public async Task<OtaApiResponse<IReadOnlyList<OtaRatePlanMappingDto>>> UpsertRatePlanMappingsAsync(Guid connectionId, OtaRateMappingBatchRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return Failure<IReadOnlyList<OtaRatePlanMappingDto>>("OTA connection was not found.", "OTA_CONNECTION_NOT_FOUND");
        }

        var rows = await _repository.UpsertRatePlanMappingsAsync(new UpsertOtaRatePlanMappingsCommand
        {
            OtaConnectionId = connectionId,
            ActorId = actorId,
            Mappings = request.Mappings.Select(item => new OtaRatePlanMappingUpsertRecord
            {
                ExternalRoomTypeCode = Normalize(item.ExternalRoomTypeCode),
                ExternalRatePlanCode = item.ExternalRatePlanCode.Trim(),
                ExternalRatePlanName = Normalize(item.ExternalRatePlanName),
                ExternalProductCode = Normalize(item.ExternalProductCode),
                ExternalProductName = Normalize(item.ExternalProductName),
                ExternalPackageCode = Normalize(item.ExternalPackageCode),
                ExternalPackageName = Normalize(item.ExternalPackageName),
                ExternalMealPlanCode = Normalize(item.ExternalMealPlanCode),
                ExternalInclusionCode = Normalize(item.ExternalInclusionCode),
                IsLinkedRate = item.IsLinkedRate,
                LinkedRateRuleJson = Normalize(item.LinkedRateRuleJson),
                RatePlanId = item.RatePlanId,
                OccupancyCode = Normalize(item.OccupancyCode),
                PricingMode = Normalize(item.PricingMode) ?? "SellRate",
                IsActive = item.IsActive
            }).ToList()
        }, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaRatePlanMapping", AuditLogWriter.Update, actorId, connection.HotelId, connectionId, newValue: new { Count = rows.Count }, cancellationToken: cancellationToken);

        return new OtaApiResponse<IReadOnlyList<OtaRatePlanMappingDto>>
        {
            Success = true,
            Message = "OTA rate mappings saved.",
            Data = rows.Select(Map).ToList()
        };
    }

    public Task<OtaMappingCompletenessRecord> GetMappingCompletenessAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        _repository.GetMappingCompletenessAsync(connectionId, cancellationToken);

    private static OtaChannelDto Map(OtaChannelRecord record) => new()
    {
        OtaChannelId = record.OtaChannelId,
        ChannelCode = record.ChannelCode,
        ChannelName = record.ChannelName,
        ProviderType = record.ProviderType,
        SupportsAriSync = record.SupportsAriSync,
        SupportsReservationImport = record.SupportsReservationImport,
        SupportsWebhook = record.SupportsWebhook,
        SupportsContentSync = record.SupportsContentSync,
        CertificationStatus = record.CertificationStatus,
        DisplayOrder = record.DisplayOrder,
        Status = record.Status
    };

    private static OtaAriSettingsResponse Map(OtaAriSettingsRecord record) => new()
    {
        ConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        OtaChannelId = record.OtaChannelId,
        ChannelCode = record.ChannelCode,
        Status = record.Status,
        AutoSyncAvailability = record.AutoSyncAvailability,
        AutoSyncRates = record.AutoSyncRates,
        AutoSyncRestrictions = record.AutoSyncRestrictions,
        SyncDelaySeconds = record.AriSyncDelaySeconds,
        SyncHorizonDays = record.AriSyncHorizonDays,
        FullRefreshSchedule = record.FullRefreshSchedule,
        RetryMaxAttempts = record.AriRetryMaxAttempts,
        RateSyncMode = record.RateSyncMode,
        RestrictionSyncMode = record.RestrictionSyncMode,
        SkipSourceOtaAfterOtaBookingImport = record.SkipSourceOtaAfterOtaBookingImport,
        EmergencyDisableAriSync = !record.AutoSyncAvailability && !record.AutoSyncRates && !record.AutoSyncRestrictions && record.SkipSourceOtaAfterOtaBookingImport,
        LastSuccessfulSyncOnUtc = record.LastSuccessfulSyncOnUtc
    };

    private static OtaModificationSettingsResponse Map(OtaModificationSettingsRecord record) => new()
    {
        ConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        OtaChannelId = record.OtaChannelId,
        ChannelCode = record.ChannelCode,
        Status = record.Status,
        AutoApplyLowRiskModifications = record.AutoApplyLowRiskModifications,
        AutoApplyMediumRiskModifications = record.AutoApplyMediumRiskModifications,
        AutoApplyHighRiskModifications = record.AutoApplyHighRiskModifications,
        ModificationPriceToleranceAmount = record.ModificationPriceToleranceAmount,
        ModificationPriceTolerancePercentage = record.ModificationPriceTolerancePercentage,
        RequireApprovalForDateChange = record.RequireApprovalForDateChange,
        RequireApprovalForRoomTypeChange = record.RequireApprovalForRoomTypeChange,
        RequireApprovalForPriceChange = record.RequireApprovalForPriceChange,
        RequireApprovalForCheckedInBooking = record.RequireApprovalForCheckedInBooking,
        RowVersion = EncodeRowVersion(record.RowVersion)
    };

    private static OtaConnectionDto Map(OtaHotelConnectionRecord record) => new()
    {
        OtaConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        OtaChannelId = record.OtaChannelId,
        ChannelCode = record.ChannelCode,
        ChannelName = record.ChannelName,
        ExternalHotelCode = record.ExternalHotelCode,
        Environment = record.Environment,
        ConnectionName = record.ConnectionName,
        CredentialReference = RedactReference(record.CredentialReference),
        WebhookSecretReference = RedactReference(record.WebhookSecretReference),
        CertificateReference = RedactReference(record.CertificateReference),
        ProviderMode = record.ProviderMode,
        ApiBaseUrl = record.ApiBaseUrl,
        OAuthClientIdReference = RedactReference(record.OAuthClientIdReference),
        OAuthClientSecretReference = RedactReference(record.OAuthClientSecretReference),
        AccessTokenCacheKey = RedactReference(record.AccessTokenCacheKey),
        AccessTokenExpiresOnUtc = record.AccessTokenExpiresOnUtc,
        AgodaApiVersion = record.AgodaApiVersion,
        WhitelistedIpNotes = record.WhitelistedIpNotes,
        MaxRequestsPerHour = record.MaxRequestsPerHour,
        MaxRequestsPerDay = record.MaxRequestsPerDay,
        BookingPollingIntervalMinutes = record.BookingPollingIntervalMinutes,
        AriBatchSizeLimitBytes = record.AriBatchSizeLimitBytes,
        AutoConfirmOtaBookings = record.AutoConfirmOtaBookings,
        AutoApplyOtaModifications = record.AutoApplyOtaModifications,
        AutoCancelOnOtaCancellation = record.AutoCancelOnOtaCancellation,
        IsAriSyncEnabled = record.IsAriSyncEnabled,
        IsReservationImportEnabled = record.IsReservationImportEnabled,
        AutoApplyLowRiskModifications = record.AutoApplyLowRiskModifications,
        AutoApplyMediumRiskModifications = record.AutoApplyMediumRiskModifications,
        AutoApplyHighRiskModifications = record.AutoApplyHighRiskModifications,
        ModificationPriceToleranceAmount = record.ModificationPriceToleranceAmount,
        ModificationPriceTolerancePercentage = record.ModificationPriceTolerancePercentage,
        RequireApprovalForDateChange = record.RequireApprovalForDateChange,
        RequireApprovalForRoomTypeChange = record.RequireApprovalForRoomTypeChange,
        RequireApprovalForPriceChange = record.RequireApprovalForPriceChange,
        RequireApprovalForCheckedInBooking = record.RequireApprovalForCheckedInBooking,
        RetryMaxAttempts = record.RetryMaxAttempts,
        Status = record.Status,
        LastSuccessfulSyncOnUtc = record.LastSuccessfulSyncOnUtc,
        LastSuccessfulImportOnUtc = record.LastSuccessfulImportOnUtc,
        CreatedOnUtc = record.CreatedOnUtc,
        ModifiedOnUtc = record.ModifiedOnUtc
    };

    private static OtaRoomTypeMappingDto Map(OtaRoomTypeMappingRecord record) => new()
    {
        OtaRoomTypeMappingId = record.OtaRoomTypeMappingId,
        OtaConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        ExternalRoomTypeCode = record.ExternalRoomTypeCode,
        ExternalRoomTypeName = record.ExternalRoomTypeName,
        ExternalProductCode = record.ExternalProductCode,
        ExternalProductName = record.ExternalProductName,
        RoomTypeId = record.RoomTypeId,
        RoomTypeName = record.RoomTypeName,
        IsActive = record.IsActive,
        LastVerifiedOnUtc = record.LastVerifiedOnUtc
    };

    private static OtaRatePlanMappingDto Map(OtaRatePlanMappingRecord record) => new()
    {
        OtaRatePlanMappingId = record.OtaRatePlanMappingId,
        OtaConnectionId = record.OtaConnectionId,
        OtaRoomTypeMappingId = record.OtaRoomTypeMappingId,
        HotelId = record.HotelId,
        ExternalRoomTypeCode = record.ExternalRoomTypeCode,
        ExternalRatePlanCode = record.ExternalRatePlanCode,
        ExternalRatePlanName = record.ExternalRatePlanName,
        ExternalProductCode = record.ExternalProductCode,
        ExternalProductName = record.ExternalProductName,
        ExternalPackageCode = record.ExternalPackageCode,
        ExternalPackageName = record.ExternalPackageName,
        ExternalMealPlanCode = record.ExternalMealPlanCode,
        ExternalInclusionCode = record.ExternalInclusionCode,
        IsLinkedRate = record.IsLinkedRate,
        LinkedRateRuleJson = record.LinkedRateRuleJson,
        RatePlanId = record.RatePlanId,
        RatePlanName = record.RatePlanName,
        OccupancyCode = record.OccupancyCode,
        PricingMode = record.PricingMode,
        IsActive = record.IsActive,
        LastVerifiedOnUtc = record.LastVerifiedOnUtc
    };

    private static string? RedactReference(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : "configured";

    private static string? EncodeRowVersion(byte[]? value) =>
        value is { Length: > 0 } ? Convert.ToBase64String(value) : null;

    private static byte[]? DecodeRowVersion(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        try { return Convert.FromBase64String(value.Trim()); }
        catch (FormatException) { return null; }
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static OtaApiResponse<T> Failure<T>(string message, string code) => new()
    {
        Success = false,
        Message = $"{message} ({code})",
        Data = default
    };

    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;
}
