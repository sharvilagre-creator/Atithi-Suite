using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.BackgroundJobs;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Finance;

public sealed class AccountingPostingWorkerTests
{
    [Fact]
    public async Task ExecuteAsync_ProcessesPendingWithRepositoryAlignedBatchClampAndHealthyHeartbeat()
    {
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var posting = new RecordingAccountingPostingService { ProcessedCount = 7 };
        var worker = CreateWorker(backgroundJobs, posting, new AccountingPostingWorkerOptions { BatchSize = 999 });

        await worker.ExecuteAsync();

        Assert.Equal(100, posting.LastBatchSize);
        Assert.Equal("AccountingPostingWorker", posting.LastWorkerId);
        Assert.Equal("AccountingPostingWorker", backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Equal("Processed 7 accounting posting queue item(s).", backgroundJobs.LastMessage);
    }

    [Fact]
    public async Task ExecuteAsync_RecordsUnhealthyHeartbeatAndRethrowsWhenPostingFails()
    {
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var posting = new RecordingAccountingPostingService
        {
            ExceptionToThrow = new InvalidOperationException("posting failed")
        };
        var worker = CreateWorker(backgroundJobs, posting, new AccountingPostingWorkerOptions { BatchSize = 0 });

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => worker.ExecuteAsync());

        Assert.Equal("posting failed", ex.Message);
        Assert.Equal(1, posting.LastBatchSize);
        Assert.Equal("AccountingPostingWorker", backgroundJobs.LastJobName);
        Assert.Equal("Unhealthy", backgroundJobs.LastStatus);
        Assert.Equal("posting failed", backgroundJobs.LastMessage);
    }

    [Fact]
    public async Task ExecuteAsync_RethrowsRequestedCancellationWithoutUnhealthyHeartbeat()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var posting = new RecordingAccountingPostingService
        {
            ExceptionToThrow = new OperationCanceledException(cancellation.Token)
        };
        var worker = CreateWorker(backgroundJobs, posting, new AccountingPostingWorkerOptions());

        await Assert.ThrowsAsync<OperationCanceledException>(() => worker.ExecuteAsync(cancellation.Token));

        Assert.Null(backgroundJobs.LastStatus);
    }

    private static AccountingPostingWorker CreateWorker(
        IBackgroundJobRepository backgroundJobs,
        IAccountingPostingService posting,
        AccountingPostingWorkerOptions options) =>
        new(
            backgroundJobs,
            posting,
            Options.Create(options),
            NullLogger<AccountingPostingWorker>.Instance);

    private sealed class RecordingAccountingPostingService : IAccountingPostingService
    {
        public int ProcessedCount { get; init; }
        public Exception? ExceptionToThrow { get; init; }
        public int? LastBatchSize { get; private set; }
        public string? LastWorkerId { get; private set; }

        public Task<int> ProcessPendingAsync(int batchSize, string workerId, CancellationToken cancellationToken = default)
        {
            LastBatchSize = batchSize;
            LastWorkerId = workerId;
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            return Task.FromResult(ProcessedCount);
        }

        public Task<FinancePagedResult<PostingQueueItemDto>> ListQueueAsync(AccountingPostingQueueQuery query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PostingQueueItemDto?> GetQueueItemAsync(Guid postingQueueId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<PostingLogDto>> ListLogsAsync(Guid? hotelId, Guid? postingQueueId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PostingQueueItemDto> QueueSourceAsync(SourcePostingRequest request, Guid actorId, bool processNow = true, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PostingQueueItemDto> QueueInvoiceAsync(Guid hotelId, Guid invoiceId, Guid actorId, DateOnly? postingDate = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PostingQueueItemDto> QueuePaymentAsync(Guid hotelId, Guid paymentId, Guid actorId, DateOnly? postingDate = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PostingQueueItemDto> QueueRefundAsync(Guid hotelId, Guid refundId, Guid actorId, DateOnly? postingDate = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PostingQueueItemDto> RetryAsync(Guid postingQueueId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PostingQueueItemDto> ProcessQueueItemAsync(Guid postingQueueId, Guid actorId, string workerId = "manual", CancellationToken cancellationToken = default) => throw new NotImplementedException();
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
