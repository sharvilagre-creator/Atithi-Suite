using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class ExpediaErrorCenterTests
{
    [Theory]
    [InlineData("EXPEDIA_ARI_VALIDATION_FAILED", "Sync", "ExpediaAri", "RetryAriSync", "Retry Expedia ARI sync")]
    [InlineData("EXPEDIA_IMPORT_FAILED", "Import", "ExpediaImport", "RetryReservationImport", "Retry Expedia import")]
    [InlineData("EXPEDIA_CONFIRMATION_FAILED", "Import", "ExpediaConfirmation", "RetryConfirmation", "Retry Expedia confirmation")]
    [InlineData("EXPEDIA_PAYMENT_MODEL_UNKNOWN", "Import", "ExpediaPayment", "MarkResolved", "Retry Expedia import")]
    [InlineData("EXPEDIA_MODIFICATION_VALIDATION_FAILED", "Modification", "ExpediaModification", "OpenModificationReview", "Open OTA modification")]
    public async Task ListErrors_ClassifiesExpediaErrorsAndActions(string errorCode, string source, string category, string retryAction, string actionLabel)
    {
        var repository = new FakeOtaRepository();
        await repository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            OtaConnectionId = repository.Connection.OtaConnectionId,
            OtaChannelId = 3,
            ErrorSource = source,
            ErrorCode = errorCode,
            ErrorMessage = "Expedia issue",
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
    public async Task ResolveError_RetriesExpediaConfirmationBeforeResolving()
    {
        var repository = new FakeOtaRepository();
        var importId = Guid.NewGuid();
        var errorId = await repository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            OtaChannelId = 3,
            ErrorSource = "Import",
            ErrorCode = "EXPEDIA_CONFIRMATION_FAILED",
            ErrorMessage = "Expedia confirmation failed.",
            RelatedEntityType = "OtaReservationImport",
            RelatedEntityId = importId
        });
        var expedia = new RecordingExpediaIntegrationService();
        var service = new OtaErrorCenterService(repository, expediaIntegrationService: expedia);

        var result = await service.ResolveErrorAsync(errorId, new OtaErrorResolutionRequest
        {
            ResolutionAction = "RetryConfirmation",
            Note = "Retry after provider outage."
        }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal(importId, expedia.LastImportId);
        Assert.Equal("Confirmed", expedia.LastRequest!.ConfirmationStatus);
        Assert.True(result.Data!.IsResolved);
        Assert.Contains("Expedia retry requested", result.Data!.ResolutionNote, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListErrors_FiltersExpediaRowsByChannelCode()
    {
        var repository = new FakeOtaRepository();
        await repository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            OtaChannelId = 3,
            ErrorSource = "Import",
            ErrorCode = "EXPEDIA_IMPORT_FAILED",
            ErrorMessage = "Expedia issue"
        });
        await repository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            OtaChannelId = 4,
            ErrorSource = "Import",
            ErrorCode = "GO_MMT_IMPORT_FAILED",
            ErrorMessage = "Go-MMT issue"
        });
        var service = new OtaErrorCenterService(repository);

        var result = await service.ListErrorsAsync(new OtaListQueryDto { ChannelCode = "EXPEDIA" });

        var error = Assert.Single(result.Items);
        Assert.Equal("EXPEDIA_IMPORT_FAILED", error.ErrorCode);
        Assert.Equal("EXPEDIA", error.ChannelCode);
    }

    private sealed class RecordingExpediaIntegrationService : IExpediaIntegrationService
    {
        public Guid? LastImportId { get; private set; }
        public ExpediaReservationConfirmationRequest? LastRequest { get; private set; }

        public Task<OtaApiResponse<ExpediaConnectionSettingsResponse>> SaveSettingsAsync(Guid connectionId, ExpediaConnectionSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<ExpediaConnectionSettingsResponse?> GetSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<ExpediaProductFetchResponse>> FetchProductsAsync(Guid connectionId, ExpediaProductFetchRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<ExpediaReservationPullResponse>> PullReservationsAsync(Guid connectionId, ExpediaReservationPullRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<ExpediaHealthPage> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        public Task<OtaApiResponse<ExpediaReservationConfirmationResponse>> ConfirmReservationAsync(Guid importId, ExpediaReservationConfirmationRequest request, Guid actorId, CancellationToken cancellationToken = default)
        {
            LastImportId = importId;
            LastRequest = request;
            return Task.FromResult(new OtaApiResponse<ExpediaReservationConfirmationResponse>
            {
                Success = true,
                Message = "Expedia reservation confirmation saved.",
                Data = new ExpediaReservationConfirmationResponse
                {
                    ReservationImportId = importId,
                    ProviderConfirmationStatus = "Confirmed",
                    ProviderConfirmedOnUtc = DateTime.UtcNow
                }
            });
        }
    }
}
