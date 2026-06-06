using AtithiSuite.API.Controllers;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class ExpediaConnectionEndpointsTests
{
    [Fact]
    public async Task ExpediaSettings_ReturnsSettings()
    {
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), null, new FakeExpediaIntegrationService());

        var result = await controller.ExpediaSettings(Guid.NewGuid(), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var settings = Assert.IsType<ExpediaConnectionSettingsResponse>(ok.Value);
        Assert.Equal("EXPEDIA", settings.ChannelCode);
        Assert.Equal("configured", settings.CredentialReference);
        Assert.True(settings.CredentialStatus.CredentialReferenceConfigured);
    }

    [Fact]
    public async Task ExpediaSettings_ReturnsNotFoundWhenConnectionIsNotExpedia()
    {
        var service = new FakeExpediaIntegrationService { SettingsFound = false };
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), null, service);

        var result = await controller.ExpediaSettings(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Theory]
    [InlineData(nameof(OtaConnectionsController.ExpediaSettings), ProductionPermissions.ExpediaConnectionManage)]
    [InlineData(nameof(OtaConnectionsController.UpdateExpediaSettings), ProductionPermissions.ExpediaConnectionManage)]
    [InlineData(nameof(OtaConnectionsController.FetchExpediaProducts), ProductionPermissions.ExpediaProductView)]
    [InlineData(nameof(OtaConnectionsController.PullExpediaReservations), ProductionPermissions.ExpediaReservationPull)]
    [InlineData(nameof(OtaConnectionsController.ConfirmExpediaReservation), ProductionPermissions.ExpediaConfirmationManage)]
    public void ExpediaEndpoints_DeclareExpectedPermissions(string actionName, string permission)
    {
        var method = typeof(OtaConnectionsController).GetMethods().Single(item => item.Name == actionName);

        var attribute = method.GetCustomAttributes(typeof(RequirePermissionAttribute), inherit: false)
            .Cast<RequirePermissionAttribute>()
            .Single();

        Assert.Equal(PermissionPolicyProvider.PolicyPrefix + permission, attribute.Policy);
    }

    [Fact]
    public async Task UpdateExpediaSettings_ReturnsBadRequestWhenServiceRejects()
    {
        var service = new FakeExpediaIntegrationService { SaveSucceeds = false, SaveMessage = "Row version conflict" };
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), null, service);

        var result = await controller.UpdateExpediaSettings(Guid.NewGuid(), Request(), CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var body = Assert.IsType<OtaApiResponse<ExpediaConnectionSettingsResponse>>(badRequest.Value);
        Assert.Contains("Row version", body.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("EXPEDIA_CREDENTIAL_MISSING", "Missing credential reference")]
    [InlineData("EXPEDIA_PROVIDER_MODE_REQUIRED", "Missing provider mode")]
    public async Task TestConnection_ReturnsExpediaReadinessFailures(string errorCode, string message)
    {
        var service = new FakeOtaConnectionService
        {
            TestConnectionResult = new OtaProviderTestConnectionResultDto
            {
                Success = false,
                Status = "NotReady",
                ErrorCode = errorCode,
                Message = message
            }
        };
        var controller = new OtaConnectionsController(service, null, new FakeExpediaIntegrationService());

        var result = await controller.TestConnection(service.ConnectionId, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaProviderTestConnectionResultDto>(ok.Value);
        Assert.False(body.Success);
        Assert.Equal(errorCode, body.ErrorCode);
    }

    [Fact]
    public async Task TestConnection_ReturnsExpediaSandboxReadyWithoutSecrets()
    {
        var service = new FakeOtaConnectionService
        {
            TestConnectionResult = new OtaProviderTestConnectionResultDto
            {
                Success = true,
                Status = "Ready",
                ProviderCorrelationId = "expedia-ready-1",
                Message = "Sandbox ready; credentials configured."
            }
        };
        var controller = new OtaConnectionsController(service, null, new FakeExpediaIntegrationService());

        var result = await controller.TestConnection(service.ConnectionId, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaProviderTestConnectionResultDto>(ok.Value);
        Assert.True(body.Success);
        Assert.Equal("Ready", body.Status);
        Assert.DoesNotContain("vault://", body.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task FetchExpediaProducts_ReturnsOk()
    {
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), null, new FakeExpediaIntegrationService());

        var result = await controller.FetchExpediaProducts(Guid.NewGuid(), new ExpediaProductFetchRequest(), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaApiResponse<ExpediaProductFetchResponse>>(ok.Value);
        Assert.Single(body.Data!.Items);
    }

    [Fact]
    public async Task FetchExpediaProducts_ReturnsBadRequestWhenProductApiDisabled()
    {
        var service = new FakeExpediaIntegrationService { ProductFetchSucceeds = false };
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), null, service);

        var result = await controller.FetchExpediaProducts(Guid.NewGuid(), new ExpediaProductFetchRequest(), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task PullExpediaReservations_ReturnsAccepted()
    {
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), null, new FakeExpediaIntegrationService());

        var result = await controller.PullExpediaReservations(Guid.NewGuid(), new ExpediaReservationPullRequest
        {
            FromUtc = DateTime.UtcNow.AddHours(-1),
            ToUtc = DateTime.UtcNow
        }, CancellationToken.None);

        var accepted = Assert.IsType<AcceptedResult>(result);
        var body = Assert.IsType<OtaApiResponse<ExpediaReservationPullResponse>>(accepted.Value);
        Assert.Equal(1, body.Data!.FetchedCount);
    }

    [Theory]
    [InlineData("EXPEDIA_PULL_WINDOW_INVALID")]
    [InlineData("EXPEDIA_BOOKING_IMPORT_DISABLED")]
    public async Task PullExpediaReservations_ReturnsBadRequestForInvalidWindowOrDisabledImport(string errorMessage)
    {
        var service = new FakeExpediaIntegrationService { PullSucceeds = false, PullMessage = errorMessage };
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), null, service);

        var result = await controller.PullExpediaReservations(Guid.NewGuid(), new ExpediaReservationPullRequest
        {
            FromUtc = DateTime.UtcNow,
            ToUtc = DateTime.UtcNow.AddHours(-2)
        }, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var body = Assert.IsType<OtaApiResponse<ExpediaReservationPullResponse>>(badRequest.Value);
        Assert.Equal(errorMessage, body.Message);
    }

    [Fact]
    public async Task PullExpediaReservations_ReturnsDuplicateSummary()
    {
        var service = new FakeExpediaIntegrationService { FetchedCount = 0, DuplicateCount = 2 };
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), null, service);

        var result = await controller.PullExpediaReservations(Guid.NewGuid(), new ExpediaReservationPullRequest
        {
            FromUtc = DateTime.UtcNow.AddHours(-2),
            ToUtc = DateTime.UtcNow
        }, CancellationToken.None);

        var accepted = Assert.IsType<AcceptedResult>(result);
        var body = Assert.IsType<OtaApiResponse<ExpediaReservationPullResponse>>(accepted.Value);
        Assert.Equal(2, body.Data!.DuplicateCount);
    }

    [Fact]
    public async Task ConfirmExpediaReservation_ReturnsOk()
    {
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), null, new FakeExpediaIntegrationService());

        var result = await controller.ConfirmExpediaReservation(Guid.NewGuid(), new ExpediaReservationConfirmationRequest(), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaApiResponse<ExpediaReservationConfirmationResponse>>(ok.Value);
        Assert.Equal("Confirmed", body.Data!.ProviderConfirmationStatus);
    }

    [Theory]
    [InlineData("NotRequired")]
    [InlineData("Failed")]
    [InlineData("Retrying")]
    public async Task ConfirmExpediaReservation_ReturnsExpectedNonConfirmedStates(string status)
    {
        var service = new FakeExpediaIntegrationService { ConfirmationStatus = status, ConfirmationMessage = status };
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), null, service);

        var result = await controller.ConfirmExpediaReservation(Guid.NewGuid(), new ExpediaReservationConfirmationRequest
        {
            ConfirmationStatus = status
        }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaApiResponse<ExpediaReservationConfirmationResponse>>(ok.Value);
        Assert.Equal(status, body.Data!.ProviderConfirmationStatus);
    }

    [Theory]
    [InlineData("EXPEDIA_CONFIRMATION_CONFLICT")]
    [InlineData("EXPEDIA_CONFIRMATION_FAILED")]
    public async Task ConfirmExpediaReservation_ReturnsBadRequestForConflictOrFailure(string message)
    {
        var service = new FakeExpediaIntegrationService { ConfirmSucceeds = false, ConfirmationMessage = message };
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), null, service);

        var result = await controller.ConfirmExpediaReservation(Guid.NewGuid(), new ExpediaReservationConfirmationRequest(), CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var body = Assert.IsType<OtaApiResponse<ExpediaReservationConfirmationResponse>>(badRequest.Value);
        Assert.Equal(message, body.Message);
    }

    [Fact]
    public async Task ExpediaHealth_ReturnsHealthPage()
    {
        var controller = new OtaErrorCenterController(
            new FakeOtaErrorCenterService(),
            new FakeOtaReconciliationService(),
            null,
            new FakeExpediaIntegrationService());

        var result = await controller.ExpediaHealth(new OtaListQueryDto(), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var page = Assert.IsType<ExpediaHealthPage>(ok.Value);
        var item = Assert.Single(page.Items);
        Assert.Equal("EXPEDIA_CONNECT", item.ProviderMode);
        Assert.Equal("Configured", item.CredentialStatus);
    }

    private static ExpediaConnectionSettingsRequest Request() => new()
    {
        ProviderMode = "EXPEDIA_CONNECT",
        ReservationManagementMode = "BookingNotification",
        ExternalHotelCode = "EXP100",
        CredentialReference = "vault://expedia/credentials",
        BookingPollingIntervalMinutes = 5
    };
}
