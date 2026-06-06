using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaMappingEndpointsTests
{
    [Fact]
    public async Task SaveRoomMappings_UpsertsBatch()
    {
        var controller = new OtaMappingsController(new FakeOtaConnectionService());

        var result = await controller.SaveRoomMappings(Guid.NewGuid(), new OtaRoomMappingBatchRequest
        {
            Mappings = [new() { ExternalRoomTypeCode = "DLX", RoomTypeId = Guid.NewGuid(), IsActive = true }]
        }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.True(Assert.IsType<OtaApiResponse<IReadOnlyList<OtaRoomTypeMappingDto>>>(ok.Value).Success);
    }

    [Fact]
    public async Task SaveRateMappings_UpsertsBatch()
    {
        var controller = new OtaMappingsController(new FakeOtaConnectionService());

        var result = await controller.SaveRateMappings(Guid.NewGuid(), new OtaRateMappingBatchRequest
        {
            Mappings = [new() { ExternalRatePlanCode = "BAR", RatePlanId = Guid.NewGuid(), IsActive = true }]
        }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.True(Assert.IsType<OtaApiResponse<IReadOnlyList<OtaRatePlanMappingDto>>>(ok.Value).Success);
    }
}
