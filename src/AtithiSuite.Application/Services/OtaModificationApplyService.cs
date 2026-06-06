using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaModificationApplyService
{
    Task<OtaApiResponse<OtaModificationApplyResultDto>> ApplyAsync(Guid reviewId, OtaModificationApplyRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class OtaModificationApplyService : IOtaModificationApplyService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IOtaRepository _repository;
    private readonly IOtaModificationAriImpactService _ariImpactService;
    private readonly IAuditLogService? _auditLogService;

    public OtaModificationApplyService(
        IOtaRepository repository,
        IOtaModificationAriImpactService ariImpactService,
        IAuditLogService? auditLogService = null)
    {
        _repository = repository;
        _ariImpactService = ariImpactService;
        _auditLogService = auditLogService;
    }

    public async Task<OtaApiResponse<OtaModificationApplyResultDto>> ApplyAsync(Guid reviewId, OtaModificationApplyRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var review = await _repository.GetModificationReviewAsync(reviewId, cancellationToken);
        if (review is null)
        {
            return Failure("OTA modification review was not found.", "OTA_MODIFICATION_NOT_FOUND");
        }

        if (review.ReviewStatus is "Applied" or "Rejected" or "Duplicate" or "Ignored")
        {
            return Failure("OTA modification cannot be applied in its current status.", "OTA_MODIFICATION_STATUS_INVALID");
        }

        if (!review.CanAutoApply && review.ReviewStatus is not ("Approved" or "Validated"))
        {
            return Failure("OTA modification must be approved or validated before apply.", "OTA_MODIFICATION_APPROVAL_REQUIRED");
        }

        if (IsRowVersionConflict(request.RowVersion, review.RowVersion))
        {
            return Failure("OTA modification review was changed by another user.", "OTA_MODIFICATION_ROWVERSION_CONFLICT");
        }

        if (review.ValidationStatus?.Equals("Invalid", StringComparison.OrdinalIgnoreCase) == true)
        {
            return Failure("OTA modification has blocking validation errors.", "OTA_MODIFICATION_VALIDATION_FAILED");
        }

        var impact = Deserialize<OtaModificationImpactSummaryDto>(review.ImpactSummaryJson);
        var modifiedSnapshot = Deserialize<OtaModificationBookingSnapshotDto>(review.OtaModifiedSnapshotJson);
        var changes = (await _repository.ListModificationChangesAsync(reviewId, cancellationToken)).ToList();

        if (review.BookingId.HasValue && modifiedSnapshot is not null)
        {
            try
            {
                var roomTypeId = modifiedSnapshot.RoomTypeId ?? await ResolveRoomTypeIdAsync(review.OtaConnectionId, modifiedSnapshot.ExternalRoomTypeCode, cancellationToken);
                var ratePlanId = modifiedSnapshot.RatePlanId ?? await ResolveRatePlanIdAsync(review.OtaConnectionId, modifiedSnapshot.ExternalRatePlanCode, cancellationToken);
                await _repository.ApplyModificationToBookingAsync(new ApplyOtaModificationToBookingCommand
                {
                    OtaModificationReviewId = reviewId,
                    BookingId = review.BookingId.Value,
                    HotelId = review.HotelId,
                    CheckInDate = modifiedSnapshot.CheckInDate,
                    CheckoutDate = modifiedSnapshot.CheckoutDate,
                    RoomTypeId = roomTypeId,
                    RatePlanId = ratePlanId,
                    Adults = modifiedSnapshot.Adults,
                    Children = modifiedSnapshot.Children,
                    TotalAmount = modifiedSnapshot.TotalAmount,
                    TaxAmount = modifiedSnapshot.TaxAmount,
                    CurrencyCode = modifiedSnapshot.CurrencyCode,
                    PaymentCollectType = modifiedSnapshot.PaymentCollectType,
                    SpecialRequest = modifiedSnapshot.SpecialRequest,
                    OldValueJson = review.CurrentBookingSnapshotJson,
                    NewValueJson = review.OtaModifiedSnapshotJson,
                    Remarks = request.Remarks,
                    ActorId = actorId
                }, cancellationToken);

                foreach (var change in changes)
                {
                    change.ApplyStatus = "Applied";
                    change.ApplyMessage = "Applied to PMS booking.";
                }

                await _repository.ReplaceModificationChangesAsync(reviewId, changes, cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                await _repository.MarkModificationReviewAsync(new MarkOtaModificationReviewCommand
                {
                    OtaModificationReviewId = reviewId,
                    ReviewStatus = "Failed",
                    ApplyErrorMessage = ex.Message
                }, cancellationToken);

                await _repository.RecordErrorAsync(new RecordOtaErrorCommand
                {
                    HotelId = review.HotelId,
                    OtaConnectionId = review.OtaConnectionId,
                    OtaChannelId = review.OtaChannelId,
                    ErrorSource = "Modification",
                    Severity = "Error",
                    ErrorCode = "OTA_MODIFICATION_APPLY_FAILED",
                    ErrorMessage = ex.Message,
                    RelatedEntityType = "OtaModification",
                    RelatedEntityId = reviewId
                }, cancellationToken);

                return Failure(ex.Message, "OTA_MODIFICATION_APPLY_FAILED");
            }
        }

        var queuedIds = new List<Guid>();
        foreach (var command in _ariImpactService.BuildAvailabilityCommands(review, impact, actorId))
        {
            var queued = await _repository.QueueAriSyncAsync(command, cancellationToken);
            queuedIds.Add(queued.OtaSyncQueueId);
        }

        var updated = await _repository.MarkModificationReviewAsync(new MarkOtaModificationReviewCommand
        {
            OtaModificationReviewId = reviewId,
            ReviewStatus = review.CanAutoApply ? "AutoApplied" : "Applied",
            ValidationStatus = review.ValidationStatus ?? "Valid",
            AppliedBy = actorId,
            ReviewRemarks = request.Remarks
        }, cancellationToken) ?? review;

        await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
        {
            OtaReservationImportId = review.OtaReservationImportId,
            ImportStatus = "Processed",
            LinkedBookingId = review.BookingId
        }, cancellationToken);

        await _repository.UpdateBookingReferenceExternalVersionAsync(new UpdateOtaBookingReferenceVersionCommand
        {
            OtaConnectionId = review.OtaConnectionId,
            ExternalReservationId = review.ExternalReservationId,
            LastExternalModifiedOnUtc = review.ExternalModifiedOnUtc,
            LastExternalMessageId = review.ExternalMessageId
        }, cancellationToken);

        await _repository.AddModificationStatusHistoryAsync(new AddOtaModificationStatusHistoryCommand
        {
            OtaModificationReviewId = reviewId,
            OldStatus = review.ReviewStatus,
            NewStatus = updated.ReviewStatus,
            Reason = "Applied",
            Remarks = request.Remarks,
            ChangedBy = actorId
        }, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaModificationReview", "Apply", actorId, review.HotelId, reviewId, newValue: new
        {
            updated.ReviewStatus,
            AriQueueIds = queuedIds,
            review.ExternalReservationId
        }, cancellationToken: cancellationToken);

        return new OtaApiResponse<OtaModificationApplyResultDto>
        {
            Success = true,
            Message = queuedIds.Count > 0 ? "OTA modification applied and ARI availability queued." : "OTA modification applied.",
            Data = new OtaModificationApplyResultDto
            {
                ReviewId = reviewId,
                BookingId = review.BookingId,
                ReviewStatus = updated.ReviewStatus,
                AppliedOnUtc = updated.AppliedOnUtc ?? DateTime.UtcNow,
                AriQueued = queuedIds.Count > 0,
                AriQueueIds = queuedIds,
                Message = queuedIds.Count > 0 ? "Old/new availability impact was queued for ARI sync." : "No ARI impact was detected."
            }
        };
    }

    private static T? Deserialize<T>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return default;
        try { return JsonSerializer.Deserialize<T>(json, JsonOptions); }
        catch (JsonException) { return default; }
    }

    private async Task<Guid?> ResolveRoomTypeIdAsync(Guid connectionId, string? externalRoomTypeCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(externalRoomTypeCode)) return null;
        var mappings = await _repository.ListRoomTypeMappingsAsync(connectionId, cancellationToken);
        return mappings.FirstOrDefault(mapping => mapping.IsActive && mapping.ExternalRoomTypeCode.Equals(externalRoomTypeCode, StringComparison.OrdinalIgnoreCase))?.RoomTypeId;
    }

    private async Task<Guid?> ResolveRatePlanIdAsync(Guid connectionId, string? externalRatePlanCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(externalRatePlanCode)) return null;
        var mappings = await _repository.ListRatePlanMappingsAsync(connectionId, cancellationToken);
        return mappings.FirstOrDefault(mapping => mapping.IsActive && mapping.ExternalRatePlanCode.Equals(externalRatePlanCode, StringComparison.OrdinalIgnoreCase))?.RatePlanId;
    }

    private static bool IsRowVersionConflict(string? requestedRowVersion, byte[]? currentRowVersion)
    {
        if (string.IsNullOrWhiteSpace(requestedRowVersion))
        {
            return false;
        }

        try
        {
            var requested = Convert.FromBase64String(requestedRowVersion.Trim());
            return currentRowVersion is null || !requested.SequenceEqual(currentRowVersion);
        }
        catch (FormatException)
        {
            return true;
        }
    }

    private static OtaApiResponse<OtaModificationApplyResultDto> Failure(string message, string code) => new()
    {
        Success = false,
        Message = message,
        Data = new OtaModificationApplyResultDto { ReviewStatus = code, Message = message }
    };
}
