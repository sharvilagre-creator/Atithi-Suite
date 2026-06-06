using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtHealthTests
{
    [Fact]
    public async Task ListHealth_ReturnsBrandCountsOperationalCountsAndLatestError()
    {
        var repository = Repository();
        repository.Queue.Add(new OtaSyncQueueRecord { QueueStatus = "Pending" });
        repository.Queue.Add(new OtaSyncQueueRecord { QueueStatus = "Failed" });
        repository.Imports.Add(new OtaReservationImportRecord { BrandCode = "MAKEMYTRIP", CreatedOnUtc = DateTime.UtcNow });
        repository.Imports.Add(new OtaReservationImportRecord { BrandCode = "GOIBIBO", CreatedOnUtc = DateTime.UtcNow });
        repository.GoMmtSettlements.Add(new GoMmtSettlementRecord
        {
            HotelId = repository.Connection.HotelId,
            OtaConnectionId = repository.Connection.OtaConnectionId,
            OtaChannelId = repository.Connection.OtaChannelId,
            ExternalReservationId = "MMT-1",
            SettlementStatus = "Pending",
            NetSettlementAmount = 1200
        });
        repository.GoMmtInvoiceUploads.Add(new GoMmtInvoiceUploadRecord
        {
            HotelId = repository.Connection.HotelId,
            OtaConnectionId = repository.Connection.OtaConnectionId,
            OtaChannelId = repository.Connection.OtaChannelId,
            BookingId = Guid.NewGuid(),
            ExternalReservationId = "GI-1",
            UploadStatus = "Rejected",
            CreatedOnUtc = DateTime.UtcNow
        });
        repository.NeedsReview.Add(new OtaNeedsReviewRecord { ReviewStatus = "Open" });
        repository.Errors.Add(new OtaErrorLogRecord { ErrorCode = "GO_MMT_ARI_REJECTED", ErrorMessage = "Rejected", CreatedOnUtc = DateTime.UtcNow });
        var service = new GoMmtIntegrationService(repository, Options.Create(new GoMmtOptions()));

        var page = await service.ListHealthAsync(new OtaListQueryDto { HotelId = repository.Connection.HotelId });

        var item = Assert.Single(page.Items);
        Assert.Equal("Active", item.ConnectionStatus);
        Assert.True(item.MakeMyTripEnabled);
        Assert.True(item.GoibiboEnabled);
        Assert.Equal(1, item.AriPending);
        Assert.Equal(1, item.AriFailed);
        Assert.Equal(2, item.BookingsToday);
        Assert.Equal(1, item.MakeMyTripBookingsToday);
        Assert.Equal(1, item.GoibiboBookingsToday);
        Assert.Equal(1200, item.PaymentPendingAmount);
        Assert.Equal(1, item.GstInvoicePending);
        Assert.Equal(1, item.NeedsReview);
        Assert.Equal("GO_MMT_ARI_REJECTED", item.LatestErrorCode);
    }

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
