using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaSettlementBatchImportEndpointsTests
{
    [Fact]
    public async Task BatchEndpoints_ReturnExpectedResults()
    {
        var service = new FakeOtaSettlementFinanceService();
        var controller = new OtaSettlementController(service);

        Assert.IsType<OkObjectResult>(await controller.Batches(new OtaSettlementBatchQueryDto(), CancellationToken.None));
        Assert.IsType<OkObjectResult>(await controller.Batch(service.BatchId, CancellationToken.None));
        Assert.IsType<CreatedAtActionResult>(await controller.CreateBatch(BatchRequest(), CancellationToken.None));
        Assert.IsType<OkObjectResult>(await controller.UpdateBatch(service.BatchId, BatchRequest(), CancellationToken.None));
        Assert.IsType<OkObjectResult>(await controller.ValidateBatch(service.BatchId, CancellationToken.None));
    }

    [Fact]
    public async Task Batch_ReturnsNotFoundWhenServiceMisses()
    {
        var controller = new OtaSettlementController(new FakeOtaSettlementFinanceService { NotFound = true });

        var result = await controller.Batch(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task ImportFile_ReturnsBadRequestWhenFileMissingAndOkWhenPresent()
    {
        var controller = new OtaSettlementController(new FakeOtaSettlementFinanceService());

        var missing = await controller.ImportFile(ImportForm(file: null), CancellationToken.None);
        var ok = await controller.ImportFile(ImportForm(new FormFile(new MemoryStream("a,b\n1,2\n"u8.ToArray()), 0, 8, "file", "settlement.csv")
        {
            Headers = new HeaderDictionary(),
            ContentType = "text/csv"
        }), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(missing);
        Assert.IsType<OkObjectResult>(ok);
    }

    [Fact]
    public async Task ImportFile_ValidatesMultipartRequestBeforeCallingService()
    {
        var controller = new OtaSettlementController(new FakeOtaSettlementFinanceService());
        var form = ImportForm(new FormFile(new MemoryStream("a,b\n1,2\n"u8.ToArray()), 0, 8, "file", "settlement.csv")
        {
            Headers = new HeaderDictionary(),
            ContentType = "text/csv"
        });
        form.BatchNumber = string.Empty;

        var result = await controller.ImportFile(form, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var response = Assert.IsType<OtaApiResponse<OtaSettlementImportResultDto>>(badRequest.Value);
        Assert.Contains("OTA_SETTLEMENT_IMPORT_VALIDATION_FAILED", response.Message);
    }

    private static OtaSettlementBatchRequest BatchRequest() => new()
    {
        HotelId = Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        BatchNumber = "API-BATCH",
        SettlementPeriodFrom = new DateOnly(2026, 6, 1),
        SettlementPeriodTo = new DateOnly(2026, 6, 7),
        CurrencyCode = "INR",
        NetAmount = 900m
    };

    private static OtaSettlementImportFormRequest ImportForm(IFormFile? file) => new()
    {
        HotelId = Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        BatchNumber = "API-IMPORT",
        SettlementPeriodFrom = new DateOnly(2026, 6, 1),
        SettlementPeriodTo = new DateOnly(2026, 6, 7),
        CurrencyCode = "INR",
        NetAmount = 900m,
        File = file
    };
}
