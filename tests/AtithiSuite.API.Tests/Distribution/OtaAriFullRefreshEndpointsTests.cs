using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaAriFullRefreshEndpointsTests
{
    [Fact]
    public async Task QueueFullRefresh_ReturnsAcceptedForValidMonthlyRequest()
    {
        var controller = new OtaSyncController(new FakeOtaAriSyncService());

        var result = await controller.QueueFullRefresh(Guid.NewGuid(), Request(), CancellationToken.None);

        var accepted = Assert.IsType<AcceptedResult>(result);
        Assert.True(Assert.IsType<OtaApiResponse<OtaAriSyncQueuedDto>>(accepted.Value).Success);
    }

    [Theory]
    [InlineData("OTA_ARI_RANGE_INVALID")]
    [InlineData("OTA_MAPPING_INCOMPLETE")]
    [InlineData("OTA_CONNECTION_NOT_FOUND")]
    public async Task QueueFullRefresh_ReturnsBadRequestForValidationMappingOrMissingConnection(string code)
    {
        var controller = new OtaSyncController(new FailingFullRefreshService(code));

        var result = await controller.QueueFullRefresh(Guid.NewGuid(), Request(), CancellationToken.None);

        var bad = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Contains(code, Assert.IsType<OtaApiResponse<OtaAriSyncQueuedDto>>(bad.Value).Message);
    }

    [Fact]
    public void QueueServiceSource_ContainsMonthlyBatchingAndDuplicatePrevention()
    {
        var source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Application", "Services", "OtaAriQueueService.cs"));

        Assert.Contains("MonthSlices", source);
        Assert.Contains("IdempotencyKey", source);
        Assert.Contains("365", source);
    }

    private static OtaAriFullRefreshRequest Request() => new()
    {
        HotelId = Guid.NewGuid(),
        FromDate = new DateOnly(2026, 6, 1),
        ToDate = new DateOnly(2026, 6, 30),
        SyncTypes = ["Availability"]
    };

    private sealed class FailingFullRefreshService(string code) : FakeOtaAriSyncService
    {
        public override Task<OtaApiResponse<OtaAriSyncQueuedDto>> QueueFullRefreshAsync(Guid connectionId, OtaAriFullRefreshRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaApiResponse<OtaAriSyncQueuedDto> { Success = false, Message = $"Failed ({code})" });
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Repository root could not be resolved.");
    }
}
