using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaAriMonitorEndpointsTests
{
    [Fact]
    public async Task QueueLogsMatrixAndReconciliationRoutesReturnData()
    {
        var controller = new OtaAriMonitorController(new FakeOtaAriSyncService(), new FakeValidationService(), new FakeOtaReconciliationService());

        var queue = await controller.Queue(new OtaListQueryDto(), CancellationToken.None);
        var logs = await controller.Logs(new OtaListQueryDto(), CancellationToken.None);
        var matrix = await controller.Matrix(new OtaAriMatrixQueryDto { FromDate = new DateOnly(2026, 6, 1), ToDate = new DateOnly(2026, 6, 1) }, CancellationToken.None);
        var reconcile = await controller.Reconcile(new OtaAriReconciliationRequest { HotelId = Guid.NewGuid(), ConnectionId = Guid.NewGuid(), FromDate = new DateOnly(2026, 6, 1), ToDate = new DateOnly(2026, 6, 1) }, CancellationToken.None);

        Assert.Single(queue.Items);
        Assert.Single(logs.Items);
        Assert.Single(matrix);
        Assert.IsType<AcceptedResult>(reconcile);
    }

    [Fact]
    public async Task RetryCancelAndValidationResolveReturnExpectedStatusCodes()
    {
        var controller = new OtaAriMonitorController(new FakeOtaAriSyncService(), new FakeValidationService(), new FakeOtaReconciliationService());

        var retry = await controller.Retry(Guid.NewGuid(), new OtaAriRetryRequest(), CancellationToken.None);
        var cancel = await controller.Cancel(Guid.NewGuid(), CancellationToken.None);
        var resolved = await controller.ResolveValidationError(Guid.NewGuid(), new OtaAriValidationResolutionRequest { ResolutionStatus = "Resolved" }, CancellationToken.None);

        Assert.IsType<AcceptedResult>(retry);
        Assert.IsType<OkObjectResult>(cancel);
        Assert.IsType<OkObjectResult>(resolved);
    }

    [Fact]
    public async Task QueueItem_ReturnsNotFoundWhenMissing()
    {
        var controller = new OtaAriMonitorController(new MissingQueueSyncService(), new FakeValidationService(), new FakeOtaReconciliationService());

        var result = await controller.QueueItem(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    private sealed class FakeValidationService : IOtaAriValidationService
    {
        public Task<IReadOnlyList<AtithiSuite.Core.Interfaces.OtaAriValidationErrorRecord>> ValidateAsync(AtithiSuite.Core.Interfaces.OtaHotelConnectionRecord connection, AtithiSuite.Core.Interfaces.OtaAriUpdateRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AtithiSuite.Core.Interfaces.OtaAriValidationErrorRecord>>([]);

        public Task<OtaPagedResult<OtaAriValidationErrorDto>> ListValidationErrorsAsync(AtithiSuite.Core.Interfaces.OtaAriValidationErrorQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaPagedResult<OtaAriValidationErrorDto> { Items = [new() { ValidationErrorId = Guid.NewGuid(), ErrorCode = "OTA_ARI_RATE_MISSING" }], TotalCount = 1 });

        public Task<OtaAriValidationErrorDto?> ResolveAsync(Guid validationErrorId, OtaAriValidationResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult<OtaAriValidationErrorDto?>(new OtaAriValidationErrorDto { ValidationErrorId = validationErrorId, ResolutionStatus = request.ResolutionStatus });
    }

    private sealed class MissingQueueSyncService : FakeOtaAriSyncService
    {
        public override Task<OtaSyncQueueItemDto?> GetQueueItemAsync(Guid queueId, CancellationToken cancellationToken = default) =>
            Task.FromResult<OtaSyncQueueItemDto?>(null);
    }
}
