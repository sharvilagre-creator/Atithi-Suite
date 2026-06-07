using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public sealed class BackgroundJobExecutionDispatcher : IBackgroundJobExecutionDispatcher
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptionsMonitor<BackgroundJobSchedulerOptions> _options;
    private readonly ILogger<BackgroundJobExecutionDispatcher> _logger;

    public BackgroundJobExecutionDispatcher(
        IServiceScopeFactory scopeFactory,
        IOptionsMonitor<BackgroundJobSchedulerOptions> options,
        ILogger<BackgroundJobExecutionDispatcher> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    public async Task<BackgroundJobRunRecord> ExecuteAsync(BackgroundJobRunRecord run, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IBackgroundJobRepository>();
        var job = scope.ServiceProvider
            .GetServices<IProductionReadinessBackgroundJob>()
            .FirstOrDefault(item => item.JobName.Equals(run.JobName, StringComparison.OrdinalIgnoreCase));

        if (job is null)
        {
            return await CompleteAsync(repository, run, "Failed", $"No executable background job is registered for {run.JobName}.", cancellationToken);
        }

        CancellationTokenSource? heartbeatCts = null;
        Task? heartbeatTask = null;
        try
        {
            heartbeatCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            heartbeatTask = HeartbeatUntilCancelledAsync(repository, run, heartbeatCts.Token);
            if (job is IProductionReadinessBackgroundJobWithRunContext contextualJob)
            {
                await contextualJob.ExecuteAsync(run, cancellationToken);
            }
            else
            {
                await job.ExecuteAsync(cancellationToken);
            }

            return await CompleteAsync(repository, run, "Succeeded", null, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return await CompleteAsync(repository, run, "Cancelled", "Background job execution was cancelled.", CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Background job {JobName} failed during manual execution", run.JobName);
            return await CompleteAsync(repository, run, "Failed", ex.Message, cancellationToken);
        }
        finally
        {
            if (heartbeatCts is not null && heartbeatTask is not null)
            {
                await StopHeartbeatAsync(heartbeatCts, heartbeatTask);
                heartbeatCts.Dispose();
            }
        }
    }

    private async Task HeartbeatUntilCancelledAsync(IBackgroundJobRepository repository, BackgroundJobRunRecord run, CancellationToken cancellationToken)
    {
        var options = _options.CurrentValue;
        var heartbeatInterval = TimeSpan.FromSeconds(Math.Clamp(options.HeartbeatIntervalSeconds, 5, 300));
        var leaseSeconds = Math.Clamp(options.LeaseSeconds, 30, 3600);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(heartbeatInterval, cancellationToken);
                await repository.HeartbeatRunAsync(new BackgroundJobHeartbeatCommand
                {
                    RunId = run.Id,
                    WorkerId = run.WorkerId ?? string.Empty,
                    UtcNow = DateTime.UtcNow,
                    LeaseSeconds = leaseSeconds
                }, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not heartbeat background job run {RunId}", run.Id);
            }
        }
    }

    private static async Task StopHeartbeatAsync(CancellationTokenSource heartbeatCts, Task heartbeatTask)
    {
        try
        {
            await heartbeatCts.CancelAsync();
            await heartbeatTask;
        }
        catch (OperationCanceledException)
        {
        }
    }

    private static async Task<BackgroundJobRunRecord> CompleteAsync(
        IBackgroundJobRepository repository,
        BackgroundJobRunRecord run,
        string status,
        string? errorMessage,
        CancellationToken cancellationToken)
    {
        var completed = await repository.CompleteRunAsync(run.Id, status, errorMessage, cancellationToken);
        if (completed is not null)
        {
            return completed;
        }

        run.Status = status;
        run.ErrorMessage = errorMessage;
        run.CompletedOnUtc = DateTime.UtcNow;
        run.DurationMs = run.StartedOnUtc == default ? null : (int)Math.Max(0, (run.CompletedOnUtc.Value - run.StartedOnUtc).TotalMilliseconds);
        return run;
    }
}
