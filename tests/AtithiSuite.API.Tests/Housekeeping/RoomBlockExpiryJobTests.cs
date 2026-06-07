using AtithiSuite.API.Tests.ProductionReadiness;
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
        var indiaHotelId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var utcHotelId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var roomBlocks = new RecordingRoomBlockRepository();
        roomBlocks.HotelContexts.Add(new RoomBlockExpiryHotelContext { HotelId = indiaHotelId, TimeZoneId = "India Standard Time" });
        roomBlocks.HotelContexts.Add(new RoomBlockExpiryHotelContext { HotelId = utcHotelId, TimeZoneId = "UTC" });
        roomBlocks.ExpireResults[(indiaHotelId, new DateOnly(2026, 5, 26))] = 2;
        roomBlocks.ExpireResults[(utcHotelId, new DateOnly(2026, 5, 25))] = 1;
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var job = new RoomBlockExpiryJob(
            backgroundJobs,
            roomBlocks,
            Options.Create(new RoomBlockExpiryJobOptions { TimeZoneId = "UTC" }),
            new FixedTimeProvider(new DateTimeOffset(2026, 5, 25, 19, 0, 0, TimeSpan.Zero)),
            NullLogger<RoomBlockExpiryJob>.Instance);

        await job.ExecuteAsync();

        Assert.Equal(RoomBlockExpiryJob.Name, job.JobName);
        Assert.Equal("UTC", roomBlocks.LastDefaultTimeZoneId);
        Assert.Collection(
            roomBlocks.ExpirationCalls,
            call =>
            {
                Assert.Equal(indiaHotelId, call.HotelId);
                Assert.Equal(new DateOnly(2026, 5, 26), call.BusinessDate);
                Assert.Equal(Guid.Empty, call.ActorUserId);
            },
            call =>
            {
                Assert.Equal(utcHotelId, call.HotelId);
                Assert.Equal(new DateOnly(2026, 5, 25), call.BusinessDate);
                Assert.Equal(Guid.Empty, call.ActorUserId);
            });
        Assert.Equal(RoomBlockExpiryJob.Name, backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Expired 3 due room blocks", backgroundJobs.LastMessage);
        Assert.Contains("across 2 hotel", backgroundJobs.LastMessage);
    }

    [Fact]
    public void GetBusinessDate_UsesConfiguredHotelTimeZone()
    {
        var utcNow = new DateTime(2026, 5, 25, 19, 0, 0, DateTimeKind.Utc);

        var businessDate = RoomBlockExpiryJob.GetBusinessDate("India Standard Time", utcNow);

        Assert.Equal(new DateOnly(2026, 5, 26), businessDate);
    }

    [Fact]
    public void RepositoryExpiry_OnlyTreatsBlocksActiveOnBusinessDateAsCurrent()
    {
        var repository = ReadSource("src", "AtithiSuite.Infrastructure", "Repositories", "RoomBlockRepository.cs");

        Assert.Contains("HasAnyOtherActiveBlockAsync(connection, transaction, block.RoomId, block.Id, businessDate", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AND FromDate <= @BusinessDate", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AND ToDate > @BusinessDate", repository, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RoomBlockExpiryConfiguration_UsesProductionSchedulerConfigWithoutLegacyWorkerKnobs()
    {
        var appsettings = ReadSource("src", "AtithiSuite.API", "appsettings.json");
        var dependencyInjection = ReadSource("src", "AtithiSuite.Infrastructure", "DependencyInjection.cs");
        var job = ReadSource("src", "AtithiSuite.Infrastructure", "BackgroundJobs", "RoomBlockExpiryJob.cs");

        Assert.Contains("\"RoomBlockExpiryJob\": { \"Enabled\": true, \"IntervalMinutes\": 60, \"TimeZoneId\": \"India Standard Time\" }", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"ExpiryEnabled\"", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"ExpiryIntervalMinutes\"", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("BackgroundJobs:RoomBlockExpiryJob:TimeZoneId", dependencyInjection, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("RoomBlocks:ExpiryEnabled", dependencyInjection, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("RoomBlocks:ExpiryIntervalMinutes", dependencyInjection, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("RoomBlockExpiryWorker", job, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("TimeProvider", job, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DateTime.UtcNow", job, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RepositoryExpiry_ListsActiveBlockHotelsWithHotelTimezoneFallback()
    {
        var repository = ReadSource("src", "AtithiSuite.Infrastructure", "Repositories", "RoomBlockRepository.cs");

        Assert.Contains("SELECT DISTINCT", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("LEFT JOIN dbo.Hotels h ON h.HotelId = b.HotelId", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("LEFT JOIN dbo.TimeZones tz ON tz.Id = h.TimeZoneId", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("COALESCE(NULLIF(tz.TimeZoneCode, N''), @DefaultTimeZoneId) AS TimeZoneId", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ExpireDueBlocksAsync(Guid hotelId, DateOnly businessDate", repository, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class RecordingRoomBlockRepository : IRoomBlockRepository
    {
        public List<RoomBlockExpiryHotelContext> HotelContexts { get; } = [];
        public Dictionary<(Guid HotelId, DateOnly BusinessDate), int> ExpireResults { get; } = [];
        public List<ExpirationCall> ExpirationCalls { get; } = [];
        public string? LastDefaultTimeZoneId { get; private set; }

        public Task<IReadOnlyList<RoomBlockExpiryHotelContext>> ListActiveBlockExpiryHotelsAsync(string defaultTimeZoneId, CancellationToken cancellationToken = default)
        {
            LastDefaultTimeZoneId = defaultTimeZoneId;
            return Task.FromResult<IReadOnlyList<RoomBlockExpiryHotelContext>>(HotelContexts);
        }

        public Task<int> ExpireDueBlocksAsync(DateOnly businessDate, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException("RoomBlockExpiryJob should expire blocks per hotel timezone.");
        }

        public Task<int> ExpireDueBlocksAsync(Guid hotelId, DateOnly businessDate, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            ExpirationCalls.Add(new ExpirationCall(hotelId, businessDate, actorUserId));
            return Task.FromResult(ExpireResults.TryGetValue((hotelId, businessDate), out var count) ? count : 0);
        }

        public Task<RoomBlockListResult> GetBlocksAsync(RoomBlockListCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomBlockAccessRecord?> GetBlockAccessAsync(Guid blockId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomMaintenanceBlockResult?> CreateBlockAsync(CreateRoomBlockCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomMaintenanceBlockResult?> ReleaseBlockAsync(RoomBlockActionCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RoomMaintenanceBlockResult?> CancelBlockAsync(RoomBlockActionCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed record ExpirationCall(Guid HotelId, DateOnly BusinessDate, Guid ActorUserId);

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow) => _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;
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

    private static string ReadSource(params string[] parts) =>
        File.ReadAllText(ProductionReadinessTestPaths.Source(parts));
}
