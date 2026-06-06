using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaProviderFactoryTests
{
    [Fact]
    public void TryGetAdapter_ResolvesExpediaAdapter()
    {
        var adapter = new ExpediaAdapter(
            new ExpediaAuthHandler(),
            new ExpediaAvailabilityRateClient(Microsoft.Extensions.Options.Options.Create(new ExpediaOptions()), new ExpediaErrorMapper()),
            new ExpediaReservationClient(Microsoft.Extensions.Options.Options.Create(new ExpediaOptions())),
            new ExpediaReservationParser(new ExpediaPaymentMapper()));
        var factory = new OtaProviderFactory([adapter]);

        var found = factory.TryGetAdapter("expedia", out var resolved);

        Assert.True(found);
        Assert.Equal("EXPEDIA", resolved.OtaCode);
    }

    [Fact]
    public void TryGetAdapter_ResolvesGoMmtAdapter()
    {
        var options = Options.Create(new GoMmtOptions());
        var adapter = new GoMmtAdapter(
            new GoMmtAuthService(options),
            new GoMmtAriClient(options, new GoMmtPayloadBuilder()),
            new GoMmtBookingClient(options),
            new GoMmtResponseParser());
        var factory = new OtaProviderFactory([adapter]);

        var found = factory.TryGetAdapter("go-mmt", out var resolved);

        Assert.True(found);
        Assert.Equal("GO_MMT", resolved.OtaCode);
    }
}
