using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.BackgroundJobs;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Finance;

public sealed class CashierShiftOverdueJobTests
{
    [Fact]
    public async Task ExecuteAsync_FlagsOverdueShiftsUsingFixedClockBatchClampAndReasonFallback()
    {
        var now = new DateTimeOffset(2026, 6, 7, 10, 0, 0, TimeSpan.Zero);
        var finance = new FinanceRepositoryStub();
        for (var index = 0; index < 501; index++)
        {
            finance.CashierShifts.Add(new CashierShiftSessionRecord
            {
                CashierShiftSessionId = Guid.NewGuid(),
                HotelId = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                ShiftNumber = $"SHIFT-{index:000}",
                PlannedEndOnUtc = now.UtcDateTime.AddHours(-1),
                GraceMinutesAfterEnd = 30,
                StartedOnUtc = now.UtcDateTime.AddHours(-9),
                ShiftStatus = "Open"
            });
        }

        var backgroundJobs = new RecordingBackgroundJobRepository();
        var job = CreateJob(
            backgroundJobs,
            finance,
            now,
            new CashierShiftOverdueJobOptions { BatchSize = 999, Reason = "   " });

        await job.ExecuteAsync();

        Assert.Equal(500, finance.LastOverdueBatchSize);
        Assert.Equal(now.UtcDateTime, finance.LastOverdueUtcNow);
        Assert.Equal("Shift was not closed after planned end time.", finance.LastOverdueReason);
        Assert.Equal(500, finance.CashierShifts.Count(shift => shift.ShiftStatus == "Overdue"));
        Assert.Single(finance.CashierShifts, shift => shift.ShiftStatus == "Open");
        Assert.Equal("CashierShiftOverdueJob", backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Flagged 500 overdue cashier shift", backgroundJobs.LastMessage);
    }

    [Fact]
    public async Task ExecuteAsync_RecordsUnhealthyHeartbeatAndRethrowsWhenRepositoryFails()
    {
        var now = new DateTimeOffset(2026, 6, 7, 10, 0, 0, TimeSpan.Zero);
        var finance = new FinanceRepositoryStub
        {
            FlagOverdueException = new InvalidOperationException("repository failed")
        };
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var job = CreateJob(backgroundJobs, finance, now, new CashierShiftOverdueJobOptions());

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => job.ExecuteAsync());

        Assert.Equal("repository failed", ex.Message);
        Assert.Equal(now.UtcDateTime, finance.LastOverdueUtcNow);
        Assert.Equal("CashierShiftOverdueJob", backgroundJobs.LastJobName);
        Assert.Equal("Unhealthy", backgroundJobs.LastStatus);
        Assert.Equal("repository failed", backgroundJobs.LastMessage);
    }

    private static CashierShiftOverdueJob CreateJob(
        IBackgroundJobRepository backgroundJobs,
        IFinanceRepository finance,
        DateTimeOffset now,
        CashierShiftOverdueJobOptions options) =>
        new(
            backgroundJobs,
            finance,
            Options.Create(options),
            new FixedTimeProvider(now),
            NullLogger<CashierShiftOverdueJob>.Instance);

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
}
