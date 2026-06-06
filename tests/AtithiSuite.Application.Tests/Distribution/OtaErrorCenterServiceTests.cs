using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaErrorCenterServiceTests
{
    [Fact]
    public async Task Dashboard_ReturnsOpenErrorAndNeedsReviewCounts()
    {
        var repository = new FakeOtaRepository();
        await repository.RecordErrorAsync(new RecordOtaErrorCommand { ErrorSource = "Webhook", ErrorMessage = "Failed" });
        await repository.CreateNeedsReviewAsync(new CreateOtaNeedsReviewCommand
        {
            HotelId = repository.Connection.HotelId,
            OtaConnectionId = repository.Connection.OtaConnectionId,
            OtaReservationImportId = Guid.NewGuid(),
            ReviewReason = "Missing mapping"
        });
        var service = new OtaErrorCenterService(repository);

        var dashboard = await service.GetDashboardAsync(repository.Connection.HotelId);

        Assert.Equal(1, dashboard.OpenErrorCount);
        Assert.Equal(1, dashboard.NeedsReviewCount);
    }

    [Fact]
    public async Task ResolveError_MarksErrorResolved()
    {
        var repository = new FakeOtaRepository();
        var errorId = await repository.RecordErrorAsync(new RecordOtaErrorCommand { ErrorSource = "Sync", ErrorMessage = "Failed" });
        var service = new OtaErrorCenterService(repository);

        var result = await service.ResolveErrorAsync(errorId, new OtaErrorResolutionRequest { Note = "Handled" }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.True(result.Data!.IsResolved);
    }

    [Theory]
    [InlineData("OtaSyncQueue", "Open ARI queue item")]
    [InlineData("OtaAriValidationError", "Open validation error")]
    [InlineData("OtaAriMatrix", "Open ARI matrix")]
    [InlineData("OtaModification", "Open OTA modification")]
    public async Task ListErrors_AddsAriRelatedLinks(string relatedEntityType, string expectedLabel)
    {
        var repository = new FakeOtaRepository();
        await repository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            OtaConnectionId = repository.Connection.OtaConnectionId,
            ErrorSource = "Sync",
            ErrorMessage = "Failed",
            RelatedEntityType = relatedEntityType,
            RelatedEntityId = Guid.NewGuid()
        });
        var service = new OtaErrorCenterService(repository);

        var errors = await service.ListErrorsAsync(new OtaListQueryDto { Search = "Sync" });

        var error = Assert.Single(errors.Items);
        Assert.Equal(expectedLabel, error.RelatedActionLabel);
        Assert.NotNull(error.RelatedLink);
    }

    [Fact]
    public void TelemetryNames_ContainAriMetricsForLatencyRetryValidationPartialAndMatrix()
    {
        Assert.Equal("ota.provider.latency_ms", OtaTelemetryNames.ProviderLatencyMs);
        Assert.Equal("ota.retry.exhausted", OtaTelemetryNames.RetryExhausted);
        Assert.Equal("ota.ari.validation_failed", OtaTelemetryNames.AriValidationFailed);
        Assert.Equal("ota.ari.matrix_mismatch", OtaTelemetryNames.AriMatrixMismatch);
        Assert.Equal("ota_provider_latency_ms", OtaMetricKeys.ProviderLatencyMilliseconds);
        Assert.Equal("ota_ari_matrix_mismatch_count", OtaMetricKeys.AriMatrixMismatchCount);
        Assert.Equal("ota.go_mmt.import.succeeded", OtaTelemetryNames.GoMmtImportSucceeded);
        Assert.Equal("ota.go_mmt.sync.succeeded", OtaTelemetryNames.GoMmtSyncSucceeded);
        Assert.Equal("ota.go_mmt.needs_review.created", OtaTelemetryNames.GoMmtNeedsReviewCreated);
        Assert.Equal("ota.go_mmt.duplicate", OtaTelemetryNames.GoMmtDuplicateReceived);
        Assert.Equal("ota.go_mmt.settlement.mismatch", OtaTelemetryNames.GoMmtSettlementMismatch);
        Assert.Equal("ota.go_mmt.invoice.pending", OtaTelemetryNames.GoMmtInvoicePending);
        Assert.Equal("ota.go_mmt.retry.exhausted", OtaTelemetryNames.GoMmtRetryExhausted);
        Assert.Equal("ota.go_mmt.provider.latency_ms", OtaTelemetryNames.GoMmtProviderLatencyMs);
        Assert.Equal("ota_go_mmt_import_success_count", OtaMetricKeys.GoMmtImportSuccessCount);
        Assert.Equal("ota_go_mmt_invoice_pending_count", OtaMetricKeys.GoMmtInvoicePendingCount);
        Assert.Equal("ota_go_mmt_provider_latency_ms", OtaMetricKeys.GoMmtProviderLatencyMilliseconds);
    }
}
