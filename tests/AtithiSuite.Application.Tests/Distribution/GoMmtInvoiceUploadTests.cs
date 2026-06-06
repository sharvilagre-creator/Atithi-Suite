using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtInvoiceUploadTests
{
    [Fact]
    public async Task ListInvoiceUploads_ReturnsPendingGstTrackingItems()
    {
        var repository = Repository();
        var invoiceId = SeedInvoice(repository);
        var service = Service(repository);

        var page = await service.ListInvoiceUploadsAsync(new OtaListQueryDto { ConnectionId = repository.Connection.OtaConnectionId, Status = "Pending" });

        var item = Assert.Single(page.Items);
        Assert.Equal(invoiceId, item.InvoiceUploadRecordId);
        Assert.Equal("GOIBIBO", item.BrandCode);
        Assert.Equal("GI-100", item.ExternalReservationId);
        Assert.Equal("Pending", item.UploadStatus);
    }

    [Theory]
    [InlineData("Manual", "Manual")]
    [InlineData("NotRequired", "NotRequired")]
    [InlineData("Retry", "Pending")]
    public async Task UploadInvoice_RecordsManualRetryAndNotRequiredActions(string action, string expectedStatus)
    {
        var repository = Repository();
        var invoiceId = SeedInvoice(repository);
        var service = Service(repository);

        var result = await service.UploadInvoiceAsync(invoiceId, new GoMmtInvoiceUploadRequest
        {
            Action = action,
            ProviderReferenceNumber = "GST-REF-1",
            InvoiceFileReference = "invoice.pdf"
        }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal(expectedStatus, result.Data!.UploadStatus);
        Assert.Equal("GST-REF-1", result.Data.ProviderReferenceNumber);
    }

    [Fact]
    public async Task UploadInvoice_FallsBackToManualWhenApiUploadIsNotApproved()
    {
        var repository = Repository();
        var invoiceId = SeedInvoice(repository);
        var service = Service(repository);

        var result = await service.UploadInvoiceAsync(invoiceId, new GoMmtInvoiceUploadRequest
        {
            Action = "Upload",
            InvoiceFileReference = "invoice.pdf"
        }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("Manual", result.Data!.UploadStatus);
        Assert.Contains("not approved", result.Data.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UploadInvoice_AuditsMaskedInvoiceFileReference()
    {
        var repository = Repository();
        var invoiceId = SeedInvoice(repository);
        var audit = new RecordingAuditLogService();
        var service = Service(repository, audit);

        var result = await service.UploadInvoiceAsync(invoiceId, new GoMmtInvoiceUploadRequest
        {
            Action = "Upload",
            InvoiceFileReference = "vault://go-mmt/invoices/GI-100.pdf"
        }, Guid.NewGuid());

        Assert.True(result.Success);
        var entry = Assert.Single(audit.Requests);
        Assert.Equal("GoMmtInvoiceUpload", entry.EntityName);
        Assert.DoesNotContain("vault://", entry.NewValueJson, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"invoiceFileReference\":\"configured\"", entry.NewValueJson, StringComparison.OrdinalIgnoreCase);
    }

    private static Guid SeedInvoice(FakeOtaRepository repository)
    {
        var id = Guid.NewGuid();
        repository.GoMmtInvoiceUploads.Add(new GoMmtInvoiceUploadRecord
        {
            OtaInvoiceUploadRecordId = id,
            HotelId = repository.Connection.HotelId,
            OtaConnectionId = repository.Connection.OtaConnectionId,
            OtaChannelId = repository.Connection.OtaChannelId,
            OtaBookingBrandId = 11,
            BrandCode = "GOIBIBO",
            BookingId = Guid.NewGuid(),
            ExternalReservationId = "GI-100",
            UploadStatus = "Pending",
            ManualTracking = true,
            CreatedOnUtc = DateTime.UtcNow
        });
        return id;
    }

    private static GoMmtIntegrationService Service(FakeOtaRepository repository, RecordingAuditLogService? auditLogService = null) =>
        new(repository, Options.Create(new GoMmtOptions()), auditLogService);

    private static FakeOtaRepository Repository()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 4;
        repository.Connection.ChannelCode = "GO_MMT";
        repository.Connection.ChannelName = "MakeMyTrip / Goibibo";
        repository.Connection.ExternalHotelCode = "GOMMT100";
        repository.Connection.CredentialReference = "vault://go-mmt/token";
        repository.Connection.ProviderMode = "Manual";
        repository.Connection.Status = "Active";
        return repository;
    }
}
