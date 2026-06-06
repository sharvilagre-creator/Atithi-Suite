using AtithiSuite.Infrastructure.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class ExpediaPaymentMapperTests
{
    [Theory]
    [InlineData("Hotel Collect", "HotelCollect")]
    [InlineData("Expedia Collect", "ExpediaCollect")]
    [InlineData("Pay Now", "PayNow")]
    [InlineData("Unexpected", "Unknown")]
    public void Normalize_MapsBusinessModelToCollectType(string model, string expectedCollectType)
    {
        var mapper = new ExpediaPaymentMapper();

        var result = mapper.Normalize(model, 1000m, 850m, null, 15m, "Available", "4111111111111234", "vault://vcn");

        Assert.Equal(expectedCollectType, result.PaymentCollectType);
        Assert.Equal(150m, result.CommissionAmount);
        Assert.Equal("************1234", result.MaskedCardNumber);
        Assert.Equal("vault://vcn", result.VirtualCardTokenReference);
    }

    [Fact]
    public void MaskCard_DoesNotReturnShortOrEmptyValues()
    {
        Assert.Null(ExpediaPaymentMapper.MaskCard(null));
        Assert.Null(ExpediaPaymentMapper.MaskCard("123"));
    }
}
