using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaConnectionServiceTests
{
    [Fact]
    public async Task GetConnection_RedactsSecretReferences()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.WebhookSecretReference = "vault://ota/webhook";
        var service = new OtaConnectionService(repository, new FakeOtaProviderFactory());

        var result = await service.GetConnectionAsync(Guid.Parse("11111111-1111-1111-1111-111111111111"));

        Assert.NotNull(result);
        Assert.Equal("configured", result.CredentialReference);
        Assert.Equal("configured", result.WebhookSecretReference);
    }

    [Fact]
    public async Task SaveConnection_BlocksAutomaticProcessingWithoutCredentialReference()
    {
        var service = new OtaConnectionService(new FakeOtaRepository(), new FakeOtaProviderFactory());

        var result = await service.SaveConnectionAsync(null, Request(status: "Active", credentialReference: ""), Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Contains("credentials", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SaveConnection_BlocksActiveAutomationUntilMappingsAreComplete()
    {
        var repository = new FakeOtaRepository { MappingComplete = false };
        var service = new OtaConnectionService(repository, new FakeOtaProviderFactory());

        var result = await service.SaveConnectionAsync(repository.Connection.OtaConnectionId, Request(status: "Active"), Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Contains("mapping", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SaveConnection_BlocksNewAutomaticConnectionUntilMappingsExist()
    {
        var service = new OtaConnectionService(new FakeOtaRepository(), new FakeOtaProviderFactory());

        var result = await service.SaveConnectionAsync(null, Request(status: "Active"), Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Contains("OTA_MAPPING_REQUIRED_BEFORE_AUTOMATION", result.Message);
    }

    private static OtaConnectionSaveRequest Request(string status, string credentialReference = "vault://ota/booking") => new()
    {
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OtaChannelId = 1,
        ExternalHotelCode = "H100",
        Environment = "Sandbox",
        ConnectionName = "Booking.com Sandbox",
        CredentialReference = credentialReference,
        IsAriSyncEnabled = true,
        IsReservationImportEnabled = true,
        Status = status,
        RetryMaxAttempts = 3
    };
}
