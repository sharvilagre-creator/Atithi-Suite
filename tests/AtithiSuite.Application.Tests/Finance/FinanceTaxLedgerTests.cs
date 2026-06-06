using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Finance;

public sealed class FinanceTaxLedgerTests
{
    [Fact]
    public async Task GstOutputRegister_ProjectsTaxAndEinvoiceFields()
    {
        var finance = new FinanceRepositoryStub();
        var reports = new FinanceReportRepositoryStub();
        var hotelId = Guid.NewGuid();
        finance.TaxLedger.Add(new() { TaxLedgerEntryId = Guid.NewGuid(), HotelId = hotelId, TaxType = "GST", TaxName = "GST 12", GstinSnapshot = "27ABCDE1234F1Z5", TaxableAmount = 1000, TaxRate = 12, CgstAmount = 60, SgstAmount = 60, TotalTaxAmount = 120, Irn = "IRN-1", EInvoiceStatus = "Generated" });
        var service = new FinanceReportService(reports, finance, new NoopLogger<FinanceReportService>());

        var rows = await service.GetGstOutputRegisterAsync(new FinanceReportQuery { HotelId = hotelId, FromDate = new DateOnly(2026, 6, 1), ToDate = new DateOnly(2026, 6, 30) });

        Assert.Single(rows);
        Assert.Equal("IRN-1", rows[0].Irn);
        Assert.Equal(120, rows[0].TotalTaxAmount);
    }
}
