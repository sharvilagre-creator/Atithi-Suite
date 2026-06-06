using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaAriSettingsEndpointsTests
{
    [Fact]
    public async Task AriSettings_ReturnsSettingsForKnownConnection()
    {
        var service = new FakeOtaConnectionService();
        var controller = new OtaConnectionsController(service);

        var result = await controller.AriSettings(service.ConnectionId, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.True(Assert.IsType<OtaAriSettingsResponse>(ok.Value).AutoSyncAvailability);
    }

    [Fact]
    public async Task AriSettings_ReturnsNotFoundForMissingConnection()
    {
        var service = new FakeOtaConnectionService { MissingAriSettings = true };
        var controller = new OtaConnectionsController(service);

        var result = await controller.AriSettings(service.ConnectionId, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task UpdateAriSettings_ReturnsBadRequestForValidationOrConflictFailures()
    {
        var service = new FakeOtaConnectionService
        {
            SaveAriSettingsResponse = new OtaApiResponse<OtaAriSettingsResponse>
            {
                Success = false,
                Message = "ARI settings are outside the supported range. (OTA_ARI_SETTINGS_INVALID)"
            }
        };
        var controller = new OtaConnectionsController(service);

        var result = await controller.UpdateAriSettings(service.ConnectionId, new OtaAriSettingsRequest { SyncHorizonDays = 366 }, CancellationToken.None);

        var bad = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Contains("OTA_ARI_SETTINGS_INVALID", Assert.IsType<OtaApiResponse<OtaAriSettingsResponse>>(bad.Value).Message);
    }

    [Fact]
    public void Source_ProtectsAriSettingsWithManagePermission()
    {
        var source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.API", "Controllers", "OtaConnectionsController.cs"));

        Assert.Contains("OtaAriSettingsManage", source);
        Assert.Contains("ari-settings", source);
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Repository root could not be resolved.");
    }
}
