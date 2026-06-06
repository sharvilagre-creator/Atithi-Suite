using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaProviderPolicyService
{
    Task<IReadOnlyList<OtaAriValidationIssue>> ValidateAriAsync(OtaHotelConnectionRecord connection, OtaAriUpdateRequest request, CancellationToken cancellationToken = default);
    OtaErrorPolicy BuildErrorPolicy(OtaErrorLogRecord record);
    string BuildResolutionNote(OtaErrorLogRecord record, string action, string? note);
    string BuildResolveMessage(OtaErrorLogRecord record, string action, string? retryMessage);
    Task<OtaBookingBrandPolicyResult> ResolveBookingBrandAsync(OtaHotelConnectionRecord connection, OtaNormalizedReservationDto normalized, CancellationToken cancellationToken = default);
    OtaCancellationPolicyResult EvaluateCancellation(OtaReservationImportRecord import, OtaHotelConnectionRecord connection);
    OtaProviderImportError? BuildImportError(OtaReservationImportRecord import, OtaHotelConnectionRecord connection, OtaProviderImportErrorScenario scenario, string? errorCode = null, string? errorMessage = null, string severity = "Warning");
    OtaProviderBookingNotification? BuildBookingNotification(OtaReservationImportRecord import);
    string BuildNeedsReviewSuggestedAction(OtaReservationImportRecord import, string suggestedAction);
    string? ResolveProviderEventId(string channelCode, IReadOnlyDictionary<string, string> headers);
    string? ResolveProviderHotelCode(string channelCode, IReadOnlyDictionary<string, string> headers);
    string? ResolveWebhookSignatureHeader(string channelCode, IReadOnlyDictionary<string, string> headers);
    Task ApplyPostBookingImportAsync(OtaReservationImportRecord import, OtaHotelConnectionRecord connection, Guid bookingId, CancellationToken cancellationToken = default);
}

public sealed record OtaAriValidationIssue(
    Guid? RoomTypeId,
    Guid? RatePlanId,
    DateOnly? FromDate,
    DateOnly? ToDate,
    string ErrorCode,
    string ErrorMessage);

public sealed record OtaErrorPolicy(
    string? ErrorCategory,
    string? RelatedActionLabel,
    string? SuggestedRetryAction);

public sealed record OtaBookingBrandPolicyResult(
    int? BookingBrandId,
    string? BrandCode,
    string? NeedsReviewReason,
    string? ErrorCode,
    string? SuggestedAction);

public sealed record OtaCancellationPolicyResult(
    string? NeedsReviewReason,
    string SuggestedAction,
    string? ProviderErrorCode);

public enum OtaProviderImportErrorScenario
{
    BookingBrandNeedsReview,
    CancellationBookingReferenceMissing,
    CancellationLifecycleBlocked,
    ModificationNeedsReview
}

public sealed record OtaProviderImportError(
    string ErrorCode,
    string ErrorMessage,
    string Severity,
    string ErrorSource);

public sealed record OtaProviderBookingNotification(
    string EventCode,
    string Subject,
    string Body,
    string Priority,
    Dictionary<string, string?> Variables);

public sealed class OtaProviderPolicyService : IOtaProviderPolicyService
{
    private readonly IOtaRepository _repository;

    public OtaProviderPolicyService(IOtaRepository repository) => _repository = repository;

    public async Task<IReadOnlyList<OtaAriValidationIssue>> ValidateAriAsync(
        OtaHotelConnectionRecord connection,
        OtaAriUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var issues = new List<OtaAriValidationIssue>();
        var provider = Provider(connection);

        if (provider is OtaProvider.Expedia && request.Rooms.Count == 0)
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "EXPEDIA_ROOM_MAPPING_MISSING", "Expedia room mapping is required before ARI sync."));
        }

        if (provider is OtaProvider.GoMmt && request.Rooms.Count == 0)
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "GO_MMT_ROOM_MAPPING_MISSING", "Go-MMT room mapping is required before ARI sync."));
        }

        if (provider is OtaProvider.Expedia)
        {
            AddExpediaConnectionIssues(issues, connection, request);
        }
        else if (provider is OtaProvider.GoMmt)
        {
            await AddGoMmtConnectionIssuesAsync(issues, connection, request, cancellationToken);
        }
        else if (provider is OtaProvider.Agoda)
        {
            AddAgodaConnectionIssues(issues, connection, request);
        }

        if (provider is OtaProvider.GoMmt &&
            !string.IsNullOrWhiteSpace(request.CurrencyCode) &&
            !request.CurrencyCode.Equals("INR", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "GO_MMT_CURRENCY_MISMATCH", "Go-MMT ARI currency does not match the INR contract currency."));
        }

        foreach (var room in request.Rooms)
        {
            AddRoomIssues(issues, provider, request, room);
        }

        return issues;
    }

    public OtaErrorPolicy BuildErrorPolicy(OtaErrorLogRecord record)
    {
        var category = BuildErrorCategory(record);
        return new OtaErrorPolicy(
            category,
            BuildRelatedActionLabel(record),
            SuggestedRetryAction(record, category));
    }

    public string BuildResolutionNote(OtaErrorLogRecord record, string action, string? note)
    {
        var prefix = Provider(record) switch
        {
            OtaProvider.GoMmt => "Go-MMT",
            OtaProvider.Expedia => "Expedia",
            _ => null
        };

        if (prefix is not null && action.StartsWith("Retry", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(note)
                ? $"{prefix} retry requested: {action}."
                : $"{prefix} retry requested: {action}. {note}";
        }

        return note ?? action;
    }

    public string BuildResolveMessage(OtaErrorLogRecord record, string action, string? retryMessage)
    {
        var prefix = Provider(record) switch
        {
            OtaProvider.GoMmt => "Go-MMT",
            OtaProvider.Expedia => "Expedia",
            _ => null
        };

        return prefix is not null && action.StartsWith("Retry", StringComparison.OrdinalIgnoreCase)
            ? $"{retryMessage ?? $"{prefix} retry action '{action}' completed."} Error resolved."
            : "OTA error resolved.";
    }

    public async Task<OtaBookingBrandPolicyResult> ResolveBookingBrandAsync(
        OtaHotelConnectionRecord connection,
        OtaNormalizedReservationDto normalized,
        CancellationToken cancellationToken = default)
    {
        if (Provider(connection) is not OtaProvider.GoMmt)
        {
            return new OtaBookingBrandPolicyResult(null, null, null, null, null);
        }

        var settings = await _repository.GetGoMmtSettingsAsync(connection.OtaConnectionId, cancellationToken);
        var brands = await _repository.ListBookingBrandsAsync(connection.OtaChannelId, cancellationToken);
        var brandCode = Normalize(normalized.OtaBookingBrandCode)?.ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(brandCode) || brandCode == "UNKNOWN")
        {
            if (settings?.BrandMappingMode.Equals("DefaultBrand", StringComparison.OrdinalIgnoreCase) == true)
            {
                brandCode = settings.EnableMakeMyTrip ? "MAKEMYTRIP" : settings.EnableGoibibo ? "GOIBIBO" : null;
            }
            else
            {
                return new OtaBookingBrandPolicyResult(null, null, "Go-MMT booking brand is unknown.", "GO_MMT_BRAND_UNKNOWN", "Choose MakeMyTrip or Goibibo for this booking, then retry import.");
            }
        }

        if (brandCode == "MAKEMYTRIP" && settings is not null && !settings.EnableMakeMyTrip)
        {
            return new OtaBookingBrandPolicyResult(null, brandCode, "MakeMyTrip brand is disabled for this Go-MMT connection.", "GO_MMT_BRAND_DISABLED", "Enable MakeMyTrip for the connection or ignore the booking.");
        }

        if (brandCode == "GOIBIBO" && settings is not null && !settings.EnableGoibibo)
        {
            return new OtaBookingBrandPolicyResult(null, brandCode, "Goibibo brand is disabled for this Go-MMT connection.", "GO_MMT_BRAND_DISABLED", "Enable Goibibo for the connection or ignore the booking.");
        }

        var brandId = brands.FirstOrDefault(item =>
            item.BrandCode.Equals(brandCode, StringComparison.OrdinalIgnoreCase) &&
            item.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))?.OtaBookingBrandId;

        return brandId is null
            ? new OtaBookingBrandPolicyResult(null, brandCode, "Go-MMT booking brand seed is missing or inactive.", "GO_MMT_BRAND_UNKNOWN", "Restore the Go-MMT booking brand seed, then retry import.")
            : new OtaBookingBrandPolicyResult(brandId, brandCode, null, null, null);
    }

    public OtaCancellationPolicyResult EvaluateCancellation(OtaReservationImportRecord import, OtaHotelConnectionRecord connection)
    {
        var status = ExtractString(import.NormalizedPayloadJson ?? string.Empty, "bookingStatus")
            ?? ExtractString(import.NormalizedPayloadJson ?? string.Empty, "pmsBookingStatus")
            ?? ExtractString(import.NormalizedPayloadJson ?? string.Empty, "lifecycleStatus")
            ?? ExtractString(import.RawPayloadJson ?? string.Empty, "bookingStatus")
            ?? ExtractString(import.RawPayloadJson ?? string.Empty, "pmsBookingStatus")
            ?? ExtractString(import.RawPayloadJson ?? string.Empty, "lifecycleStatus");

        var provider = Provider(connection);
        var providerName = provider switch
        {
            OtaProvider.GoMmt => "Go-MMT",
            OtaProvider.Expedia => "Expedia",
            _ => "OTA"
        };

        var reason = string.IsNullOrWhiteSpace(status)
            ? null
            : status.Trim() switch
            {
                var value when value.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase) => $"{providerName} cancellation received for a checked-in booking.",
                var value when value.Equals("CheckedOut", StringComparison.OrdinalIgnoreCase) => $"{providerName} cancellation received for a checked-out booking.",
                var value when value.Equals("NoShow", StringComparison.OrdinalIgnoreCase) => $"{providerName} cancellation received for a no-show booking.",
                var value when value.Equals("Invoiced", StringComparison.OrdinalIgnoreCase) => $"{providerName} cancellation received for an invoiced booking.",
                var value when value.Equals("Cancelled", StringComparison.OrdinalIgnoreCase) || value.Equals("AlreadyCancelled", StringComparison.OrdinalIgnoreCase) => $"{providerName} cancellation received for an already-cancelled booking.",
                var value when value.Equals("Disputed", StringComparison.OrdinalIgnoreCase) => $"{providerName} cancellation received for a disputed booking.",
                var value when value.Equals("Unknown", StringComparison.OrdinalIgnoreCase) => $"{providerName} cancellation received for a booking with unknown PMS lifecycle.",
                _ => null
            };

        var action = provider is OtaProvider.GoMmt
            ? "Review the Go-MMT cancellation against the PMS booking lifecycle before changing inventory."
            : provider is OtaProvider.Expedia
                ? "Review the Expedia cancellation against the PMS booking lifecycle before changing inventory."
                : "Review the OTA cancellation against the PMS booking lifecycle before changing inventory.";

        return new OtaCancellationPolicyResult(reason, action, provider is OtaProvider.GoMmt ? "GO_MMT_CANCELLATION_LIFECYCLE_BLOCKED" : null);
    }

    public OtaProviderImportError? BuildImportError(
        OtaReservationImportRecord import,
        OtaHotelConnectionRecord connection,
        OtaProviderImportErrorScenario scenario,
        string? errorCode = null,
        string? errorMessage = null,
        string severity = "Warning")
    {
        return Provider(connection) switch
        {
            OtaProvider.GoMmt => scenario switch
            {
                OtaProviderImportErrorScenario.BookingBrandNeedsReview => new OtaProviderImportError(
                    errorCode ?? "GO_MMT_BRAND_UNKNOWN",
                    errorMessage ?? "Go-MMT booking brand requires review.",
                    severity,
                    "Import"),
                OtaProviderImportErrorScenario.CancellationBookingReferenceMissing => new OtaProviderImportError(
                    "GO_MMT_CANCELLATION_BOOKING_NOT_FOUND",
                    "Go-MMT cancellation could not be matched to an existing PMS booking reference.",
                    severity,
                    "Cancellation"),
                OtaProviderImportErrorScenario.CancellationLifecycleBlocked => new OtaProviderImportError(
                    errorCode ?? "GO_MMT_CANCELLATION_LIFECYCLE_BLOCKED",
                    errorMessage ?? "Go-MMT cancellation could not be applied.",
                    severity,
                    "Cancellation"),
                OtaProviderImportErrorScenario.ModificationNeedsReview => new OtaProviderImportError(
                    "GO_MMT_MODIFICATION_NEEDS_REVIEW",
                    "Go-MMT modification requires operations review before booking or ARI mutation.",
                    severity,
                    "Modification"),
                _ => null
            },
            _ => null
        };
    }

    public OtaProviderBookingNotification? BuildBookingNotification(OtaReservationImportRecord import)
    {
        if (Provider(import) is not OtaProvider.GoMmt || string.IsNullOrWhiteSpace(import.ExternalReservationId))
        {
            return null;
        }

        var importLink = $"/distribution/ota-imports/{import.OtaReservationImportId}";
        var bookingLink = import.LinkedBookingId.HasValue ? $"/booking-operations/bookings/{import.LinkedBookingId}" : null;
        var variables = NotificationRenderingData.ForOtaBookingImport(
            import.ExternalReservationId,
            import.BrandCode,
            import.ImportStatus,
            import.GuestName,
            import.CheckInDate,
            import.CheckoutDate,
            import.GoMmtPaymentStatus,
            import.GoMmtInvoiceStatus,
            importLink,
            bookingLink);

        var needsReview = import.ImportStatus.Equals("NeedsReview", StringComparison.OrdinalIgnoreCase);
        return new OtaProviderBookingNotification(
            needsReview ? "GO_MMT_BOOKING_NEEDS_REVIEW" : "GO_MMT_BOOKING_IMPORTED",
            needsReview ? "GO MMT BOOKING NEEDS REVIEW" : "GO MMT BOOKING IMPORTED",
            needsReview
                ? $"Go-MMT booking {import.ExternalReservationId} needs review: {import.NeedsReviewReason}"
                : $"Go-MMT booking {import.ExternalReservationId} imported for {import.GuestName}.",
            needsReview ? "High" : "Normal",
            variables);
    }

    public string BuildNeedsReviewSuggestedAction(OtaReservationImportRecord import, string suggestedAction) =>
        Provider(import) is OtaProvider.Expedia
            ? $"Expedia review required. {suggestedAction}"
            : suggestedAction;

    public string? ResolveProviderEventId(string channelCode, IReadOnlyDictionary<string, string> headers)
    {
        var provider = Provider(channelCode);
        return provider switch
        {
            OtaProvider.Expedia => Header(headers, "X-Expedia-Event-Id") ?? GenericProviderEventId(headers),
            OtaProvider.BookingCom => Header(headers, "X-Booking-Event-Id") ?? GenericProviderEventId(headers),
            _ => GenericProviderEventId(headers)
        };
    }

    public string? ResolveProviderHotelCode(string channelCode, IReadOnlyDictionary<string, string> headers)
    {
        var provider = Provider(channelCode);
        return provider switch
        {
            OtaProvider.Agoda => Header(headers, "X-Agoda-Hotel-Id") ?? Header(headers, "X-Agoda-Hotel-Code") ?? GenericProviderHotelCode(headers),
            OtaProvider.Expedia => Header(headers, "X-Expedia-Hotel-Id") ?? Header(headers, "X-Expedia-Property-Id") ?? GenericProviderHotelCode(headers),
            OtaProvider.BookingCom => Header(headers, "X-Booking-Hotel-Id") ?? GenericProviderHotelCode(headers),
            _ => GenericProviderHotelCode(headers)
        };
    }

    public string? ResolveWebhookSignatureHeader(string channelCode, IReadOnlyDictionary<string, string> headers)
    {
        var provider = Provider(channelCode);
        return provider switch
        {
            OtaProvider.GoMmt => Header(headers, "X-GoMmt-Signature") ?? Header(headers, "X-Ota-Signature"),
            OtaProvider.Expedia => Header(headers, "X-Expedia-Signature") ?? Header(headers, "X-Ota-Signature"),
            OtaProvider.BookingCom => Header(headers, "X-Booking-Signature") ?? Header(headers, "X-Ota-Signature"),
            _ => Header(headers, "X-Ota-Signature")
                ?? Header(headers, "X-GoMmt-Signature")
                ?? Header(headers, "X-Expedia-Signature")
                ?? Header(headers, "X-Booking-Signature")
        };
    }

    public async Task ApplyPostBookingImportAsync(
        OtaReservationImportRecord import,
        OtaHotelConnectionRecord connection,
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        if (Provider(connection) is not OtaProvider.GoMmt)
        {
            return;
        }

        var settings = await _repository.GetGoMmtSettingsAsync(connection.OtaConnectionId, cancellationToken);
        if (settings is null)
        {
            return;
        }

        if (settings.SettlementImportEnabled || IsExternallySettled(import.PaymentCollectType))
        {
            await _repository.UpsertGoMmtSettlementAsync(new UpsertGoMmtSettlementCommand
            {
                HotelId = import.HotelId,
                OtaConnectionId = import.OtaConnectionId,
                OtaChannelId = import.OtaChannelId,
                OtaBookingBrandId = import.OtaBookingBrandId,
                BookingId = bookingId,
                ExternalReservationId = import.ExternalReservationId,
                PaymentCollectType = import.PaymentCollectType,
                GrossAmount = import.GrossAmount ?? import.TotalAmount,
                CommissionAmount = import.CommissionAmount,
                NetSettlementAmount = import.NetAmount,
                SettlementStatus = "Pending",
                RawSettlementJson = import.GoMmtRawPaymentJson
            }, cancellationToken);
        }

        if ((settings.GstInvoiceUploadEnabled || settings.ManualGstTrackingEnabled) && IsInvoiceTrackingRequired(import))
        {
            await _repository.UpsertGoMmtInvoiceUploadAsync(new UpsertGoMmtInvoiceUploadCommand
            {
                HotelId = import.HotelId,
                OtaConnectionId = import.OtaConnectionId,
                OtaChannelId = import.OtaChannelId,
                OtaBookingBrandId = import.OtaBookingBrandId,
                BookingId = bookingId,
                ExternalReservationId = import.ExternalReservationId,
                UploadStatus = string.Equals(import.GoMmtInvoiceStatus, "Uploaded", StringComparison.OrdinalIgnoreCase) ? "Uploaded" : "Pending",
                ErrorMessage = settings.GstInvoiceUploadEnabled ? null : "Manual GST invoice tracking is enabled until Go-MMT upload API access is approved.",
                RawRequestJson = import.GoMmtRawPaymentJson
            }, cancellationToken);
        }
    }

    private static void AddExpediaConnectionIssues(List<OtaAriValidationIssue> issues, OtaHotelConnectionRecord connection, OtaAriUpdateRequest request)
    {
        if (!connection.Status.Equals("Active", StringComparison.OrdinalIgnoreCase) || !connection.IsAriSyncEnabled)
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "EXPEDIA_ARI_CONNECTION_INACTIVE", "Expedia ARI requires an active connection with ARI enabled."));
        }

        if (string.IsNullOrWhiteSpace(connection.ProviderMode))
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "EXPEDIA_PROVIDER_MODE_REQUIRED", "Expedia provider mode is required before ARI sync."));
        }

        if (string.IsNullOrWhiteSpace(connection.ReservationManagementMode))
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "EXPEDIA_RESERVATION_MODE_REQUIRED", "Expedia reservation-management mode is required before ARI sync."));
        }

        if (!connection.IsReservationImportEnabled)
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "EXPEDIA_RESERVATION_MANAGEMENT_REQUIRED", "Expedia Availability and Rates must be paired with reservation import or management."));
        }

        if (connection.AriBatchSizeLimitBytes is < 10_000 or > 1_000_000)
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "EXPEDIA_ARI_REQUEST_LIMIT_INVALID", "Expedia ARI batch size must be between 10 KB and 1 MB."));
        }
    }

    private async Task AddGoMmtConnectionIssuesAsync(List<OtaAriValidationIssue> issues, OtaHotelConnectionRecord connection, OtaAriUpdateRequest request, CancellationToken cancellationToken)
    {
        var settings = await _repository.GetGoMmtSettingsAsync(connection.OtaConnectionId, cancellationToken);
        if (!connection.Status.Equals("Active", StringComparison.OrdinalIgnoreCase) || !connection.IsAriSyncEnabled)
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "GO_MMT_ARI_CONNECTION_INACTIVE", "Go-MMT ARI requires an active connection with ARI enabled."));
        }

        if (settings is null || string.IsNullOrWhiteSpace(settings.ApprovedApiContractVersion))
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "GO_MMT_API_NOT_APPROVED", "Go-MMT ARI requires an approved partner API contract version before sync."));
        }

        if (settings is null || string.IsNullOrWhiteSpace(settings.AccessTokenReference))
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "GO_MMT_ACCESS_TOKEN_REQUIRED", "Go-MMT ARI requires a configured access-token reference."));
        }

        if (settings is not null && !settings.EnableMakeMyTrip && !settings.EnableGoibibo)
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "GO_MMT_BRAND_DISABLED", "At least one Go-MMT brand must be enabled before ARI sync."));
        }

        if (connection.AriBatchSizeLimitBytes is < 10_000 or > 1_000_000)
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "GO_MMT_ARI_REQUEST_LIMIT_INVALID", "Go-MMT ARI batch size must be between 10 KB and 1 MB."));
        }
    }

    private static void AddAgodaConnectionIssues(List<OtaAriValidationIssue> issues, OtaHotelConnectionRecord connection, OtaAriUpdateRequest request)
    {
        var mode = string.IsNullOrWhiteSpace(connection.ProviderMode) ? "YCS" : connection.ProviderMode.Trim();
        if (!mode.Equals("YCS", StringComparison.OrdinalIgnoreCase) && !mode.Equals("OTA_DIRECT", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "AGODA_PROVIDER_MODE_INVALID", "Agoda provider mode must be YCS or OTA_DIRECT."));
        }

        if (connection.AccessTokenExpiresOnUtc is null || connection.AccessTokenExpiresOnUtc <= DateTime.UtcNow)
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "AGODA_TOKEN_EXPIRED", "Refresh the Agoda OAuth token before sending ARI."));
        }

        if (connection.AriBatchSizeLimitBytes is < 10_000 or > 1_000_000)
        {
            issues.Add(Issue(null, null, request.FromDate, request.ToDate, "AGODA_ARI_REQUEST_LIMIT_INVALID", "Agoda ARI batch size must be between 10 KB and 1 MB."));
        }
    }

    private static void AddRoomIssues(List<OtaAriValidationIssue> issues, OtaProvider provider, OtaAriUpdateRequest request, OtaAriRoomUpdate room)
    {
        if (string.IsNullOrWhiteSpace(room.ExternalRoomTypeCode))
        {
            if (provider is OtaProvider.Expedia) issues.Add(Issue(room.RoomTypeId, null, request.FromDate, request.ToDate, "EXPEDIA_ROOM_MAPPING_MISSING", "Expedia room type id is missing."));
            if (provider is OtaProvider.GoMmt) issues.Add(Issue(room.RoomTypeId, null, request.FromDate, request.ToDate, "GO_MMT_ROOM_MAPPING_MISSING", "Go-MMT room type code is missing."));
        }

        if (provider is OtaProvider.Agoda && string.IsNullOrWhiteSpace(room.ExternalProductCode))
        {
            issues.Add(Issue(room.RoomTypeId, null, request.FromDate, request.ToDate, "AGODA_PRODUCT_MAPPING_MISSING", "Agoda product code is missing for the mapped room type."));
        }

        var invalidAvailability = room.Dates.FirstOrDefault(date => date.RoomsToSell < 0);
        if (provider is OtaProvider.GoMmt && invalidAvailability is not null)
        {
            issues.Add(Issue(room.RoomTypeId, null, invalidAvailability.Date, invalidAvailability.Date, "GO_MMT_NEGATIVE_AVAILABILITY", "Go-MMT rooms to sell cannot be negative."));
        }

        foreach (var date in room.Dates)
        {
            foreach (var rate in date.Rates)
            {
                AddRateIssues(issues, provider, request, room, date, rate);
            }
        }
    }

    private static void AddRateIssues(List<OtaAriValidationIssue> issues, OtaProvider provider, OtaAriUpdateRequest request, OtaAriRoomUpdate room, OtaAriDateUpdate date, OtaAriRateUpdate rate)
    {
        if (!request.SyncType.Equals("Availability", StringComparison.OrdinalIgnoreCase) && rate.Price is null or <= 0)
        {
            if (provider is OtaProvider.Expedia) issues.Add(Issue(room.RoomTypeId, rate.RatePlanId, date.Date, date.Date, "EXPEDIA_RATE_INVALID", "Expedia requires a positive rate amount for rate sync."));
            if (provider is OtaProvider.GoMmt) issues.Add(Issue(room.RoomTypeId, rate.RatePlanId, date.Date, date.Date, "GO_MMT_RATE_INVALID", "Go-MMT requires a positive rate amount for rate sync."));
        }

        if (provider is OtaProvider.GoMmt && !request.SyncType.Equals("Availability", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(rate.ExternalRatePlanCode))
            {
                issues.Add(Issue(room.RoomTypeId, rate.RatePlanId, date.Date, date.Date, "GO_MMT_RATE_MAPPING_MISSING", "Go-MMT rate plan code is missing."));
            }

            if (string.IsNullOrWhiteSpace(rate.ExternalPackageCode) && string.IsNullOrWhiteSpace(rate.ExternalProductCode))
            {
                issues.Add(Issue(room.RoomTypeId, rate.RatePlanId, date.Date, date.Date, "GO_MMT_PACKAGE_MAPPING_MISSING", "Go-MMT package or product code is missing."));
            }
        }

        if (provider is OtaProvider.Expedia)
        {
            if (!request.SyncType.Equals("Availability", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(rate.ExternalRatePlanCode))
            {
                issues.Add(Issue(room.RoomTypeId, rate.RatePlanId, date.Date, date.Date, "EXPEDIA_RATE_MAPPING_MISSING", "Expedia rate plan id is missing."));
            }

            if (!IsValidExpediaRateTransmission(rate.RateTransmissionType))
            {
                issues.Add(Issue(room.RoomTypeId, rate.RatePlanId, date.Date, date.Date, "EXPEDIA_RATE_TRANSMISSION_INVALID", "Expedia rate transmission type must be SellRate, NetRate, or LowestAvailableRate."));
            }
        }

        if (provider is OtaProvider.Agoda && string.IsNullOrWhiteSpace(rate.ExternalProductCode))
        {
            issues.Add(Issue(room.RoomTypeId, rate.RatePlanId, date.Date, date.Date, "AGODA_PRODUCT_MAPPING_MISSING", "Agoda product code is missing for the mapped rate plan."));
        }

        if (rate.MinimumStay.HasValue && rate.MaximumStay.HasValue && rate.MinimumStay.Value > rate.MaximumStay.Value)
        {
            if (provider is OtaProvider.Expedia) issues.Add(Issue(room.RoomTypeId, rate.RatePlanId, date.Date, date.Date, "EXPEDIA_RESTRICTION_CONFLICT", "Expedia minimum stay cannot exceed maximum stay."));
            if (provider is OtaProvider.GoMmt) issues.Add(Issue(room.RoomTypeId, rate.RatePlanId, date.Date, date.Date, "GO_MMT_RESTRICTION_INVALID", "Go-MMT minimum stay cannot exceed maximum stay."));
        }
    }

    private static string? BuildRelatedActionLabel(OtaErrorLogRecord record)
    {
        return Provider(record) switch
        {
            OtaProvider.GoMmt => GoMmtActionLabel(record),
            OtaProvider.Expedia => ExpediaActionLabel(record),
            _ => GenericActionLabel(record)
        };
    }

    private static string? BuildErrorCategory(OtaErrorLogRecord record)
    {
        var code = record.ErrorCode ?? string.Empty;
        return Provider(record) switch
        {
            OtaProvider.GoMmt when code.Contains("INVOICE", StringComparison.OrdinalIgnoreCase) => "GoMmtInvoice",
            OtaProvider.GoMmt when code.Contains("SETTLEMENT", StringComparison.OrdinalIgnoreCase) => "GoMmtSettlement",
            OtaProvider.GoMmt when code.Contains("PAYMENT", StringComparison.OrdinalIgnoreCase) => "GoMmtPayment",
            OtaProvider.GoMmt when code.Contains("CANCEL", StringComparison.OrdinalIgnoreCase) || record.ErrorSource.Equals("Cancellation", StringComparison.OrdinalIgnoreCase) => "GoMmtCancellation",
            OtaProvider.GoMmt when code.Contains("MODIFICATION", StringComparison.OrdinalIgnoreCase) || record.ErrorSource.Equals("Modification", StringComparison.OrdinalIgnoreCase) => "GoMmtModification",
            OtaProvider.GoMmt when code.Contains("ARI", StringComparison.OrdinalIgnoreCase) || record.ErrorSource.Equals("Sync", StringComparison.OrdinalIgnoreCase) => "GoMmtAri",
            OtaProvider.GoMmt when code.Contains("IMPORT", StringComparison.OrdinalIgnoreCase) || record.ErrorSource.Equals("Import", StringComparison.OrdinalIgnoreCase) => "GoMmtImport",
            OtaProvider.GoMmt => "GoMmt",
            OtaProvider.Expedia when code.Contains("CONFIRMATION", StringComparison.OrdinalIgnoreCase) => "ExpediaConfirmation",
            OtaProvider.Expedia when code.Contains("PAYMENT", StringComparison.OrdinalIgnoreCase) || code.Contains("COMMISSION", StringComparison.OrdinalIgnoreCase) => "ExpediaPayment",
            OtaProvider.Expedia when code.Contains("CANCEL", StringComparison.OrdinalIgnoreCase) || record.ErrorSource.Equals("Cancellation", StringComparison.OrdinalIgnoreCase) => "ExpediaCancellation",
            OtaProvider.Expedia when code.Contains("MODIFICATION", StringComparison.OrdinalIgnoreCase) || record.ErrorSource.Equals("Modification", StringComparison.OrdinalIgnoreCase) => "ExpediaModification",
            OtaProvider.Expedia when code.Contains("ARI", StringComparison.OrdinalIgnoreCase) || record.ErrorSource.Equals("Sync", StringComparison.OrdinalIgnoreCase) => "ExpediaAri",
            OtaProvider.Expedia when code.Contains("IMPORT", StringComparison.OrdinalIgnoreCase) || record.ErrorSource.Equals("Import", StringComparison.OrdinalIgnoreCase) => "ExpediaImport",
            OtaProvider.Expedia => "Expedia",
            _ => record.ErrorSource
        };
    }

    private static string? SuggestedRetryAction(OtaErrorLogRecord record, string? category)
    {
        if (record.IsResolved)
        {
            return null;
        }

        return category switch
        {
            "GoMmtAri" or "ExpediaAri" => "RetryAriSync",
            "GoMmtImport" or "ExpediaImport" => "RetryReservationImport",
            "ExpediaConfirmation" => "RetryConfirmation",
            "GoMmtCancellation" or "ExpediaCancellation" => "OpenCancellationReview",
            "GoMmtModification" or "ExpediaModification" => "OpenModificationReview",
            "GoMmtSettlement" or "GoMmtPayment" => "OpenSettlementReview",
            "GoMmtInvoice" => "RetryInvoiceUpload",
            "ExpediaPayment" or "GoMmt" or "Expedia" => "MarkResolved",
            _ => null
        };
    }

    private static string? GoMmtActionLabel(OtaErrorLogRecord record)
    {
        if (record.ErrorCode?.Contains("INVOICE", StringComparison.OrdinalIgnoreCase) == true) return "Open Go-MMT invoice";
        if (record.ErrorCode?.Contains("SETTLEMENT", StringComparison.OrdinalIgnoreCase) == true ||
            record.ErrorCode?.Contains("PAYMENT", StringComparison.OrdinalIgnoreCase) == true) return "Open Go-MMT settlement";
        if (record.ErrorCode?.Contains("CANCEL", StringComparison.OrdinalIgnoreCase) == true ||
            record.ErrorSource.Equals("Cancellation", StringComparison.OrdinalIgnoreCase)) return "Open Go-MMT cancellation review";
        if (record.ErrorCode?.Contains("MODIFICATION", StringComparison.OrdinalIgnoreCase) == true ||
            record.ErrorSource.Equals("Modification", StringComparison.OrdinalIgnoreCase)) return "Open Go-MMT modification";
        if (record.ErrorCode?.Contains("ARI", StringComparison.OrdinalIgnoreCase) == true ||
            record.ErrorSource.Equals("Sync", StringComparison.OrdinalIgnoreCase)) return "Retry Go-MMT ARI sync";
        if (record.ErrorCode?.Contains("IMPORT", StringComparison.OrdinalIgnoreCase) == true ||
            record.ErrorSource.Equals("Import", StringComparison.OrdinalIgnoreCase)) return "Retry Go-MMT import";
        return GenericActionLabel(record);
    }

    private static string? ExpediaActionLabel(OtaErrorLogRecord record)
    {
        if (record.ErrorCode?.Contains("CONFIRMATION", StringComparison.OrdinalIgnoreCase) == true) return "Retry Expedia confirmation";
        if (record.ErrorCode?.Contains("IMPORT", StringComparison.OrdinalIgnoreCase) == true ||
            record.ErrorSource.Equals("Import", StringComparison.OrdinalIgnoreCase)) return "Retry Expedia import";
        if (record.ErrorSource.Equals("Sync", StringComparison.OrdinalIgnoreCase)) return "Retry Expedia ARI sync";
        return GenericActionLabel(record);
    }

    private static string? GenericActionLabel(OtaErrorLogRecord record) =>
        record.RelatedEntityType switch
        {
            "OtaSyncQueue" => "Open ARI queue item",
            "OtaAriValidationError" => "Open validation error",
            "OtaAriMatrix" => "Open ARI matrix",
            "OtaReservationImport" => "Open OTA import",
            "OtaNeedsReview" => "Open NeedsReview item",
            "OtaModification" => "Open OTA modification",
            _ => null
        };

    private static OtaAriValidationIssue Issue(Guid? roomTypeId, Guid? ratePlanId, DateOnly? fromDate, DateOnly? toDate, string code, string message) =>
        new(roomTypeId, ratePlanId, fromDate, toDate, code, message);

    private static bool IsValidExpediaRateTransmission(string? value) =>
        string.IsNullOrWhiteSpace(value) ||
        value.Equals("SellRate", StringComparison.OrdinalIgnoreCase) ||
        value.Equals("NetRate", StringComparison.OrdinalIgnoreCase) ||
        value.Equals("LowestAvailableRate", StringComparison.OrdinalIgnoreCase);

    private static OtaProvider Provider(OtaHotelConnectionRecord connection) =>
        Provider(connection.ChannelCode);

    private static OtaProvider Provider(string channelCode) =>
        NormalizeCode(channelCode) switch
        {
            "EXPEDIA" => OtaProvider.Expedia,
            "GO_MMT" => OtaProvider.GoMmt,
            "AGODA" => OtaProvider.Agoda,
            "BOOKING" or "BOOKING_COM" or "BOOKINGCOM" => OtaProvider.BookingCom,
            _ => OtaProvider.Generic
        };

    private static OtaProvider Provider(OtaReservationImportRecord import)
    {
        if (import.ChannelCode.Equals("GO_MMT", StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrWhiteSpace(import.BrandCode) ||
            !string.IsNullOrWhiteSpace(import.GoMmtPaymentStatus) ||
            !string.IsNullOrWhiteSpace(import.GoMmtBookingVoucherUrl) ||
            !string.IsNullOrWhiteSpace(import.GoMmtInvoiceStatus))
        {
            return OtaProvider.GoMmt;
        }

        if (import.ChannelCode.Equals("EXPEDIA", StringComparison.OrdinalIgnoreCase))
        {
            return OtaProvider.Expedia;
        }

        return OtaProvider.Generic;
    }

    private static OtaProvider Provider(OtaErrorLogRecord record)
    {
        if (record.ChannelCode?.Equals("GO_MMT", StringComparison.OrdinalIgnoreCase) == true ||
            record.ErrorCode?.StartsWith("GO_MMT_", StringComparison.OrdinalIgnoreCase) == true ||
            record.ErrorMessage.Contains("Go-MMT", StringComparison.OrdinalIgnoreCase) ||
            record.ErrorMessage.Contains("MakeMyTrip", StringComparison.OrdinalIgnoreCase) ||
            record.ErrorMessage.Contains("Goibibo", StringComparison.OrdinalIgnoreCase))
        {
            return OtaProvider.GoMmt;
        }

        if (record.ChannelCode?.Equals("EXPEDIA", StringComparison.OrdinalIgnoreCase) == true ||
            record.ErrorCode?.StartsWith("EXPEDIA_", StringComparison.OrdinalIgnoreCase) == true ||
            record.ErrorMessage.Contains("Expedia", StringComparison.OrdinalIgnoreCase))
        {
            return OtaProvider.Expedia;
        }

        return OtaProvider.Generic;
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NormalizeCode(string? value) =>
        (value ?? string.Empty).Trim().Replace("-", "_", StringComparison.Ordinal).ToUpperInvariant();

    private static string? Header(IReadOnlyDictionary<string, string> headers, string name) =>
        headers.TryGetValue(name, out var value)
            ? value
            : headers.FirstOrDefault(item => item.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;

    private static string? GenericProviderEventId(IReadOnlyDictionary<string, string> headers) =>
        Header(headers, "X-Ota-Event-Id") ?? Header(headers, "X-External-Event-Id");

    private static string? GenericProviderHotelCode(IReadOnlyDictionary<string, string> headers) =>
        Header(headers, "X-External-Hotel-Code") ?? Header(headers, "X-Ota-Hotel-Code") ?? Header(headers, "X-Ota-Hotel-Id");

    private static bool IsExternallySettled(string? paymentCollectType)
    {
        var normalized = Normalize(paymentCollectType)?.Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant();
        return normalized is "OTACOLLECT" or "PREPAID" or "CORPORATECOLLECT" or "TRAVELAGENTCOLLECT";
    }

    private static bool IsInvoiceTrackingRequired(OtaReservationImportRecord import) =>
        import.IsMyBizBooking ||
        import.IsMyPartnerBooking ||
        (!string.IsNullOrWhiteSpace(import.GoMmtInvoiceStatus) &&
         !import.GoMmtInvoiceStatus.Equals("NotRequired", StringComparison.OrdinalIgnoreCase));

    private static string? ExtractString(string rawPayload, string property)
    {
        if (string.IsNullOrWhiteSpace(rawPayload) || !rawPayload.TrimStart().StartsWith("{", StringComparison.Ordinal))
        {
            return null;
        }

        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(rawPayload);
            return ExtractString(doc.RootElement, property);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    private static string? ExtractString(System.Text.Json.JsonElement element, string property)
    {
        if (element.ValueKind == System.Text.Json.JsonValueKind.Object)
        {
            foreach (var child in element.EnumerateObject())
            {
                if (child.Name.Equals(property, StringComparison.OrdinalIgnoreCase) && child.Value.ValueKind == System.Text.Json.JsonValueKind.String)
                {
                    return child.Value.GetString();
                }

                var nested = ExtractString(child.Value, property);
                if (nested is not null)
                {
                    return nested;
                }
            }
        }
        else if (element.ValueKind == System.Text.Json.JsonValueKind.Array)
        {
            foreach (var child in element.EnumerateArray())
            {
                var nested = ExtractString(child, property);
                if (nested is not null)
                {
                    return nested;
                }
            }
        }

        return null;
    }

    private enum OtaProvider
    {
        Generic,
        Expedia,
        GoMmt,
        Agoda,
        BookingCom
    }
}
