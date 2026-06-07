using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.BackgroundJobs;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class ExpediaReservationPullJobTests
{
    [Fact]
    public async Task ExecuteAsync_UsesFixedClockAndCapsStaleWindowAtTwentyFourHours()
    {
        var now = new DateTimeOffset(2026, 6, 7, 12, 0, 0, TimeSpan.Zero);
        var repository = new FakeOtaRepository
        {
            Connection = ExpediaConnection(0)
        };
        repository.Connection.BookingPollingIntervalMinutes = 30;
        repository.Connection.LastSuccessfulImportOnUtc = now.UtcDateTime.AddDays(-2);
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var expedia = new CapturingExpediaIntegrationService { ErrorCount = 0 };
        var job = new ExpediaReservationPullJob(backgroundJobs, repository, expedia, NullLogger<ExpediaReservationPullJob>.Instance, new FixedTimeProvider(now));

        await job.ExecuteAsync();

        Assert.NotNull(expedia.LastRequest);
        Assert.Equal(now.UtcDateTime.AddHours(-24), expedia.LastRequest!.FromUtc);
        Assert.Equal(now.UtcDateTime, expedia.LastRequest.ToUtc);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
    }

    [Fact]
    public async Task ExecuteAsync_PagesThroughAllActiveExpediaConnections()
    {
        var repository = new FakeOtaRepository();
        repository.Connections.Clear();
        for (var index = 0; index < 201; index++)
        {
            repository.Connections.Add(ExpediaConnection(index));
        }

        var backgroundJobs = new RecordingBackgroundJobRepository();
        var expedia = new CapturingExpediaIntegrationService { ErrorCount = 0 };
        var job = new ExpediaReservationPullJob(backgroundJobs, repository, expedia, NullLogger<ExpediaReservationPullJob>.Instance, new FixedTimeProvider(new DateTimeOffset(2026, 6, 7, 12, 0, 0, TimeSpan.Zero)));

        await job.ExecuteAsync();

        Assert.Equal(201, expedia.ConnectionIds.Count);
        Assert.Equal(repository.Connections[^1].OtaConnectionId, expedia.ConnectionIds[^1]);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Polled 201/201", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExecuteAsync_RecordsUnhealthyHeartbeatAndRethrowsWhenConnectionLoadFails()
    {
        var repository = new FakeOtaRepository
        {
            ListChannelsException = new InvalidOperationException("channel load failed")
        };
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var job = new ExpediaReservationPullJob(backgroundJobs, repository, new CapturingExpediaIntegrationService(), NullLogger<ExpediaReservationPullJob>.Instance);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => job.ExecuteAsync());

        Assert.Equal("channel load failed", ex.Message);
        Assert.Equal(nameof(ExpediaReservationPullJob), backgroundJobs.LastJobName);
        Assert.Equal("Unhealthy", backgroundJobs.LastStatus);
        Assert.Equal("channel load failed", backgroundJobs.LastMessage);
    }

    [Fact]
    public async Task ExecuteAsync_ContinuesWhenConnectionAndErrorRecordingFail()
    {
        var repository = new FakeOtaRepository
        {
            RecordErrorException = new InvalidOperationException("error center offline")
        };
        repository.Connections.Clear();
        var failed = ExpediaConnection(0);
        var successful = ExpediaConnection(1);
        repository.Connections.Add(failed);
        repository.Connections.Add(successful);
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var expedia = new CapturingExpediaIntegrationService { ErrorCount = 0 };
        expedia.ThrowOnConnectionIds.Add(failed.OtaConnectionId);
        var job = new ExpediaReservationPullJob(backgroundJobs, repository, expedia, NullLogger<ExpediaReservationPullJob>.Instance, new FixedTimeProvider(new DateTimeOffset(2026, 6, 7, 12, 0, 0, TimeSpan.Zero)));

        await job.ExecuteAsync();

        Assert.Equal([failed.OtaConnectionId, successful.OtaConnectionId], expedia.ConnectionIds);
        Assert.Equal("Degraded", backgroundJobs.LastStatus);
        Assert.Contains("errors 1", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PullReservationsAsync_RecordsCheckpointOnSuccessfulExpediaPull()
    {
        var repository = new FakeOtaRepository
        {
            Connection = ExpediaConnection(0)
        };
        var service = new ExpediaIntegrationService(
            repository,
            new FakeOtaProviderFactory { Adapter = new SuccessfulReservationPullAdapter() },
            new ExpediaAuthHandler(),
            new ExpediaReservationClient(Options.Create(new ExpediaOptions())),
            new ExpediaProductMapper());
        var fromUtc = new DateTime(2026, 6, 7, 10, 0, 0, DateTimeKind.Utc);
        var toUtc = new DateTime(2026, 6, 7, 10, 5, 0, DateTimeKind.Utc);

        var result = await service.PullReservationsAsync(repository.Connection.OtaConnectionId, new ExpediaReservationPullRequest
        {
            FromUtc = fromUtc,
            ToUtc = toUtc
        }, Guid.Parse("33333333-3333-3333-3333-333333333333"));

        Assert.True(result.Success);
        Assert.Equal(toUtc, repository.Connection.LastSuccessfulImportOnUtc);
        Assert.Equal(toUtc, repository.ExpediaSettings!.LastSuccessfulImportOnUtc);
    }

    private static OtaHotelConnectionRecord ExpediaConnection(int index) => new()
    {
        OtaConnectionId = Guid.Parse($"11111111-1111-1111-1111-{index + 1:000000000000}"),
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OtaChannelId = 3,
        ChannelCode = "EXPEDIA",
        ChannelName = "Expedia",
        ProviderMode = "EXPEDIA_CONNECT",
        ReservationManagementMode = "BookingNotification",
        ExternalHotelCode = $"EXP{index + 1:000}",
        ConnectionName = $"Expedia {index + 1}",
        Environment = "Sandbox",
        ApiBaseUrl = "https://sandbox.expedia.test",
        CredentialReference = "vault://expedia/credentials",
        WebhookSecretReference = "vault://expedia/webhook",
        BookingPollingIntervalMinutes = 5,
        AriBatchSizeLimitBytes = 1_000_000,
        IsReservationImportEnabled = true,
        AutoConfirmOtaBookings = true,
        Status = "Active",
        CreatedOnUtc = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow) => _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }

    private sealed class CapturingExpediaIntegrationService : IExpediaIntegrationService
    {
        public List<Guid> ConnectionIds { get; } = [];
        public List<ExpediaReservationPullRequest> Requests { get; } = [];
        public HashSet<Guid> ThrowOnConnectionIds { get; } = [];
        public ExpediaReservationPullRequest? LastRequest => Requests.Count == 0 ? null : Requests[^1];
        public int FetchedCount { get; set; } = 3;
        public int DuplicateCount { get; set; } = 1;
        public int NeedsReviewCount { get; set; } = 1;
        public int ConfirmationRequiredCount { get; set; } = 1;
        public int ErrorCount { get; set; } = 1;
        public bool Success { get; set; } = true;

        public Task<OtaApiResponse<ExpediaReservationPullResponse>> PullReservationsAsync(Guid connectionId, ExpediaReservationPullRequest request, Guid actorId, CancellationToken cancellationToken = default)
        {
            ConnectionIds.Add(connectionId);
            Requests.Add(request);
            if (ThrowOnConnectionIds.Contains(connectionId))
            {
                throw new InvalidOperationException("Expedia pull failed");
            }

            return Task.FromResult(new OtaApiResponse<ExpediaReservationPullResponse>
            {
                Success = Success,
                Message = Success ? "Expedia reservations pulled." : "Expedia reservations failed.",
                Data = Success
                    ? new ExpediaReservationPullResponse
                    {
                        PullWindowFromUtc = request.FromUtc,
                        PullWindowToUtc = request.ToUtc,
                        FetchedCount = FetchedCount,
                        DuplicateCount = DuplicateCount,
                        NeedsReviewCount = NeedsReviewCount,
                        ConfirmationRequiredCount = ConfirmationRequiredCount,
                        ErrorCount = ErrorCount
                    }
                    : null
            });
        }

        public Task<ExpediaConnectionSettingsResponse?> GetSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<ExpediaConnectionSettingsResponse>> SaveSettingsAsync(Guid connectionId, ExpediaConnectionSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<ExpediaProductFetchResponse>> FetchProductsAsync(Guid connectionId, ExpediaProductFetchRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<ExpediaReservationConfirmationResponse>> ConfirmReservationAsync(Guid importId, ExpediaReservationConfirmationRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<ExpediaHealthPage> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class SuccessfulReservationPullAdapter : FakeOtaProviderAdapter
    {
        public override Task<OtaReservationPullResult> PullReservationsAsync(OtaReservationPullRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaReservationPullResult
            {
                Success = true,
                ProviderCorrelationId = "expedia-test-pull"
            });
    }
}
