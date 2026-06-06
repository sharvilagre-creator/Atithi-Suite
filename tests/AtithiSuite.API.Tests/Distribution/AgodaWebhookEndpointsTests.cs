using System.Text;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class AgodaWebhookEndpointsTests
{
    [Fact]
    public async Task Receive_AgodaWebhook_ForwardsRawPayloadHeadersAndAcknowledges()
    {
        var service = new CapturingAgodaReservationImportService();
        var controller = CreateController(service, """{"eventType":"Create","reservation":{"id":"AGD-1"}}""");
        controller.Request.Headers["X-Agoda-Event-Id"] = "evt-agoda-1";
        controller.Request.Headers["X-Agoda-Hotel-Code"] = "AGH100";

        var result = await controller.Receive("agoda", CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaWebhookReceiveResultDto>(ok.Value);
        Assert.True(body.Accepted);
        Assert.Equal("agoda", service.ChannelCode);
        Assert.Contains("AGD-1", service.RawPayload, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("evt-agoda-1", service.Headers["X-Agoda-Event-Id"]);
    }

    [Fact]
    public async Task Receive_AgodaDuplicate_ReturnsSafeAcknowledgement()
    {
        var service = new CapturingAgodaReservationImportService
        {
            Result = new OtaWebhookReceiveResultDto
            {
                Accepted = true,
                Duplicate = true,
                Status = "Duplicate",
                Message = "Duplicate Agoda reservation ignored safely.",
                WebhookEventId = Guid.NewGuid(),
                ReservationImportId = Guid.NewGuid()
            }
        };
        var controller = CreateController(service, """{"eventType":"Create","reservation":{"id":"AGD-DUP"}}""");

        var result = await controller.Receive("agoda", CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaWebhookReceiveResultDto>(ok.Value);
        Assert.True(body.Duplicate);
        Assert.Equal("Duplicate", body.Status);
    }

    [Theory]
    [InlineData("Cancel", "AGODA_CANCELLATION_BOOKING_NOT_FOUND")]
    [InlineData("Modify", "AGODA_MODIFICATION_UNSUPPORTED")]
    public async Task Receive_AgodaCancellationOrUnsupportedModification_CanBeAcceptedForReview(string eventType, string code)
    {
        var service = new CapturingAgodaReservationImportService
        {
            Result = new OtaWebhookReceiveResultDto
            {
                Accepted = true,
                Status = "NeedsReview",
                Message = code,
                WebhookEventId = Guid.NewGuid(),
                ReservationImportId = Guid.NewGuid()
            }
        };
        var controller = CreateController(service, "{\"eventType\":\"" + eventType + "\",\"reservation\":{\"id\":\"AGD-2\"}}");

        var result = await controller.Receive("agoda", CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaWebhookReceiveResultDto>(ok.Value);
        Assert.Equal("NeedsReview", body.Status);
        Assert.Contains(code, body.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Receive_AgodaParserError_ReturnsBadRequestWhenNotAccepted()
    {
        var service = new CapturingAgodaReservationImportService
        {
            Result = new OtaWebhookReceiveResultDto
            {
                Accepted = false,
                Status = "Failed",
                Message = "AGODA_BOOKING_PARSE_FAILED"
            }
        };
        var controller = CreateController(service, """{"bad":true}""");

        var result = await controller.Receive("agoda", CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var body = Assert.IsType<OtaWebhookReceiveResultDto>(badRequest.Value);
        Assert.False(body.Accepted);
        Assert.Equal("Failed", body.Status);
    }

    private static OtaWebhooksController CreateController(CapturingAgodaReservationImportService service, string payload)
    {
        var controller = new OtaWebhooksController(service);
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(payload));
        controller.ControllerContext = new ControllerContext { HttpContext = context };
        return controller;
    }

    private sealed class CapturingAgodaReservationImportService : IOtaReservationImportService
    {
        public string ChannelCode { get; private set; } = string.Empty;
        public string RawPayload { get; private set; } = string.Empty;
        public IReadOnlyDictionary<string, string> Headers { get; private set; } = new Dictionary<string, string>();
        public OtaWebhookReceiveResultDto? Result { get; set; }

        public Task<OtaWebhookReceiveResultDto> ReceiveWebhookAsync(string channelCode, string rawPayload, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken = default)
        {
            ChannelCode = channelCode;
            RawPayload = rawPayload;
            Headers = headers;
            return Task.FromResult(Result ?? new OtaWebhookReceiveResultDto
            {
                Accepted = true,
                Status = "Processed",
                Message = "Agoda webhook processed.",
                WebhookEventId = Guid.NewGuid(),
                ReservationImportId = Guid.NewGuid()
            });
        }

        public Task<OtaPagedResult<OtaReservationImportDto>> ListImportsAsync(OtaListQueryDto query, bool includeRawPayload = false, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaReservationImportDto?> GetImportAsync(Guid importId, bool includeRawPayload, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<OtaReservationImportDto>> RetryImportAsync(Guid importId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<OtaReservationImportDto>> ResolveImportAsync(Guid importId, OtaNeedsReviewResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
