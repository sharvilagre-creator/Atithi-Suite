using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Caching;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface ISystemHealthService
{
    Task<HealthCheckResponse> GetLivenessAsync(string? traceId = null, CancellationToken cancellationToken = default);
    Task<HealthCheckResponse> GetReadinessAsync(string? traceId = null, bool includeDiagnostics = false, CancellationToken cancellationToken = default);
}

public sealed class SystemHealthService : ISystemHealthService
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly ICacheHealthProbe? _cacheHealth;

    public SystemHealthService(IBackgroundJobRepository backgroundJobs, ICacheHealthProbe? cacheHealth = null)
    {
        _backgroundJobs = backgroundJobs;
        _cacheHealth = cacheHealth;
    }

    public Task<HealthCheckResponse> GetLivenessAsync(string? traceId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(new HealthCheckResponse
        {
            Status = "Healthy",
            TraceId = traceId,
            Components =
            [
                new HealthCheckComponentDto
                {
                    Name = "API",
                    Status = "Healthy",
                    Message = "API process is responding."
                }
            ]
        });

    public async Task<HealthCheckResponse> GetReadinessAsync(string? traceId = null, bool includeDiagnostics = false, CancellationToken cancellationToken = default)
    {
        var components = new List<HealthCheckComponentDto>
        {
            new()
            {
                Name = "API",
                Status = "Healthy",
                Message = "API process is responding."
            }
        };

        try
        {
            var startedOn = DateTime.UtcNow;
            var jobs = await _backgroundJobs.ListDefinitionsAsync(cancellationToken);
            components.Add(new HealthCheckComponentDto
            {
                Name = "Database",
                Status = "Healthy",
                ElapsedMs = (int)Math.Max(0, (DateTime.UtcNow - startedOn).TotalMilliseconds),
                Message = "System administration tables are queryable."
            });
            components.Add(new HealthCheckComponentDto
            {
                Name = "BackgroundWorker",
                Status = jobs.Any(job => job.IsEnabled) ? "Healthy" : "Degraded",
                Message = jobs.Any(job => job.IsEnabled) ? "Background job registry is available." : "No production background jobs are enabled."
            });
        }
        catch (Exception ex)
        {
            components.Add(new HealthCheckComponentDto
            {
                Name = "Database",
                Status = "Unhealthy",
                Message = includeDiagnostics ? ex.Message : "Database readiness check failed."
            });
            components.Add(new HealthCheckComponentDto
            {
                Name = "BackgroundWorker",
                Status = "Unknown",
                Message = "Worker registry could not be queried."
            });
        }

        components.Add(await CacheComponentAsync(cancellationToken));
        components.AddRange(
        [
            new HealthCheckComponentDto { Name = "EmailProvider", Status = "Unknown", Message = "Provider probe is not configured yet." },
            new HealthCheckComponentDto { Name = "PaymentProvider", Status = "Unknown", Message = "Provider probe is not configured yet." },
            new HealthCheckComponentDto { Name = "StorageProvider", Status = "Unknown", Message = "Provider probe is not configured yet." }
        ]);

        return new HealthCheckResponse
        {
            Status = components.Any(component => component.Status == "Unhealthy") ? "Unhealthy" :
                components.Any(component => component.Status is "Degraded" or "Unknown") ? "Degraded" : "Healthy",
            Components = components,
            CheckedOnUtc = DateTime.UtcNow,
            TraceId = traceId
        };
    }

    private async Task<HealthCheckComponentDto> CacheComponentAsync(CancellationToken cancellationToken)
    {
        if (_cacheHealth is null)
        {
            return new HealthCheckComponentDto
            {
                Name = "Cache",
                Status = "Unknown",
                Message = "Cache health probe is not configured yet."
            };
        }

        var snapshot = await _cacheHealth.CheckAsync(cancellationToken);
        return new HealthCheckComponentDto
        {
            Name = "Cache",
            Status = snapshot.Status,
            Message = snapshot.Message,
            ElapsedMs = snapshot.ElapsedMs,
            Metadata = new Dictionary<string, string?>
            {
                [CacheTelemetry.Provider] = snapshot.Provider,
                ["cache.enabled"] = snapshot.Enabled.ToString(),
                [CacheTelemetry.ErrorCode] = snapshot.LastErrorCode,
                [CacheTelemetry.FallbackCount] = snapshot.FallbackCount.ToString()
            }
        };
    }
}
