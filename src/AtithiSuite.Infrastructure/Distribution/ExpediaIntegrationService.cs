using System.Text.Json;
using System.Text.Json.Serialization;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class ExpediaIntegrationService : IExpediaIntegrationService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static readonly HashSet<string> ProviderModes = new(StringComparer.OrdinalIgnoreCase)
    {
        "EXPEDIA_CONNECT", "QUICKCONNECT", "GRAPHQL"
    };

    private static readonly HashSet<string> ReservationModes = new(StringComparer.OrdinalIgnoreCase)
    {
        "BookingNotification", "BookingRetrieval", "ConfirmationRequired"
    };

    private static readonly HashSet<string> RateTransmissionTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "SellRate", "NetRate", "LowestAvailableRate"
    };

    private readonly IOtaRepository _repository;
    private readonly IOtaProviderFactory _providerFactory;
    private readonly ExpediaAuthHandler _authHandler;
    private readonly ExpediaReservationClient _reservationClient;
    private readonly ExpediaProductMapper _productMapper;
    private readonly ILogger<ExpediaIntegrationService>? _logger;

    public ExpediaIntegrationService(
        IOtaRepository repository,
        IOtaProviderFactory providerFactory,
        ExpediaAuthHandler authHandler,
        ExpediaReservationClient reservationClient,
        ExpediaProductMapper productMapper,
        ILogger<ExpediaIntegrationService>? logger = null)
    {
        _repository = repository;
        _providerFactory = providerFactory;
        _authHandler = authHandler;
        _reservationClient = reservationClient;
        _productMapper = productMapper;
        _logger = logger;
    }

    public async Task<ExpediaConnectionSettingsResponse?> GetSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var settings = await _repository.GetExpediaSettingsAsync(connectionId, cancellationToken);
        return settings is null ? null : Map(settings);
    }

    public async Task<OtaApiResponse<ExpediaConnectionSettingsResponse>> SaveSettingsAsync(Guid connectionId, ExpediaConnectionSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetExpediaSettingsAsync(connectionId, cancellationToken);
        if (existing is null)
        {
            return Failure<ExpediaConnectionSettingsResponse>("Expedia connection was not found.", "EXPEDIA_CONNECTION_NOT_FOUND");
        }

        var providerMode = Normalize(request.ProviderMode) ?? "EXPEDIA_CONNECT";
        if (!ProviderModes.Contains(providerMode))
        {
            return Failure<ExpediaConnectionSettingsResponse>("Expedia provider mode is invalid.", "EXPEDIA_PROVIDER_MODE_INVALID");
        }

        var reservationMode = Normalize(request.ReservationManagementMode) ?? "BookingNotification";
        if (!ReservationModes.Contains(reservationMode))
        {
            return Failure<ExpediaConnectionSettingsResponse>("Expedia reservation management mode is invalid.", "EXPEDIA_RESERVATION_MODE_INVALID");
        }

        var rateTransmission = Normalize(request.RateTransmissionType) ?? "SellRate";
        if (!RateTransmissionTypes.Contains(rateTransmission))
        {
            return Failure<ExpediaConnectionSettingsResponse>("Expedia rate transmission type is invalid.", "EXPEDIA_RATE_TRANSMISSION_INVALID");
        }

        if (string.IsNullOrWhiteSpace(request.ExternalHotelCode))
        {
            return Failure<ExpediaConnectionSettingsResponse>("Expedia hotel id is required.", "EXPEDIA_HOTEL_CODE_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(request.CredentialReference))
        {
            return Failure<ExpediaConnectionSettingsResponse>("Expedia credential reference is required.", "EXPEDIA_CREDENTIAL_REFERENCE_REQUIRED");
        }

        var wantsProviderTraffic = request.AvailabilitySyncEnabled ||
            request.RateSyncEnabled ||
            request.RestrictionSyncEnabled ||
            request.BookingImportEnabled ||
            request.CancellationImportEnabled ||
            request.AutoConfirmExpediaBookings ||
            request.AutoCancelOnExpediaCancellation;

        if (existing.Environment.Equals("Production", StringComparison.OrdinalIgnoreCase) &&
            wantsProviderTraffic &&
            string.IsNullOrWhiteSpace(request.ApiBaseUrl))
        {
            return Failure<ExpediaConnectionSettingsResponse>("Production Expedia traffic requires an API base URL.", "EXPEDIA_ENDPOINT_REQUIRED");
        }

        var rowVersion = DecodeRowVersion(request.RowVersion);
        if (!string.IsNullOrWhiteSpace(request.RowVersion) && rowVersion is null)
        {
            return Failure<ExpediaConnectionSettingsResponse>("Expedia settings row version is invalid.", "EXPEDIA_ROWVERSION_INVALID");
        }

        var saved = await _repository.SaveExpediaSettingsAsync(new SaveExpediaConnectionSettingsCommand
        {
            OtaConnectionId = connectionId,
            ProviderMode = providerMode.ToUpperInvariant(),
            ReservationManagementMode = reservationMode,
            ExternalHotelCode = request.ExternalHotelCode.Trim(),
            ApiBaseUrl = Normalize(request.ApiBaseUrl),
            CredentialReference = request.CredentialReference.Trim(),
            WebhookSecretReference = Normalize(request.WebhookSecretReference),
            ProductApiEnabled = request.ProductApiEnabled,
            AvailabilitySyncEnabled = request.AvailabilitySyncEnabled,
            RateSyncEnabled = request.RateSyncEnabled,
            RestrictionSyncEnabled = request.RestrictionSyncEnabled,
            BookingImportEnabled = request.BookingImportEnabled,
            CancellationImportEnabled = request.CancellationImportEnabled,
            ModificationImportEnabled = request.ModificationImportEnabled,
            AutoConfirmExpediaBookings = request.AutoConfirmExpediaBookings,
            AutoCancelOnExpediaCancellation = request.AutoCancelOnExpediaCancellation,
            AutoApplyExpediaModifications = request.AutoApplyExpediaModifications,
            RateTransmissionType = rateTransmission,
            BookingPollingIntervalMinutes = Math.Clamp(request.BookingPollingIntervalMinutes, 5, 60),
            MaxRequestsPerHour = request.MaxRequestsPerHour is null ? null : Math.Clamp(request.MaxRequestsPerHour.Value, 1, 10_000),
            MaxRequestsPerDay = request.MaxRequestsPerDay is null ? null : Math.Clamp(request.MaxRequestsPerDay.Value, 1, 100_000),
            AriBatchSizeLimitBytes = request.AriBatchSizeLimitBytes is null ? 1_000_000 : Math.Clamp(request.AriBatchSizeLimitBytes.Value, 10_000, 1_000_000),
            ExpectedRowVersion = rowVersion,
            ActorId = actorId
        }, cancellationToken);

        if (saved is null)
        {
            _logger?.LogWarning("Expedia settings save failed for connection {ConnectionId}: row version conflict or non-Expedia connection.", connectionId);
            return Failure<ExpediaConnectionSettingsResponse>("Expedia settings were changed by another user or are not an Expedia connection.", "EXPEDIA_SETTINGS_CONFLICT");
        }

        _logger?.LogInformation(
            "Expedia settings saved for connection {ConnectionId}: provider mode {ProviderMode}, reservation mode {ReservationMode}, ARI enabled {AriEnabled}, import enabled {ImportEnabled}.",
            connectionId,
            providerMode,
            reservationMode,
            request.AvailabilitySyncEnabled || request.RateSyncEnabled || request.RestrictionSyncEnabled,
            request.BookingImportEnabled);

        return new OtaApiResponse<ExpediaConnectionSettingsResponse>
        {
            Success = true,
            Message = "Expedia settings saved.",
            Data = Map(saved)
        };
    }

    public async Task<OtaApiResponse<ExpediaProductFetchResponse>> FetchProductsAsync(Guid connectionId, ExpediaProductFetchRequest request, CancellationToken cancellationToken = default)
    {
        var settings = await _repository.GetExpediaSettingsAsync(connectionId, cancellationToken);
        if (settings is null)
        {
            return Failure<ExpediaProductFetchResponse>("Expedia connection was not found.", "EXPEDIA_CONNECTION_NOT_FOUND");
        }

        if (!settings.ProductApiEnabled)
        {
            return Failure<ExpediaProductFetchResponse>("Expedia Product API is disabled for this connection.", "EXPEDIA_PRODUCT_API_DISABLED");
        }

        var check = _authHandler.Check(settings);
        if (!check.Success)
        {
            return Failure<ExpediaProductFetchResponse>(check.ErrorMessage ?? "Expedia credentials are not ready.", check.ErrorCode ?? "EXPEDIA_CREDENTIALS_NOT_READY");
        }

        var started = DateTime.UtcNow;
        var products = await _reservationClient.FetchProductsAsync(settings, cancellationToken);
        var roomMappings = await _repository.ListRoomTypeMappingsAsync(connectionId, cancellationToken);
        var rateMappings = await _repository.ListRatePlanMappingsAsync(connectionId, cancellationToken);
        var items = _productMapper.Normalize(settings, request.IncludeInactive ? products : products.Where(item => item.Sellable), roomMappings, rateMappings);

        var correlationId = $"expedia-products-{Guid.NewGuid():N}";
        _logger?.LogInformation(
            "Expedia product fetch completed for connection {ConnectionId}: {ProductCount} products, correlation {ProviderCorrelationId}, latency {LatencyMs}ms.",
            connectionId,
            items.Count,
            correlationId,
            (int)Math.Max(0, (DateTime.UtcNow - started).TotalMilliseconds));

        return new OtaApiResponse<ExpediaProductFetchResponse>
        {
            Success = true,
            Message = "Expedia products fetched.",
            Data = new ExpediaProductFetchResponse
            {
                ProviderMode = settings.ProviderMode,
                ReservationManagementMode = settings.ReservationManagementMode,
                ProviderCorrelationId = correlationId,
                Items = items
            }
        };
    }

    public async Task<OtaApiResponse<ExpediaReservationPullResponse>> PullReservationsAsync(Guid connectionId, ExpediaReservationPullRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null || !connection.ChannelCode.Equals("EXPEDIA", StringComparison.OrdinalIgnoreCase))
        {
            return Failure<ExpediaReservationPullResponse>("Expedia connection was not found.", "EXPEDIA_CONNECTION_NOT_FOUND");
        }

        if (!connection.IsReservationImportEnabled)
        {
            return Failure<ExpediaReservationPullResponse>("Expedia reservation import is disabled for this connection.", "EXPEDIA_IMPORT_DISABLED");
        }

        if (request.ToUtc <= request.FromUtc || request.ToUtc - request.FromUtc > TimeSpan.FromHours(24))
        {
            return Failure<ExpediaReservationPullResponse>("Expedia reservation pull window must be greater than zero and no more than 24 hours.", "EXPEDIA_PULL_WINDOW_INVALID");
        }

        var settings = await _repository.GetExpediaSettingsAsync(connectionId, cancellationToken);
        if (settings is null)
        {
            return Failure<ExpediaReservationPullResponse>("Expedia settings were not found.", "EXPEDIA_SETTINGS_MISSING");
        }

        var check = _authHandler.Check(settings);
        if (!check.Success)
        {
            return Failure<ExpediaReservationPullResponse>(check.ErrorMessage ?? "Expedia credentials are not ready.", check.ErrorCode ?? "EXPEDIA_CREDENTIALS_NOT_READY");
        }

        if (!_providerFactory.TryGetAdapter("EXPEDIA", out var adapter))
        {
            return Failure<ExpediaReservationPullResponse>("Expedia adapter is not registered.", "EXPEDIA_ADAPTER_NOT_REGISTERED");
        }

        var started = DateTime.UtcNow;
        var result = await adapter.PullReservationsAsync(new OtaReservationPullRequest
        {
            Context = ToContext(connection),
            ModifiedSinceUtc = request.FromUtc
        }, cancellationToken);

        var importIds = new List<Guid>();
        var duplicates = 0;
        var needsReview = 0;
        var confirmationRequired = 0;
        var errors = 0;

        for (var i = 0; i < result.Reservations.Count; i++)
        {
            var parsed = result.Reservations[i];
            if (!parsed.Success)
            {
                errors++;
                _logger?.LogWarning(
                    "Expedia reservation import parse failed for connection {ConnectionId}: reservation index {ReservationIndex}, correlation {ProviderCorrelationId}.",
                    connectionId,
                    i,
                    result.ProviderCorrelationId);
                continue;
            }

            var normalized = DeserializeNormalized(parsed.NormalizedPayloadJson) ?? new OtaNormalizedReservationDto
            {
                ReservationAction = parsed.EventType,
                ExternalReservationId = parsed.ExternalReservationId ?? Guid.NewGuid().ToString("N")
            };

            var isConfirmationRequired = settings.ReservationManagementMode.Equals("ConfirmationRequired", StringComparison.OrdinalIgnoreCase) ||
                normalized.ProviderConfirmationStatus.Equals("Pending", StringComparison.OrdinalIgnoreCase);
            if (isConfirmationRequired) confirmationRequired++;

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
                GrossAmount = normalized.GrossAmount,
                NetAmount = normalized.NetAmount,
                TaxOnCommissionAmount = normalized.TaxOnCommissionAmount,
                ExpediaBusinessModel = normalized.ExpediaBusinessModel,
                VirtualCardStatus = normalized.VirtualCardStatus,
                VirtualCardTokenReference = normalized.VirtualCardTokenReference,
                MaskedCardNumber = normalized.MaskedCardNumber,
                VirtualCardActivationDate = normalized.VirtualCardActivationDate,
                VirtualCardExpiryDate = normalized.VirtualCardExpiryDate,
                ProviderConfirmationStatus = isConfirmationRequired ? "Pending" : normalized.ProviderConfirmationStatus,
                ProviderConfirmationNumber = normalized.ProviderConfirmationNumber,
                ProviderConfirmedOnUtc = normalized.ProviderConfirmedOnUtc,
                ProviderConfirmationError = normalized.ProviderConfirmationError,
                CurrencyCode = string.IsNullOrWhiteSpace(normalized.CurrencyCode) ? "INR" : normalized.CurrencyCode,
                PaymentCollectType = normalized.PaymentCollectType,
                ImportStatus = connection.AutoConfirmOtaBookings ? "Received" : "NeedsReview",
                NeedsReviewReason = connection.AutoConfirmOtaBookings ? null : "Automatic Expedia booking confirmation is disabled for this connection.",
                RawPayloadJson = i < result.RawPayloads.Count ? result.RawPayloads[i] : null,
                NormalizedPayloadJson = parsed.NormalizedPayloadJson
            }, cancellationToken);

            if (import.ImportStatus.Equals("Duplicate", StringComparison.OrdinalIgnoreCase)) duplicates++;
            if (import.ImportStatus.Equals("NeedsReview", StringComparison.OrdinalIgnoreCase)) needsReview++;
            importIds.Add(import.OtaReservationImportId);
        }

        _logger?.LogInformation(
            "Expedia reservation pull completed for connection {ConnectionId}: success {Success}, fetched {FetchedCount}, duplicates {DuplicateCount}, needs review {NeedsReviewCount}, errors {ErrorCount}, confirmation required {ConfirmationRequiredCount}, correlation {ProviderCorrelationId}, latency {LatencyMs}ms.",
            connectionId,
            result.Success,
            result.Reservations.Count,
            duplicates,
            needsReview,
            errors,
            confirmationRequired,
            result.ProviderCorrelationId,
            (int)Math.Max(0, (DateTime.UtcNow - started).TotalMilliseconds));

        if (result.Success)
        {
            await _repository.RecordExpediaReservationPullCheckpointAsync(connectionId, request.ToUtc, actorId, cancellationToken);
        }

        return new OtaApiResponse<ExpediaReservationPullResponse>
        {
            Success = result.Success,
            Message = result.Success ? "Expedia reservations pulled." : result.ErrorMessage ?? "Expedia reservation pull completed with errors.",
            Data = new ExpediaReservationPullResponse
            {
                Queued = false,
                PullWindowFromUtc = request.FromUtc,
                PullWindowToUtc = request.ToUtc,
                FetchedCount = result.Reservations.Count,
                ImportIds = importIds,
                DuplicateCount = duplicates,
                NeedsReviewCount = needsReview,
                ConfirmationRequiredCount = confirmationRequired,
                ErrorCount = errors,
                ProviderCorrelationId = result.ProviderCorrelationId
            }
        };
    }

    public async Task<OtaApiResponse<ExpediaReservationConfirmationResponse>> ConfirmReservationAsync(Guid importId, ExpediaReservationConfirmationRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var import = await _repository.GetReservationImportAsync(importId, cancellationToken);
        if (import is null || !import.ChannelCode.Equals("EXPEDIA", StringComparison.OrdinalIgnoreCase))
        {
            return Failure<ExpediaReservationConfirmationResponse>("Expedia reservation import was not found.", "EXPEDIA_IMPORT_NOT_FOUND");
        }

        if (import.ProviderConfirmationStatus.Equals("Confirmed", StringComparison.OrdinalIgnoreCase))
        {
            return new OtaApiResponse<ExpediaReservationConfirmationResponse>
            {
                Success = true,
                Message = "Expedia reservation is already confirmed.",
                Data = MapConfirmation(import)
            };
        }

        if (import.ProviderConfirmationStatus.Equals("NotRequired", StringComparison.OrdinalIgnoreCase) &&
            !request.ConfirmationStatus.Equals("NotRequired", StringComparison.OrdinalIgnoreCase))
        {
            return Failure<ExpediaReservationConfirmationResponse>("Expedia confirmation is not required for this reservation.", "EXPEDIA_CONFIRMATION_NOT_REQUIRED");
        }

        var started = DateTime.UtcNow;
        var response = await _reservationClient.ConfirmReservationAsync(import, request, cancellationToken);
        var saved = await _repository.SaveExpediaReservationConfirmationAsync(new SaveExpediaReservationConfirmationCommand
        {
            OtaReservationImportId = importId,
            ProviderConfirmationStatus = response.ProviderConfirmationStatus,
            ProviderConfirmationNumber = response.ProviderConfirmationNumber,
            ProviderConfirmedOnUtc = response.ProviderConfirmedOnUtc,
            ProviderConfirmationError = response.ProviderConfirmationError
        }, cancellationToken);

        if (response.ProviderConfirmationStatus.Equals("Failed", StringComparison.OrdinalIgnoreCase))
        {
            _logger?.LogWarning(
                "Expedia confirmation failed for import {ImportId}: status {ProviderConfirmationStatus}, correlation {ProviderCorrelationId}, latency {LatencyMs}ms.",
                importId,
                response.ProviderConfirmationStatus,
                response.ProviderCorrelationId,
                (int)Math.Max(0, (DateTime.UtcNow - started).TotalMilliseconds));
        }
        else
        {
            _logger?.LogInformation(
                "Expedia confirmation saved for import {ImportId}: status {ProviderConfirmationStatus}, correlation {ProviderCorrelationId}, latency {LatencyMs}ms.",
                importId,
                response.ProviderConfirmationStatus,
                response.ProviderCorrelationId,
                (int)Math.Max(0, (DateTime.UtcNow - started).TotalMilliseconds));
        }

        return new OtaApiResponse<ExpediaReservationConfirmationResponse>
        {
            Success = saved is not null && !response.ProviderConfirmationStatus.Equals("Failed", StringComparison.OrdinalIgnoreCase),
            Message = response.ProviderConfirmationStatus.Equals("Failed", StringComparison.OrdinalIgnoreCase)
                ? response.ProviderConfirmationError ?? "Expedia reservation confirmation failed."
                : "Expedia reservation confirmation saved.",
            Data = saved is null ? response : MapConfirmation(saved, response.ProviderCorrelationId)
        };
    }

    public async Task<ExpediaHealthPage> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListExpediaHealthAsync(new ExpediaHealthQuery
        {
            HotelId = query.HotelId,
            Status = Normalize(query.Status),
            PageNumber = query.Page,
            PageSize = query.PageSize
        }, cancellationToken);

        return new ExpediaHealthPage
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount
        };
    }

    private ExpediaConnectionSettingsResponse Map(ExpediaConnectionSettingsRecord record)
    {
        var credential = _authHandler.Check(record);
        return new ExpediaConnectionSettingsResponse
        {
            ConnectionId = record.OtaConnectionId,
            HotelId = record.HotelId,
            OtaChannelId = record.OtaChannelId,
            ChannelCode = record.ChannelCode,
            ConnectionStatus = record.ConnectionStatus,
            Environment = record.Environment,
            ProviderMode = record.ProviderMode,
            ReservationManagementMode = record.ReservationManagementMode,
            ExternalHotelCode = record.ExternalHotelCode,
            ApiBaseUrl = record.ApiBaseUrl,
            CredentialReference = Redact(record.CredentialReference) ?? string.Empty,
            WebhookSecretReference = Redact(record.WebhookSecretReference),
            ProductApiEnabled = record.ProductApiEnabled,
            AvailabilitySyncEnabled = record.AvailabilitySyncEnabled,
            RateSyncEnabled = record.RateSyncEnabled,
            RestrictionSyncEnabled = record.RestrictionSyncEnabled,
            BookingImportEnabled = record.BookingImportEnabled,
            CancellationImportEnabled = record.CancellationImportEnabled,
            ModificationImportEnabled = record.ModificationImportEnabled,
            AutoConfirmExpediaBookings = record.AutoConfirmExpediaBookings,
            AutoCancelOnExpediaCancellation = record.AutoCancelOnExpediaCancellation,
            AutoApplyExpediaModifications = record.AutoApplyExpediaModifications,
            RateTransmissionType = record.RateTransmissionType,
            BookingPollingIntervalMinutes = record.BookingPollingIntervalMinutes,
            MaxRequestsPerHour = record.MaxRequestsPerHour,
            MaxRequestsPerDay = record.MaxRequestsPerDay,
            AriBatchSizeLimitBytes = record.AriBatchSizeLimitBytes,
            RowVersion = EncodeRowVersion(record.RowVersion),
            CredentialStatus = new ExpediaCredentialStatusResponse
            {
                Status = credential.Status,
                CredentialReferenceConfigured = credential.CredentialReferenceConfigured,
                WebhookSecretConfigured = credential.WebhookSecretConfigured,
                LastError = credential.ErrorMessage
            },
            LastSuccessfulSyncOnUtc = record.LastSuccessfulSyncOnUtc,
            LastSuccessfulImportOnUtc = record.LastSuccessfulImportOnUtc
        };
    }

    private static ExpediaHealthSummaryDto Map(ExpediaHealthSummaryRecord record) => new()
    {
        ConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        HotelName = record.HotelName,
        ConnectionStatus = record.ConnectionStatus,
        ProviderMode = record.ProviderMode,
        ReservationManagementMode = record.ReservationManagementMode,
        CredentialStatus = record.CredentialStatus,
        MappingStatus = record.MappingStatus,
        LastAriSyncOnUtc = record.LastAriSyncOnUtc,
        LastReservationPullOnUtc = record.LastReservationPullOnUtc,
        PendingSyncCount = record.PendingSyncCount,
        FailedSyncCount = record.FailedSyncCount,
        ReservationsImportedToday = record.ReservationsImportedToday,
        ConfirmationFailureCount = record.ConfirmationFailureCount,
        NeedsReviewCount = record.NeedsReviewCount
    };

    private static ExpediaReservationConfirmationResponse MapConfirmation(OtaReservationImportRecord record, string? providerCorrelationId = null) => new()
    {
        ReservationImportId = record.OtaReservationImportId,
        ProviderConfirmationStatus = record.ProviderConfirmationStatus,
        ProviderConfirmationNumber = record.ProviderConfirmationNumber,
        ProviderConfirmedOnUtc = record.ProviderConfirmedOnUtc,
        ProviderConfirmationError = record.ProviderConfirmationError,
        ProviderCorrelationId = providerCorrelationId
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
        ApiBaseUrl = connection.ApiBaseUrl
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
