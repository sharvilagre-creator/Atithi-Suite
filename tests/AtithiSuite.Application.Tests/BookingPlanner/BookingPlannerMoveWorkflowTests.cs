using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.BookingPlanner;

public sealed class BookingPlannerMoveWorkflowTests
{
    private static readonly Guid BookingId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid AssignmentId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid Room101 = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid Room205 = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid HotelId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid ActorId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly byte[] RowVersion = [1, 2, 3, 4, 5, 6, 7, 8];

    [Fact]
    public async Task PreviewMove_ForwardsCheckoutExclusiveDatesAndBackendValidationImpact()
    {
        var repository = new RecordingBookingPlannerRepository
        {
            MovePreviewRecord = new BookingPlannerMovePreviewRecord
            {
                CanMove = false,
                MovementType = "RoomAndDateChange",
                InventoryImpact = "Conflict",
                PaymentImpact = "BalanceIncreased",
                Warnings = ["Price will increase after date movement."],
                Errors = ["Room is already assigned for the selected dates."]
            }
        };
        var service = new BookingPlannerService(repository);

        var response = await service.PreviewMoveAsync(ValidMovePreview(), ActorId);

        Assert.False(response.CanMove);
        Assert.Equal("Conflict", response.InventoryImpact);
        Assert.Contains("Room is already assigned", response.Errors.Single());
        Assert.Equal(new DateOnly(2026, 5, 12), repository.LastMovePreviewCommand?.NewCheckInDate);
        Assert.Equal(new DateOnly(2026, 5, 15), repository.LastMovePreviewCommand?.NewCheckoutDate);
        Assert.Equal(HotelId, repository.LastMovePreviewCommand?.HotelId);
        Assert.Equal(RowVersion, repository.LastMovePreviewCommand?.BookingRowVersion);
    }

    [Fact]
    public async Task MoveApply_RequiresReasonAndSendsTrimmedReasonWithRowVersion()
    {
        var repository = new RecordingBookingPlannerRepository
        {
            MoveRecord = new BookingPlannerMoveApplyRecord
            {
                BookingId = BookingId,
                BookingNumber = "BK-2026-000101",
                NewRoomNumber = "205",
                NewCheckInDate = new DateOnly(2026, 5, 12),
                NewCheckoutDate = new DateOnly(2026, 5, 15),
                NewGrandTotal = 12000,
                PaymentStatus = "PartiallyPaid",
                BookingRowVersion = RowVersion
            }
        };
        var service = new BookingPlannerService(repository);

        var invalid = await Assert.ThrowsAsync<BookingPlannerValidationException>(() => service.MoveAsync(new BookingPlannerMoveRequest
        {
            BookingId = BookingId,
            RoomAssignmentId = AssignmentId,
            ToRoomId = Room205,
            NewCheckInDate = new DateOnly(2026, 5, 12),
            NewCheckoutDate = new DateOnly(2026, 5, 15),
            BookingRowVersion = Convert.ToBase64String(RowVersion)
        }, ActorId));
        Assert.Contains("reason", invalid.Errors.Keys);

        var response = await service.MoveAsync(new BookingPlannerMoveRequest
        {
            HotelId = HotelId,
            BookingId = BookingId,
            RoomAssignmentId = AssignmentId,
            ToRoomId = Room205,
            NewCheckInDate = new DateOnly(2026, 5, 12),
            NewCheckoutDate = new DateOnly(2026, 5, 15),
            Reason = "  Guest requested higher floor  ",
            BookingRowVersion = Convert.ToBase64String(RowVersion),
            PreviewToken = "preview-token"
        }, ActorId);

        Assert.True(response.Success);
        Assert.Equal(HotelId, repository.LastMoveCommand?.HotelId);
        Assert.Equal("Guest requested higher floor", repository.LastMoveCommand?.Reason);
        Assert.Equal("preview-token", repository.LastMoveCommand?.PreviewToken);
        Assert.Equal(Convert.ToBase64String(RowVersion), response.Data.BookingRowVersion);
    }

    [Theory]
    [InlineData("Confirmed", true)]
    [InlineData("Hold", true)]
    [InlineData("PendingPayment", true)]
    [InlineData("CheckedIn", true)]
    [InlineData("Cancelled", false)]
    [InlineData("NoShow", false)]
    [InlineData("CheckedOut", false)]
    [InlineData("Expired", false)]
    [InlineData("Failed", false)]
    public void DragStatusGate_MatchesPlannerRules(string status, bool allowed) =>
        Assert.Equal(allowed, BookingPlannerService.BookingStatusAllowsDrag(status));

    private static BookingPlannerMovePreviewRequest ValidMovePreview() => new()
    {
        HotelId = HotelId,
        BookingId = BookingId,
        RoomAssignmentId = AssignmentId,
        FromRoomId = Room101,
        ToRoomId = Room205,
        OldCheckInDate = new DateOnly(2026, 5, 10),
        OldCheckoutDate = new DateOnly(2026, 5, 13),
        NewCheckInDate = new DateOnly(2026, 5, 12),
        NewCheckoutDate = new DateOnly(2026, 5, 15),
        BookingRowVersion = Convert.ToBase64String(RowVersion)
    };
}
