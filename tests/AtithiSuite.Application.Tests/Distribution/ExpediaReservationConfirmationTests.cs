using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class ExpediaReservationConfirmationTests
{
    [Fact]
    public async Task ConfirmReservation_ReturnsConflictWhenConfirmationIsNotRequired()
    {
        var repository = ExpediaRepository();
        var import = await AddImportAsync(repository, "NotRequired");
        var service = Service(repository);

        var result = await service.ConfirmReservationAsync(import.OtaReservationImportId, new ExpediaReservationConfirmationRequest { ConfirmationStatus = "Confirmed" }, Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Contains("EXPEDIA_CONFIRMATION_NOT_REQUIRED", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ConfirmReservation_MovesPendingToConfirmed()
    {
        var repository = ExpediaRepository();
        var import = await AddImportAsync(repository, "Pending");
        var service = Service(repository);

        var result = await service.ConfirmReservationAsync(import.OtaReservationImportId, new ExpediaReservationConfirmationRequest
        {
            ConfirmationStatus = "Confirmed",
            ProviderConfirmationNumber = "PMS-100"
        }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("Confirmed", result.Data!.ProviderConfirmationStatus);
        Assert.Equal("PMS-100", result.Data.ProviderConfirmationNumber);
    }

    [Theory]
    [InlineData("Failed")]
    [InlineData("Retrying")]
    [InlineData("NotRequired")]
    public async Task ConfirmReservation_PersistsExplicitProviderStatus(string status)
    {
        var repository = ExpediaRepository();
        var import = await AddImportAsync(repository, "Pending");
        var service = Service(repository);

        var result = await service.ConfirmReservationAsync(import.OtaReservationImportId, new ExpediaReservationConfirmationRequest
        {
            ConfirmationStatus = status,
            Reason = status == "Failed" ? "Provider rejected confirmation." : "Manual update"
        }, Guid.NewGuid());

        Assert.Equal(status != "Failed", result.Success);
        Assert.Equal(status, result.Data!.ProviderConfirmationStatus);
    }

    private static FakeOtaRepository ExpediaRepository()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 3;
        repository.Connection.ChannelCode = "EXPEDIA";
        repository.Connection.ChannelName = "Expedia";
        repository.Connection.ProviderMode = "EXPEDIA_CONNECT";
        repository.Connection.ReservationManagementMode = "ConfirmationRequired";
        repository.Connection.CredentialReference = "vault://expedia/credentials";
        return repository;
    }

    private static ExpediaIntegrationService Service(FakeOtaRepository repository) =>
        new(
            repository,
            new OtaProviderFactory([]),
            new ExpediaAuthHandler(),
            new ExpediaReservationClient(Options.Create(new ExpediaOptions())),
            new ExpediaProductMapper());

    private static Task<Core.Interfaces.OtaReservationImportRecord> AddImportAsync(FakeOtaRepository repository, string confirmationStatus) =>
        repository.UpsertReservationImportAsync(new Core.Interfaces.UpsertOtaReservationImportCommand
        {
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            ReservationAction = "Create",
            ExternalReservationId = Guid.NewGuid().ToString("N"),
            ExternalRoomTypeCode = "DLX",
            ExternalRatePlanCode = "BAR",
            CurrencyCode = "INR",
            ImportStatus = "Processed",
            ProviderConfirmationStatus = confirmationStatus
        });
}
