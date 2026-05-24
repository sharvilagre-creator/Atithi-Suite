using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public sealed class BackgroundJobExecutionDispatcher : IBackgroundJobExecutionDispatcher
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<BackgroundJobExecutionDispatcher> _logger;

    public BackgroundJobExecutionDispatcher(
        IServiceScopeFactory scopeFactory,
        ILogger<BackgroundJobExecutionDispatcher> logger)
    {
        _scopeFactory = scopeFactory;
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

        try
        {
            await job.ExecuteAsync(cancellationToken);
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
