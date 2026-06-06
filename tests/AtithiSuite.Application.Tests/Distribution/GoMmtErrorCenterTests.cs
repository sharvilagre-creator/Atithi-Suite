using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtErrorCenterTests
{
    [Theory]
    [InlineData("GO_MMT_CANCELLATION_BOOKING_NOT_FOUND", "Cancellation", "GoMmtCancellation", "OpenCancellationReview", "Open Go-MMT cancellation review")]
    [InlineData("GO_MMT_MODIFICATION_NEEDS_REVIEW", "Modification", "GoMmtModification", "OpenModificationReview", "Open Go-MMT modification")]
    [InlineData("GO_MMT_ARI_RATE_REJECTED", "Sync", "GoMmtAri", "RetryAriSync", "Retry Go-MMT ARI sync")]
    [InlineData("GO_MMT_INVOICE_UPLOAD_FAILED", "Invoice", "GoMmtInvoice", "RetryInvoiceUpload", "Open Go-MMT invoice")]
    [InlineData("GO_MMT_SETTLEMENT_MISMATCH", "Settlement", "GoMmtSettlement", "OpenSettlementReview", "Open Go-MMT settlement")]
    public async Task ListErrors_ClassifiesGoMmtErrorsAndActions(string errorCode, string source, string category, string retryAction, string actionLabel)
    {
        var repository = GoMmtRepository();
        await repository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            OtaConnectionId = repository.Connection.OtaConnectionId,
            OtaChannelId = 4,
            ErrorSource = source,
            ErrorCode = errorCode,
            ErrorMessage = "Go-MMT issue",
            RelatedEntityType = source.Equals("Modification", StringComparison.OrdinalIgnoreCase) ? "OtaModification" : "OtaReservationImport",
            RelatedEntityId = Guid.NewGuid()
        });
        var service = new OtaErrorCenterService(repository);

        var result = await service.ListErrorsAsync(new OtaListQueryDto());

        var error = Assert.Single(result.Items);
        Assert.Equal(category, error.ErrorCategory);
        Assert.Equal(retryAction, error.SuggestedRetryAction);
        Assert.Equal(actionLabel, error.RelatedActionLabel);
        Assert.NotNull(error.RelatedLink);
    }

    [Fact]
    public async Task ResolveError_RecordsGoMmtRetryIntent()
    {
        var repository = GoMmtRepository();
        var errorId = await repository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            ErrorSource = "Invoice",
            ErrorCode = "GO_MMT_INVOICE_UPLOAD_FAILED",
            ErrorMessage = "Go-MMT invoice upload failed."
        });
        var service = new OtaErrorCenterService(repository);

        var result = await service.ResolveErrorAsync(errorId, new OtaErrorResolutionRequest
        {
            ResolutionAction = "RetryInvoiceUpload",
            Note = "Retry after provider outage."
        }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Contains("RetryInvoiceUpload", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Go-MMT retry requested", result.Data!.ResolutionNote, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListErrors_FiltersGoMmtRowsByErrorCodeSearch()
    {
        var repository = GoMmtRepository();
        await repository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            ErrorSource = "Cancellation",
            ErrorCode = "GO_MMT_CANCELLATION_BOOKING_NOT_FOUND",
            ErrorMessage = "Go-MMT issue"
        });
        await repository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            ErrorSource = "Import",
            ErrorCode = "EXPEDIA_IMPORT_FAILED",
            ErrorMessage = "Expedia issue"
        });
        var service = new OtaErrorCenterService(repository);

        var result = await service.ListErrorsAsync(new OtaListQueryDto { Search = "GO_MMT" });

        var error = Assert.Single(result.Items);
        Assert.Equal("GO_MMT_CANCELLATION_BOOKING_NOT_FOUND", error.ErrorCode);
    }

    private static FakeOtaRepository GoMmtRepository()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 4;
        repository.Connection.ChannelCode = "GO_MMT";
        repository.Connection.ChannelName = "MakeMyTrip / Goibibo";
        return repository;
    }
}
