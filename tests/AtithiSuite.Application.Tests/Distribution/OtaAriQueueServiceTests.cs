using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaAriQueueServiceTests
{
    [Fact]
    public async Task QueueAsync_CoalescesByIdempotencyKeyAndKeepsHighestPriority()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaAriQueueService(repository);
        var from = new DateOnly(2026, 6, 1);
        var to = new DateOnly(2026, 6, 3);

        var first = await service.QueueAsync(repository.Connection, "Availability", null, null, from, to, "Booking", Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), Guid.Empty, 10);
        var second = await service.QueueAsync(repository.Connection, "Availability", null, null, from, to, "Booking", Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), Guid.Empty, 5);

        Assert.Same(first, second);
        Assert.Single(repository.Queue);
        Assert.Equal(5, repository.Queue[0].Priority);
        Assert.False(string.IsNullOrWhiteSpace(repository.Queue[0].IdempotencyKey));
        Assert.Contains("Availability", repository.Queue[0].PayloadScope);
        Assert.True(repository.Queue[0].DebounceUntilUtc >= repository.Queue[0].ScheduledOnUtc);
    }

    [Fact]
    public async Task QueueFullRefreshAsync_SplitsByCalendarMonthAndPreventsDuplicates()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaAriQueueService(repository);
        var request = new OtaAriFullRefreshRequest
        {
            HotelId = repository.Connection.HotelId,
            FromDate = new DateOnly(2026, 1, 28),
            ToDate = new DateOnly(2026, 2, 2),
            SyncTypes = ["Availability"]
        };

        var first = await service.QueueFullRefreshAsync(repository.Connection.OtaConnectionId, request, Guid.Empty);
        var second = await service.QueueFullRefreshAsync(repository.Connection.OtaConnectionId, request, Guid.Empty);

        Assert.True(first.Success);
        Assert.Equal(2, first.Data!.Items.Count);
        Assert.Equal(2, repository.Queue.Count);
        Assert.Equal(2, second.Data!.Items.Count);
        Assert.Equal(2, repository.Queue.Count);
        Assert.Contains(repository.Queue, item => item.FromDate == new DateOnly(2026, 1, 28) && item.ToDate == new DateOnly(2026, 1, 31));
        Assert.Contains(repository.Queue, item => item.FromDate == new DateOnly(2026, 2, 1) && item.ToDate == new DateOnly(2026, 2, 2));
    }
}
