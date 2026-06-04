using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.BookingPlanner;

public sealed class BookingPlannerResizeWorkflowTests
{
    private static readonly Guid BookingId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid AssignmentId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid HotelId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid ActorId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly byte[] RowVersion = [1, 2, 3, 4, 5, 6, 7, 8];

    [Theory]
    [InlineData("2026-05-10", "2026-05-13", "2026-05-10", "2026-05-15", "ExtendStay")]
    [InlineData("2026-05-10", "2026-05-15", "2026-05-10", "2026-05-13", "ShortenStay")]
    [InlineData("2026-05-10", "2026-05-13", "2026-05-08", "2026-05-13", "EarlierCheckIn")]
    [InlineData("2026-05-10", "2026-05-13", "2026-05-12", "2026-05-13", "LaterCheckIn")]
    [InlineData("2026-05-10", "2026-05-13", "2026-05-10", "2026-05-13", "NoChange")]
    public void ResizeTypeClassification_CoversAllPlannerEdges(string oldIn, string oldOut, string newIn, string newOut, string expected)
    {
        Assert.Equal(expected, BookingPlannerService.ClassifyResize(
            DateOnly.Parse(oldIn),
            DateOnly.Parse(oldOut),
            DateOnly.Parse(newIn),
            DateOnly.Parse(newOut)));
    }

    [Fact]
    public async Task ResizePreview_RejectsInvalidDatesBeforeRepositoryCall()
    {
        var service = new BookingPlannerService(new RecordingBookingPlannerRepository());

        var ex = await Assert.ThrowsAsync<BookingPlannerValidationException>(() => service.PreviewResizeAsync(new BookingPlannerResizePreviewRequest
        {
            BookingId = BookingId,
            RoomAssignmentId = AssignmentId,
            OldCheckInDate = new DateOnly(2026, 5, 10),
            OldCheckoutDate = new DateOnly(2026, 5, 13),
            NewCheckInDate = new DateOnly(2026, 5, 13),
            NewCheckoutDate = new DateOnly(2026, 5, 13),
            BookingRowVersion = Convert.ToBase64String(RowVersion)
        }, ActorId));

        Assert.Contains("newDateRange", ex.Errors.Keys);
    }

    [Fact]
    public async Task ResizePreview_PreservesInventoryAndPaymentImpactFromBackendValidation()
    {
        var repository = new RecordingBookingPlannerRepository
        {
            ResizePreviewRecord = new BookingPlannerResizePreviewRecord
            {
                CanResize = false,
                ResizeType = "ExtendStay",
                OldNights = 3,
                NewNights = 5,
                InventoryAvailable = false,
                PaymentImpact = "BalanceIncreased",
                Errors = ["Inventory is not available for the resized dates."]
            }
        };
        var service = new BookingPlannerService(repository);

        var response = await service.PreviewResizeAsync(ValidResizePreview(), ActorId);

        Assert.False(response.CanResize);
        Assert.False(response.InventoryAvailable);
        Assert.Equal("BalanceIncreased", response.PaymentImpact);
        Assert.Equal(HotelId, repository.LastResizePreviewCommand?.HotelId);
        Assert.Equal(RowVersion, repository.LastResizePreviewCommand?.BookingRowVersion);
    }

    [Fact]
    public async Task ResizeApply_RequiresReasonAndMapsUpdatedTotals()
    {
        var repository = new RecordingBookingPlannerRepository
        {
            ResizeRecord = new BookingPlannerResizeApplyRecord
            {
                BookingId = BookingId,
                BookingNumber = "BK-2026-000101",
                NewCheckInDate = new DateOnly(2026, 5, 10),
                NewCheckoutDate = new DateOnly(2026, 5, 15),
                NewNights = 5,
                NewGrandTotal = 20000,
                PaymentStatus = "PartiallyPaid",
                BookingRowVersion = RowVersion
            }
        };
        var service = new BookingPlannerService(repository);

        var response = await service.ResizeAsync(new BookingPlannerResizeRequest
        {
            HotelId = HotelId,
            BookingId = BookingId,
            RoomAssignmentId = AssignmentId,
            NewCheckInDate = new DateOnly(2026, 5, 10),
            NewCheckoutDate = new DateOnly(2026, 5, 15),
            Reason = "  Extend stay  ",
            BookingRowVersion = Convert.ToBase64String(RowVersion),
            PreviewToken = "preview-token"
        }, ActorId);

        Assert.Equal(5, response.Data.NewNights);
        Assert.Equal(20000, response.Data.NewGrandTotal);
        Assert.Equal(HotelId, repository.LastResizeCommand?.HotelId);
        Assert.Equal("Extend stay", repository.LastResizeCommand?.Reason);
    }

    [Theory]
    [InlineData("Draft", true)]
    [InlineData("Hold", true)]
    [InlineData("PendingPayment", true)]
    [InlineData("Confirmed", true)]
    [InlineData("CheckedIn", true)]
    [InlineData("CheckedOut", false)]
    [InlineData("Cancelled", false)]
    [InlineData("NoShow", false)]
    public void ResizeStatusGate_MatchesPlannerRules(string status, bool allowed) =>
        Assert.Equal(allowed, BookingPlannerService.BookingStatusAllowsResize(status));

    private static BookingPlannerResizePreviewRequest ValidResizePreview() => new()
    {
        HotelId = HotelId,
        BookingId = BookingId,
        RoomAssignmentId = AssignmentId,
        OldCheckInDate = new DateOnly(2026, 5, 10),
        OldCheckoutDate = new DateOnly(2026, 5, 13),
        NewCheckInDate = new DateOnly(2026, 5, 10),
        NewCheckoutDate = new DateOnly(2026, 5, 15),
        BookingRowVersion = Convert.ToBase64String(RowVersion)
    };
}
