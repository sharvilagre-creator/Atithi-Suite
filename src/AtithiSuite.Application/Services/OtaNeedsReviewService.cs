using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaNeedsReviewService
{
    Task<OtaPagedResult<OtaNeedsReviewItemDto>> ListAsync(OtaListQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaNeedsReviewItemDto>> ResolveAsync(Guid needsReviewItemId, OtaNeedsReviewResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class OtaNeedsReviewService : IOtaNeedsReviewService
{
    private readonly IOtaRepository _repository;
    private readonly IAuditLogService? _auditLogService;
    private readonly IOtaAriSyncService? _ariSyncService;

    public OtaNeedsReviewService(IOtaRepository repository, IAuditLogService? auditLogService = null, IOtaAriSyncService? ariSyncService = null)
    {
        _repository = repository;
        _auditLogService = auditLogService;
        _ariSyncService = ariSyncService;
    }

    public async Task<OtaPagedResult<OtaNeedsReviewItemDto>> ListAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListNeedsReviewAsync(new OtaNeedsReviewQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.ConnectionId,
            ReviewStatus = Normalize(query.Status),
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaNeedsReviewItemDto>
        {
            Items = result.Items.Select(item => Map(item)).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<OtaApiResponse<OtaNeedsReviewItemDto>> ResolveAsync(Guid needsReviewItemId, OtaNeedsReviewResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var resolved = await _repository.ResolveNeedsReviewAsync(new ResolveOtaNeedsReviewCommand
        {
            NeedsReviewItemId = needsReviewItemId,
            ResolutionAction = Normalize(request.ResolutionAction) ?? "MarkResolved",
            ResolutionNote = request.Note,
            BookingId = request.BookingId,
            ActorId = actorId
        }, cancellationToken);

        if (resolved is null)
        {
            return new OtaApiResponse<OtaNeedsReviewItemDto>
            {
                Success = false,
                Message = "NeedsReview item was not found."
            };
        }

        var importStatus = resolved.ReviewStatus.Equals("Ignored", StringComparison.OrdinalIgnoreCase) ? "Ignored" : "Processed";
        await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
        {
            OtaReservationImportId = resolved.OtaReservationImportId,
            ImportStatus = importStatus,
            LinkedBookingId = request.BookingId
        }, cancellationToken);

        var modificationReview = await _repository.GetModificationReviewByImportAsync(resolved.OtaReservationImportId, cancellationToken);
        if (modificationReview is not null)
        {
            var modificationStatus = importStatus.Equals("Ignored", StringComparison.OrdinalIgnoreCase)
                ? "Ignored"
                : Normalize(request.ResolutionAction) is "Retry" or "MapAndRetry"
                    ? "Received"
                    : modificationReview.ReviewStatus;

            if (!modificationStatus.Equals(modificationReview.ReviewStatus, StringComparison.OrdinalIgnoreCase))
            {
                await _repository.MarkModificationReviewAsync(new MarkOtaModificationReviewCommand
                {
                    OtaModificationReviewId = modificationReview.OtaModificationReviewId,
                    ReviewStatus = modificationStatus,
                    ReviewedBy = actorId,
                    ReviewRemarks = request.Note
                }, cancellationToken);

                await _repository.AddModificationStatusHistoryAsync(new AddOtaModificationStatusHistoryCommand
                {
                    OtaModificationReviewId = modificationReview.OtaModificationReviewId,
                    OldStatus = modificationReview.ReviewStatus,
                    NewStatus = modificationStatus,
                    Reason = "NeedsReview resolution",
                    Remarks = request.Note,
                    ChangedBy = actorId
                }, cancellationToken);
            }
        }

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaNeedsReview", resolved.ResolutionAction ?? "Resolve", actorId, resolved.HotelId, needsReviewItemId, newValue: request, cancellationToken: cancellationToken);

        var ariQueueMessage = importStatus.Equals("Ignored", StringComparison.OrdinalIgnoreCase)
            ? "ARI queue skipped because the NeedsReview item was ignored."
            : "ARI queue service was not available.";
        if (!importStatus.Equals("Ignored", StringComparison.OrdinalIgnoreCase) && _ariSyncService is not null)
        {
            var queued = await _ariSyncService.QueuePostCommitAriSyncAsync(resolved.HotelId, "OtaNeedsReviewResolution", resolved.OtaReservationImportId, actorId, cancellationToken);
            ariQueueMessage = queued > 0 ? "ARI availability queued after NeedsReview resolution." : "No eligible ARI connection was available for this NeedsReview resolution.";
        }

        return new OtaApiResponse<OtaNeedsReviewItemDto>
        {
            Success = true,
            Message = "NeedsReview item resolved.",
            Data = Map(resolved, ariQueueMessage)
        };
    }

    private static OtaNeedsReviewItemDto Map(OtaNeedsReviewRecord record, string? ariQueueMessage = null) => new()
    {
        NeedsReviewItemId = record.NeedsReviewItemId,
        HotelId = record.HotelId,
        OtaConnectionId = record.OtaConnectionId,
        OtaReservationImportId = record.OtaReservationImportId,
        ReviewReason = record.ReviewReason,
        SuggestedAction = record.SuggestedAction,
        ReviewStatus = record.ReviewStatus,
        AssignedToUserId = record.AssignedToUserId,
        ResolutionAction = record.ResolutionAction,
        ResolutionNote = record.ResolutionNote,
        ResolvedBy = record.ResolvedBy,
        ResolvedOnUtc = record.ResolvedOnUtc,
        AriQueueMessage = ariQueueMessage,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;
}
