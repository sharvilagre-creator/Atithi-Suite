using AtithiSuite.Infrastructure.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class AgodaErrorMapperTests
{
    [Theory]
    [InlineData(429, "AGODA_RATE_LIMITED")]
    [InlineData(413, "AGODA_REQUEST_TOO_LARGE")]
    [InlineData(500, "AGODA_HTTP_500")]
    public void ParseSyncResponse_MapsHttpErrors(int statusCode, string expectedCode)
    {
        var mapper = new AgodaErrorMapper();

        var result = mapper.ParseSyncResponse("{}", statusCode);

        Assert.False(result.Success);
        Assert.Equal(expectedCode, result.ErrorCode);
    }

    [Fact]
    public void ToSyncResult_MasksSecretMarkers()
    {
        var mapper = new AgodaErrorMapper();

        var result = mapper.ToSyncResult("Rate", """{"client_secret":"secret","access_token":"token"}""", """{"status":"Success"}""");

        Assert.True(result.Success);
        Assert.Contains("client_secret_masked", result.RequestPayload);
        Assert.Contains("access_token_masked", result.RequestPayload);
    }
}
