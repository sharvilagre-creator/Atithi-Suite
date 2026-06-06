using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class ExpediaConnectionSettingsTests
{
    [Fact]
    public async Task SaveSettings_RejectsMissingCredentialReference()
    {
        var repository = Repository();
        var service = Service(repository);
        var request = Request();
        request.CredentialReference = "";

        var result = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, request, Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Contains("EXPEDIA_CREDENTIAL_REFERENCE_REQUIRED", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SaveSettings_RejectsInvalidProviderAndReservationModes()
    {
        var repository = Repository();
        var service = Service(repository);
        var request = Request();
        request.ProviderMode = "UnknownMode";

        var providerResult = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, request, Guid.NewGuid());

        request.ProviderMode = "EXPEDIA_CONNECT";
        request.ReservationManagementMode = "AvailabilityOnly";
        var reservationResult = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, request, Guid.NewGuid());

        Assert.False(providerResult.Success);
        Assert.Contains("EXPEDIA_PROVIDER_MODE_INVALID", providerResult.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(reservationResult.Success);
        Assert.Contains("EXPEDIA_RESERVATION_MODE_INVALID", reservationResult.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SaveSettings_RejectsProductionTrafficWithoutApiBaseUrl()
    {
        var repository = Repository();
        repository.Connection.Environment = "Production";
        var service = Service(repository);
        var request = Request();
        request.ApiBaseUrl = "";
        request.BookingImportEnabled = true;

        var result = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, request, Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Contains("EXPEDIA_ENDPOINT_REQUIRED", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SaveSettings_MasksSecretReferencesAndClampsOperationalLimits()
    {
        var repository = Repository();
        var service = Service(repository);
        var request = Request();
        request.BookingPollingIntervalMinutes = 1;
        request.MaxRequestsPerHour = 50_000;
        request.AriBatchSizeLimitBytes = 1;

        var result = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, request, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("configured", result.Data!.CredentialReference);
        Assert.Equal("configured", result.Data.WebhookSecretReference);
        Assert.Equal(5, result.Data.BookingPollingIntervalMinutes);
        Assert.Equal(10_000, result.Data.MaxRequestsPerHour);
        Assert.Equal(10_000, result.Data.AriBatchSizeLimitBytes);
    }

    [Fact]
    public async Task SaveSettings_RejectsStaleRowVersion()
    {
        var repository = Repository();
        repository.ExpediaSettings = await repository.GetExpediaSettingsAsync(repository.Connection.OtaConnectionId);
        var service = Service(repository);
        var request = Request();
        request.RowVersion = Convert.ToBase64String(new byte[] { 1, 2, 3, 4 });

        var result = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, request, Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Contains("EXPEDIA_SETTINGS_CONFLICT", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static FakeOtaRepository Repository()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 3;
        repository.Connection.ChannelCode = "EXPEDIA";
        repository.Connection.ChannelName = "Expedia";
        repository.Connection.ExternalHotelCode = "EXP100";
        repository.Connection.CredentialReference = "vault://expedia/credentials";
        repository.Connection.WebhookSecretReference = "vault://expedia/webhook";
        return repository;
    }

    private static ExpediaIntegrationService Service(FakeOtaRepository repository) =>
        new(
            repository,
            new OtaProviderFactory([]),
            new ExpediaAuthHandler(),
            new ExpediaReservationClient(Options.Create(new ExpediaOptions())),
            new ExpediaProductMapper());

    private static ExpediaConnectionSettingsRequest Request() => new()
    {
        ProviderMode = "EXPEDIA_CONNECT",
        ReservationManagementMode = "BookingNotification",
        ExternalHotelCode = "EXP100",
        ApiBaseUrl = "https://sandbox.expedia.test",
        CredentialReference = "vault://expedia/credentials",
        WebhookSecretReference = "vault://expedia/webhook",
        BookingImportEnabled = true,
        AutoConfirmExpediaBookings = true,
        AutoCancelOnExpediaCancellation = true,
        RateTransmissionType = "SellRate",
        BookingPollingIntervalMinutes = 5
    };
}
