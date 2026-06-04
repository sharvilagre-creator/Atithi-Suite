using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.BackgroundJobs;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.API.Tests.Housekeeping;

public sealed class RoomBlockExpiryJobTests
{
    [Fact]
    public async Task ExecuteAsync_ExpiresDueBlocksUsingBusinessDateAndRecordsHeartbeat()
    {
        var roomBlocks = new RecordingRoomBlockRepository { ExpireResult = 2 };
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var job = new RoomBlockExpiryJob(
            backgroundJobs,
            roomBlocks,
            Options.Create(new RoomBlockExpiryJobOptions { TimeZoneId = "UTC" }),
            NullLogger<RoomBlockExpiryJob>.Instance);

        var before = DateOnly.FromDateTime(DateTime.UtcNow);
        await job.ExecuteAsync();
        var after = DateOnly.FromDateTime(DateTime.UtcNow);

        Assert.Equal(RoomBlockExpiryJob.Name, job.JobName);
        Assert.True(roomBlocks.LastBusinessDate == before || roomBlocks.LastBusinessDate == after);
        Assert.Equal(Guid.Empty, roomBlocks.LastActorUserId);
        Assert.Equal(RoomBlockExpiryJob.Name, backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Expired 2 due room blocks", backgroundJobs.LastMessage);
    }

    [Fact]
    public void GetBusinessDate_UsesConfiguredHotelTimeZone()
    {
        var utcNow = new DateTime(2026, 5, 25, 19, 0, 0, DateTimeKind.Utc);

        var businessDate = RoomBlockExpiryJob.GetBusinessDate("India Standard Time", utcNow);

        Assert.Equal(new DateOnly(2026, 5, 26), businessDate);
    }

    private sealed class RecordingRoomBlockRepository : IRoomBlockRepository
    {
        public int ExpireResult { get; init; }
        public DateOnly? LastBusinessDate { get; private set; }
        public Guid? LastActorUserId { get; private set; }

        public Task<int> ExpireDueBlocksAsync(DateOnly businessDate, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            LastBusinessDate = businessDate;
            LastActorUserId = actorUserId;
            return Task.FromResult(ExpireResult);
        }

        public Task<RoomBlockListResult> GetBlocksAsync(RoomBlockListCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomBlockAccessRecord?> GetBlockAccessAsync(Guid blockId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomMaintenanceBlockResult?> CreateBlockAsync(CreateRoomBlockCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomMaintenanceBlockResult?> ReleaseBlockAsync(RoomBlockActionCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomMaintenanceBlockResult?> CancelBlockAsync(RoomBlockActionCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class RecordingBackgroundJobRepository : IBackgroundJobRepository
    {
        public string? LastJobName { get; private set; }
        public string? LastStatus { get; private set; }
        public string? LastMessage { get; private set; }

        public Task UpdateHeartbeatAsync(string jobName, string status, string? message, CancellationToken cancellationToken = default)
        {
            LastJobName = jobName;
            LastStatus = status;
            LastMessage = message;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<BackgroundJobDefinitionRecord>> ListDefinitionsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PagedResult<BackgroundJobRunRecord>> ListRunsAsync(BackgroundJobRunQuery query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<BackgroundJobRunRecord?> CreateRunAsync(BackgroundJobRunRecord run, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<BackgroundJobRunRecord?> EnqueueScheduledRunAsync(BackgroundJobScheduleRunCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<BackgroundJobRunRecord?> ClaimNextQueuedRunAsync(BackgroundJobClaimCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<BackgroundJobRunRecord?> HeartbeatRunAsync(BackgroundJobHeartbeatCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> MarkStaleRunningAsync(BackgroundJobStaleRunCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<BackgroundJobRunRecord?> CompleteRunAsync(Guid runId, string status, string? errorMessage, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<BackgroundJobDefinitionRecord?> SetEnabledAsync(string jobName, bool isEnabled, Guid actorId, string? reason, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
