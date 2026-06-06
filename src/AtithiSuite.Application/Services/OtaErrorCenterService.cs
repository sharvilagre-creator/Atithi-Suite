using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaErrorCenterService
{
    Task<OtaDashboardSummaryDto> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default);
    Task<OtaPagedResult<OtaErrorLogDto>> ListErrorsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaErrorLogDto?> GetErrorAsync(Guid errorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaErrorLogDto>> ResolveErrorAsync(Guid errorId, OtaErrorResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaPagedResult<OtaModificationReportRowDto>> ListModificationReportAsync(OtaModificationReportQueryDto query, CancellationToken cancellationToken = default);
}

public sealed class OtaErrorCenterService : IOtaErrorCenterService
{
    private readonly IOtaRepository _repository;
    private readonly IAuditLogService? _auditLogService;
    private readonly IOtaAriSyncService? _ariSyncService;
    private readonly IOtaReservationImportService? _reservationImportService;
    private readonly IExpediaIntegrationService? _expediaIntegrationService;
    private readonly IOtaProviderPolicyService _providerPolicy;

    public OtaErrorCenterService(
        IOtaRepository repository,
        IAuditLogService? auditLogService = null,
        IOtaAriSyncService? ariSyncService = null,
        IOtaReservationImportService? reservationImportService = null,
        IExpediaIntegrationService? expediaIntegrationService = null,
        IOtaProviderPolicyService? providerPolicy = null)
    {
        _repository = repository;
        _auditLogService = auditLogService;
        _ariSyncService = ariSyncService;
        _reservationImportService = reservationImportService;
        _expediaIntegrationService = expediaIntegrationService;
        _providerPolicy = providerPolicy ?? new OtaProviderPolicyService(repository);
    }

    public async Task<OtaDashboardSummaryDto> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default)
    {
        var record = await _repository.GetDashboardSummaryAsync(hotelId, cancellationToken);
        return new OtaDashboardSummaryDto
        {
            ActiveConnections = record.ActiveConnections,
            PendingSyncCount = record.PendingSyncCount,
            FailedSyncCount = record.FailedSyncCount,
            NeedsReviewCount = record.NeedsReviewCount,
            DuplicateEventCount = record.DuplicateEventCount,
            OpenErrorCount = record.OpenErrorCount,
            ModificationNeedsReviewCount = record.ModificationNeedsReviewCount,
            ModificationFailedCount = record.ModificationFailedCount,
            ModificationAutoAppliedCount = record.ModificationAutoAppliedCount,
            LatestSyncOnUtc = record.LatestSyncOnUtc,
            LatestImportOnUtc = record.LatestImportOnUtc,
            LatestModificationOnUtc = record.LatestModificationOnUtc
        };
    }

    public async Task<OtaPagedResult<OtaErrorLogDto>> ListErrorsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListErrorsAsync(new OtaErrorQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.ConnectionId,
            ChannelCode = Normalize(query.ChannelCode),
            Search = Normalize(query.Search),
            Severity = Normalize(query.Status),
            DateFrom = query.DateFrom,
            DateTo = query.DateTo,
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaErrorLogDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<OtaErrorLogDto?> GetErrorAsync(Guid errorId, CancellationToken cancellationToken = default)
    {
        var record = await _repository.GetErrorAsync(errorId, cancellationToken);
        return record is null ? null : Map(record);
    }

    public async Task<OtaApiResponse<OtaErrorLogDto>> ResolveErrorAsync(Guid errorId, OtaErrorResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetErrorAsync(errorId, cancellationToken);
        if (existing is null)
        {
            return new OtaApiResponse<OtaErrorLogDto>
            {
                Success = false,
                Message = "OTA error was not found."
            };
        }

        var action = Normalize(request.ResolutionAction) ?? "MarkResolved";
        RetryOutcome? retryOutcome = null;
        if (action.StartsWith("Open", StringComparison.OrdinalIgnoreCase))
        {
            return new OtaApiResponse<OtaErrorLogDto>
            {
                Success = false,
                Message = "Open actions must navigate to the related OTA workflow before the error is resolved.",
                Data = Map(existing)
            };
        }

        if (action.StartsWith("Retry", StringComparison.OrdinalIgnoreCase))
        {
            retryOutcome = await ExecuteRetryAsync(existing, action, actorId, cancellationToken);
            if (!retryOutcome.Success)
            {
                return new OtaApiResponse<OtaErrorLogDto>
                {
                    Success = false,
                    Message = retryOutcome.Message,
                    Data = Map(existing)
                };
            }
        }

        var resolved = await _repository.ResolveErrorAsync(new ResolveOtaErrorCommand
        {
            OtaErrorLogId = errorId,
            ActorId = actorId,
            ResolutionNote = ResolutionNote(existing, request)
        }, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaErrorLog", "Resolve", actorId, existing.HotelId, errorId, oldValue: existing, newValue: request, cancellationToken: cancellationToken);

        return new OtaApiResponse<OtaErrorLogDto>
        {
            Success = true,
            Message = ResolveMessage(existing, request, retryOutcome),
            Data = resolved is null ? null : Map(resolved)
        };
    }

    public async Task<OtaPagedResult<OtaModificationReportRowDto>> ListModificationReportAsync(OtaModificationReportQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListModificationReportRowsAsync(new OtaModificationReportQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.ConnectionId,
            ReviewStatus = Normalize(query.ReviewStatus) ?? Normalize(query.Status),
            RiskLevel = Normalize(query.RiskLevel),
            AppliedBy = query.AppliedBy,
            Search = Normalize(query.Search),
            DateFrom = query.DateFrom,
            DateTo = query.DateTo,
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaModificationReportRowDto>
        {
            Items = result.Items.Select(MapReportRow).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    private OtaErrorLogDto Map(OtaErrorLogRecord record)
    {
        var policy = _providerPolicy.BuildErrorPolicy(record);
        return new OtaErrorLogDto
        {
            OtaErrorLogId = record.OtaErrorLogId,
            HotelId = record.HotelId,
            OtaConnectionId = record.OtaConnectionId,
            OtaChannelId = record.OtaChannelId,
            ChannelCode = record.ChannelCode,
            ErrorSource = record.ErrorSource,
            Severity = record.Severity,
            ErrorCode = record.ErrorCode,
            ErrorMessage = record.ErrorMessage,
            ErrorCategory = policy.ErrorCategory,
            RelatedEntityType = record.RelatedEntityType,
            RelatedEntityId = record.RelatedEntityId,
            RelatedLink = BuildRelatedLink(record),
            RelatedActionLabel = policy.RelatedActionLabel,
            SuggestedRetryAction = policy.SuggestedRetryAction,
            IsResolved = record.IsResolved,
            ResolvedBy = record.ResolvedBy,
            ResolvedOnUtc = record.ResolvedOnUtc,
            ResolutionNote = record.ResolutionNote,
            CreatedOnUtc = record.CreatedOnUtc
        };
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? BuildRelatedLink(OtaErrorLogRecord record)
    {
        if (!record.RelatedEntityId.HasValue)
        {
            return null;
        }

        return record.RelatedEntityType switch
        {
            "OtaSyncQueue" => $"/admin/distribution/ota-ari-monitor?queueId={record.RelatedEntityId}",
            "OtaAriValidationError" => $"/admin/distribution/ota-ari-monitor?validationErrorId={record.RelatedEntityId}",
            "OtaAriMatrix" => $"/admin/distribution/ota-ari-matrix?connectionId={record.OtaConnectionId}",
            "OtaReservationImport" => $"/admin/distribution/ota-imports?importId={record.RelatedEntityId}",
            "OtaNeedsReview" => $"/admin/distribution/ota-imports?needsReviewId={record.RelatedEntityId}",
            "OtaModification" => $"/admin/distribution/ota-modifications/{record.RelatedEntityId}",
            _ => null
        };
    }

    private string ResolutionNote(OtaErrorLogRecord record, OtaErrorResolutionRequest request)
    {
        var action = Normalize(request.ResolutionAction) ?? "MarkResolved";
        var note = Normalize(request.Note);
        return _providerPolicy.BuildResolutionNote(record, action, note);
    }

    private async Task<RetryOutcome> ExecuteRetryAsync(OtaErrorLogRecord record, string action, Guid actorId, CancellationToken cancellationToken)
    {
        if (action.Equals("RetryAriSync", StringComparison.OrdinalIgnoreCase))
        {
            if (_ariSyncService is null)
            {
                return new RetryOutcome(false, "ARI retry service is not available.");
            }

            if (!IsRelated(record, "OtaSyncQueue"))
            {
                return new RetryOutcome(false, "ARI retry requires a related sync queue item.");
            }

            var result = await _ariSyncService.RetryQueueItemAsync(record.RelatedEntityId!.Value, actorId, cancellationToken);
            return new RetryOutcome(result.Success, result.Message);
        }

        if (action.Equals("RetryReservationImport", StringComparison.OrdinalIgnoreCase))
        {
            if (_reservationImportService is null)
            {
                return new RetryOutcome(false, "Reservation import retry service is not available.");
            }

            if (!IsRelated(record, "OtaReservationImport"))
            {
                return new RetryOutcome(false, "Reservation import retry requires a related import record.");
            }

            var result = await _reservationImportService.RetryImportAsync(record.RelatedEntityId!.Value, actorId, cancellationToken);
            return new RetryOutcome(result.Success, result.Message);
        }

        if (action.Equals("RetryConfirmation", StringComparison.OrdinalIgnoreCase))
        {
            if (_expediaIntegrationService is null)
            {
                return new RetryOutcome(false, "Expedia confirmation retry service is not available.");
            }

            if (!IsRelated(record, "OtaReservationImport"))
            {
                return new RetryOutcome(false, "Expedia confirmation retry requires a related import record.");
            }

            var result = await _expediaIntegrationService.ConfirmReservationAsync(
                record.RelatedEntityId!.Value,
                new ExpediaReservationConfirmationRequest
                {
                    ConfirmationStatus = "Confirmed",
                    Reason = "Retry requested from OTA Error Center."
                },
                actorId,
                cancellationToken);
            return new RetryOutcome(result.Success, result.Message);
        }

        return new RetryOutcome(true, $"{action} completed.");
    }

    private string ResolveMessage(OtaErrorLogRecord record, OtaErrorResolutionRequest request, RetryOutcome? retryOutcome)
    {
        var action = Normalize(request.ResolutionAction) ?? "MarkResolved";
        return _providerPolicy.BuildResolveMessage(record, action, retryOutcome?.Message);
    }

    private static bool IsRelated(OtaErrorLogRecord record, string entityType) =>
        record.RelatedEntityId.HasValue &&
        record.RelatedEntityType?.Equals(entityType, StringComparison.OrdinalIgnoreCase) == true;

    private static OtaModificationReportRowDto MapReportRow(OtaModificationReportRowRecord record) => new()
    {
        OtaModificationReviewId = record.OtaModificationReviewId,
        OtaReservationImportId = record.OtaReservationImportId,
        HotelId = record.HotelId,
        OtaConnectionId = record.OtaConnectionId,
        OtaChannelId = record.OtaChannelId,
        OtaChannelName = record.OtaChannelName,
        BookingId = record.BookingId,
        BookingNumber = record.BookingNumber,
        ExternalReservationId = record.ExternalReservationId,
        ExternalReservationCode = record.ExternalReservationCode,
        ModificationType = record.ModificationType,
        RiskLevel = record.RiskLevel,
        ReviewStatus = record.ReviewStatus,
        ValidationStatus = record.ValidationStatus,
        ChannelCode = record.OtaChannelName?.Contains("Expedia", StringComparison.OrdinalIgnoreCase) == true
            ? "EXPEDIA"
            : record.OtaChannelName?.Contains("MakeMyTrip", StringComparison.OrdinalIgnoreCase) == true || record.OtaChannelName?.Contains("Goibibo", StringComparison.OrdinalIgnoreCase) == true
                ? "GO_MMT"
                : null,
        GuestName = record.GuestName,
        CheckInDate = record.CheckInDate,
        CheckoutDate = record.CheckoutDate,
        FinancialImpactAmount = record.FinancialImpactAmount,
        ImpactSummary = record.ImpactSummary,
        ModificationOutcome = record.ReviewStatus,
        NeedsReviewReason = record.ReviewStatus.Equals("NeedsReview", StringComparison.OrdinalIgnoreCase)
            ? record.ImpactSummary
            : null,
        AppliedBy = record.AppliedBy,
        AppliedOnUtc = record.AppliedOnUtc,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;

    private sealed record RetryOutcome(bool Success, string Message);
}
