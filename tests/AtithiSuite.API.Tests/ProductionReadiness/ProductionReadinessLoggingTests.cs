using System.Security.Claims;
using AtithiSuite.API.Middleware;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessLoggingTests
{
    private const int ClientClosedRequestStatusCode = 499;

    [Fact]
    public async Task Telemetry_persists_standard_error_details_for_failed_requests()
    {
        var hotelId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var repository = new CapturingProductionReadinessRepository();
        var middleware = Middleware(ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        });
        var context = Context("/api/v1/bookings", "GET", userId, hotelId);

        await middleware.InvokeAsync(context, repository);

        var record = Assert.Single(repository.ApiErrors);
        Assert.Equal("trace-test", record.TraceId);
        Assert.Equal(userId, record.UserId);
        Assert.Equal(hotelId, record.HotelId);
        Assert.Equal("/api/v1/bookings", record.RequestPath);
        Assert.Equal("GET", record.HttpMethod);
        Assert.Equal(StatusCodes.Status403Forbidden, record.StatusCode);
        Assert.Equal(ProductionErrorCodes.Forbidden, record.ErrorCode);
        Assert.Equal("Forbidden.", record.ErrorMessage);
    }

    [Fact]
    public async Task Telemetry_persists_exceptions_before_rethrowing()
    {
        var repository = new CapturingProductionReadinessRepository();
        var middleware = Middleware(_ => throw new TimeoutException("Database timeout."));
        var context = Context("/api/v1/reports", "POST");

        await Assert.ThrowsAsync<TimeoutException>(() => middleware.InvokeAsync(context, repository));

        var record = Assert.Single(repository.ApiErrors);
        Assert.Equal(StatusCodes.Status500InternalServerError, record.StatusCode);
        Assert.Equal(ProductionErrorCodes.UnexpectedError, record.ErrorCode);
        Assert.Equal("Database timeout.", record.ErrorMessage);
        Assert.Equal(typeof(TimeoutException).FullName, record.ExceptionType);
        Assert.Contains("Database timeout.", record.Exception);
    }

    [Fact]
    public async Task Telemetry_skips_client_aborted_requests()
    {
        using var cancellation = new CancellationTokenSource();
        var repository = new CapturingProductionReadinessRepository();
        var logger = new CapturingLogger<RequestTelemetryMiddleware>();
        var middleware = Middleware(_ => throw new OperationCanceledException("Client disconnected.", cancellation.Token), logger);
        var context = Context("/api/v1/hotels/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/dashboard/management", "GET");
        cancellation.Cancel();
        context.RequestAborted = cancellation.Token;

        await middleware.InvokeAsync(context, repository);

        Assert.Empty(repository.ApiErrors);
        Assert.Equal(ClientClosedRequestStatusCode, context.Response.StatusCode);
        Assert.Contains(logger.Entries, entry =>
            entry.Level == LogLevel.Debug &&
            entry.Message.Contains("cancelled by client", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Telemetry_logs_slow_requests_with_trace_context()
    {
        var repository = new CapturingProductionReadinessRepository();
        var logger = new CapturingLogger<RequestTelemetryMiddleware>();
        var middleware = Middleware(ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status200OK;
            return Task.CompletedTask;
        }, logger, slowRequestThresholdMs: 0);
        var context = Context("/api/v1/system/audit-logs", "GET");

        await middleware.InvokeAsync(context, repository);

        Assert.Empty(repository.ApiErrors);
        Assert.Contains(logger.Entries, entry =>
            entry.Level == LogLevel.Warning &&
            entry.Message.Contains("Slow API request", StringComparison.Ordinal) &&
            entry.Message.Contains("TraceId=trace-test", StringComparison.Ordinal));
    }

    private static RequestTelemetryMiddleware Middleware(
        RequestDelegate next,
        ILogger<RequestTelemetryMiddleware>? logger = null,
        int slowRequestThresholdMs = 100000) =>
        new(
            next,
            logger ?? new CapturingLogger<RequestTelemetryMiddleware>(),
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Monitoring:SlowRequestThresholdMs"] = slowRequestThresholdMs.ToString()
                })
                .Build());

    private static DefaultHttpContext Context(string path, string method, Guid? userId = null, Guid? hotelId = null)
    {
        var context = new DefaultHttpContext
        {
            TraceIdentifier = "trace-test"
        };
        context.Request.Path = path;
        context.Request.Method = method;
        if (hotelId.HasValue)
        {
            context.Request.QueryString = QueryString.Create("hotelId", hotelId.Value.ToString());
        }

        var claims = new List<Claim>();
        if (userId.HasValue)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString()));
        }

        context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        return context;
    }

    private sealed class CapturingProductionReadinessRepository : IProductionReadinessRepository
    {
        public List<ApiErrorLogRecord> ApiErrors { get; } = [];

        public Task<Guid> InsertApiErrorLogAsync(ApiErrorLogRecord record, CancellationToken cancellationToken = default)
        {
            record.Id = Guid.NewGuid();
            ApiErrors.Add(record);
            return Task.FromResult(record.Id);
        }

        public Task<PagedResult<ApiErrorLogRecord>> ListApiErrorLogsAsync(ApiErrorLogQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<ApiErrorLogRecord>());

        public Task<ApiErrorLogRecord?> GetApiErrorLogAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<ApiErrorLogRecord?>(null);

        public Task<Guid> InsertSupportOperationAsync(SupportOperationLogRecord record, CancellationToken cancellationToken = default) =>
            Task.FromResult(Guid.NewGuid());

        public Task<PagedResult<SupportOperationLogRecord>> ListSupportOperationsAsync(PagedQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<SupportOperationLogRecord>());

        public Task<IdempotencyRecord?> TryCreateIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) =>
            Task.FromResult<IdempotencyRecord?>(record);

        public Task<IdempotencyRecord?> GetIdempotencyRecordAsync(string scope, string idempotencyKey, CancellationToken cancellationToken = default) =>
            Task.FromResult<IdempotencyRecord?>(null);

        public Task<IdempotencyRecord?> CompleteIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) =>
            Task.FromResult<IdempotencyRecord?>(new IdempotencyRecord { Scope = scope, IdempotencyKey = idempotencyKey, Status = "Succeeded", ResponseJson = responseJson });

        public Task<IdempotencyRecord?> FailIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) =>
            Task.FromResult<IdempotencyRecord?>(new IdempotencyRecord { Scope = scope, IdempotencyKey = idempotencyKey, Status = "Failed", ResponseJson = responseJson });

        public Task<DatabaseCleanupResult> RunDatabaseCleanupAsync(DatabaseCleanupCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(new DatabaseCleanupResult());

        public Task<PagedResult<FileAssetRecord>> ListFileAssetsAsync(FileAssetQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<FileAssetRecord>());

        public Task<FileAssetRecord?> GetFileAssetAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<FileAssetRecord?>(null);

        public Task<IReadOnlyList<ReadinessChecklistRunRecord>> ListReadinessChecklistRunsAsync(ReadinessChecklistRunQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ReadinessChecklistRunRecord>>([]);

        public Task<IReadOnlyList<ReadinessChecklistItemRecord>> ListReadinessChecklistItemsAsync(Guid runId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ReadinessChecklistItemRecord>>([]);

        public Task<ReadinessChecklistRunRecord?> CreateReadinessChecklistRunAsync(ReadinessChecklistCreateCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<ReadinessChecklistRunRecord?>(null);

        public Task<ReadinessChecklistItemRecord?> UpdateReadinessChecklistItemAsync(ReadinessChecklistItemUpdateCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<ReadinessChecklistItemRecord?>(null);

        public Task<ReadinessChecklistRunRecord?> ApproveReadinessChecklistRunAsync(ReadinessChecklistApprovalCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<ReadinessChecklistRunRecord?>(null);
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<LogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new LogEntry(logLevel, formatter(state, exception)));
        }
    }

    private sealed record LogEntry(LogLevel Level, string Message);

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();
        public void Dispose()
        {
        }
    }
}
