using System.Text;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class ExpediaWebhookEndpointsTests
{
    [Fact]
    public async Task Receive_ExpediaWebhook_ForwardsRawPayloadHeadersAndAcknowledges()
    {
        var service = new CapturingExpediaReservationImportService();
        var controller = CreateController(service, """{"eventType":"Create","reservation":{"id":"EXP-1"}}""");
        controller.Request.Headers["X-Expedia-Event-Id"] = "evt-expedia-1";
        controller.Request.Headers["X-Expedia-Signature"] = "signature";

        var result = await controller.Receive("expedia", CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaWebhookReceiveResultDto>(ok.Value);
        Assert.True(body.Accepted);
        Assert.Equal("expedia", service.ChannelCode);
        Assert.Contains("EXP-1", service.RawPayload, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("evt-expedia-1", service.Headers["X-Expedia-Event-Id"]);
    }

    [Fact]
    public async Task Receive_ExpediaDuplicate_ReturnsSafeAcknowledgement()
    {
        var service = new CapturingExpediaReservationImportService
        {
            Result = new OtaWebhookReceiveResultDto
            {
                Accepted = true,
                Duplicate = true,
                Status = "Duplicate",
                Message = "Duplicate Expedia reservation ignored safely.",
                WebhookEventId = Guid.NewGuid(),
                ReservationImportId = Guid.NewGuid()
            }
        };
        var controller = CreateController(service, """{"eventType":"Create","reservation":{"id":"EXP-DUP"}}""");

        var result = await controller.Receive("expedia", CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaWebhookReceiveResultDto>(ok.Value);
        Assert.True(body.Duplicate);
        Assert.Equal("Duplicate", body.Status);
    }

    [Fact]
    public async Task Receive_ExpediaParserFailure_ReturnsBadRequest()
    {
        var service = new CapturingExpediaReservationImportService
        {
            Result = new OtaWebhookReceiveResultDto
            {
                Accepted = false,
                Status = "Failed",
                Message = "Expedia payload could not be parsed."
            }
        };
        var controller = CreateController(service, """{"reservation":""");

        var result = await controller.Receive("expedia", CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var body = Assert.IsType<OtaWebhookReceiveResultDto>(badRequest.Value);
        Assert.False(body.Accepted);
        Assert.Equal("Failed", body.Status);
    }

    [Theory]
    [InlineData("Cancel", "NeedsReview")]
    [InlineData("Modify", "NeedsReview")]
    [InlineData("Cancel", "Processed")]
    [InlineData("Modify", "Processed")]
    public async Task Receive_ExpediaCancellationAndModification_ReturnsProviderOutcome(string action, string status)
    {
        var service = new CapturingExpediaReservationImportService
        {
            Result = new OtaWebhookReceiveResultDto
            {
                Accepted = true,
                Status = status,
                Message = $"Expedia {action} {status}",
                WebhookEventId = Guid.NewGuid(),
                ReservationImportId = Guid.NewGuid()
            }
        };
        var controller = CreateController(service, $$$"""{"eventType":"{{{action}}}","reservation":{"id":"EXP-ACTION-1"}}""");

        var result = await controller.Receive("expedia", CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaWebhookReceiveResultDto>(ok.Value);
        Assert.True(body.Accepted);
        Assert.Equal(status, body.Status);
        Assert.Contains(action, service.RawPayload, StringComparison.OrdinalIgnoreCase);
    }

    private static OtaWebhooksController CreateController(CapturingExpediaReservationImportService service, string payload)
    {
        var controller = new OtaWebhooksController(service);
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(payload));
        controller.ControllerContext = new ControllerContext { HttpContext = context };
        return controller;
    }

    private sealed class CapturingExpediaReservationImportService : IOtaReservationImportService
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
                Message = "Expedia webhook processed.",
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
