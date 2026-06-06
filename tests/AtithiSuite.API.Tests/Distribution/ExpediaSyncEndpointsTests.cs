using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class ExpediaSyncEndpointsTests
{
    [Fact]
    public async Task QueueAri_AcceptsManualExpediaSyncRequest()
    {
        var service = new CapturingExpediaAriSyncService();
        var controller = new OtaSyncController(service);
        var connectionId = Guid.NewGuid();

        var result = await controller.QueueAri(connectionId, Request(["Availability", "Rate", "Restriction"]), CancellationToken.None);

        var accepted = Assert.IsType<AcceptedResult>(result);
        var body = Assert.IsType<OtaApiResponse<OtaAriSyncQueuedDto>>(accepted.Value);
        Assert.True(body.Success);
        Assert.Equal(connectionId, service.ConnectionId);
        Assert.Contains("Rate", service.ManualRequest!.SyncTypes);
    }

    [Fact]
    public async Task QueueFullRefresh_AcceptsExpediaMonthlyRefreshRequest()
    {
        var service = new CapturingExpediaAriSyncService();
        var controller = new OtaSyncController(service);
        var connectionId = Guid.NewGuid();
        var hotelId = Guid.NewGuid();

        var result = await controller.QueueFullRefresh(connectionId, new OtaAriFullRefreshRequest
        {
            HotelId = hotelId,
            FromDate = new DateOnly(2026, 6, 1),
            ToDate = new DateOnly(2026, 7, 3),
            SyncTypes = ["Availability"]
        }, CancellationToken.None);

        var accepted = Assert.IsType<AcceptedResult>(result);
        var body = Assert.IsType<OtaApiResponse<OtaAriSyncQueuedDto>>(accepted.Value);
        Assert.True(body.Success);
        Assert.Equal(connectionId, service.ConnectionId);
        Assert.Equal(hotelId, service.FullRefreshRequest!.HotelId);
    }

    private static OtaAriSyncRequest Request(IReadOnlyList<string> syncTypes) => new()
    {
        SyncTypes = syncTypes,
        FromDate = new DateOnly(2026, 6, 1),
        ToDate = new DateOnly(2026, 6, 7),
        Reason = "Expedia manual ARI sync"
    };

    private sealed class CapturingExpediaAriSyncService : FakeOtaAriSyncService
    {
        public Guid ConnectionId { get; private set; }
        public OtaAriSyncRequest? ManualRequest { get; private set; }
        public OtaAriFullRefreshRequest? FullRefreshRequest { get; private set; }

        public override Task<OtaApiResponse<OtaAriSyncQueuedDto>> QueueManualAriSyncAsync(Guid connectionId, OtaAriSyncRequest request, Guid actorId, CancellationToken cancellationToken = default)
        {
            ConnectionId = connectionId;
            ManualRequest = request;
            return base.QueueManualAriSyncAsync(connectionId, request, actorId, cancellationToken);
        }

        public override Task<OtaApiResponse<OtaAriSyncQueuedDto>> QueueFullRefreshAsync(Guid connectionId, OtaAriFullRefreshRequest request, Guid actorId, CancellationToken cancellationToken = default)
        {
            ConnectionId = connectionId;
            FullRefreshRequest = request;
            return base.QueueFullRefreshAsync(connectionId, request, actorId, cancellationToken);
        }
    }
}
