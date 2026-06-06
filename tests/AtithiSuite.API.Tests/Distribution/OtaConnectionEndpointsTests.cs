using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaConnectionEndpointsTests
{
    [Fact]
    public async Task CreateConnection_ReturnsCreatedResponse()
    {
        var controller = new OtaConnectionsController(new FakeOtaConnectionService());

        var result = await controller.CreateConnection(Request(), CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result);
        var body = Assert.IsType<OtaApiResponse<OtaConnectionDto>>(created.Value);
        Assert.True(body.Success);
    }

    [Fact]
    public async Task Channels_ReturnsAvailableChannels()
    {
        var controller = new OtaConnectionsController(new FakeOtaConnectionService());

        var result = await controller.Channels(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var channels = Assert.IsAssignableFrom<IReadOnlyList<OtaChannelDto>>(ok.Value);
        Assert.Contains(channels, channel => channel.ChannelCode == "BOOKING_COM");
    }

    private static OtaConnectionSaveRequest Request() => new()
    {
        HotelId = Guid.NewGuid(),
        OtaChannelId = 1,
        ExternalHotelCode = "H100",
        Environment = "Sandbox",
        ConnectionName = "Booking.com Sandbox",
        CredentialReference = "vault://ota/booking",
        Status = "Draft"
    };
}
