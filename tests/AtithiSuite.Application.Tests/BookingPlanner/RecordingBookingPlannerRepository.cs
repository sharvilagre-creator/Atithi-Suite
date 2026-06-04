using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Tests.BookingPlanner;

internal sealed class RecordingBookingPlannerRepository : IBookingPlannerRepository
{
    public BookingPlannerMovePreviewCommand? LastMovePreviewCommand { get; private set; }
    public BookingPlannerMoveCommand? LastMoveCommand { get; private set; }
    public BookingPlannerResizePreviewCommand? LastResizePreviewCommand { get; private set; }
    public BookingPlannerResizeCommand? LastResizeCommand { get; private set; }
    public BookingPlannerSplitPreviewCommand? LastSplitPreviewCommand { get; private set; }
    public BookingPlannerSplitCommand? LastSplitCommand { get; private set; }
    public BookingPlannerMergePreviewCommand? LastMergePreviewCommand { get; private set; }
    public BookingPlannerMergeCommand? LastMergeCommand { get; private set; }

    public BookingPlannerMovePreviewRecord MovePreviewRecord { get; set; } = new() { CanMove = true, InventoryImpact = "Available" };
    public BookingPlannerMoveApplyRecord MoveRecord { get; set; } = new();
    public BookingPlannerResizePreviewRecord ResizePreviewRecord { get; set; } = new() { CanResize = true, InventoryAvailable = true };
    public BookingPlannerResizeApplyRecord ResizeRecord { get; set; } = new();
    public BookingPlannerQuickViewRecord? QuickViewRecord { get; set; }
    public IReadOnlyList<BookingPlannerModificationHistoryRecord> ModificationHistoryRecords { get; set; } = Array.Empty<BookingPlannerModificationHistoryRecord>();
    public BookingPlannerSplitPreviewRecord SplitPreviewRecord { get; set; } = new() { CanSplit = true };
    public BookingPlannerSplitApplyRecord SplitRecord { get; set; } = new() { Success = true };
    public BookingPlannerMergePreviewRecord MergePreviewRecord { get; set; } = new() { CanMerge = true };
    public BookingPlannerMergeApplyRecord MergeRecord { get; set; } = new() { Success = true };

    public Task<BookingPlannerResult> GetPlannerAsync(BookingPlannerCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<BookingPlannerDaySummaryResult> GetDaySummaryAsync(BookingPlannerDaySummaryCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<BookingPlannerMonthSummaryResult> GetMonthSummaryAsync(BookingPlannerMonthSummaryCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Task<BookingPlannerMovePreviewRecord> PreviewMoveAsync(BookingPlannerMovePreviewCommand command, CancellationToken cancellationToken = default)
    {
        LastMovePreviewCommand = command;
        return Task.FromResult(MovePreviewRecord);
    }

    public Task<BookingPlannerMoveApplyRecord> MoveAsync(BookingPlannerMoveCommand command, CancellationToken cancellationToken = default)
    {
        LastMoveCommand = command;
        return Task.FromResult(MoveRecord);
    }

    public Task<BookingPlannerResizePreviewRecord> PreviewResizeAsync(BookingPlannerResizePreviewCommand command, CancellationToken cancellationToken = default)
    {
        LastResizePreviewCommand = command;
        return Task.FromResult(ResizePreviewRecord);
    }

    public Task<BookingPlannerResizeApplyRecord> ResizeAsync(BookingPlannerResizeCommand command, CancellationToken cancellationToken = default)
    {
        LastResizeCommand = command;
        return Task.FromResult(ResizeRecord);
    }

    public Task<BookingPlannerQuickViewRecord?> GetQuickViewAsync(Guid bookingId, Guid hotelId, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(QuickViewRecord);

    public Task<IReadOnlyList<BookingPlannerModificationHistoryRecord>> GetModificationHistoryAsync(BookingPlannerModificationHistoryCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult(ModificationHistoryRecords);

    public Task<BookingPlannerSplitPreviewRecord> PreviewSplitAsync(BookingPlannerSplitPreviewCommand command, CancellationToken cancellationToken = default)
    {
        LastSplitPreviewCommand = command;
        return Task.FromResult(SplitPreviewRecord);
    }

    public Task<BookingPlannerSplitApplyRecord> SplitAsync(BookingPlannerSplitCommand command, CancellationToken cancellationToken = default)
    {
        LastSplitCommand = command;
        return Task.FromResult(SplitRecord);
    }

    public Task<BookingPlannerMergePreviewRecord> PreviewMergeAsync(BookingPlannerMergePreviewCommand command, CancellationToken cancellationToken = default)
    {
        LastMergePreviewCommand = command;
        return Task.FromResult(MergePreviewRecord);
    }

    public Task<BookingPlannerMergeApplyRecord> MergeAsync(BookingPlannerMergeCommand command, CancellationToken cancellationToken = default)
    {
        LastMergeCommand = command;
        return Task.FromResult(MergeRecord);
    }
}
