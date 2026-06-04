using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.BookingPlanner;

public sealed class BookingPlannerWorkflowServiceTests
{
    private static readonly Guid BookingId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid AssignmentId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid Room101 = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid Room205 = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid HotelId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid ActorId = Guid.Parse("55555555-5555-5555-5555-555555555555");

    [Fact]
    public void CheckoutExclusiveDateMath_UsesNightsBetweenCheckInAndCheckout()
    {
        Assert.Equal(3, BookingPlannerService.DaysBetween(new DateOnly(2026, 5, 10), new DateOnly(2026, 5, 13)));
        Assert.Equal("ExtendStay", BookingPlannerService.ClassifyResize(new DateOnly(2026, 5, 10), new DateOnly(2026, 5, 13), new DateOnly(2026, 5, 10), new DateOnly(2026, 5, 15)));
        Assert.Equal("EarlierCheckIn", BookingPlannerService.ClassifyResize(new DateOnly(2026, 5, 10), new DateOnly(2026, 5, 13), new DateOnly(2026, 5, 8), new DateOnly(2026, 5, 13)));
    }

    [Fact]
    public void StatusGates_MatchPlannerMutationRules()
    {
        Assert.True(BookingPlannerService.BookingStatusAllowsDrag("Confirmed"));
        Assert.True(BookingPlannerService.BookingStatusAllowsDrag("PendingPayment"));
        Assert.True(BookingPlannerService.BookingStatusAllowsDrag("CheckedIn"));
        Assert.False(BookingPlannerService.BookingStatusAllowsDrag("CheckedOut"));
        Assert.False(BookingPlannerService.BookingStatusAllowsDrag("Cancelled"));

        Assert.True(BookingPlannerService.BookingStatusAllowsResize("Draft"));
        Assert.True(BookingPlannerService.BookingStatusAllowsResize("Confirmed"));
        Assert.True(BookingPlannerService.BookingStatusAllowsResize("CheckedIn"));
        Assert.False(BookingPlannerService.BookingStatusAllowsResize("NoShow"));
    }

    [Fact]
    public async Task MovePreview_DecodesRowVersionBeforeCallingRepository()
    {
        var repository = new RecordingPlannerRepository();
        var service = new BookingPlannerService(repository);
        var rowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8]);

        await service.PreviewMoveAsync(new BookingPlannerMovePreviewRequest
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
            BookingRowVersion = rowVersion
        }, ActorId);

        Assert.Equal(HotelId, repository.LastMovePreviewCommand?.HotelId);
        Assert.Equal([1, 2, 3, 4, 5, 6, 7, 8], repository.LastMovePreviewCommand?.BookingRowVersion);
    }

    [Fact]
    public async Task MovePreview_RejectsInvalidRowVersion()
    {
        var service = new BookingPlannerService(new RecordingPlannerRepository());

        var ex = await Assert.ThrowsAsync<BookingPlannerValidationException>(() => service.PreviewMoveAsync(new BookingPlannerMovePreviewRequest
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
            BookingRowVersion = "not-base64"
        }, ActorId));

        Assert.Contains("bookingRowVersion", ex.Errors.Keys);
    }

    private sealed class RecordingPlannerRepository : IBookingPlannerRepository
    {
        public BookingPlannerMovePreviewCommand? LastMovePreviewCommand { get; private set; }

        public Task<BookingPlannerResult> GetPlannerAsync(BookingPlannerCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerDaySummaryResult> GetDaySummaryAsync(BookingPlannerDaySummaryCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerMonthSummaryResult> GetMonthSummaryAsync(BookingPlannerMonthSummaryCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<BookingPlannerMovePreviewRecord> PreviewMoveAsync(BookingPlannerMovePreviewCommand command, CancellationToken cancellationToken = default)
        {
            LastMovePreviewCommand = command;
            return Task.FromResult(new BookingPlannerMovePreviewRecord { CanMove = true });
        }

        public Task<BookingPlannerMoveApplyRecord> MoveAsync(BookingPlannerMoveCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerResizePreviewRecord> PreviewResizeAsync(BookingPlannerResizePreviewCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerResizeApplyRecord> ResizeAsync(BookingPlannerResizeCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerQuickViewRecord?> GetQuickViewAsync(Guid bookingId, Guid hotelId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<BookingPlannerModificationHistoryRecord>> GetModificationHistoryAsync(BookingPlannerModificationHistoryCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerSplitPreviewRecord> PreviewSplitAsync(BookingPlannerSplitPreviewCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerSplitApplyRecord> SplitAsync(BookingPlannerSplitCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerMergePreviewRecord> PreviewMergeAsync(BookingPlannerMergePreviewCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPlannerMergeApplyRecord> MergeAsync(BookingPlannerMergeCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
