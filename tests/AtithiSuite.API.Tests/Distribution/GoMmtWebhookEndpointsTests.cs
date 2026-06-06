using System.Text;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class GoMmtWebhookEndpointsTests
{
    [Fact]
    public async Task Receive_GoMmtWebhook_ForwardsRawPayloadHeadersAndAcknowledges()
    {
        var service = new CapturingGoMmtReservationImportService();
        var controller = CreateController(service, """{"eventType":"BookingCreated","bookingId":"MMT-1"}""");
        controller.Request.Headers["X-GoMmt-Event-Id"] = "evt-go-mmt-1";
        controller.Request.Headers["X-GoMmt-Signature"] = "signature";

        var result = await controller.Receive("go-mmt", CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaWebhookReceiveResultDto>(ok.Value);
        Assert.True(body.Accepted);
        Assert.Equal("go-mmt", service.ChannelCode);
        Assert.Contains("MMT-1", service.RawPayload, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("evt-go-mmt-1", service.Headers["X-GoMmt-Event-Id"]);
        Assert.Equal("signature", service.Headers["X-GoMmt-Signature"]);
    }

    [Fact]
    public async Task Receive_GoMmtDuplicate_ReturnsSafeAcknowledgement()
    {
        var service = new CapturingGoMmtReservationImportService
        {
            Result = new OtaWebhookReceiveResultDto
            {
                Accepted = true,
                Duplicate = true,
                Status = "Duplicate",
                Message = "Duplicate Go-MMT reservation ignored safely.",
                WebhookEventId = Guid.NewGuid()
            }
        };
        var controller = CreateController(service, """{"eventType":"BookingCreated","bookingId":"MMT-DUP"}""");

        var result = await controller.Receive("go-mmt", CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaWebhookReceiveResultDto>(ok.Value);
        Assert.True(body.Duplicate);
        Assert.Equal("Duplicate", body.Status);
    }

    [Fact]
    public async Task Receive_GoMmtNeedsReview_ReturnsAcknowledgement()
    {
        var service = new CapturingGoMmtReservationImportService
        {
            Result = new OtaWebhookReceiveResultDto
            {
                Accepted = true,
                Status = "NeedsReview",
                Message = "Go-MMT booking requires review.",
                WebhookEventId = Guid.NewGuid(),
                ReservationImportId = Guid.NewGuid(),
                NeedsReviewItemId = Guid.NewGuid()
            }
        };
        var controller = CreateController(service, """{"eventType":"BookingCreated","bookingId":"MMT-REVIEW"}""");

        var result = await controller.Receive("go-mmt", CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaWebhookReceiveResultDto>(ok.Value);
        Assert.True(body.Accepted);
        Assert.Equal("NeedsReview", body.Status);
        Assert.NotNull(body.NeedsReviewItemId);
    }

    [Fact]
    public async Task Receive_GoMmtParserFailure_ReturnsBadRequest()
    {
        var service = new CapturingGoMmtReservationImportService
        {
            Result = new OtaWebhookReceiveResultDto
            {
                Accepted = false,
                Status = "Failed",
                Message = "Go-MMT payload could not be parsed."
            }
        };
        var controller = CreateController(service, """{"bookingId":""");

        var result = await controller.Receive("go-mmt", CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var body = Assert.IsType<OtaWebhookReceiveResultDto>(badRequest.Value);
        Assert.False(body.Accepted);
        Assert.Equal("Failed", body.Status);
    }

    private static OtaWebhooksController CreateController(CapturingGoMmtReservationImportService service, string payload)
    {
        var controller = new OtaWebhooksController(service);
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(payload));
        controller.ControllerContext = new ControllerContext { HttpContext = context };
        return controller;
    }

    private sealed class CapturingGoMmtReservationImportService : IOtaReservationImportService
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
                Message = "Go-MMT webhook processed.",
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
