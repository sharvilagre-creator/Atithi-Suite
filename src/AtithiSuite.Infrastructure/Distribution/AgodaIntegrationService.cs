using System.Text.Json;
using System.Text.Json.Serialization;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class AgodaIntegrationService : IAgodaIntegrationService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly IOtaRepository _repository;
    private readonly IOtaProviderFactory _providerFactory;
    private readonly IAgodaAuthService _authService;
    private readonly AgodaYcsClient _ycsClient;
    private readonly AgodaOtaDirectClient _otaDirectClient;
    private readonly AgodaProductMapper _productMapper;
    private readonly AgodaOptions _options;

    public AgodaIntegrationService(
        IOtaRepository repository,
        IOtaProviderFactory providerFactory,
        IAgodaAuthService authService,
        AgodaYcsClient ycsClient,
        AgodaOtaDirectClient otaDirectClient,
        AgodaProductMapper productMapper,
        IOptions<AgodaOptions>? options = null)
    {
        _repository = repository;
        _providerFactory = providerFactory;
        _authService = authService;
        _ycsClient = ycsClient;
        _otaDirectClient = otaDirectClient;
        _productMapper = productMapper;
        _options = options?.Value ?? new AgodaOptions();
    }

    public async Task<AgodaConnectionSettingsResponse?> GetSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var settings = await _repository.GetAgodaSettingsAsync(connectionId, cancellationToken);
        return settings is null ? null : await MapAsync(settings, cancellationToken);
    }

    public async Task<OtaApiResponse<AgodaConnectionSettingsResponse>> SaveSettingsAsync(Guid connectionId, AgodaConnectionSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetAgodaSettingsAsync(connectionId, cancellationToken);
        if (existing is null)
        {
            return Failure<AgodaConnectionSettingsResponse>("Agoda connection was not found.", "AGODA_CONNECTION_NOT_FOUND");
        }

        var mode = Normalize(request.ProviderMode) ?? "YCS";
        if (!mode.Equals("YCS", StringComparison.OrdinalIgnoreCase) && !mode.Equals("OTA_DIRECT", StringComparison.OrdinalIgnoreCase))
        {
            return Failure<AgodaConnectionSettingsResponse>("Agoda provider mode must be YCS or OTA_DIRECT.", "AGODA_PROVIDER_MODE_INVALID");
        }

        if (string.IsNullOrWhiteSpace(request.ExternalHotelCode))
        {
            return Failure<AgodaConnectionSettingsResponse>("Agoda external hotel code is required.", "AGODA_HOTEL_CODE_REQUIRED");
        }

        var oauthClientIdReference = PreserveConfiguredReference(request.OAuthClientIdReference, existing.OAuthClientIdReference);
        var oauthClientSecretReference = PreserveConfiguredReference(request.OAuthClientSecretReference, existing.OAuthClientSecretReference);
        var accessTokenCacheKey = PreserveConfiguredReference(request.AccessTokenCacheKey, existing.AccessTokenCacheKey) ?? connectionId.ToString("N");

        if (string.IsNullOrWhiteSpace(oauthClientIdReference) || string.IsNullOrWhiteSpace(oauthClientSecretReference))
        {
            return Failure<AgodaConnectionSettingsResponse>("Agoda OAuth references are required.", "AGODA_OAUTH_REFERENCE_REQUIRED");
        }

        var wantsProviderTraffic = request.AvailabilitySyncEnabled ||
            request.RateSyncEnabled ||
            request.RestrictionSyncEnabled ||
            request.BookingImportEnabled ||
            request.CancellationImportEnabled ||
            request.AutoConfirmAgodaBookings ||
            request.AutoCancelOnAgodaCancellation;

        if (existing.Environment.Equals("Production", StringComparison.OrdinalIgnoreCase) &&
            wantsProviderTraffic &&
            string.IsNullOrWhiteSpace(request.WhitelistedIpNotes))
        {
            return Failure<AgodaConnectionSettingsResponse>("Production Agoda traffic requires IP whitelist notes.", "AGODA_IP_WHITELIST_REQUIRED");
        }

        var rowVersion = DecodeRowVersion(request.RowVersion);
        if (!string.IsNullOrWhiteSpace(request.RowVersion) && rowVersion is null)
        {
            return Failure<AgodaConnectionSettingsResponse>("Agoda settings row version is invalid.", "AGODA_ROWVERSION_INVALID");
        }

        var saved = await _repository.SaveAgodaSettingsAsync(new SaveAgodaConnectionSettingsCommand
        {
            OtaConnectionId = connectionId,
            ProviderMode = mode.ToUpperInvariant(),
            AgodaApiVersion = Normalize(request.AgodaApiVersion) ?? "YCS5",
            ExternalHotelCode = request.ExternalHotelCode.Trim(),
            ApiBaseUrl = Normalize(request.ApiBaseUrl),
            OAuthClientIdReference = oauthClientIdReference,
            OAuthClientSecretReference = oauthClientSecretReference,
            AccessTokenCacheKey = accessTokenCacheKey,
            WhitelistedIpNotes = Normalize(request.WhitelistedIpNotes),
            AvailabilitySyncEnabled = request.AvailabilitySyncEnabled,
            RateSyncEnabled = request.RateSyncEnabled,
            RestrictionSyncEnabled = request.RestrictionSyncEnabled,
            BookingImportEnabled = request.BookingImportEnabled,
            CancellationImportEnabled = request.CancellationImportEnabled,
            ModificationImportEnabled = false,
            AutoConfirmAgodaBookings = request.AutoConfirmAgodaBookings,
            AutoCancelOnAgodaCancellation = request.AutoCancelOnAgodaCancellation,
            AutoApplyAgodaModifications = false,
            BookingPollingIntervalMinutes = Math.Clamp(request.BookingPollingIntervalMinutes, 5, 60),
            MaxRequestsPerHour = request.MaxRequestsPerHour is null ? null : Math.Clamp(request.MaxRequestsPerHour.Value, 1, 10_000),
            MaxRequestsPerDay = request.MaxRequestsPerDay is null ? null : Math.Clamp(request.MaxRequestsPerDay.Value, 1, 100_000),
            AriBatchSizeLimitBytes = request.AriBatchSizeLimitBytes is null ? 1_000_000 : Math.Clamp(request.AriBatchSizeLimitBytes.Value, 10_000, 1_000_000),
            ExpectedRowVersion = rowVersion,
            ActorId = actorId
        }, cancellationToken);

        if (saved is null)
        {
            return Failure<AgodaConnectionSettingsResponse>("Agoda settings were changed by another user or are not an Agoda connection.", "AGODA_SETTINGS_CONFLICT");
        }

        return new OtaApiResponse<AgodaConnectionSettingsResponse>
        {
            Success = true,
            Message = "Agoda settings saved.",
            Data = await MapAsync(saved, cancellationToken)
        };
    }

    public async Task<OtaApiResponse<AgodaTokenStatusResponse>> RefreshTokenAsync(Guid connectionId, AgodaTokenRefreshRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var settings = await _repository.GetAgodaSettingsAsync(connectionId, cancellationToken);
        if (settings is null)
        {
            return Failure<AgodaTokenStatusResponse>("Agoda connection was not found.", "AGODA_CONNECTION_NOT_FOUND");
        }

        var result = await _authService.RefreshAsync(settings, request.ForceRefresh, cancellationToken);
        return result.Status is "Failed" or "MissingCredentials" or "IpWhitelistRequired" or "ProviderClientNotConfigured"
            ? Failure<AgodaTokenStatusResponse>(result.LastError ?? "Agoda token refresh failed.", AgodaStatusCode(result.Status))
            : new OtaApiResponse<AgodaTokenStatusResponse>
            {
                Success = true,
                Message = result.ReusedExistingToken ? "Existing Agoda token is still valid." : "Agoda token refreshed.",
                Data = result
            };
    }

    public async Task<OtaApiResponse<AgodaProductFetchResponse>> FetchProductsAsync(Guid connectionId, AgodaProductFetchRequest request, CancellationToken cancellationToken = default)
    {
        var settings = await _repository.GetAgodaSettingsAsync(connectionId, cancellationToken);
        if (settings is null)
        {
            return Failure<AgodaProductFetchResponse>("Agoda connection was not found.", "AGODA_CONNECTION_NOT_FOUND");
        }

        var token = await _authService.GetStatusAsync(connectionId, cancellationToken);
        if (!token.Status.Equals("Active", StringComparison.OrdinalIgnoreCase) && !token.Status.Equals("ExpiringSoon", StringComparison.OrdinalIgnoreCase))
        {
            token = await _authService.RefreshAsync(settings, forceRefresh: false, cancellationToken);
        }

        if (token.Status.Equals("ProviderClientNotConfigured", StringComparison.OrdinalIgnoreCase))
        {
            return Failure<AgodaProductFetchResponse>(token.LastError ?? "Agoda product fetch is not configured for live provider traffic.", "AGODA_PROVIDER_CLIENT_NOT_CONFIGURED");
        }

        if (token.Status is "Failed" or "Missing" or "MissingCredentials" or "IpWhitelistRequired" or "Expired")
        {
            return Failure<AgodaProductFetchResponse>("Agoda token is not ready for product fetch.", "AGODA_TOKEN_NOT_READY");
        }

        if (!_options.AllowMockProviderResponses)
        {
            return Failure<AgodaProductFetchResponse>("Agoda product fetch is not configured for live provider traffic.", "AGODA_PROVIDER_CLIENT_NOT_CONFIGURED");
        }

        var products = settings.ProviderMode.Equals("OTA_DIRECT", StringComparison.OrdinalIgnoreCase)
            ? await _otaDirectClient.FetchProductsAsync(settings, cancellationToken)
            : await _ycsClient.FetchProductsAsync(settings, cancellationToken);

        var roomMappings = await _repository.ListRoomTypeMappingsAsync(connectionId, cancellationToken);
        var rateMappings = await _repository.ListRatePlanMappingsAsync(connectionId, cancellationToken);
        var items = _productMapper.Normalize(settings, request.IncludeInactive ? products : products.Where(item => item.Sellable), roomMappings, rateMappings);

        return new OtaApiResponse<AgodaProductFetchResponse>
        {
            Success = true,
            Message = "Agoda products fetched.",
            Data = new AgodaProductFetchResponse
            {
                ProviderMode = settings.ProviderMode,
                ProviderCorrelationId = $"agoda-products-{Guid.NewGuid():N}",
                Items = items
            }
        };
    }

    public async Task<OtaApiResponse<AgodaBookingPullResponse>> PullBookingsAsync(Guid connectionId, AgodaBookingPullRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null || !connection.ChannelCode.Equals("AGODA", StringComparison.OrdinalIgnoreCase))
        {
            return Failure<AgodaBookingPullResponse>("Agoda connection was not found.", "AGODA_CONNECTION_NOT_FOUND");
        }

        if (request.ToUtc <= request.FromUtc || request.ToUtc - request.FromUtc > TimeSpan.FromHours(24))
        {
            return Failure<AgodaBookingPullResponse>("Agoda booking pull window must be greater than zero and no more than 24 hours.", "AGODA_PULL_WINDOW_INVALID");
        }

        var settings = await _repository.GetAgodaSettingsAsync(connectionId, cancellationToken);
        if (settings is null)
        {
            return Failure<AgodaBookingPullResponse>("Agoda settings were not found.", "AGODA_SETTINGS_MISSING");
        }

        var token = await _authService.RefreshAsync(settings, forceRefresh: false, cancellationToken);
        if (token.Status.Equals("ProviderClientNotConfigured", StringComparison.OrdinalIgnoreCase))
        {
            return Failure<AgodaBookingPullResponse>(token.LastError ?? "Agoda booking pull is not configured for live provider traffic.", "AGODA_PROVIDER_CLIENT_NOT_CONFIGURED");
        }

        if (token.Status is "Failed" or "MissingCredentials" or "IpWhitelistRequired" or "Expired")
        {
            return Failure<AgodaBookingPullResponse>("Agoda token is not ready for booking pull.", "AGODA_TOKEN_NOT_READY");
        }

        if (!connection.IsReservationImportEnabled || !settings.BookingImportEnabled)
        {
            return Failure<AgodaBookingPullResponse>("Agoda booking import is disabled for this connection.", "AGODA_BOOKING_IMPORT_DISABLED");
        }

        if (!_options.AllowMockProviderResponses)
        {
            return Failure<AgodaBookingPullResponse>("Agoda booking pull is not configured for live provider traffic.", "AGODA_PROVIDER_CLIENT_NOT_CONFIGURED");
        }

        if (!_providerFactory.TryGetAdapter("AGODA", out var adapter))
        {
            return Failure<AgodaBookingPullResponse>("Agoda adapter is not registered.", "AGODA_ADAPTER_NOT_REGISTERED");
        }

        var result = await adapter.PullReservationsAsync(new OtaReservationPullRequest
        {
            Context = ToContext(connection),
            ModifiedSinceUtc = request.FromUtc
        }, cancellationToken);

        var importIds = new List<Guid>();
        var duplicates = 0;
        var needsReview = 0;
        var errors = 0;

        for (var i = 0; i < result.Reservations.Count; i++)
        {
            var parsed = result.Reservations[i];
            if (!parsed.Success)
            {
                errors++;
                continue;
            }

            var normalized = DeserializeNormalized(parsed.NormalizedPayloadJson) ?? new OtaNormalizedReservationDto
            {
                ReservationAction = parsed.EventType,
                ExternalReservationId = parsed.ExternalReservationId ?? Guid.NewGuid().ToString("N")
            };

            var import = await _repository.UpsertReservationImportAsync(new UpsertOtaReservationImportCommand
            {
                OtaConnectionId = connection.OtaConnectionId,
                HotelId = connection.HotelId,
                OtaChannelId = connection.OtaChannelId,
                ReservationAction = NormalizeAction(normalized.ReservationAction),
                ExternalReservationId = normalized.ExternalReservationId,
                ExternalReservationCode = normalized.ExternalReservationCode,
                ExternalRoomTypeCode = normalized.ExternalRoomTypeCode,
                ExternalRatePlanCode = normalized.ExternalRatePlanCode,
                CheckInDate = normalized.CheckInDate,
                CheckoutDate = normalized.CheckoutDate,
                GuestName = normalized.GuestName,
                GuestEmail = normalized.GuestEmail,
                GuestMobile = normalized.GuestMobile,
                Adults = normalized.Adults,
                Children = normalized.Children,
                TotalAmount = normalized.TotalAmount,
                CommissionAmount = normalized.CommissionAmount,
                ReferenceSellAmount = normalized.ReferenceSellAmount,
                NetInclusiveAmount = normalized.NetInclusiveAmount,
                AgodaPriceJson = normalized.AgodaPriceJson,
                CurrencyCode = string.IsNullOrWhiteSpace(normalized.CurrencyCode) ? "INR" : normalized.CurrencyCode,
                PaymentCollectType = normalized.PaymentCollectType,
                ImportStatus = connection.AutoConfirmOtaBookings ? "Received" : "NeedsReview",
                NeedsReviewReason = connection.AutoConfirmOtaBookings ? null : "Automatic Agoda booking confirmation is disabled for this connection.",
                RawPayloadJson = i < result.RawPayloads.Count ? result.RawPayloads[i] : null,
                NormalizedPayloadJson = parsed.NormalizedPayloadJson
            }, cancellationToken);

            if (import.ImportStatus.Equals("Duplicate", StringComparison.OrdinalIgnoreCase)) duplicates++;
            if (import.ImportStatus.Equals("NeedsReview", StringComparison.OrdinalIgnoreCase)) needsReview++;
            importIds.Add(import.OtaReservationImportId);
        }

        if (result.Success)
        {
            await _repository.RecordAgodaBookingPullCheckpointAsync(connectionId, request.ToUtc, actorId, cancellationToken);
        }

        return new OtaApiResponse<AgodaBookingPullResponse>
        {
            Success = result.Success,
            Message = result.Success ? "Agoda bookings pulled." : result.ErrorMessage ?? "Agoda booking pull completed with errors.",
            Data = new AgodaBookingPullResponse
            {
                Queued = false,
                PullWindowFromUtc = request.FromUtc,
                PullWindowToUtc = request.ToUtc,
                FetchedCount = result.Reservations.Count,
                ImportIds = importIds,
                DuplicateCount = duplicates,
                NeedsReviewCount = needsReview,
                ErrorCount = errors,
                ProviderCorrelationId = result.ProviderCorrelationId
            }
        };
    }

    public async Task<AgodaHealthPage> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListAgodaHealthAsync(new AgodaHealthQuery
        {
            HotelId = query.HotelId,
            Status = Normalize(query.Status),
            PageNumber = query.Page,
            PageSize = query.PageSize
        }, cancellationToken);

        return new AgodaHealthPage
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount
        };
    }

    private async Task<AgodaConnectionSettingsResponse> MapAsync(AgodaConnectionSettingsRecord record, CancellationToken cancellationToken)
    {
        var token = await _authService.GetStatusAsync(record.OtaConnectionId, cancellationToken);
        return new AgodaConnectionSettingsResponse
        {
            ConnectionId = record.OtaConnectionId,
            HotelId = record.HotelId,
            OtaChannelId = record.OtaChannelId,
            ChannelCode = record.ChannelCode,
            ConnectionStatus = record.ConnectionStatus,
            Environment = record.Environment,
            ProviderMode = record.ProviderMode,
            AgodaApiVersion = record.AgodaApiVersion,
            ExternalHotelCode = record.ExternalHotelCode,
            ApiBaseUrl = record.ApiBaseUrl,
            OAuthClientIdReference = Redact(record.OAuthClientIdReference) ?? string.Empty,
            OAuthClientSecretReference = Redact(record.OAuthClientSecretReference) ?? string.Empty,
            AccessTokenCacheKey = Redact(record.AccessTokenCacheKey),
            WhitelistedIpNotes = record.WhitelistedIpNotes,
            AvailabilitySyncEnabled = record.AvailabilitySyncEnabled,
            RateSyncEnabled = record.RateSyncEnabled,
            RestrictionSyncEnabled = record.RestrictionSyncEnabled,
            BookingImportEnabled = record.BookingImportEnabled,
            CancellationImportEnabled = record.CancellationImportEnabled,
            ModificationImportEnabled = false,
            AutoConfirmAgodaBookings = record.AutoConfirmAgodaBookings,
            AutoCancelOnAgodaCancellation = record.AutoCancelOnAgodaCancellation,
            AutoApplyAgodaModifications = false,
            BookingPollingIntervalMinutes = record.BookingPollingIntervalMinutes,
            MaxRequestsPerHour = record.MaxRequestsPerHour,
            MaxRequestsPerDay = record.MaxRequestsPerDay,
            AriBatchSizeLimitBytes = record.AriBatchSizeLimitBytes,
            RowVersion = EncodeRowVersion(record.RowVersion),
            TokenStatus = token,
            LastSuccessfulSyncOnUtc = record.LastSuccessfulSyncOnUtc,
            LastSuccessfulImportOnUtc = record.LastSuccessfulImportOnUtc
        };
    }

    private static AgodaHealthSummaryDto Map(AgodaHealthSummaryRecord record) => new()
    {
        ConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        HotelName = record.HotelName,
        ConnectionStatus = record.ConnectionStatus,
        ProviderMode = record.ProviderMode,
        TokenStatus = record.TokenStatus,
        TokenExpiresOnUtc = record.TokenExpiresOnUtc,
        IpWhitelistStatus = record.IpWhitelistStatus,
        LastAriSyncOnUtc = record.LastAriSyncOnUtc,
        LastBookingPollOnUtc = record.LastBookingPollOnUtc,
        PendingSyncCount = record.PendingSyncCount,
        FailedSyncCount = record.FailedSyncCount,
        BookingsImportedToday = record.BookingsImportedToday,
        NeedsReviewCount = record.NeedsReviewCount
    };

    private static OtaConnectionContext ToContext(OtaHotelConnectionRecord connection) => new()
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
    };

    private static OtaNormalizedReservationDto? DeserializeNormalized(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<OtaNormalizedReservationDto>(json, JsonOptions); }
        catch (JsonException) { return null; }
    }

    private static string NormalizeAction(string? value)
    {
        var candidate = Normalize(value) ?? "Create";
        if (candidate.Contains("cancel", StringComparison.OrdinalIgnoreCase)) return "Cancel";
        if (candidate.Contains("modify", StringComparison.OrdinalIgnoreCase) || candidate.Contains("update", StringComparison.OrdinalIgnoreCase)) return "Modify";
        return "Create";
    }

    private static string? Redact(string? value) => string.IsNullOrWhiteSpace(value) ? null : "configured";
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string? EncodeRowVersion(byte[]? value) => value is { Length: > 0 } ? Convert.ToBase64String(value) : null;
    private static string AgodaStatusCode(string status) =>
        status.Equals("ProviderClientNotConfigured", StringComparison.OrdinalIgnoreCase)
            ? "AGODA_PROVIDER_CLIENT_NOT_CONFIGURED"
            : status.ToUpperInvariant();

    private static string? PreserveConfiguredReference(string? requested, string? existing)
    {
        var value = Normalize(requested);
        if (value is null || value.Equals("configured", StringComparison.OrdinalIgnoreCase))
        {
            return Normalize(existing);
        }

        return value;
    }

    private static byte[]? DecodeRowVersion(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        try { return Convert.FromBase64String(value.Trim()); }
        catch (FormatException) { return null; }
    }

    private static OtaApiResponse<T> Failure<T>(string message, string code) => new()
    {
        Success = false,
        Message = $"{message} ({code})",
        Data = default
    };
}
