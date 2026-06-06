using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaModificationReviewService
{
    Task<OtaPagedResult<OtaModificationReviewSummaryDto>> ListAsync(OtaModificationQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaModificationReviewDetailDto?> GetAsync(Guid reviewId, bool includeRawPayload = false, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaModificationValidationResultDto>> ValidateAsync(Guid reviewId, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaModificationReviewDetailDto>> ApproveAsync(Guid reviewId, OtaModificationDecisionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaModificationApplyResultDto>> ApplyAsync(Guid reviewId, OtaModificationApplyRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaModificationReviewDetailDto>> RejectAsync(Guid reviewId, OtaModificationDecisionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaModificationReviewDetailDto>> IgnoreAsync(Guid reviewId, OtaModificationDecisionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaModificationReviewDetailDto>> RetryAsync(Guid reviewId, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class OtaModificationReviewService : IOtaModificationReviewService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly IOtaRepository _repository;
    private readonly IOtaModificationValidationService _validationService;
    private readonly IOtaModificationApplyService _applyService;
    private readonly IAuditLogService? _auditLogService;
    private readonly INotificationEventPublisher? _notificationPublisher;
    private readonly IOtaReservationImportService? _reservationImportService;

    public OtaModificationReviewService(
        IOtaRepository repository,
        IOtaModificationValidationService validationService,
        IOtaModificationApplyService applyService,
        IAuditLogService? auditLogService = null,
        INotificationEventPublisher? notificationPublisher = null,
        IOtaReservationImportService? reservationImportService = null)
    {
        _repository = repository;
        _validationService = validationService;
        _applyService = applyService;
        _auditLogService = auditLogService;
        _notificationPublisher = notificationPublisher;
        _reservationImportService = reservationImportService;
    }

    public async Task<OtaPagedResult<OtaModificationReviewSummaryDto>> ListAsync(OtaModificationQueryDto query, CancellationToken cancellationToken = default)
    {
        var search = FirstNonEmpty(query.Search, query.ExternalReservationId, query.GuestName);
        var result = await _repository.ListModificationReviewsAsync(new OtaModificationReviewQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.ConnectionId,
            ReviewStatus = Normalize(query.ReviewStatus) ?? Normalize(query.Status),
            RiskLevel = Normalize(query.RiskLevel),
            Search = search,
            DateFrom = query.DateFrom ?? query.CheckInDate,
            DateTo = query.DateTo,
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaModificationReviewSummaryDto>
        {
            Items = result.Items.Select(MapSummary).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<OtaModificationReviewDetailDto?> GetAsync(Guid reviewId, bool includeRawPayload = false, CancellationToken cancellationToken = default)
    {
        var review = await _repository.GetModificationReviewAsync(reviewId, cancellationToken);
        if (review is null) return null;

        var changes = await _repository.ListModificationChangesAsync(reviewId, cancellationToken);
        var history = await _repository.ListModificationStatusHistoryAsync(reviewId, cancellationToken);
        return MapDetail(review, changes, history, includeRawPayload);
    }

    public async Task<OtaApiResponse<OtaModificationValidationResultDto>> ValidateAsync(Guid reviewId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var review = await _repository.GetModificationReviewAsync(reviewId, cancellationToken);
        if (review is null)
        {
            return Failure<OtaModificationValidationResultDto>("OTA modification review was not found.", "OTA_MODIFICATION_NOT_FOUND");
        }

        var import = await _repository.GetReservationImportAsync(review.OtaReservationImportId, cancellationToken);
        if (import is null)
        {
            return Failure<OtaModificationValidationResultDto>("OTA reservation import was not found.", "OTA_IMPORT_NOT_FOUND");
        }

        var bookingReference = await _repository.GetBookingReferenceAsync(review.OtaConnectionId, review.ExternalReservationId, cancellationToken)
            ?? await _repository.FindBookingReferenceByBookingSourceAsync(review.OtaConnectionId, review.ExternalReservationId, cancellationToken);
        var changes = (await _repository.ListModificationChangesAsync(reviewId, cancellationToken)).Select(MapChange).ToList();
        var validation = await _validationService.ValidateAsync(import, bookingReference, changes, cancellationToken);
        var newStatus = validation.ValidationStatus.Equals("Valid", StringComparison.OrdinalIgnoreCase)
            ? "Validated"
            : "NeedsReview";

        await _repository.MarkModificationReviewAsync(new MarkOtaModificationReviewCommand
        {
            OtaModificationReviewId = reviewId,
            ReviewStatus = newStatus,
            ValidationStatus = validation.ValidationStatus,
            ValidationErrorsJson = JsonSerializer.Serialize(validation.Errors, JsonOptions),
            ReviewedBy = actorId
        }, cancellationToken);

        await _repository.AddModificationStatusHistoryAsync(new AddOtaModificationStatusHistoryCommand
        {
            OtaModificationReviewId = reviewId,
            OldStatus = review.ReviewStatus,
            NewStatus = newStatus,
            Reason = "Validated",
            ChangedBy = actorId
        }, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaModificationReview", "Validate", actorId, review.HotelId, reviewId, newValue: validation, cancellationToken: cancellationToken);

        return new OtaApiResponse<OtaModificationValidationResultDto>
        {
            Success = validation.ValidationStatus != "Invalid",
            Message = validation.ValidationStatus == "Valid" ? "OTA modification validation passed." : "OTA modification requires review.",
            Data = new OtaModificationValidationResultDto
            {
                ReviewId = reviewId,
                ValidationStatus = validation.ValidationStatus,
                Errors = validation.Errors
            }
        };
    }

    public Task<OtaApiResponse<OtaModificationReviewDetailDto>> ApproveAsync(Guid reviewId, OtaModificationDecisionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        MarkAsync(reviewId, "Approved", request.Remarks, request.RowVersion, actorId, "Approve", cancellationToken);

    public Task<OtaApiResponse<OtaModificationApplyResultDto>> ApplyAsync(Guid reviewId, OtaModificationApplyRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        _applyService.ApplyAsync(reviewId, request, actorId, cancellationToken);

    public Task<OtaApiResponse<OtaModificationReviewDetailDto>> RejectAsync(Guid reviewId, OtaModificationDecisionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        MarkAsync(reviewId, "Rejected", request.Remarks, request.RowVersion, actorId, "Reject", cancellationToken);

    public Task<OtaApiResponse<OtaModificationReviewDetailDto>> IgnoreAsync(Guid reviewId, OtaModificationDecisionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        MarkAsync(reviewId, "Ignored", request.Remarks, request.RowVersion, actorId, "Ignore", cancellationToken);

    public async Task<OtaApiResponse<OtaModificationReviewDetailDto>> RetryAsync(Guid reviewId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var review = await _repository.GetModificationReviewAsync(reviewId, cancellationToken);
        if (review is null)
        {
            return Failure<OtaModificationReviewDetailDto>("OTA modification review was not found.", "OTA_MODIFICATION_NOT_FOUND");
        }

        await MarkAsync(reviewId, "Received", "Retry requested.", rowVersion: null, actorId, "Retry", cancellationToken);
        if (_reservationImportService is not null)
        {
            await _reservationImportService.RetryImportAsync(review.OtaReservationImportId, actorId, cancellationToken);
        }

        var updated = await _repository.GetModificationReviewAsync(reviewId, cancellationToken) ?? review;
        var changes = await _repository.ListModificationChangesAsync(reviewId, cancellationToken);
        var history = await _repository.ListModificationStatusHistoryAsync(reviewId, cancellationToken);
        return new OtaApiResponse<OtaModificationReviewDetailDto>
        {
            Success = true,
            Message = "OTA modification retry processed.",
            Data = MapDetail(updated, changes, history, includeRawPayload: false)
        };
    }

    private async Task<OtaApiResponse<OtaModificationReviewDetailDto>> MarkAsync(
        Guid reviewId,
        string status,
        string? remarks,
        string? rowVersion,
        Guid actorId,
        string action,
        CancellationToken cancellationToken)
    {
        var review = await _repository.GetModificationReviewAsync(reviewId, cancellationToken);
        if (review is null)
        {
            return Failure<OtaModificationReviewDetailDto>("OTA modification review was not found.", "OTA_MODIFICATION_NOT_FOUND");
        }

        var closedStatus = review.ReviewStatus is "Applied" or "Rejected" or "Duplicate" or "Ignored";
        if (closedStatus && status != "Received")
        {
            return Failure<OtaModificationReviewDetailDto>("OTA modification cannot be changed in its current status.", "OTA_MODIFICATION_STATUS_INVALID");
        }

        var updated = await _repository.MarkModificationReviewAsync(new MarkOtaModificationReviewCommand
        {
            OtaModificationReviewId = reviewId,
            ReviewStatus = status,
            ReviewedBy = actorId,
            ReviewRemarks = remarks,
            ExpectedRowVersion = DecodeRowVersion(rowVersion)
        }, cancellationToken);

        if (updated is null)
        {
            return Failure<OtaModificationReviewDetailDto>("OTA modification review was changed by another user.", "OTA_MODIFICATION_ROWVERSION_CONFLICT");
        }

        await _repository.AddModificationStatusHistoryAsync(new AddOtaModificationStatusHistoryCommand
        {
            OtaModificationReviewId = reviewId,
            OldStatus = review.ReviewStatus,
            NewStatus = status,
            Reason = action,
            Remarks = remarks,
            ChangedBy = actorId
        }, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaModificationReview", action, actorId, review.HotelId, reviewId, newValue: new { status, remarks }, cancellationToken: cancellationToken);
        await PublishProviderDecisionNotificationAsync(updated ?? review, status, action, actorId, cancellationToken);

        var changes = await _repository.ListModificationChangesAsync(reviewId, cancellationToken);
        var history = await _repository.ListModificationStatusHistoryAsync(reviewId, cancellationToken);
        return new OtaApiResponse<OtaModificationReviewDetailDto>
        {
            Success = true,
            Message = $"OTA modification {status.ToLowerInvariant()}.",
            Data = MapDetail(updated ?? review, changes, history, includeRawPayload: false)
        };
    }

    private static OtaModificationReviewSummaryDto MapSummary(OtaModificationReviewRecord record)
    {
        var modified = Deserialize<OtaModificationBookingSnapshotDto>(record.OtaModifiedSnapshotJson);
        return new OtaModificationReviewSummaryDto
        {
            OtaModificationReviewId = record.OtaModificationReviewId,
            OtaReservationImportId = record.OtaReservationImportId,
            OtaConnectionId = record.OtaConnectionId,
            HotelId = record.HotelId,
            OtaChannelId = record.OtaChannelId,
            OtaChannelName = record.OtaChannelName,
            BookingId = record.BookingId,
            BookingNumber = record.BookingNumber,
            ExternalReservationId = record.ExternalReservationId,
            ExternalReservationCode = record.ExternalReservationCode,
            GuestName = modified?.GuestName,
            CheckInDate = modified?.CheckInDate,
            CheckoutDate = modified?.CheckoutDate,
            ModificationType = record.ModificationType,
            RiskLevel = record.RiskLevel,
            ReviewStatus = record.ReviewStatus,
            ValidationStatus = record.ValidationStatus,
            ExternalModifiedOnUtc = record.ExternalModifiedOnUtc,
            PaymentCollectType = modified?.PaymentCollectType,
            ExpediaBusinessModel = modified?.ExpediaBusinessModel,
            VirtualCardStatus = modified?.VirtualCardStatus,
            ProviderConfirmationStatus = modified?.ProviderConfirmationStatus,
            GoMmtPaymentStatus = modified?.GoMmtPaymentStatus,
            GoMmtInvoiceStatus = modified?.GoMmtInvoiceStatus,
            IsMyBizBooking = modified?.IsMyBizBooking,
            IsMyPartnerBooking = modified?.IsMyPartnerBooking,
            CreatedOnUtc = record.CreatedOnUtc
        };
    }

    private static OtaModificationReviewDetailDto MapDetail(
        OtaModificationReviewRecord record,
        IReadOnlyList<OtaModificationChangeRecord> changes,
        IReadOnlyList<OtaModificationStatusHistoryRecord> history,
        bool includeRawPayload)
    {
        var summary = MapSummary(record);
        return new OtaModificationReviewDetailDto
        {
            OtaModificationReviewId = summary.OtaModificationReviewId,
            OtaReservationImportId = summary.OtaReservationImportId,
            OtaConnectionId = summary.OtaConnectionId,
            HotelId = summary.HotelId,
            OtaChannelId = summary.OtaChannelId,
            OtaChannelName = summary.OtaChannelName,
            BookingId = summary.BookingId,
            BookingNumber = summary.BookingNumber,
            ExternalReservationId = summary.ExternalReservationId,
            ExternalReservationCode = summary.ExternalReservationCode,
            GuestName = summary.GuestName,
            CheckInDate = summary.CheckInDate,
            CheckoutDate = summary.CheckoutDate,
            ModificationType = summary.ModificationType,
            RiskLevel = summary.RiskLevel,
            ReviewStatus = summary.ReviewStatus,
            ValidationStatus = summary.ValidationStatus,
            CreatedOnUtc = summary.CreatedOnUtc,
            ExternalMessageId = record.ExternalMessageId,
            ExternalModifiedOnUtc = record.ExternalModifiedOnUtc,
            CanAutoApply = record.CanAutoApply,
            RequiresApproval = record.RequiresApproval,
            CurrentBookingSnapshot = Deserialize<OtaModificationBookingSnapshotDto>(record.CurrentBookingSnapshotJson),
            OtaModifiedSnapshot = Deserialize<OtaModificationBookingSnapshotDto>(record.OtaModifiedSnapshotJson),
            ImpactSummary = Deserialize<OtaModificationImpactSummaryDto>(record.ImpactSummaryJson),
            ValidationErrors = Deserialize<List<OtaModificationValidationErrorDto>>(record.ValidationErrorsJson) ?? [],
            Changes = changes.Select(MapChange).ToList(),
            StatusHistory = history.Select(MapHistory).ToList(),
            RowVersion = EncodeRowVersion(record.RowVersion),
            RawPayloadJson = includeRawPayload ? MaskRawPayload(record.RawPayloadJson) : null
        };
    }

    private static OtaModificationChangeDto MapChange(OtaModificationChangeRecord record) => new()
    {
        OtaModificationChangeId = record.OtaModificationChangeId,
        OtaModificationReviewId = record.OtaModificationReviewId,
        ChangeGroup = record.ChangeGroup,
        FieldName = record.FieldName,
        OldValue = record.OldValue,
        NewValue = record.NewValue,
        ChangeSeverity = record.ChangeSeverity,
        RequiresInventoryRecheck = record.RequiresInventoryRecheck,
        RequiresRateRecalculation = record.RequiresRateRecalculation,
        RequiresPaymentUpdate = record.RequiresPaymentUpdate,
        RequiresGuestReview = record.RequiresGuestReview,
        ApplyStatus = record.ApplyStatus,
        ApplyMessage = record.ApplyMessage,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static OtaModificationStatusHistoryDto MapHistory(OtaModificationStatusHistoryRecord record) => new()
    {
        OldStatus = record.OldStatus,
        NewStatus = record.NewStatus,
        Reason = record.Reason,
        Remarks = record.Remarks,
        ChangedBy = record.ChangedBy,
        ChangedOnUtc = record.ChangedOnUtc
    };

    private async Task PublishProviderDecisionNotificationAsync(
        OtaModificationReviewRecord review,
        string status,
        string action,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        if (_notificationPublisher is null)
        {
            return;
        }

        var providerName = review.OtaChannelName?.Contains("Goibibo", StringComparison.OrdinalIgnoreCase) == true ||
            review.OtaChannelName?.Contains("MakeMyTrip", StringComparison.OrdinalIgnoreCase) == true ||
            review.OtaChannelName?.Contains("Go-MMT", StringComparison.OrdinalIgnoreCase) == true
                ? "Go-MMT"
                : review.OtaChannelName?.Contains("Expedia", StringComparison.OrdinalIgnoreCase) == true ? "Expedia" : null;
        if (providerName is null)
        {
            return;
        }

        var modified = Deserialize<OtaModificationBookingSnapshotDto>(review.OtaModifiedSnapshotJson);
        var impact = Deserialize<OtaModificationImpactSummaryDto>(review.ImpactSummaryJson);
        var variables = NotificationRenderingData.ForOtaModification(
            review.ExternalReservationId,
            review.BookingNumber,
            status,
            review.RiskLevel,
            modified?.GuestName,
            modified?.CheckInDate,
            modified?.CheckoutDate,
            impact?.AmountDifference,
            $"/admin/distribution/ota-modifications/{review.OtaModificationReviewId}");

        await _notificationPublisher.PublishAsync(new NotificationEventPayload
        {
            EventCode = providerName == "Go-MMT" ? $"GO_MMT_MODIFICATION_{action.ToUpperInvariant()}" : $"OTA_EXPEDIA_MODIFICATION_{action.ToUpperInvariant()}",
            HotelId = review.HotelId,
            Channel = "InApp",
            RecipientType = "Role",
            RecipientName = "OTA operations",
            RecipientAddress = "ota-operations",
            Subject = $"{providerName} modification {status}",
            Body = $"{providerName} modification {review.ExternalReservationId} was {status.ToLowerInvariant()}.",
            RelatedEntityType = "OtaModification",
            RelatedEntityId = review.OtaModificationReviewId,
            Priority = status is "Rejected" or "Received" ? "High" : "Normal",
            ActorId = actorId,
            Variables = variables
        }, cancellationToken);
    }

    private static T? Deserialize<T>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return default;
        try { return JsonSerializer.Deserialize<T>(json, JsonOptions); }
        catch (JsonException) { return default; }
    }

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 100 ? 25 : pageSize;

    private static string? EncodeRowVersion(byte[]? value) =>
        value is { Length: > 0 } ? Convert.ToBase64String(value) : null;

    private static byte[]? DecodeRowVersion(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        try { return Convert.FromBase64String(value.Trim()); }
        catch (FormatException) { return []; }
    }

    private static string? MaskRawPayload(string? payload) =>
        string.IsNullOrWhiteSpace(payload)
            ? payload
            : Regex.Replace(
                payload,
                """("?(?:card_number|cardNumber|credit_card|cvv|cvc|paymentToken)"?\s*:\s*"?)([^",}\]]+)("?)(?=[,}\]])""",
                "$1***$3",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static OtaApiResponse<T> Failure<T>(string message, string code) => new()
    {
        Success = false,
        Message = message,
        Data = default
    };
}
