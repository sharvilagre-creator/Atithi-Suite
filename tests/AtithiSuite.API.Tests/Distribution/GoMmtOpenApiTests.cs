using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class GoMmtOpenApiTests
{
    private static readonly string Contract = File.ReadAllText(Path.Combine(
        RepoRoot(),
        "specs",
        "040-direct-ota-integration",
        "contracts",
        "go-mmt-adapter-integration.openapi.yaml"));

    [Theory]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/go-mmt-settings")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/go-mmt-token/validate")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/go-mmt-products/fetch")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/go-mmt-ari/sync")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/go-mmt-bookings/pull")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/go-mmt-payments/pull")]
    [InlineData("/api/v1/admin/ota/go-mmt/health")]
    [InlineData("/api/v1/admin/ota/go-mmt/settlements")]
    [InlineData("/api/v1/admin/ota/go-mmt/invoice-uploads")]
    [InlineData("/api/v1/public/ota/webhooks/go-mmt")]
    public void Contract_ContainsGoMmtPaths(string path)
    {
        Assert.Contains(path, Contract, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("GoMmtConnectionSettingsRequest")]
    [InlineData("GoMmtTokenValidationResponse")]
    [InlineData("GoMmtProductFetchResponse")]
    [InlineData("GoMmtAriSyncRequest")]
    [InlineData("GoMmtBookingPullResponse")]
    [InlineData("GoMmtSettlementRecord")]
    [InlineData("GoMmtInvoiceUploadRecord")]
    public void Contract_ContainsGoMmtSchemas(string schema)
    {
        Assert.Contains(schema, Contract, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("GO_MMT_API_NOT_APPROVED")]
    [InlineData("GO_MMT_ROOM_MAPPING_MISSING")]
    [InlineData("GO_MMT_RATE_MAPPING_MISSING")]
    [InlineData("GO_MMT_PACKAGE_MAPPING_MISSING")]
    [InlineData("GO_MMT_ARI_REJECTED")]
    [InlineData("GO_MMT_ARI_PARTIAL_SUCCESS")]
    [InlineData("GO_MMT_MODIFICATION_NEEDS_REVIEW")]
    [InlineData("GO_MMT_GST_INVOICE_UPLOAD_FAILED")]
    public void Contract_ContainsGoMmtErrorCodes(string code)
    {
        Assert.Contains(code, Contract, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("raw payment details")]
    [InlineData("never be returned in API responses")]
    [InlineData("Public webhook endpoints must validate")]
    [InlineData("GoMmtAriSyncResponse")]
    [InlineData("GoMmtHealthPage")]
    [InlineData("GoMmtHealthItem")]
    [InlineData("GoMmtSettlementRecord")]
    [InlineData("GoMmtInvoiceUploadRecord")]
    public void Contract_DocumentsMobileSafeAndOperationalSchemas(string text)
    {
        Assert.Contains(text, Contract, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(typeof(GoMmtOtaController), nameof(GoMmtOtaController.Health), typeof(GoMmtHealthPage), StatusCodes.Status200OK)]
    [InlineData(typeof(GoMmtOtaController), nameof(GoMmtOtaController.Settlements), typeof(GoMmtSettlementPage), StatusCodes.Status200OK)]
    [InlineData(typeof(GoMmtOtaController), nameof(GoMmtOtaController.InvoiceUploads), typeof(GoMmtInvoiceUploadPage), StatusCodes.Status200OK)]
    [InlineData(typeof(OtaErrorCenterController), nameof(OtaErrorCenterController.Errors), typeof(OtaPagedResult<OtaErrorLogDto>), StatusCodes.Status200OK)]
    [InlineData(typeof(OtaErrorCenterController), nameof(OtaErrorCenterController.Error), typeof(OtaErrorLogDto), StatusCodes.Status200OK)]
    [InlineData(typeof(OtaWebhooksController), nameof(OtaWebhooksController.Receive), typeof(OtaWebhookReceiveResultDto), StatusCodes.Status200OK)]
    public void LiveControllers_DeclareGoMmtOperationalAndSafeResponseSchemas(Type controller, string actionName, Type responseType, int statusCode)
    {
        var action = controller.GetMethods().Single(method => method.Name == actionName);

        Assert.Contains(action.GetCustomAttributes(typeof(ProducesResponseTypeAttribute), inherit: true).Cast<ProducesResponseTypeAttribute>(),
            attribute => attribute.Type == responseType && attribute.StatusCode == statusCode);
    }

    [Theory]
    [InlineData(nameof(GoMmtOtaController.ReconcileSettlement), typeof(OtaApiResponse<GoMmtSettlementRecordDto>))]
    [InlineData(nameof(GoMmtOtaController.UploadInvoice), typeof(OtaApiResponse<GoMmtInvoiceUploadRecordDto>))]
    public void LiveGoMmtActions_DeclareMutationResponseSchemas(string actionName, Type responseType)
    {
        var action = typeof(GoMmtOtaController).GetMethods().Single(method => method.Name == actionName);

        Assert.Contains(action.GetCustomAttributes(typeof(ProducesResponseTypeAttribute), inherit: true).Cast<ProducesResponseTypeAttribute>(),
            attribute => attribute.Type == responseType && attribute.StatusCode == StatusCodes.Status200OK);
    }

    [Fact]
    public void ErrorCenterSchema_DoesNotExposeRawPayloadFields()
    {
        var properties = typeof(OtaErrorLogDto).GetProperties().Select(property => property.Name).ToList();

        Assert.DoesNotContain(properties, property => property.Contains("RawPayload", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(properties, property => property.Contains("PaymentJson", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(nameof(OtaErrorLogDto.RelatedLink), properties);
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? AppContext.BaseDirectory;
    }
}
