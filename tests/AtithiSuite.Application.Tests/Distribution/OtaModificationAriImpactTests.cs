using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaModificationAriImpactTests
{
    [Fact]
    public void BuildAvailabilityCommands_CreatesOldAndNewRangesForInventoryImpact()
    {
        var reviewId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var oldRoomTypeId = Guid.NewGuid();
        var newRoomTypeId = Guid.NewGuid();
        var service = new OtaModificationAriImpactService();

        var commands = service.BuildAvailabilityCommands(
            new OtaModificationReviewRecord
            {
                OtaModificationReviewId = reviewId,
                OtaConnectionId = Guid.NewGuid(),
                BookingId = bookingId
            },
            new OtaModificationImpactSummaryDto
            {
                AriImpact = true,
                OldRoomTypeId = oldRoomTypeId,
                NewRoomTypeId = newRoomTypeId,
                OldFromDate = new DateOnly(2026, 6, 1),
                OldToDate = new DateOnly(2026, 6, 3),
                NewFromDate = new DateOnly(2026, 6, 2),
                NewToDate = new DateOnly(2026, 6, 5)
            },
            Guid.Empty);

        Assert.Equal(2, commands.Count);
        Assert.Contains(commands, item => item.PayloadScope == "old" && item.RoomTypeId == oldRoomTypeId);
        Assert.Contains(commands, item => item.PayloadScope == "new" && item.RoomTypeId == newRoomTypeId);
        Assert.All(commands, item => Assert.Equal("OtaModification", item.RelatedEntityType));
        Assert.All(commands, item => Assert.Equal("BookingModification", item.EntityType));
    }

    [Fact]
    public void BuildAvailabilityCommands_ReturnsEmptyWhenAriImpactIsFalse()
    {
        var commands = new OtaModificationAriImpactService().BuildAvailabilityCommands(
            new OtaModificationReviewRecord { OtaModificationReviewId = Guid.NewGuid(), OtaConnectionId = Guid.NewGuid() },
            new OtaModificationImpactSummaryDto { AriImpact = false },
            Guid.Empty);

        Assert.Empty(commands);
    }
}
