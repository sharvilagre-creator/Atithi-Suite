using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class GoMmtAdapter : IOtaProviderAdapter
{
    private readonly GoMmtAuthService _authService;
    private readonly GoMmtAriClient _ariClient;
    private readonly GoMmtBookingClient _bookingClient;
    private readonly GoMmtResponseParser _parser;

    public GoMmtAdapter(
        GoMmtAuthService authService,
        GoMmtAriClient ariClient,
        GoMmtBookingClient bookingClient,
        GoMmtResponseParser parser)
    {
        _authService = authService;
        _ariClient = ariClient;
        _bookingClient = bookingClient;
        _parser = parser;
    }

    public string OtaCode => "GO_MMT";

    public Task<OtaTestConnectionResult> TestConnectionAsync(OtaConnectionContext context, CancellationToken cancellationToken = default)
    {
        var check = _authService.Check(context);
        return Task.FromResult(check.Success
            ? new OtaTestConnectionResult
            {
                Success = true,
                Status = "Ready",
                Message = "Go-MMT connection metadata and access-token reference are configured.",
                ProviderCorrelationId = $"go-mmt-test-{Guid.NewGuid():N}"
            }
            : new OtaTestConnectionResult
            {
                Success = false,
                Status = check.Status,
                ErrorCode = check.ErrorCode,
                Message = check.ErrorMessage ?? "Go-MMT connection is not ready."
            });
    }

    public Task<OtaSyncResult> PushAvailabilityAsync(OtaAvailabilitySyncRequest request, CancellationToken cancellationToken = default) =>
        ValidateSync(request.Context) ?? _ariClient.PushAvailabilityAsync(request, cancellationToken);

    public Task<OtaSyncResult> PushRatesAsync(OtaRateSyncRequest request, CancellationToken cancellationToken = default) =>
        ValidateSync(request.Context) ?? _ariClient.PushRatesAsync(request, cancellationToken);

    public Task<OtaSyncResult> PushRestrictionsAsync(OtaRestrictionSyncRequest request, CancellationToken cancellationToken = default) =>
        ValidateSync(request.Context) ?? _ariClient.PushRestrictionsAsync(request, cancellationToken);

    public Task<OtaReservationPullResult> PullReservationsAsync(OtaReservationPullRequest request, CancellationToken cancellationToken = default)
    {
        var check = _authService.Check(request.Context);
        return check.Success
            ? _bookingClient.PullReservationsAsync(request, cancellationToken)
            : Task.FromResult(new OtaReservationPullResult { Success = false, ErrorMessage = check.ErrorMessage });
    }

    public Task<OtaWebhookParseResult> ParseWebhookAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(_parser.ParseWebhook(request));

    public Task<OtaWebhookParseResult> ParseReservationModificationAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
        ParseWebhookAsync(request, cancellationToken);

    public Task<OtaAcknowledgementResult> AcknowledgeModificationAsync(OtaModificationAcknowledgementRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaAcknowledgementResult
        {
            Success = true,
            Status = "NeedsReview",
            ProviderCorrelationId = $"go-mmt-mod-review-{request.ExternalReservationId}",
            ErrorCode = "GO_MMT_MODIFICATION_NEEDS_REVIEW",
            ErrorMessage = "Go-MMT modifications are acknowledged and routed to manual review by default."
        });

    private Task<OtaSyncResult>? ValidateSync(OtaConnectionContext context)
    {
        var check = _authService.Check(context);
        return check.Success
            ? null
            : Task.FromResult(new OtaSyncResult
            {
                Success = false,
                SyncStatus = "Failed",
                ProviderErrorCode = check.ErrorCode,
                ProviderErrorMessage = check.ErrorMessage
            });
    }
}

public sealed class GoMmtAuthService
{
    private readonly GoMmtOptions _options;

    public GoMmtAuthService(IOptions<GoMmtOptions> options)
    {
        _options = options.Value;
    }

    public GoMmtAuthCheck Check(OtaConnectionContext context)
    {
        if (string.IsNullOrWhiteSpace(context.ExternalHotelCode))
        {
            return GoMmtAuthCheck.Fail("Missing", "GO_MMT_HOTEL_CODE_MISSING", "Go-MMT hotel code is required.");
        }

        if (string.IsNullOrWhiteSpace(context.CredentialReference))
        {
            return GoMmtAuthCheck.Fail("Missing", "GO_MMT_ACCESS_TOKEN_MISSING", "Go-MMT access-token reference is required.");
        }

        if (!_options.ApiTrafficApproved && !string.Equals(context.ProviderMode, "Manual", StringComparison.OrdinalIgnoreCase))
        {
            return GoMmtAuthCheck.Fail("NotSupported", "GO_MMT_API_NOT_APPROVED", "Go-MMT API traffic is not approved for this environment.");
        }

        return new GoMmtAuthCheck
        {
            Success = true,
            Status = _options.ApiTrafficApproved ? "Ready" : "MetadataReady",
            CredentialReferenceConfigured = true
        };
    }
}

public sealed class GoMmtAuthCheck
{
    public bool Success { get; set; }
    public string Status { get; set; } = "Failed";
    public bool CredentialReferenceConfigured { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }

    public static GoMmtAuthCheck Fail(string status, string code, string message) => new()
    {
        Success = false,
        Status = status,
        ErrorCode = code,
        ErrorMessage = message
    };
}

public sealed class GoMmtAriClient
{
    private readonly GoMmtOptions _options;
    private readonly GoMmtPayloadBuilder _payloadBuilder;
    private readonly HttpClient _httpClient;

    public GoMmtAriClient(IOptions<GoMmtOptions> options, GoMmtPayloadBuilder payloadBuilder)
        : this(options, payloadBuilder, new HttpClient())
    {
    }

    public GoMmtAriClient(IOptions<GoMmtOptions> options, GoMmtPayloadBuilder payloadBuilder, HttpClient httpClient)
    {
        _options = options.Value;
        _payloadBuilder = payloadBuilder;
        _httpClient = httpClient;
    }

    public Task<OtaSyncResult> PushAvailabilityAsync(OtaAvailabilitySyncRequest request, CancellationToken cancellationToken = default) =>
        PushAsync(request, "Availability", cancellationToken);

    public Task<OtaSyncResult> PushRatesAsync(OtaRateSyncRequest request, CancellationToken cancellationToken = default) =>
        PushAsync(request, "Rate", cancellationToken);

    public Task<OtaSyncResult> PushRestrictionsAsync(OtaRestrictionSyncRequest request, CancellationToken cancellationToken = default) =>
        PushAsync(request, "Restriction", cancellationToken);

    private async Task<OtaSyncResult> PushAsync(OtaProviderRequest request, string operation, CancellationToken cancellationToken)
    {
        if (!_options.ApiTrafficApproved)
        {
            return NotSupported(operation, "GO_MMT_API_NOT_APPROVED", $"Go-MMT {operation} sync is not enabled until partner API approval is configured.");
        }

        var payload = request.PayloadJson ?? JsonSerializer.Serialize(new
        {
            request.Context.ExternalHotelCode,
            request.FromDate,
            request.ToDate,
            Operation = operation
        });

        var endpoint = BuildEndpoint(request.Context.ApiBaseUrl ?? _options.BaseUrl, operation);
        if (endpoint is null)
        {
            var result = NotSupported(operation, "GO_MMT_ARI_ENDPOINT_NOT_CONFIGURED", "Go-MMT ARI endpoint is not configured for this connection.");
            result.RequestPayload = payload;
            return result;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(_options.TimeoutSeconds, 1, 120)));

        using var message = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        AddHeaders(message, request.Context, operation);

        try
        {
            var started = DateTime.UtcNow;
            using var response = await _httpClient.SendAsync(message, timeout.Token).ConfigureAwait(false);
            var responsePayload = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
            var parsed = _payloadBuilder.ParseResponse(responsePayload, (int)response.StatusCode);
            var correlationId = ExtractCorrelationId(response, responsePayload) ?? $"go-mmt-{operation.ToLowerInvariant()}-{Guid.NewGuid():N}";

            return new OtaSyncResult
            {
                Success = parsed.Success,
                SyncStatus = parsed.SyncStatus,
                ProviderCorrelationId = correlationId,
                ProviderErrorCode = parsed.ErrorCode,
                ProviderErrorMessage = parsed.ErrorMessage,
                RequestPayload = payload,
                ResponsePayload = responsePayload
            };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new OtaSyncResult
            {
                Success = false,
                SyncStatus = "Failed",
                ProviderCorrelationId = $"go-mmt-{operation.ToLowerInvariant()}-{Guid.NewGuid():N}",
                ProviderErrorCode = "GO_MMT_ARI_TIMEOUT",
                ProviderErrorMessage = $"Go-MMT {operation} sync timed out after {_options.TimeoutSeconds} second(s).",
                RequestPayload = payload
            };
        }
        catch (HttpRequestException ex)
        {
            return new OtaSyncResult
            {
                Success = false,
                SyncStatus = "Failed",
                ProviderCorrelationId = $"go-mmt-{operation.ToLowerInvariant()}-{Guid.NewGuid():N}",
                ProviderErrorCode = "GO_MMT_ARI_HTTP_FAILED",
                ProviderErrorMessage = ex.Message,
                RequestPayload = payload
            };
        }
    }

    private static OtaSyncResult NotSupported(string operation, string code, string message) => new()
    {
        Success = false,
        SyncStatus = "Skipped",
        ProviderCorrelationId = $"go-mmt-{operation.ToLowerInvariant()}-{Guid.NewGuid():N}",
        ProviderErrorCode = code,
        ProviderErrorMessage = message
    };

    private Uri? BuildEndpoint(string? baseUrl, string operation)
    {
        if (string.IsNullOrWhiteSpace(baseUrl) || !Uri.TryCreate(baseUrl.Trim(), UriKind.Absolute, out var root))
        {
            return null;
        }

        var path = operation switch
        {
            "Availability" => _options.AriAvailabilityPath,
            "Rate" => _options.AriRatePath,
            "Restriction" => _options.AriRestrictionPath,
            _ => _options.AriAvailabilityPath
        };

        return Uri.TryCreate(root, path, out var endpoint) ? endpoint : null;
    }

    private void AddHeaders(HttpRequestMessage message, OtaConnectionContext context, string operation)
    {
        if (!_options.SecretReferenceMode && !string.IsNullOrWhiteSpace(context.CredentialReference))
        {
            message.Headers.TryAddWithoutValidation(_options.AuthHeaderName, $"{_options.AuthScheme} {context.CredentialReference}");
        }

        message.Headers.TryAddWithoutValidation("X-GoMmt-Hotel-Code", context.ExternalHotelCode);
        message.Headers.TryAddWithoutValidation("X-GoMmt-Operation", operation);
        message.Headers.TryAddWithoutValidation("X-Atithi-Correlation-Id", $"atithi-go-mmt-{Guid.NewGuid():N}");
        if (_options.SecretReferenceMode)
        {
            message.Headers.TryAddWithoutValidation("X-Atithi-Secret-Reference-Mode", "true");
        }
    }

    private static string? ExtractCorrelationId(HttpResponseMessage response, string responsePayload)
    {
        foreach (var header in new[] { "X-GoMmt-Correlation-Id", "X-Correlation-Id", "X-Request-Id" })
        {
            if (response.Headers.TryGetValues(header, out var values))
            {
                var value = values.FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(value)) return value;
            }
        }

        if (string.IsNullOrWhiteSpace(responsePayload)) return null;
        try
        {
            using var document = JsonDocument.Parse(responsePayload);
            var root = document.RootElement;
            return GoMmtResponseParser.ReadAny(root, "providerCorrelationId", "correlationId", "requestId", "transactionId");
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

public sealed class GoMmtBookingClient
{
    private readonly GoMmtOptions _options;

    public GoMmtBookingClient(IOptions<GoMmtOptions> options)
    {
        _options = options.Value;
    }

    public Task<OtaReservationPullResult> PullReservationsAsync(OtaReservationPullRequest request, CancellationToken cancellationToken = default)
    {
        if (!_options.BookingPullApproved)
        {
            return Task.FromResult(new OtaReservationPullResult
            {
                Success = false,
                ErrorMessage = "Go-MMT booking pull is not approved for this environment."
            });
        }

        return Task.FromResult(new OtaReservationPullResult
        {
            Success = true,
            ProviderCorrelationId = $"go-mmt-pull-{Guid.NewGuid():N}"
        });
    }
}

public sealed class GoMmtPaymentClient
{
    private readonly GoMmtOptions _options;

    public GoMmtPaymentClient(IOptions<GoMmtOptions> options)
    {
        _options = options.Value;
    }

    public bool IsSupported => _options.PaymentStatusApproved;
}

public sealed class GoMmtInvoiceClient
{
    private readonly GoMmtOptions _options;

    public GoMmtInvoiceClient(IOptions<GoMmtOptions> options)
    {
        _options = options.Value;
    }

    public bool IsSupported => _options.GstInvoiceUploadApproved;
}

public sealed class GoMmtPayloadBuilder : IOtaAriPayloadBuilder
{
    public string ProviderCode => "GO_MMT";

    public OtaProviderPayload Build(OtaAriUpdateRequest request)
    {
        var payload = JsonSerializer.Serialize(new
        {
            Provider = ProviderCode,
            request.ExternalHotelCode,
            request.SyncType,
            request.CurrencyCode,
            request.FromDate,
            request.ToDate,
            Rooms = request.Rooms.Select(room => new
            {
                room.ExternalRoomTypeCode,
                room.ExternalProductCode,
                Dates = room.Dates.Select(date => new
                {
                    date.Date,
                    date.RoomsToSell,
                    date.RoomClosed,
                    Rates = date.Rates.Select(rate => new
                    {
                        rate.ExternalRatePlanCode,
                        rate.ExternalProductCode,
                        rate.ExternalPackageCode,
                        rate.ExternalPackageName,
                        rate.ExternalMealPlanCode,
                        rate.ExternalInclusionCode,
                        rate.IsLinkedRate,
                        rate.LinkedRateRuleJson,
                        rate.Price,
                        rate.StopSell,
                        rate.MinimumStay,
                        rate.MaximumStay
                    })
                })
            })
        });

        return new OtaProviderPayload
        {
            RequestPayload = payload,
            PayloadHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)))
        };
    }

    public IReadOnlyList<OtaProviderPayload> BuildBatches(OtaAriUpdateRequest request)
    {
        var limit = Math.Clamp(request.AriBatchSizeLimitBytes, 10_000, 1_000_000);
        var batches = new List<OtaProviderPayload>();
        var current = CloneShell(request);

        foreach (var room in request.Rooms)
        {
            foreach (var date in room.Dates)
            {
                AddDate(current, room, date);
                var payload = Build(current);
                if (Encoding.UTF8.GetByteCount(payload.RequestPayload) <= limit || CountDates(current) == 1)
                {
                    continue;
                }

                RemoveDate(current, room, date);
                batches.Add(Build(current));
                current = CloneShell(request);
                AddDate(current, room, date);
            }
        }

        if (CountDates(current) > 0)
        {
            batches.Add(Build(current));
        }

        return batches;
    }

    public OtaProviderSyncParseResult ParseResponse(string? responsePayload, int? httpStatusCode = null) =>
        GoMmtResponseParser.ParseAriResponsePayload(responsePayload, httpStatusCode);

    private static OtaAriUpdateRequest CloneShell(OtaAriUpdateRequest request) => new()
    {
        HotelId = request.HotelId,
        OtaConnectionId = request.OtaConnectionId,
        OtaChannelId = request.OtaChannelId,
        ExternalHotelCode = request.ExternalHotelCode,
        CurrencyCode = request.CurrencyCode,
        SyncType = request.SyncType,
        ProviderMode = request.ProviderMode,
        AriBatchSizeLimitBytes = request.AriBatchSizeLimitBytes,
        FromDate = request.FromDate,
        ToDate = request.ToDate
    };

    private static void AddDate(OtaAriUpdateRequest request, OtaAriRoomUpdate room, OtaAriDateUpdate date)
    {
        var targetRoom = request.Rooms.FirstOrDefault(item => item.RoomTypeId == room.RoomTypeId && item.ExternalRoomTypeCode == room.ExternalRoomTypeCode);
        if (targetRoom is null)
        {
            targetRoom = new OtaAriRoomUpdate
            {
                RoomTypeId = room.RoomTypeId,
                ExternalRoomTypeCode = room.ExternalRoomTypeCode,
                ExternalProductCode = room.ExternalProductCode,
                ExternalProductName = room.ExternalProductName
            };
            request.Rooms.Add(targetRoom);
        }

        targetRoom.Dates.Add(date);
    }

    private static void RemoveDate(OtaAriUpdateRequest request, OtaAriRoomUpdate room, OtaAriDateUpdate date)
    {
        var targetRoom = request.Rooms.FirstOrDefault(item => item.RoomTypeId == room.RoomTypeId && item.ExternalRoomTypeCode == room.ExternalRoomTypeCode);
        targetRoom?.Dates.Remove(date);
        if (targetRoom is not null && targetRoom.Dates.Count == 0)
        {
            request.Rooms.Remove(targetRoom);
        }
    }

    private static int CountDates(OtaAriUpdateRequest request) =>
        request.Rooms.Sum(room => room.Dates.Count);
}

public sealed class GoMmtResponseParser
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static OtaProviderSyncParseResult ParseAriResponsePayload(string? responsePayload, int? httpStatusCode = null)
    {
        if (string.IsNullOrWhiteSpace(responsePayload))
        {
            return new OtaProviderSyncParseResult
            {
                Success = false,
                SyncStatus = "Skipped",
                ErrorCode = "GO_MMT_API_NOT_APPROVED",
                ErrorMessage = "Go-MMT provider response is unavailable because live ARI traffic is not approved or configured."
            };
        }

        var httpSuccess = httpStatusCode is null or >= 200 and < 300;
        try
        {
            using var document = JsonDocument.Parse(responsePayload);
            var root = document.RootElement;
            var status = ReadAny(root, "status", "syncStatus", "result", "code");
            var providerCode = ReadAny(root, "errorCode", "providerErrorCode", "code");
            var message = ReadAny(root, "message", "errorMessage", "description", "reason");
            var hasWarnings = HasArrayItems(root, "warnings") || HasArrayItems(root, "warningDetails");
            var hasErrors = HasArrayItems(root, "errors") || HasArrayItems(root, "errorDetails");
            var explicitSuccess = ReadBool(root, "success") ?? ReadBool(root, "accepted");

            if (httpSuccess &&
                (IsPartial(status) || hasWarnings || (explicitSuccess == true && hasErrors)))
            {
                return new OtaProviderSyncParseResult
                {
                    Success = true,
                    SyncStatus = "PartialSuccess",
                    ErrorCode = "GO_MMT_ARI_PARTIAL_SUCCESS",
                    ErrorMessage = message ?? "Go-MMT accepted the ARI payload with warnings or item-level rejections."
                };
            }

            if (httpSuccess && explicitSuccess != false && !IsRejected(status) && !hasErrors)
            {
                return new OtaProviderSyncParseResult
                {
                    Success = true,
                    SyncStatus = "Success"
                };
            }

            var mapped = new GoMmtErrorMapper().Map(providerCode ?? status, "GO_MMT_ARI_REJECTED");
            return new OtaProviderSyncParseResult
            {
                Success = false,
                SyncStatus = "Failed",
                ErrorCode = mapped,
                ErrorMessage = message ?? "Go-MMT rejected the ARI payload."
            };
        }
        catch (JsonException)
        {
            return new OtaProviderSyncParseResult
            {
                Success = httpSuccess,
                SyncStatus = httpSuccess ? "Success" : "Failed",
                ErrorCode = httpSuccess ? null : "GO_MMT_ARI_REJECTED",
                ErrorMessage = httpSuccess ? null : "Go-MMT returned a non-JSON ARI rejection response."
            };
        }
    }

    public OtaWebhookParseResult ParseWebhook(OtaWebhookRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.RawPayload))
        {
            return new OtaWebhookParseResult
            {
                Success = false,
                EventType = "Unknown",
                ErrorMessage = "Go-MMT payload is empty."
            };
        }

        try
        {
            using var document = JsonDocument.Parse(request.RawPayload);
            var root = document.RootElement;
            var eventType = Read(root, "eventType") ?? Read(root, "bookingStatus") ?? Header(request.Headers, "X-GoMmt-Event-Type") ?? "Create";
            var externalReservationId = Read(root, "externalReservationId") ?? Read(root, "bookingId") ?? Read(root, "reservationId");
            var normalized = NormalizeReservation(root, eventType, externalReservationId);

            return new OtaWebhookParseResult
            {
                Success = !string.IsNullOrWhiteSpace(externalReservationId),
                EventId = Read(root, "eventId") ?? Header(request.Headers, "X-GoMmt-Event-Id"),
                EventType = eventType,
                ExternalReservationId = externalReservationId,
                ErrorMessage = string.IsNullOrWhiteSpace(externalReservationId) ? "Go-MMT reservation id is missing." : null,
                NormalizedPayloadJson = JsonSerializer.Serialize(normalized, JsonOptions)
            };
        }
        catch (JsonException ex)
        {
            return new OtaWebhookParseResult
            {
                Success = false,
                EventType = "Unknown",
                ErrorMessage = $"Go-MMT payload could not be parsed: {ex.Message}"
            };
        }
    }

    private static OtaNormalizedReservationDto NormalizeReservation(JsonElement root, string eventType, string? externalReservationId)
    {
        var brandText = Read(root, "brand") ?? Read(root, "source") ?? Read(root, "channel") ?? Read(root, "voucherUrl");
        var payment = TryGet(root, "payment", out var paymentElement) ? paymentElement : default;

        return new OtaNormalizedReservationDto
        {
            ReservationAction = NormalizeAction(eventType),
            ExternalReservationId = externalReservationId ?? string.Empty,
            ExternalReservationCode = Read(root, "externalReservationCode") ?? Read(root, "voucherNumber") ?? Read(root, "bookingCode"),
            ExternalRoomTypeCode = Read(root, "externalRoomTypeCode") ?? Read(root, "roomTypeCode"),
            ExternalRatePlanCode = Read(root, "externalRatePlanCode") ?? Read(root, "ratePlanCode") ?? Read(root, "packageCode"),
            ExternalPackageCode = Read(root, "externalPackageCode") ?? Read(root, "packageCode"),
            CheckInDate = ReadDate(root, "checkInDate") ?? ReadDate(root, "checkin"),
            CheckoutDate = ReadDate(root, "checkoutDate") ?? ReadDate(root, "checkOutDate") ?? ReadDate(root, "checkout"),
            GuestName = Read(root, "guestName") ?? Read(root, "guest"),
            GuestEmail = Read(root, "guestEmail") ?? Read(root, "email"),
            GuestMobile = Read(root, "guestMobile") ?? Read(root, "mobile") ?? Read(root, "phone"),
            Adults = ReadInt(root, "adults") ?? 1,
            Children = ReadInt(root, "children") ?? 0,
            TotalAmount = ReadDecimal(root, "totalAmount") ?? ReadDecimal(root, "bookingAmount"),
            CommissionAmount = ReadDecimal(root, "commissionAmount"),
            GrossAmount = ReadDecimal(root, "grossAmount") ?? ReadDecimal(payment, "grossAmount"),
            NetAmount = ReadDecimal(root, "netAmount") ?? ReadDecimal(payment, "netAmount"),
            OtaBookingBrandCode = ResolveBrand(brandText),
            GoMmtBookingVoucherUrl = Read(root, "voucherUrl") ?? Read(root, "bookingVoucherUrl"),
            GoMmtPaymentStatus = Read(root, "paymentStatus") ?? Read(payment, "paymentStatus"),
            GoMmtCustomerPaymentStatus = Read(root, "customerPaymentStatus") ?? Read(payment, "customerPaymentStatus"),
            GoMmtInvoiceStatus = Read(root, "invoiceStatus") ?? Read(payment, "invoiceStatus"),
            IsMyBizBooking = ReadBool(root, "isMyBizBooking") ?? ReadBool(root, "myBiz") ?? false,
            IsMyPartnerBooking = ReadBool(root, "isMyPartnerBooking") ?? ReadBool(root, "myPartner") ?? false,
            GoMmtRawPaymentJson = payment.ValueKind == JsonValueKind.Undefined ? null : payment.GetRawText(),
            ExternalMessageId = Read(root, "messageId") ?? Read(root, "eventId") ?? Read(root, "modificationId") ?? Read(root, "cancellationId"),
            ExternalModifiedOnUtc = ReadDateTime(root, "modifiedOnUtc") ?? ReadDateTime(root, "lastModifiedOnUtc") ?? ReadDateTime(root, "updatedAt"),
            SpecialRequest = Read(root, "specialRequest") ?? Read(root, "guestRequest") ?? Read(root, "remarks"),
            CancellationPolicyCode = Read(root, "cancellationPolicyCode") ?? Read(root, "policyCode"),
            CurrencyCode = Read(root, "currencyCode") ?? Read(payment, "currencyCode") ?? "INR",
            PaymentCollectType = NormalizeCollectType(Read(root, "paymentCollectType") ?? Read(payment, "collectType") ?? Read(payment, "paymentType"))
        };
    }

    private static string NormalizeAction(string? value)
    {
        var candidate = value ?? "Create";
        if (candidate.Contains("cancel", StringComparison.OrdinalIgnoreCase)) return "Cancel";
        if (candidate.Contains("modify", StringComparison.OrdinalIgnoreCase) || candidate.Contains("modif", StringComparison.OrdinalIgnoreCase) || candidate.Contains("update", StringComparison.OrdinalIgnoreCase)) return "Modify";
        return "Create";
    }

    private static string ResolveBrand(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? "UNKNOWN"
            : value.Contains("goibibo", StringComparison.OrdinalIgnoreCase) ? "GOIBIBO" :
              value.Contains("mmt", StringComparison.OrdinalIgnoreCase) || value.Contains("makemytrip", StringComparison.OrdinalIgnoreCase) ? "MAKEMYTRIP" :
              "UNKNOWN";

    private static string? NormalizeCollectType(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim().Replace(" ", string.Empty, StringComparison.Ordinal);

    public static string? ReadAny(JsonElement root, params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            var value = Read(root, propertyName);
            if (!string.IsNullOrWhiteSpace(value)) return value;
        }

        return null;
    }

    private static string? Read(JsonElement root, string propertyName) =>
        root.ValueKind == JsonValueKind.Object &&
        root.TryGetProperty(propertyName, out var value) &&
        value.ValueKind is JsonValueKind.String or JsonValueKind.Number
            ? value.ToString()
            : null;

    private static bool TryGet(JsonElement root, string propertyName, out JsonElement value)
    {
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty(propertyName, out value))
        {
            return true;
        }

        value = default;
        return false;
    }

    private static DateOnly? ReadDate(JsonElement root, string propertyName) =>
        DateOnly.TryParse(Read(root, propertyName), out var value) ? value : null;

    private static DateTime? ReadDateTime(JsonElement root, string propertyName) =>
        DateTime.TryParse(Read(root, propertyName), out var value) ? value : null;

    private static int? ReadInt(JsonElement root, string propertyName) =>
        int.TryParse(Read(root, propertyName), out var value) ? value : null;

    private static decimal? ReadDecimal(JsonElement root, string propertyName) =>
        decimal.TryParse(Read(root, propertyName), out var value) ? value : null;

    private static bool? ReadBool(JsonElement root, string propertyName)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(propertyName, out var value)) return null;
        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String => bool.TryParse(value.GetString(), out var parsed) ? parsed : null,
            _ => null
        };
    }

    private static bool HasArrayItems(JsonElement root, string propertyName) =>
        root.ValueKind == JsonValueKind.Object &&
        root.TryGetProperty(propertyName, out var value) &&
        value.ValueKind == JsonValueKind.Array &&
        value.GetArrayLength() > 0;

    private static bool IsPartial(string? value) =>
        value?.Contains("partial", StringComparison.OrdinalIgnoreCase) == true ||
        value?.Contains("warning", StringComparison.OrdinalIgnoreCase) == true;

    private static bool IsRejected(string? value) =>
        value?.Contains("reject", StringComparison.OrdinalIgnoreCase) == true ||
        value?.Contains("fail", StringComparison.OrdinalIgnoreCase) == true ||
        value?.Contains("error", StringComparison.OrdinalIgnoreCase) == true;

    private static string? Header(IReadOnlyDictionary<string, string> headers, string name) =>
        headers.TryGetValue(name, out var value)
            ? value
            : headers.FirstOrDefault(item => item.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;
}

public sealed class GoMmtReservationMapper
{
    public string ResolveBrand(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? "UNKNOWN"
            : value.Contains("goibibo", StringComparison.OrdinalIgnoreCase) ? "GOIBIBO" :
              value.Contains("mmt", StringComparison.OrdinalIgnoreCase) || value.Contains("makemytrip", StringComparison.OrdinalIgnoreCase) ? "MAKEMYTRIP" :
              "UNKNOWN";

    public GoMmtBrandMappingResult ResolveBrand(
        string? payloadBrand,
        string? voucherUrl,
        string brandMappingMode = "PayloadBrand",
        bool makeMyTripEnabled = true,
        bool goibiboEnabled = true)
    {
        var mode = string.IsNullOrWhiteSpace(brandMappingMode) ? "PayloadBrand" : brandMappingMode.Trim();
        var brand = mode.Equals("VoucherBrand", StringComparison.OrdinalIgnoreCase)
            ? ResolveBrand(voucherUrl) is "UNKNOWN" ? ResolveBrand(payloadBrand) : ResolveBrand(voucherUrl)
            : ResolveBrand(payloadBrand) is "UNKNOWN" ? ResolveBrand(voucherUrl) : ResolveBrand(payloadBrand);

        if (brand == "UNKNOWN" && mode.Equals("DefaultBrand", StringComparison.OrdinalIgnoreCase))
        {
            brand = makeMyTripEnabled ? "MAKEMYTRIP" : goibiboEnabled ? "GOIBIBO" : "UNKNOWN";
        }

        if (brand == "MAKEMYTRIP" && !makeMyTripEnabled)
        {
            return GoMmtBrandMappingResult.NeedsReview(brand, "GO_MMT_BRAND_DISABLED", "MakeMyTrip brand is disabled for this Go-MMT connection.");
        }

        if (brand == "GOIBIBO" && !goibiboEnabled)
        {
            return GoMmtBrandMappingResult.NeedsReview(brand, "GO_MMT_BRAND_DISABLED", "Goibibo brand is disabled for this Go-MMT connection.");
        }

        return brand == "UNKNOWN"
            ? GoMmtBrandMappingResult.NeedsReview(brand, "GO_MMT_BRAND_UNKNOWN", "Go-MMT booking brand is unknown.")
            : new GoMmtBrandMappingResult { BrandCode = brand, RequiresReview = false };
    }
}

public sealed class GoMmtBrandMappingResult
{
    public string BrandCode { get; set; } = "UNKNOWN";
    public bool RequiresReview { get; set; }
    public string? ErrorCode { get; set; }
    public string? ReviewReason { get; set; }

    public static GoMmtBrandMappingResult NeedsReview(string brandCode, string errorCode, string reason) => new()
    {
        BrandCode = brandCode,
        RequiresReview = true,
        ErrorCode = errorCode,
        ReviewReason = reason
    };
}

public sealed class GoMmtPaymentMapper
{
    public string NormalizeCollectType(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? "Unknown"
            : value.Trim().Replace(" ", string.Empty, StringComparison.Ordinal);
}

public sealed class GoMmtSettlementMapper
{
    public string NormalizeStatus(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? "Pending"
            : value.Trim().Replace(" ", string.Empty, StringComparison.Ordinal);
}

public sealed class GoMmtErrorMapper
{
    public string Map(string? providerCode, string fallback = "GO_MMT_CONNECTION_FAILED")
    {
        if (string.IsNullOrWhiteSpace(providerCode))
        {
            return fallback;
        }

        var normalized = providerCode.Trim().ToUpperInvariant().Replace("-", "_", StringComparison.Ordinal).Replace(" ", "_", StringComparison.Ordinal);
        if (normalized.Contains("AUTH", StringComparison.OrdinalIgnoreCase) || normalized.Contains("401", StringComparison.OrdinalIgnoreCase)) return "GO_MMT_AUTH_FAILED";
        if (normalized.Contains("TOKEN", StringComparison.OrdinalIgnoreCase)) return "GO_MMT_TOKEN_INVALID";
        if (normalized.Contains("HOTEL", StringComparison.OrdinalIgnoreCase)) return "GO_MMT_HOTEL_CODE_INVALID";
        if (normalized.Contains("ROOM", StringComparison.OrdinalIgnoreCase)) return "GO_MMT_ROOM_MAPPING_INVALID";
        if (normalized.Contains("PACKAGE", StringComparison.OrdinalIgnoreCase)) return "GO_MMT_PACKAGE_MAPPING_INVALID";
        if (normalized.Contains("RATE_MAPPING", StringComparison.OrdinalIgnoreCase) || normalized.Contains("RATE_PLAN", StringComparison.OrdinalIgnoreCase)) return "GO_MMT_RATE_MAPPING_INVALID";
        if (normalized.Contains("PRICE", StringComparison.OrdinalIgnoreCase) || normalized.Contains("INVALID_RATE", StringComparison.OrdinalIgnoreCase)) return "GO_MMT_RATE_INVALID";
        if (normalized.Contains("PARTIAL", StringComparison.OrdinalIgnoreCase)) return "GO_MMT_ARI_PARTIAL_SUCCESS";
        if (normalized.Contains("DUPLICATE", StringComparison.OrdinalIgnoreCase)) return "GO_MMT_DUPLICATE";
        if (normalized.Contains("PAYMENT", StringComparison.OrdinalIgnoreCase)) return "GO_MMT_PAYMENT_UNKNOWN";
        if (normalized.Contains("PARSE", StringComparison.OrdinalIgnoreCase)) return "GO_MMT_PARSE_FAILED";
        if (normalized.Contains("NOT_APPROVED", StringComparison.OrdinalIgnoreCase)) return "GO_MMT_API_NOT_APPROVED";
        if (normalized.Contains("REJECT", StringComparison.OrdinalIgnoreCase) || normalized.Contains("FAILED", StringComparison.OrdinalIgnoreCase)) return "GO_MMT_ARI_REJECTED";
        return normalized.StartsWith("GO_MMT_", StringComparison.OrdinalIgnoreCase) ? normalized : $"GO_MMT_{normalized}";
    }
}
