using System.Text;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaWebhookEndpointsTests
{
    [Fact]
    public async Task Receive_StoresRawPayloadAndAcknowledgesWebhook()
    {
        var controller = new OtaWebhooksController(new FakeOtaReservationImportService());
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("""{"reservation":{"id":"res-1"}}"""));
        context.Request.Headers["X-Booking-Event-Id"] = "evt-1";
        controller.ControllerContext = new ControllerContext { HttpContext = context };

        var result = await controller.Receive("booking-com", CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaWebhookReceiveResultDto>(ok.Value);
        Assert.True(body.Accepted);
    }

    [Theory]
    [InlineData("Received", true, typeof(OkObjectResult))]
    [InlineData("Parsed", true, typeof(OkObjectResult))]
    [InlineData("Matched", true, typeof(OkObjectResult))]
    [InlineData("Duplicate", true, typeof(OkObjectResult))]
    [InlineData("Ignored", true, typeof(OkObjectResult))]
    [InlineData("Failed", false, typeof(BadRequestObjectResult))]
    public async Task Receive_ReturnsModificationImportStatusValues(string status, bool accepted, Type resultType)
    {
        var service = new FakeOtaReservationImportService
        {
            WebhookResult = new OtaWebhookReceiveResultDto
            {
                Accepted = accepted,
                Duplicate = status == "Duplicate",
                Status = status,
                Message = status,
                WebhookEventId = Guid.NewGuid(),
                ReservationImportId = Guid.NewGuid()
            }
        };
        var controller = new OtaWebhooksController(service);
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("""{"reservation":{"id":"res-1","action":"Modify"}}"""));
        controller.ControllerContext = new ControllerContext { HttpContext = context };

        var result = await controller.Receive("booking-com", CancellationToken.None);

        Assert.IsType(resultType, result);
        var body = Assert.IsType<OtaWebhookReceiveResultDto>(((ObjectResult)result).Value);
        Assert.Equal(status, body.Status);
    }
}
