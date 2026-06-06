using AtithiSuite.Infrastructure.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtPaymentMapperTests
{
    [Theory]
    [InlineData("Hotel Collect", "HotelCollect")]
    [InlineData("OTA Collect", "OTACollect")]
    [InlineData("Prepaid", "Prepaid")]
    [InlineData("Pay At Hotel", "PayAtHotel")]
    [InlineData("Corporate Collect", "CorporateCollect")]
    [InlineData("Travel Agent Collect", "TravelAgentCollect")]
    [InlineData("", "Unknown")]
    public void NormalizeCollectType_MapsGoMmtPaymentLabelsConservatively(string input, string expected)
    {
        var mapper = new GoMmtPaymentMapper();

        var result = mapper.NormalizeCollectType(input);

        Assert.Equal(expected, result);
    }
}
