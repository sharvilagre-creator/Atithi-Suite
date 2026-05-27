using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessHealthTests
{
    [Fact]
    public async Task Liveness_returns_minimal_healthy_api_component()
    {
        var service = new SystemHealthService(new HealthyBackgroundJobRepository());

        var response = await service.GetLivenessAsync("trace-live");

        Assert.Equal("Healthy", response.Status);
        Assert.Equal("trace-live", response.TraceId);
        Assert.Contains(response.Components, component => component.Name == "API" && component.Status == "Healthy");
    }

    [Fact]
    public async Task Readiness_reports_dependencies_without_leaking_exception_details_by_default()
    {
        var service = new SystemHealthService(new ThrowingBackgroundJobRepository());

        var response = await service.GetReadinessAsync("trace-ready", includeDiagnostics: false);

        Assert.Equal("Unhealthy", response.Status);
        Assert.Contains(response.Components, component => component.Name == "Database" && component.Message == "Database readiness check failed.");
        Assert.DoesNotContain(response.Components, component => component.Message?.Contains("password=secret", StringComparison.OrdinalIgnoreCase) == true);
        Assert.Contains(response.Components, component => component.Name == "Cache");
        Assert.Contains(response.Components, component => component.Name == "EmailProvider");
        Assert.Contains(response.Components, component => component.Name == "PaymentProvider");
        Assert.Contains(response.Components, component => component.Name == "StorageProvider");
    }

    [Fact]
    public async Task Admin_readiness_can_include_diagnostic_details()
    {
        var service = new SystemHealthService(new ThrowingBackgroundJobRepository());

        var response = await service.GetReadinessAsync("trace-admin", includeDiagnostics: true);

        Assert.Contains(response.Components, component => component.Name == "Database" && component.Message?.Contains("password=secret", StringComparison.Ordinal) == true);
    }

    [Fact]
    public void Health_controller_exposes_live_ready_and_combined_routes()
    {
        var source = File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.API", "Controllers", "SystemHealthController.cs"));

        Assert.Contains("[Route(\"api/health\")]", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[HttpGet(\"live\")]", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[HttpGet(\"ready\")]", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("includeDiagnostics: false", source, StringComparison.OrdinalIgnoreCase);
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

    private sealed class ThrowingBackgroundJobRepository : IBackgroundJobRepository
    {
        public Task<IReadOnlyList<BackgroundJobDefinitionRecord>> ListDefinitionsAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Database login failed password=secret");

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
