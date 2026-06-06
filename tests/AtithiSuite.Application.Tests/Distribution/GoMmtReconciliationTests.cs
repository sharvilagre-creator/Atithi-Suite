using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtReconciliationTests
{
    [Theory]
    [InlineData("PmsMissingBooking")]
    [InlineData("PmsStillConfirmedAfterGoMmtCancellation")]
    [InlineData("FailedAriState")]
    [InlineData("MappingMissing")]
    [InlineData("PaymentMismatch")]
    [InlineData("SettlementMismatch")]
    [InlineData("InvoicePending")]
    public async Task CreateRunAsync_IncludesGoMmtOperationalMismatchTypes(string mismatchType)
    {
        var repository = GoMmtRepository();
        var service = new OtaReconciliationService(repository);

        var result = await service.CreateRunAsync(new OtaReconciliationRunRequest
        {
            HotelId = repository.Connection.HotelId,
            OtaConnectionId = repository.Connection.OtaConnectionId,
            RunType = "GoMmtOperational",
            FromDate = new DateOnly(2026, 6, 1),
            ToDate = new DateOnly(2026, 6, 2)
        }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("GoMmtOperational", result.Data!.RunType);
        using var document = JsonDocument.Parse(result.Data.SummaryJson!);
        Assert.Equal("GO_MMT", document.RootElement.GetProperty("provider").GetString());
        Assert.Contains(document.RootElement.GetProperty("mismatchTypes").EnumerateArray(), item => item.GetString() == mismatchType);
    }

    [Fact]
    public async Task CreateRunAsync_IncludesGoMmtRelatedEntities()
    {
        var repository = GoMmtRepository();
        var service = new OtaReconciliationService(repository);

        var result = await service.CreateRunAsync(new OtaReconciliationRunRequest
        {
            HotelId = repository.Connection.HotelId,
            OtaConnectionId = repository.Connection.OtaConnectionId,
            RunType = "GoMmtOperational"
        }, Guid.NewGuid());

        using var document = JsonDocument.Parse(result.Data!.SummaryJson!);
        var related = document.RootElement.GetProperty("relatedEntities").EnumerateArray().Select(item => item.GetString()).ToList();
        Assert.Contains("OtaAriMatrix", related);
        Assert.Contains("GoMmtSettlement", related);
        Assert.Contains("GoMmtInvoiceUpload", related);
        Assert.Contains("pending GST invoices", document.RootElement.GetProperty("message").GetString(), StringComparison.OrdinalIgnoreCase);
    }

    private static FakeOtaRepository GoMmtRepository()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 4;
        repository.Connection.ChannelCode = "GO_MMT";
        repository.Connection.ChannelName = "MakeMyTrip / Goibibo";
        repository.Connection.Status = "Active";
        return repository;
    }
}
