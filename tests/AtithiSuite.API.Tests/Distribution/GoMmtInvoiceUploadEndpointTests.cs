using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class GoMmtInvoiceUploadEndpointTests
{
    [Fact]
    public async Task InvoiceUploads_ReturnsSearchPage()
    {
        var controller = new GoMmtOtaController(new FakeGoMmtIntegrationService());

        var result = await controller.InvoiceUploads(new OtaListQueryDto { Status = "Pending", Search = "GI" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var page = Assert.IsType<GoMmtInvoiceUploadPage>(ok.Value);
        var item = Assert.Single(page.Items);
        Assert.Equal("GOIBIBO", item.BrandCode);
        Assert.Equal("Pending", item.UploadStatus);
    }

    [Fact]
    public async Task UploadInvoice_ReturnsUpdatedRecord()
    {
        var controller = new GoMmtOtaController(new FakeGoMmtIntegrationService());

        var result = await controller.UploadInvoice(Guid.NewGuid(), new GoMmtInvoiceUploadRequest { Action = "Upload", InvoiceFileReference = "invoice.pdf" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaApiResponse<GoMmtInvoiceUploadRecordDto>>(ok.Value);
        Assert.Equal("Uploaded", body.Data!.UploadStatus);
    }

    [Fact]
    public async Task UploadInvoice_ReturnsBadRequestWhenServiceRejects()
    {
        var controller = new GoMmtOtaController(new FakeGoMmtIntegrationService { InvoiceActionSucceeds = false });

        var result = await controller.UploadInvoice(Guid.NewGuid(), new GoMmtInvoiceUploadRequest { Action = "Upload" }, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Theory]
    [InlineData(nameof(GoMmtOtaController.InvoiceUploads))]
    [InlineData(nameof(GoMmtOtaController.UploadInvoice))]
    public void GoMmtInvoiceEndpoints_DeclareExpectedPermission(string actionName)
    {
        var method = typeof(GoMmtOtaController).GetMethods().Single(item => item.Name == actionName);

        var attribute = method.GetCustomAttributes(typeof(RequirePermissionAttribute), inherit: false)
            .Cast<RequirePermissionAttribute>()
            .Single();

        Assert.Equal(PermissionPolicyProvider.PolicyPrefix + ProductionPermissions.GoMmtInvoiceManage, attribute.Policy);
    }
}
