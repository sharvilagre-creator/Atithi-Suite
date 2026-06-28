using AtithiSuite.Application.Caching;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class CacheHealthEndpointTests
{
    [Fact]
    public async Task Readiness_reports_disabled_cache_without_secret_details()
    {
        var service = new SystemHealthService(new HealthyBackgroundJobRepository(), new StubCacheHealthProbe(new CacheHealthSnapshot
        {
            Enabled = false,
            Provider = CacheProviderMode.None.ToString(),
            Status = "Disabled",
            Message = "Cache is disabled by configuration."
        }));

        var response = await service.GetReadinessAsync("trace-cache", includeDiagnostics: false);

        var cache = Assert.Single(response.Components, component => component.Name == "Cache");
        Assert.Equal("Disabled", cache.Status);
        Assert.Equal("Cache is disabled by configuration.", cache.Message);
        Assert.NotNull(cache.Metadata);
        Assert.Equal(CacheProviderMode.None.ToString(), cache.Metadata![CacheTelemetry.Provider]);
        Assert.DoesNotContain("localhost:6379", cache.Message);
    }

    [Fact]
    public async Task Readiness_reports_degraded_cache_with_sanitized_message()
    {
        var service = new SystemHealthService(new HealthyBackgroundJobRepository(), new StubCacheHealthProbe(new CacheHealthSnapshot
        {
            Enabled = true,
            Provider = CacheProviderMode.Redis.ToString(),
            Status = "Degraded",
            Message = "Configured cache provider is unavailable; reads will fall back to source data.",
            LastErrorCode = "RedisConnectionException"
        }));

        var response = await service.GetReadinessAsync("trace-cache", includeDiagnostics: true);

        var cache = Assert.Single(response.Components, component => component.Name == "Cache");
        Assert.Equal("Degraded", cache.Status);
        Assert.Contains("fall back", cache.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(cache.Metadata);
        Assert.Equal("RedisConnectionException", cache.Metadata![CacheTelemetry.ErrorCode]);
        Assert.DoesNotContain("password", cache.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Readiness_reports_memory_cache_as_healthy()
    {
        var service = new SystemHealthService(new HealthyBackgroundJobRepository(), new StubCacheHealthProbe(new CacheHealthSnapshot
        {
            Enabled = true,
            Provider = CacheProviderMode.Memory.ToString(),
            Status = "Healthy",
            Message = "Memory cache provider is enabled.",
            ElapsedMs = 0
        }));

        var response = await service.GetReadinessAsync("trace-cache", includeDiagnostics: false);

        var cache = Assert.Single(response.Components, component => component.Name == "Cache");
        Assert.Equal("Healthy", cache.Status);
        Assert.Equal("Memory cache provider is enabled.", cache.Message);
        Assert.NotNull(cache.Metadata);
        Assert.Equal(CacheProviderMode.Memory.ToString(), cache.Metadata![CacheTelemetry.Provider]);
    }

    private sealed class StubCacheHealthProbe : ICacheHealthProbe
    {
        private readonly CacheHealthSnapshot _snapshot;

        public StubCacheHealthProbe(CacheHealthSnapshot snapshot) => _snapshot = snapshot;

        public Task<CacheHealthSnapshot> CheckAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(_snapshot);
    }

    private sealed class HealthyBackgroundJobRepository : IBackgroundJobRepository
    {
        public Task<IReadOnlyList<BackgroundJobDefinitionRecord>> ListDefinitionsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<BackgroundJobDefinitionRecord>>([
                new BackgroundJobDefinitionRecord { JobName = "NotificationDispatchJob", DisplayName = "Notification Dispatch", IsEnabled = true }
            ]);

        public Task<PagedResult<BackgroundJobRunRecord>> ListRunsAsync(BackgroundJobRunQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobRunRecord?> CreateRunAsync(BackgroundJobRunRecord run, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobRunRecord?> EnqueueScheduledRunAsync(BackgroundJobScheduleRunCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobRunRecord?> ClaimNextQueuedRunAsync(BackgroundJobClaimCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobRunRecord?> HeartbeatRunAsync(BackgroundJobHeartbeatCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> MarkStaleRunningAsync(BackgroundJobStaleRunCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobRunRecord?> CompleteRunAsync(Guid runId, string status, string? errorMessage, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobDefinitionRecord?> SetEnabledAsync(string jobName, bool isEnabled, Guid actorId, string? reason, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task UpdateHeartbeatAsync(string jobName, string status, string? message, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
