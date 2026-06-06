using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaModificationSettingsEndpointsTests
{
    [Fact]
    public async Task Get_ReturnsSettingsOrNotFound()
    {
        var service = new FakeOtaConnectionService();
        var controller = new OtaConnectionsController(service);

        var okResult = await controller.ModificationSettings(service.ConnectionId, CancellationToken.None);
        Assert.IsType<OkObjectResult>(okResult);

        service.MissingModificationSettings = true;
        var missing = await controller.ModificationSettings(service.ConnectionId, CancellationToken.None);
        Assert.IsType<NotFoundResult>(missing);
    }

    [Fact]
    public async Task Update_ReturnsOkForValidSettingsAndBadRequestForValidationOrConflict()
    {
        var service = new FakeOtaConnectionService();
        var controller = new OtaConnectionsController(service);

        var okResult = await controller.UpdateModificationSettings(service.ConnectionId, Request(), CancellationToken.None);
        Assert.IsType<OkObjectResult>(okResult);

        service.SaveModificationSettingsResponse = Failure("Modification price tolerance is outside the supported range. (OTA_MODIFICATION_SETTINGS_INVALID)");
        var invalid = await controller.UpdateModificationSettings(service.ConnectionId, Request(amount: -1), CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(invalid);

        service.SaveModificationSettingsResponse = Failure("OTA modification settings were changed by another user. (OTA_MODIFICATION_SETTINGS_CONFLICT)");
        var conflict = await controller.UpdateModificationSettings(service.ConnectionId, Request(rowVersion: "stale"), CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(conflict);
    }

    [Fact]
    public async Task Update_ReturnsBadRequestWhenConnectionIsMissing()
    {
        var service = new FakeOtaConnectionService
        {
            SaveModificationSettingsResponse = Failure("OTA connection was not found. (OTA_CONNECTION_NOT_FOUND)")
        };
        var controller = new OtaConnectionsController(service);

        var result = await controller.UpdateModificationSettings(Guid.NewGuid(), Request(), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    private static OtaModificationSettingsRequest Request(decimal? amount = null, string? rowVersion = null) => new()
    {
        AutoApplyLowRiskModifications = true,
        AutoApplyMediumRiskModifications = false,
        AutoApplyHighRiskModifications = false,
        ModificationPriceToleranceAmount = amount,
        ModificationPriceTolerancePercentage = 0,
        RequireApprovalForDateChange = true,
        RequireApprovalForRoomTypeChange = true,
        RequireApprovalForPriceChange = true,
        RequireApprovalForCheckedInBooking = true,
        RowVersion = rowVersion
    };

    private static OtaApiResponse<OtaModificationSettingsResponse> Failure(string message) => new()
    {
        Success = false,
        Message = message
    };
}
