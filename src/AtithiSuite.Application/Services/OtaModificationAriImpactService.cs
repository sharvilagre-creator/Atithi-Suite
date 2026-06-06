using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaModificationAriImpactService
{
    IReadOnlyList<QueueOtaAriSyncCommand> BuildAvailabilityCommands(
        OtaModificationReviewRecord review,
        OtaModificationImpactSummaryDto? impact,
        Guid actorId);
}

public sealed class OtaModificationAriImpactService : IOtaModificationAriImpactService
{
    public IReadOnlyList<QueueOtaAriSyncCommand> BuildAvailabilityCommands(
        OtaModificationReviewRecord review,
        OtaModificationImpactSummaryDto? impact,
        Guid actorId)
    {
        if (impact is null || !impact.AriImpact)
        {
            return Array.Empty<QueueOtaAriSyncCommand>();
        }

        var commands = new List<QueueOtaAriSyncCommand>();
        Add(commands, review, impact.OldRoomTypeId, impact.OldFromDate, impact.OldToDate, actorId, "old");
        Add(commands, review, impact.NewRoomTypeId ?? impact.OldRoomTypeId, impact.NewFromDate, impact.NewToDate, actorId, "new");
        return commands;
    }

    private static void Add(
        ICollection<QueueOtaAriSyncCommand> commands,
        OtaModificationReviewRecord review,
        Guid? roomTypeId,
        DateOnly? fromDate,
        DateOnly? toDate,
        Guid actorId,
        string scope)
    {
        if (!fromDate.HasValue || !toDate.HasValue)
        {
            return;
        }

        commands.Add(new QueueOtaAriSyncCommand
        {
            OtaConnectionId = review.OtaConnectionId,
            SyncType = "Availability",
            RoomTypeId = roomTypeId,
            FromDate = fromDate,
            ToDate = toDate,
            PayloadHash = $"ota-modification:{review.OtaModificationReviewId:N}:{scope}:{fromDate:yyyyMMdd}:{toDate:yyyyMMdd}",
            Priority = 10,
            RelatedEntityType = "OtaModification",
            RelatedEntityId = review.OtaModificationReviewId,
            EntityType = "BookingModification",
            EntityId = review.BookingId ?? review.OtaModificationReviewId,
            IdempotencyKey = $"ota-modification:{review.OtaModificationReviewId:N}:{scope}",
            PayloadScope = scope,
            ActorId = actorId
        });
    }
}
