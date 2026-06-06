using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class GoMmtReservationImportEndpointTests
{
    [Fact]
    public async Task ReservationImport_WithoutRawPayloadPermission_ReturnsMaskedGoMmtImport()
    {
        var service = new CapturingReservationImportService();
        var controller = Controller(service, User("Staff"));

        var result = await controller.ReservationImport(Guid.NewGuid(), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<OtaReservationImportDto>(ok.Value);
        Assert.False(service.IncludeRawPayload);
        Assert.Null(dto.RawPayloadJson);
        Assert.Null(dto.NormalizedPayloadJson);
        Assert.Null(dto.GoMmtRawPaymentJson);
        Assert.Equal("Paid", dto.GoMmtPaymentStatus);
        Assert.Equal("MAKEMYTRIP", dto.OtaBookingBrandCode);
    }

    [Fact]
    public async Task ReservationImport_WithRawPayloadPermission_ReturnsSafeGoMmtPayloadSummary()
    {
        var service = new CapturingReservationImportService();
        var controller = Controller(service, User("Manager", ProductionPermissions.OtaRawPayloadView));

        var result = await controller.ReservationImport(Guid.NewGuid(), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<OtaReservationImportDto>(ok.Value);
        Assert.True(service.IncludeRawPayload);
        Assert.Contains("bookingId", dto.RawPayloadJson, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("***", dto.GoMmtRawPaymentJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("4111111111111111", dto.GoMmtRawPaymentJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReservationImports_ListPassesRawPayloadPermissionFlag()
    {
        var service = new CapturingReservationImportService();
        var controller = Controller(service, User("Admin"));

        var result = await controller.ReservationImports(new OtaListQueryDto { OtaChannelId = 4 }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var page = Assert.IsType<OtaPagedResult<OtaReservationImportDto>>(ok.Value);
        Assert.True(service.IncludeRawPayload);
        Assert.Single(page.Items);
    }

    private static OtaReservationImportsController Controller(CapturingReservationImportService service, ClaimsPrincipal user)
    {
        var controller = new OtaReservationImportsController(service, new NoopNeedsReviewService());
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };
        return controller;
    }

    private static ClaimsPrincipal User(string role, string? permission = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Role, role)
        };
        if (!string.IsNullOrWhiteSpace(permission))
        {
            claims.Add(new Claim("permission", permission));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
    }

    private sealed class CapturingReservationImportService : IOtaReservationImportService
    {
        public bool IncludeRawPayload { get; private set; }

        public Task<OtaWebhookReceiveResultDto> ReceiveWebhookAsync(string channelCode, string rawPayload, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        public Task<OtaPagedResult<OtaReservationImportDto>> ListImportsAsync(OtaListQueryDto query, bool includeRawPayload = false, CancellationToken cancellationToken = default)
        {
            IncludeRawPayload = includeRawPayload;
            return Task.FromResult(new OtaPagedResult<OtaReservationImportDto>
            {
                Items = [Import(includeRawPayload)],
                TotalCount = 1,
                Page = 1,
                PageSize = 25
            });
        }

        public Task<OtaReservationImportDto?> GetImportAsync(Guid importId, bool includeRawPayload, CancellationToken cancellationToken = default)
        {
            IncludeRawPayload = includeRawPayload;
            return Task.FromResult<OtaReservationImportDto?>(Import(includeRawPayload));
        }

        public Task<OtaApiResponse<OtaReservationImportDto>> RetryImportAsync(Guid importId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<OtaReservationImportDto>> ResolveImportAsync(Guid importId, OtaNeedsReviewResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        private static OtaReservationImportDto Import(bool includeRawPayload) => new()
        {
            OtaReservationImportId = Guid.NewGuid(),
            OtaConnectionId = Guid.NewGuid(),
            HotelId = Guid.NewGuid(),
            OtaChannelId = 4,
            ChannelCode = "GO_MMT",
            ExternalReservationId = "MMT-RAW-1",
            OtaBookingBrandCode = "MAKEMYTRIP",
            GoMmtPaymentStatus = "Paid",
            GoMmtCustomerPaymentStatus = "Captured",
            GoMmtInvoiceStatus = "Pending",
            PaymentCollectType = "OTACollect",
            ImportStatus = "Processed",
            RawPayloadJson = includeRawPayload ? """{"bookingId":"MMT-RAW-1","guestName":"Ada"}""" : null,
            NormalizedPayloadJson = includeRawPayload ? """{"externalReservationId":"MMT-RAW-1"}""" : null,
            GoMmtRawPaymentJson = includeRawPayload ? """{"cardNumber":"***","token":"***"}""" : null
        };
    }

    private sealed class NoopNeedsReviewService : IOtaNeedsReviewService
    {
        public Task<OtaPagedResult<OtaNeedsReviewItemDto>> ListAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaPagedResult<OtaNeedsReviewItemDto>());

        public Task<OtaApiResponse<OtaNeedsReviewItemDto>> ResolveAsync(Guid needsReviewItemId, OtaNeedsReviewResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaApiResponse<OtaNeedsReviewItemDto> { Success = true });
    }
}
