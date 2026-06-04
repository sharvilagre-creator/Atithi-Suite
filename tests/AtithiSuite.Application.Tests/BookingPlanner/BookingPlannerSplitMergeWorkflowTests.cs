using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.BookingPlanner;

public sealed class BookingPlannerSplitMergeWorkflowTests
{
    private static readonly Guid BookingId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Assignment1 = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid Assignment2 = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid Room205 = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid HotelId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid ActorId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly byte[] RowVersion = [1, 2, 3, 4, 5, 6, 7, 8];

    [Fact]
    public async Task SplitPreview_RequiresAssignmentRoomSplitDateAndRowVersion()
    {
        var service = new BookingPlannerService(new RecordingBookingPlannerRepository());

        var ex = await Assert.ThrowsAsync<BookingPlannerValidationException>(() =>
            service.PreviewSplitAsync(Guid.Empty, new BookingPlannerRoomSplitPreviewRequest(), ActorId));

        Assert.Contains("bookingId", ex.Errors.Keys);
        Assert.Contains("currentRoomAssignmentId", ex.Errors.Keys);
        Assert.Contains("newRoomId", ex.Errors.Keys);
        Assert.Contains("splitDate", ex.Errors.Keys);
        Assert.Contains("bookingRowVersion", ex.Errors.Keys);
    }

    [Fact]
    public async Task SplitPreview_MapsOverlapSameRoomTypeAndAuditWarningsFromBackend()
    {
        var repository = new RecordingBookingPlannerRepository
        {
            SplitPreviewRecord = new BookingPlannerSplitPreviewRecord
            {
                CanSplit = false,
                SplitDate = new DateOnly(2026, 5, 12),
                PriceImpact = "NoChange",
                Segments =
                [
                    new BookingPlannerSegmentRecord { RoomAssignmentId = Assignment1, RoomNumber = "101", FromDate = new DateOnly(2026, 5, 10), ToDate = new DateOnly(2026, 5, 12) },
                    new BookingPlannerSegmentRecord { RoomNumber = "205", FromDate = new DateOnly(2026, 5, 12), ToDate = new DateOnly(2026, 5, 15) }
                ],
                Errors = ["New room is not available for the second segment."]
            }
        };
        var service = new BookingPlannerService(repository);

        var response = await service.PreviewSplitAsync(BookingId, ValidSplitRequest(), ActorId);

        Assert.False(response.CanSplit);
        Assert.Equal(2, response.Segments.Count);
        Assert.Equal(HotelId, repository.LastSplitPreviewCommand?.HotelId);
        Assert.Equal(RowVersion, repository.LastSplitPreviewCommand?.BookingRowVersion);
        Assert.Contains("not available", response.Errors.Single());
    }

    [Fact]
    public async Task SplitApply_RequiresReasonAndReturnsSegments()
    {
        var repository = new RecordingBookingPlannerRepository
        {
            SplitRecord = new BookingPlannerSplitApplyRecord
            {
                Success = true,
                Message = "Room stay split successfully.",
                Segments =
                [
                    new BookingPlannerSegmentRecord { RoomAssignmentId = Assignment1, RoomNumber = "101", FromDate = new DateOnly(2026, 5, 10), ToDate = new DateOnly(2026, 5, 12) },
                    new BookingPlannerSegmentRecord { RoomAssignmentId = Assignment2, RoomNumber = "205", FromDate = new DateOnly(2026, 5, 12), ToDate = new DateOnly(2026, 5, 15) }
                ]
            }
        };
        var service = new BookingPlannerService(repository);

        var invalid = await Assert.ThrowsAsync<BookingPlannerValidationException>(() =>
            service.SplitAsync(BookingId, ValidSplitApply(reason: ""), ActorId));
        Assert.Contains("reason", invalid.Errors.Keys);

        var response = await service.SplitAsync(BookingId, ValidSplitApply(reason: "  Room maintenance required  "), ActorId);

        Assert.True(response.Success);
        Assert.Equal(2, response.Segments.Count);
        Assert.Equal(HotelId, repository.LastSplitCommand?.HotelId);
        Assert.Equal("Room maintenance required", repository.LastSplitCommand?.Reason);
    }

    [Fact]
    public async Task MergePreview_RequiresAdjacentSegmentSelectionShape()
    {
        var service = new BookingPlannerService(new RecordingBookingPlannerRepository());

        var ex = await Assert.ThrowsAsync<BookingPlannerValidationException>(() => service.PreviewMergeAsync(BookingId, new BookingPlannerRoomMergePreviewRequest
        {
            AssignmentIds = [Assignment1],
            TargetRoomId = Room205,
            BookingRowVersion = Convert.ToBase64String(RowVersion)
        }, ActorId));

        Assert.Contains("assignmentIds", ex.Errors.Keys);
    }

    [Fact]
    public async Task MergePreview_MapsAdjacencyAvailabilityAndRoomTypeErrorsFromBackend()
    {
        var repository = new RecordingBookingPlannerRepository
        {
            MergePreviewRecord = new BookingPlannerMergePreviewRecord
            {
                CanMerge = false,
                MergedFromDate = new DateOnly(2026, 5, 10),
                MergedToDate = new DateOnly(2026, 5, 15),
                TargetRoomNumber = "205",
                AvailabilityImpact = "Conflict",
                PriceImpact = "NoChange",
                Errors = ["Selected room segments are not adjacent."]
            }
        };
        var service = new BookingPlannerService(repository);

        var response = await service.PreviewMergeAsync(BookingId, ValidMergeRequest(), ActorId);

        Assert.False(response.CanMerge);
        Assert.Equal("Conflict", response.AvailabilityImpact);
        Assert.Equal(HotelId, repository.LastMergePreviewCommand?.HotelId);
        Assert.Equal(RowVersion, repository.LastMergePreviewCommand?.BookingRowVersion);
        Assert.Contains("not adjacent", response.Errors.Single());
    }

    [Fact]
    public async Task MergeApply_RequiresReasonAndReturnsMergedSegment()
    {
        var repository = new RecordingBookingPlannerRepository
        {
            MergeRecord = new BookingPlannerMergeApplyRecord
            {
                Success = true,
                Message = "Room segments merged successfully.",
                Segment = new BookingPlannerSegmentRecord { RoomAssignmentId = Assignment2, RoomNumber = "205", FromDate = new DateOnly(2026, 5, 10), ToDate = new DateOnly(2026, 5, 15) }
            }
        };
        var service = new BookingPlannerService(repository);

        var response = await service.MergeAsync(BookingId, new BookingPlannerRoomMergeRequest
        {
            HotelId = HotelId,
            AssignmentIds = [Assignment1, Assignment2],
            TargetRoomId = Room205,
            Reason = "  Same room available  ",
            BookingRowVersion = Convert.ToBase64String(RowVersion),
            PreviewToken = "preview-token"
        }, ActorId);

        Assert.True(response.Success);
        Assert.Equal("205", response.Segment.RoomNumber);
        Assert.Equal(HotelId, repository.LastMergeCommand?.HotelId);
        Assert.Equal("Same room available", repository.LastMergeCommand?.Reason);
        Assert.Equal("preview-token", repository.LastMergeCommand?.PreviewToken);
    }

    private static BookingPlannerRoomSplitPreviewRequest ValidSplitRequest() => new()
    {
        HotelId = HotelId,
        CurrentRoomAssignmentId = Assignment1,
        SplitDate = new DateOnly(2026, 5, 12),
        NewRoomId = Room205,
        Reason = "Room maintenance",
        BookingRowVersion = Convert.ToBase64String(RowVersion)
    };

    private static BookingPlannerRoomSplitRequest ValidSplitApply(string reason) => new()
    {
        HotelId = HotelId,
        CurrentRoomAssignmentId = Assignment1,
        SplitDate = new DateOnly(2026, 5, 12),
        NewRoomId = Room205,
        Reason = reason,
        BookingRowVersion = Convert.ToBase64String(RowVersion),
        PreviewToken = "preview-token"
    };

    private static BookingPlannerRoomMergePreviewRequest ValidMergeRequest() => new()
    {
        HotelId = HotelId,
        AssignmentIds = [Assignment1, Assignment2],
        TargetRoomId = Room205,
        Reason = "Same room available",
        BookingRowVersion = Convert.ToBase64String(RowVersion)
    };
}
