using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class ExpediaAriClientTests
{
    [Fact]
    public async Task PushRatesAsync_ReturnsAcceptedResultAndMasksRequestPayload()
    {
        var client = new ExpediaAvailabilityRateClient(Options.Create(new ExpediaOptions()), new ExpediaErrorMapper());

        var result = await client.PushRatesAsync(new OtaRateSyncRequest
        {
            Context = Context(),
            PayloadJson = """{"apiKey":"secret","token":"abc","amount":100}"""
        });

        Assert.True(result.Success);
        Assert.Equal("Success", result.SyncStatus);
        Assert.NotNull(result.ProviderCorrelationId);
        Assert.Contains("\"apiKey\":\"***\"", result.RequestPayload);
        Assert.Contains("\"token\":\"***\"", result.RequestPayload);
        Assert.DoesNotContain("secret", result.RequestPayload, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("abc", result.RequestPayload, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PushAvailabilityAsync_ReturnsProviderErrorWhenPayloadExceedsLimit()
    {
        var client = new ExpediaAvailabilityRateClient(
            Options.Create(new ExpediaOptions { AriBatchSizeLimitBytes = 10_000 }),
            new ExpediaErrorMapper());

        var result = await client.PushAvailabilityAsync(new OtaAvailabilitySyncRequest
        {
            Context = Context(),
            PayloadJson = new string('x', 10_001)
        });

        Assert.False(result.Success);
        Assert.Equal("Failed", result.SyncStatus);
        Assert.Equal("EXPEDIA_REQUEST_TOO_LARGE", result.ProviderErrorCode);
    }

    private static OtaConnectionContext Context() => new()
    {
        OtaCode = "EXPEDIA",
        ExternalHotelCode = "EXP100",
        CredentialReference = "vault://expedia/credentials",
        ProviderMode = "EXPEDIA_CONNECT"
    };
}
