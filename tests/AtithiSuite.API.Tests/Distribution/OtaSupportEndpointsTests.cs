using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaSupportEndpointsTests
{
    [Fact]
    public async Task SupportRoutes_ReturnAuditedResults()
    {
        var service = new FakeOtaSupportActionService();
        var controller = new OtaSupportController(service);
        var connectionId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var request = new OtaSupportActionRequest { Reason = "support", RelatedEntityId = Guid.NewGuid(), ReservationImportId = Guid.NewGuid(), BookingId = Guid.NewGuid() };

        var test = await controller.TestConnection(connectionId, request, CancellationToken.None);
        var fullRefresh = await controller.FullAriRefresh(connectionId, request, CancellationToken.None);
        var retry = await controller.RetryFailedSyncs(connectionId, request, CancellationToken.None);
        var reconcile = await controller.RunReconciliation(connectionId, request, CancellationToken.None);
        var token = await controller.RefreshToken(connectionId, request, CancellationToken.None);
        var bookingImport = await controller.RetryBookingImport(connectionId, request, CancellationToken.None);
        var cancellationImport = await controller.RetryCancellationImport(connectionId, request, CancellationToken.None);
        var modification = await controller.RetryModification(connectionId, request, CancellationToken.None);
        var link = await controller.LinkBooking(connectionId, request, CancellationToken.None);
        var resolved = await controller.MarkIssueResolved(connectionId, request, CancellationToken.None);
        var ignored = await controller.IgnoreIssue(connectionId, request, CancellationToken.None);

        Assert.All(new[] { test, fullRefresh, retry, reconcile, token, bookingImport, cancellationImport, modification, link, resolved, ignored }, result => Assert.IsType<OkObjectResult>(result));
    }

    [Fact]
    public async Task SupportRoute_ReturnsConflictWhenActionFails()
    {
        var controller = new OtaSupportController(new FakeOtaSupportActionService { ReturnConflict = true });

        var result = await controller.RetryFailedSyncs(Guid.NewGuid(), new OtaSupportActionRequest(), CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(result);
    }

    [Theory]
    [InlineData(nameof(OtaSupportController.TestConnection), ProductionPermissions.OtaSupportTestConnection)]
    [InlineData(nameof(OtaSupportController.FullAriRefresh), ProductionPermissions.OtaSupportFullRefresh)]
    [InlineData(nameof(OtaSupportController.RetryFailedSyncs), ProductionPermissions.OtaSupportRetrySync)]
    [InlineData(nameof(OtaSupportController.RunReconciliation), ProductionPermissions.OtaSupportReconciliation)]
    [InlineData(nameof(OtaSupportController.RefreshToken), ProductionPermissions.OtaSupportRefreshToken)]
    public void SupportRoutes_DeclareRequiredPermission(string methodName, string permission)
    {
        var method = typeof(OtaSupportController).GetMethods().Single(item => item.Name == methodName);
        var attribute = method.GetCustomAttributes(typeof(RequirePermissionAttribute), inherit: false).Cast<RequirePermissionAttribute>().Single();

        Assert.Contains(permission, attribute.Policy, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SupportResult_MasksSensitivePayloads()
    {
        var controller = new OtaSupportController(new FakeOtaSupportActionService());

        var result = Assert.IsType<OkObjectResult>(await controller.RefreshToken(Guid.NewGuid(), new OtaSupportActionRequest(), CancellationToken.None));
        var payload = Assert.IsAssignableFrom<OtaApiResponse<OtaSupportActionResultDto>>(result.Value);

        Assert.Contains("***MASKED***", payload.Data!.ResultJson, StringComparison.OrdinalIgnoreCase);
    }
}
