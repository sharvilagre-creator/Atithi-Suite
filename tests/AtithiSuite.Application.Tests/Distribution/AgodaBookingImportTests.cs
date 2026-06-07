using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.BackgroundJobs;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class AgodaBookingImportTests
{
    [Fact]
    public void Parse_JsonBooking_NormalizesPriceSnapshot()
    {
        var parser = new AgodaBookingParser();

        var result = parser.Parse(new OtaWebhookRequest
        {
            Context = Context(),
            RawPayload = """
            {
              "eventId": "evt-agoda-1",
              "eventType": "Create",
              "hotelCode": "AGH100",
              "reservation": {
                "id": "AGD-1",
                "confirmationNumber": "CNF-1",
                "roomTypeCode": "DLX",
                "ratePlanCode": "BAR",
                "productCode": "AGH100-DLX-BAR",
                "checkInDate": "2026-06-10",
                "checkoutDate": "2026-06-12",
                "guestName": "Agoda Guest",
                "referenceSellAmount": 4200,
                "netInclusiveAmount": 3570,
                "currency": "INR",
                "paymentCollectType": "AgodaCollect"
              }
            }
            """
        });

        var normalized = JsonSerializer.Deserialize<OtaNormalizedReservationDto>(result.NormalizedPayloadJson!, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.True(result.Success);
        Assert.Equal("Create", result.EventType);
        Assert.Equal("AGD-1", normalized!.ExternalReservationId);
        Assert.Equal(4200m, normalized.ReferenceSellAmount);
        Assert.Equal(3570m, normalized.NetInclusiveAmount);
        Assert.Equal(630m, normalized.CommissionAmount);
        Assert.Contains("AGH100-DLX-BAR", normalized.AgodaPriceJson);
    }

    [Fact]
    public async Task BookingPollJob_PullsEnabledAgodaConnectionsAndRecordsMetrics()
    {
        var repository = new FakeOtaRepository
        {
            Connection =
            {
                OtaChannelId = 2,
                ChannelCode = "AGODA",
                ChannelName = "Agoda",
                ProviderMode = "YCS",
                OAuthClientIdReference = "vault://agoda/client-id",
                OAuthClientSecretReference = "vault://agoda/client-secret",
                WhitelistedIpNotes = "Sandbox",
                BookingPollingIntervalMinutes = 5,
                IsReservationImportEnabled = true,
                Status = "Active"
            }
        };
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var agoda = new CapturingAgodaIntegrationService();
        var job = new AgodaBookingPollJob(backgroundJobs, repository, agoda, NullLogger<AgodaBookingPollJob>.Instance);

        await job.ExecuteAsync();

        Assert.Equal(repository.Connection.OtaConnectionId, agoda.LastConnectionId);
        Assert.Equal(nameof(AgodaBookingPollJob), backgroundJobs.LastJobName);
        Assert.Equal("Degraded", backgroundJobs.LastStatus);
        Assert.Contains("duplicates 1", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("NeedsReview 1", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task BookingPollJob_UsesFixedClockAndCapsStaleWindowAtTwentyFourHours()
    {
        var now = new DateTimeOffset(2026, 6, 7, 12, 0, 0, TimeSpan.Zero);
        var repository = new FakeOtaRepository
        {
            Connection = AgodaConnection(0)
        };
        repository.Connection.BookingPollingIntervalMinutes = 30;
        repository.Connection.LastSuccessfulImportOnUtc = now.UtcDateTime.AddDays(-2);
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var agoda = new CapturingAgodaIntegrationService { ErrorCount = 0 };
        var job = new AgodaBookingPollJob(backgroundJobs, repository, agoda, NullLogger<AgodaBookingPollJob>.Instance, new FixedTimeProvider(now));

        await job.ExecuteAsync();

        Assert.NotNull(agoda.LastRequest);
        Assert.Equal(now.UtcDateTime.AddHours(-24), agoda.LastRequest!.FromUtc);
        Assert.Equal(now.UtcDateTime, agoda.LastRequest.ToUtc);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
    }

    [Fact]
    public async Task BookingPollJob_PagesThroughAllActiveAgodaConnections()
    {
        var repository = new FakeOtaRepository();
        repository.Connections.Clear();
        for (var index = 0; index < 201; index++)
        {
            repository.Connections.Add(AgodaConnection(index));
        }

        var backgroundJobs = new RecordingBackgroundJobRepository();
        var agoda = new CapturingAgodaIntegrationService { ErrorCount = 0 };
        var job = new AgodaBookingPollJob(backgroundJobs, repository, agoda, NullLogger<AgodaBookingPollJob>.Instance, new FixedTimeProvider(new DateTimeOffset(2026, 6, 7, 12, 0, 0, TimeSpan.Zero)));

        await job.ExecuteAsync();

        Assert.Equal(201, agoda.ConnectionIds.Count);
        Assert.Equal(repository.Connections[^1].OtaConnectionId, agoda.ConnectionIds[^1]);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Polled 201/201", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task BookingPollJob_RecordsUnhealthyHeartbeatAndRethrowsWhenConnectionLoadFails()
    {
        var repository = new FakeOtaRepository
        {
            ListChannelsException = new InvalidOperationException("channel load failed")
        };
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var job = new AgodaBookingPollJob(backgroundJobs, repository, new CapturingAgodaIntegrationService(), NullLogger<AgodaBookingPollJob>.Instance);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => job.ExecuteAsync());

        Assert.Equal("channel load failed", ex.Message);
        Assert.Equal(nameof(AgodaBookingPollJob), backgroundJobs.LastJobName);
        Assert.Equal("Unhealthy", backgroundJobs.LastStatus);
        Assert.Equal("channel load failed", backgroundJobs.LastMessage);
    }

    [Fact]
    public async Task BookingPollJob_ContinuesWhenConnectionAndErrorRecordingFail()
    {
        var repository = new FakeOtaRepository
        {
            RecordErrorException = new InvalidOperationException("error center offline")
        };
        repository.Connections.Clear();
        var failed = AgodaConnection(0);
        var successful = AgodaConnection(1);
        repository.Connections.Add(failed);
        repository.Connections.Add(successful);
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var agoda = new CapturingAgodaIntegrationService { ErrorCount = 0 };
        agoda.ThrowOnConnectionIds.Add(failed.OtaConnectionId);
        var job = new AgodaBookingPollJob(backgroundJobs, repository, agoda, NullLogger<AgodaBookingPollJob>.Instance, new FixedTimeProvider(new DateTimeOffset(2026, 6, 7, 12, 0, 0, TimeSpan.Zero)));

        await job.ExecuteAsync();

        Assert.Equal([failed.OtaConnectionId, successful.OtaConnectionId], agoda.ConnectionIds);
        Assert.Equal("Degraded", backgroundJobs.LastStatus);
        Assert.Contains("errors 1", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PullBookingsAsync_RecordsCheckpointOnSuccessfulAgodaPull()
    {
        var repository = new FakeOtaRepository
        {
            Connection = AgodaConnection(0)
        };
        var options = Options.Create(new AgodaOptions { AllowMockProviderResponses = true, TokenEncryptionKey = "test-key" });
        var service = new AgodaIntegrationService(
            repository,
            new FakeOtaProviderFactory { Adapter = new SuccessfulReservationPullAdapter() },
            new AgodaAuthService(new AgodaTokenCacheService(repository, options), options),
            new AgodaYcsClient(options, new AgodaErrorMapper()),
            new AgodaOtaDirectClient(new AgodaErrorMapper(), options),
            new AgodaProductMapper(),
            options);
        var fromUtc = new DateTime(2026, 6, 7, 10, 0, 0, DateTimeKind.Utc);
        var toUtc = new DateTime(2026, 6, 7, 10, 5, 0, DateTimeKind.Utc);

        var result = await service.PullBookingsAsync(repository.Connection.OtaConnectionId, new AgodaBookingPullRequest
        {
            FromUtc = fromUtc,
            ToUtc = toUtc
        }, Guid.Parse("33333333-3333-3333-3333-333333333333"));

        Assert.True(result.Success);
        Assert.Equal(toUtc, repository.Connection.LastSuccessfulImportOnUtc);
        Assert.Equal(toUtc, repository.AgodaSettings!.LastSuccessfulImportOnUtc);
    }

    private static OtaConnectionContext Context() => new()
    {
        OtaCode = "AGODA",
        ExternalHotelCode = "AGH100",
        ProviderMode = "YCS",
        Environment = "Sandbox"
    };

    private static OtaHotelConnectionRecord AgodaConnection(int index) => new()
    {
        OtaConnectionId = Guid.Parse($"11111111-1111-1111-1111-{index + 1:000000000000}"),
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OtaChannelId = 2,
        ChannelCode = "AGODA",
        ChannelName = "Agoda",
        ProviderMode = "YCS",
        AgodaApiVersion = "YCS5",
        ExternalHotelCode = $"AGH{index + 1:000}",
        ConnectionName = $"Agoda {index + 1}",
        Environment = "Sandbox",
        OAuthClientIdReference = "vault://agoda/client-id",
        OAuthClientSecretReference = "vault://agoda/client-secret",
        AccessTokenCacheKey = $"agoda-token-{index + 1}",
        WhitelistedIpNotes = "Sandbox",
        BookingPollingIntervalMinutes = 5,
        AriBatchSizeLimitBytes = 1_000_000,
        IsReservationImportEnabled = true,
        Status = "Active",
        CreatedOnUtc = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow) => _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }

    private sealed class CapturingAgodaIntegrationService : IAgodaIntegrationService
    {
        public List<Guid> ConnectionIds { get; } = [];
        public List<AgodaBookingPullRequest> Requests { get; } = [];
        public HashSet<Guid> ThrowOnConnectionIds { get; } = [];
        public Guid? LastConnectionId => ConnectionIds.Count == 0 ? null : ConnectionIds[^1];
        public AgodaBookingPullRequest? LastRequest => Requests.Count == 0 ? null : Requests[^1];
        public int FetchedCount { get; set; } = 3;
        public int DuplicateCount { get; set; } = 1;
        public int NeedsReviewCount { get; set; } = 1;
        public int ErrorCount { get; set; } = 1;
        public bool Success { get; set; } = true;

        public Task<OtaApiResponse<AgodaBookingPullResponse>> PullBookingsAsync(Guid connectionId, AgodaBookingPullRequest request, Guid actorId, CancellationToken cancellationToken = default)
        {
            ConnectionIds.Add(connectionId);
            Requests.Add(request);
            if (ThrowOnConnectionIds.Contains(connectionId))
            {
                throw new InvalidOperationException("Agoda pull failed");
            }

            return Task.FromResult(new OtaApiResponse<AgodaBookingPullResponse>
            {
                Success = Success,
                Message = Success ? "Agoda bookings pulled." : "Agoda bookings failed.",
                Data = Success
                    ? new AgodaBookingPullResponse
                    {
                        PullWindowFromUtc = request.FromUtc,
                        PullWindowToUtc = request.ToUtc,
                        FetchedCount = FetchedCount,
                        DuplicateCount = DuplicateCount,
                        NeedsReviewCount = NeedsReviewCount,
                        ErrorCount = ErrorCount
                    }
                    : null
            });
        }

        public Task<AgodaConnectionSettingsResponse?> GetSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<AgodaConnectionSettingsResponse>> SaveSettingsAsync(Guid connectionId, AgodaConnectionSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<AgodaTokenStatusResponse>> RefreshTokenAsync(Guid connectionId, AgodaTokenRefreshRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<AgodaProductFetchResponse>> FetchProductsAsync(Guid connectionId, AgodaProductFetchRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<AgodaHealthPage> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class SuccessfulReservationPullAdapter : FakeOtaProviderAdapter
    {
        public override Task<OtaReservationPullResult> PullReservationsAsync(OtaReservationPullRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaReservationPullResult
            {
                Success = true,
                ProviderCorrelationId = "agoda-test-pull"
            });
    }
}
