using System.Net;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtAriClientTests
{
    [Fact]
    public async Task PushAvailabilityAsync_SecretReferenceModeDoesNotSendReferenceAsBearerToken()
    {
        var handler = new StubHttpHandler((_, _) => Task.FromResult(Json(HttpStatusCode.OK, """{"status":"Accepted","correlationId":"gommt-correlation-1"}""")));
        var client = Client(handler);

        var result = await client.PushAvailabilityAsync(new OtaAvailabilitySyncRequest
        {
            Context = Context(),
            PayloadJson = """{"rooms":[{"code":"DLX"}]}"""
        });

        Assert.True(result.Success);
        Assert.Equal("Success", result.SyncStatus);
        Assert.Equal("gommt-correlation-1", result.ProviderCorrelationId);
        Assert.Equal(new Uri("https://go-mmt.test/ari/availability"), handler.LastRequest!.RequestUri);
        Assert.False(handler.LastRequest.Headers.Contains("Authorization"));
        Assert.True(handler.LastRequest.Headers.Contains("X-Atithi-Secret-Reference-Mode"));
        Assert.True(handler.LastRequest.Headers.Contains("X-GoMmt-Hotel-Code"));
        Assert.Contains("DLX", result.RequestPayload);
    }

    [Fact]
    public async Task PushAvailabilityAsync_DirectTokenModeSendsAuthHeader()
    {
        var handler = new StubHttpHandler((_, _) => Task.FromResult(Json(HttpStatusCode.OK, """{"status":"Accepted"}""")));
        var client = Client(handler, secretReferenceMode: false);

        var result = await client.PushAvailabilityAsync(new OtaAvailabilitySyncRequest
        {
            Context = Context(),
            PayloadJson = """{"rooms":[{"code":"DLX"}]}"""
        });

        Assert.True(result.Success);
        Assert.True(handler.LastRequest!.Headers.Contains("Authorization"));
    }

    [Fact]
    public async Task PushRatesAsync_MapsRejectedPayload()
    {
        var handler = new StubHttpHandler((_, _) => Task.FromResult(Json(HttpStatusCode.UnprocessableEntity, """{"status":"Rejected","errorCode":"invalid-rate","message":"Rate is invalid"}""")));
        var client = Client(handler);

        var result = await client.PushRatesAsync(new OtaRateSyncRequest
        {
            Context = Context(),
            PayloadJson = """{"rate":0}"""
        });

        Assert.False(result.Success);
        Assert.Equal("Failed", result.SyncStatus);
        Assert.Equal("GO_MMT_RATE_INVALID", result.ProviderErrorCode);
        Assert.Equal("Rate is invalid", result.ProviderErrorMessage);
    }

    [Fact]
    public async Task PushRestrictionsAsync_MapsPartialSuccessWithWarnings()
    {
        var handler = new StubHttpHandler((_, _) => Task.FromResult(Json(HttpStatusCode.OK, """{"status":"PartialSuccess","warnings":[{"code":"PACKAGE_MISSING"}],"requestId":"req-77"}""")));
        var client = Client(handler);

        var result = await client.PushRestrictionsAsync(new OtaRestrictionSyncRequest
        {
            Context = Context(),
            PayloadJson = """{"restriction":"stop-sell"}"""
        });

        Assert.True(result.Success);
        Assert.Equal("PartialSuccess", result.SyncStatus);
        Assert.Equal("GO_MMT_ARI_PARTIAL_SUCCESS", result.ProviderErrorCode);
        Assert.Equal("req-77", result.ProviderCorrelationId);
    }

    [Fact]
    public async Task PushAvailabilityAsync_ReturnsHttpFailure()
    {
        var handler = new StubHttpHandler((_, _) => throw new HttpRequestException("network down"));
        var client = Client(handler);

        var result = await client.PushAvailabilityAsync(new OtaAvailabilitySyncRequest
        {
            Context = Context(),
            PayloadJson = "{}"
        });

        Assert.False(result.Success);
        Assert.Equal("Failed", result.SyncStatus);
        Assert.Equal("GO_MMT_ARI_HTTP_FAILED", result.ProviderErrorCode);
    }

    [Fact]
    public async Task PushAvailabilityAsync_ReturnsTimeout()
    {
        var handler = new StubHttpHandler(async (_, cancellationToken) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            return Json(HttpStatusCode.OK, """{"status":"Accepted"}""");
        });
        var client = Client(handler, timeoutSeconds: 1);

        var result = await client.PushAvailabilityAsync(new OtaAvailabilitySyncRequest
        {
            Context = Context(),
            PayloadJson = "{}"
        });

        Assert.False(result.Success);
        Assert.Equal("GO_MMT_ARI_TIMEOUT", result.ProviderErrorCode);
    }

    [Fact]
    public async Task PushRatesAsync_ReturnsNotSupportedWhenTrafficIsNotApproved()
    {
        var client = Client(new StubHttpHandler((_, _) => Task.FromResult(Json(HttpStatusCode.OK, """{"status":"Accepted"}"""))), approved: false);

        var result = await client.PushRatesAsync(new OtaRateSyncRequest
        {
            Context = Context(),
            PayloadJson = "{}"
        });

        Assert.False(result.Success);
        Assert.Equal("Skipped", result.SyncStatus);
        Assert.Equal("GO_MMT_API_NOT_APPROVED", result.ProviderErrorCode);
    }

    private static GoMmtAriClient Client(StubHttpHandler handler, bool approved = true, int timeoutSeconds = 30, bool secretReferenceMode = true) =>
        new(
            Options.Create(new GoMmtOptions
            {
                ApiTrafficApproved = approved,
                BaseUrl = "https://go-mmt.test/",
                TimeoutSeconds = timeoutSeconds,
                SecretReferenceMode = secretReferenceMode
            }),
            new GoMmtPayloadBuilder(),
            new HttpClient(handler));

    private static OtaConnectionContext Context() => new()
    {
        OtaCode = "GO_MMT",
        ExternalHotelCode = "GOMMT100",
        CredentialReference = "vault://go-mmt/access-token",
        ProviderMode = "Hybrid"
    };

    private static HttpResponseMessage Json(HttpStatusCode statusCode, string payload) => new(statusCode)
    {
        Content = new StringContent(payload)
    };

    private sealed class StubHttpHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;
        public HttpRequestMessage? LastRequest { get; private set; }

        public StubHttpHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) => _handler = handler;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return _handler(request, cancellationToken);
        }
    }
}
