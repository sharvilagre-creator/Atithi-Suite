using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class GoMmtConnectionEndpointsTests
{
    [Fact]
    public async Task GoMmtSettings_ReturnsMaskedSettings()
    {
        var controller = Controller(new FakeGoMmtIntegrationService());

        var result = await controller.GoMmtSettings(Guid.NewGuid(), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var settings = Assert.IsType<GoMmtConnectionSettingsResponse>(ok.Value);
        Assert.Equal("GO_MMT", settings.ChannelCode);
        Assert.Equal("configured", settings.AccessTokenReference);
        Assert.True(settings.EnableMakeMyTrip);
        Assert.True(settings.EnableGoibibo);
    }

    [Fact]
    public async Task GoMmtSettings_ReturnsNotFoundForNonGoMmtConnection()
    {
        var controller = Controller(new FakeGoMmtIntegrationService { SettingsFound = false });

        var result = await controller.GoMmtSettings(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Theory]
    [InlineData(nameof(OtaConnectionsController.GoMmtSettings), ProductionPermissions.GoMmtConnectionManage)]
    [InlineData(nameof(OtaConnectionsController.UpdateGoMmtSettings), ProductionPermissions.GoMmtConnectionManage)]
    [InlineData(nameof(OtaConnectionsController.ValidateGoMmtToken), ProductionPermissions.GoMmtTokenValidate)]
    [InlineData(nameof(OtaConnectionsController.FetchGoMmtProducts), ProductionPermissions.GoMmtProductView)]
    [InlineData(nameof(OtaConnectionsController.PullGoMmtBookings), ProductionPermissions.GoMmtBookingPull)]
    [InlineData(nameof(OtaConnectionsController.PullGoMmtPayments), ProductionPermissions.GoMmtPaymentPull)]
    public void GoMmtConnectionEndpoints_DeclareExpectedPermissions(string actionName, string permission)
    {
        var method = typeof(OtaConnectionsController).GetMethods().Single(item => item.Name == actionName);

        var attribute = method.GetCustomAttributes(typeof(RequirePermissionAttribute), inherit: false)
            .Cast<RequirePermissionAttribute>()
            .Single();

        Assert.Equal(PermissionPolicyProvider.PolicyPrefix + permission, attribute.Policy);
    }

    [Fact]
    public async Task UpdateGoMmtSettings_ReturnsBadRequestWhenServiceRejects()
    {
        var controller = Controller(new FakeGoMmtIntegrationService { SaveSucceeds = false, SaveMessage = "GO_MMT_SETTINGS_CONFLICT" });

        var result = await controller.UpdateGoMmtSettings(Guid.NewGuid(), Request(), CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var body = Assert.IsType<OtaApiResponse<GoMmtConnectionSettingsResponse>>(badRequest.Value);
        Assert.Contains("CONFLICT", body.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidateGoMmtToken_ReturnsMaskedTokenStatus()
    {
        var controller = Controller(new FakeGoMmtIntegrationService());

        var result = await controller.ValidateGoMmtToken(Guid.NewGuid(), new GoMmtTokenValidationRequest { ForceRefresh = true }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaApiResponse<GoMmtTokenValidationResponse>>(ok.Value);
        Assert.Equal("Valid", body.Data!.Status);
        Assert.Equal("configured", body.Data.AccessTokenReference);
        Assert.DoesNotContain("vault://", body.Data.AccessTokenReference, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidateGoMmtToken_ReturnsBadRequestForInvalidReference()
    {
        var controller = Controller(new FakeGoMmtIntegrationService { TokenValid = false });

        var result = await controller.ValidateGoMmtToken(Guid.NewGuid(), new GoMmtTokenValidationRequest(), CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var body = Assert.IsType<OtaApiResponse<GoMmtTokenValidationResponse>>(badRequest.Value);
        Assert.Equal("Invalid", body.Data!.Status);
    }

    [Fact]
    public async Task FetchGoMmtProducts_ReturnsLocalMappingCandidates()
    {
        var controller = Controller(new FakeGoMmtIntegrationService());

        var result = await controller.FetchGoMmtProducts(Guid.NewGuid(), new GoMmtProductFetchRequest(), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaApiResponse<GoMmtProductFetchResponse>>(ok.Value);
        Assert.Single(body.Data!.Rooms);
        Assert.Single(body.Data.RatePlans);
        Assert.Single(body.Data.Packages);
    }

    [Fact]
    public async Task FetchGoMmtProducts_ReturnsBadRequestWhenProviderFetchIsNotSupported()
    {
        var controller = Controller(new FakeGoMmtIntegrationService { ProductFetchSucceeds = false });

        var result = await controller.FetchGoMmtProducts(Guid.NewGuid(), new GoMmtProductFetchRequest(), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    private static OtaConnectionsController Controller(FakeGoMmtIntegrationService service) =>
        new(new FakeOtaConnectionService(), null, null, service);

    private static GoMmtConnectionSettingsRequest Request() => new()
    {
        ProviderMode = "Manual",
        BrandMappingMode = "PayloadBrand",
        ExternalHotelCode = "GOMMT100",
        AccessTokenReference = "vault://go-mmt/token",
        EnableMakeMyTrip = true,
        EnableGoibibo = true,
        ManualGstTrackingEnabled = true
    };
}
