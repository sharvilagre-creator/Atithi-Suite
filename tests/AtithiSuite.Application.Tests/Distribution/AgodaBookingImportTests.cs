using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.BackgroundJobs;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Logging.Abstractions;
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

    private static OtaConnectionContext Context() => new()
    {
        OtaCode = "AGODA",
        ExternalHotelCode = "AGH100",
        ProviderMode = "YCS",
        Environment = "Sandbox"
    };

    private sealed class CapturingAgodaIntegrationService : IAgodaIntegrationService
    {
        public Guid? LastConnectionId { get; private set; }

        public Task<OtaApiResponse<AgodaBookingPullResponse>> PullBookingsAsync(Guid connectionId, AgodaBookingPullRequest request, Guid actorId, CancellationToken cancellationToken = default)
        {
            LastConnectionId = connectionId;
            return Task.FromResult(new OtaApiResponse<AgodaBookingPullResponse>
            {
                Success = true,
                Message = "Agoda bookings pulled.",
                Data = new AgodaBookingPullResponse
                {
                    PullWindowFromUtc = request.FromUtc,
                    PullWindowToUtc = request.ToUtc,
                    FetchedCount = 3,
                    DuplicateCount = 1,
                    NeedsReviewCount = 1,
                    ErrorCount = 1
                }
            });
        }

        public Task<AgodaConnectionSettingsResponse?> GetSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<AgodaConnectionSettingsResponse>> SaveSettingsAsync(Guid connectionId, AgodaConnectionSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<AgodaTokenStatusResponse>> RefreshTokenAsync(Guid connectionId, AgodaTokenRefreshRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<AgodaProductFetchResponse>> FetchProductsAsync(Guid connectionId, AgodaProductFetchRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<AgodaHealthPage> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
