using AtithiSuite.Application.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewayAmountTests
{
    [Theory]
    [MemberData(nameof(Amounts))]
    public void ToSubUnits_UsesCurrencyMinorUnits(decimal amount, string currencyCode, long expected)
    {
        var service = new PaymentGatewayApplicationService(
            repository: null!,
            factory: null!,
            notifications: null!,
            logger: NullLogger<PaymentGatewayApplicationService>.Instance);

        Assert.Equal(expected, service.ToSubUnits(amount, currencyCode));
    }

    public static IEnumerable<object[]> Amounts()
    {
        yield return [2000.00m, "INR", 200000L];
        yield return [299.49m, "USD", 29949L];
        yield return [299.50m, "USD", 29950L];
        yield return [299.50m, "JPY", 300L];
        yield return [1.235m, "INR", 124L];
    }
}
