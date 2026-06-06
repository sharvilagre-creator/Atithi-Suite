using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtConnectionSettingsTests
{
    [Fact]
    public async Task SaveSettings_RejectsInvalidProviderAndBrandModes()
    {
        var repository = Repository();
        var service = Service(repository);
        var request = Request();
        request.ProviderMode = "DirectMagic";

        var providerResult = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, request, Guid.NewGuid());

        request.ProviderMode = "Manual";
        request.BrandMappingMode = "Guess";
        var brandResult = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, request, Guid.NewGuid());

        Assert.False(providerResult.Success);
        Assert.Contains("GO_MMT_PROVIDER_MODE_INVALID", providerResult.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(brandResult.Success);
        Assert.Contains("GO_MMT_BRAND_MAPPING_MODE_INVALID", brandResult.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("", "vault://go-mmt/token", true, true, "GO_MMT_HOTEL_CODE_REQUIRED")]
    [InlineData("GOMMT100", "", true, true, "GO_MMT_ACCESS_TOKEN_REQUIRED")]
    [InlineData("GOMMT100", "vault://go-mmt/token", false, false, "GO_MMT_BRAND_REQUIRED")]
    public async Task SaveSettings_RejectsMissingActivationPrerequisites(string hotelCode, string tokenReference, bool enableMmt, bool enableGoibibo, string expectedCode)
    {
        var repository = Repository();
        var service = Service(repository);
        var request = Request();
        request.ExternalHotelCode = hotelCode;
        request.AccessTokenReference = tokenReference;
        request.EnableMakeMyTrip = enableMmt;
        request.EnableGoibibo = enableGoibibo;

        var result = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, request, Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Contains(expectedCode, result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SaveSettings_RejectsEnabledBrandWhenSeedIsMissing()
    {
        var repository = Repository();
        repository.BookingBrands.RemoveAll(item => item.BrandCode == "GOIBIBO");
        var service = Service(repository);
        var request = Request();

        var result = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, request, Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Contains("GO_MMT_BRAND_SEED_MISSING", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SaveSettings_RequiresApiApprovalBeforeProviderTraffic()
    {
        var repository = Repository();
        var service = Service(repository);
        var request = Request();
        request.PushAvailabilityEnabled = true;

        var result = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, request, Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Contains("GO_MMT_API_NOT_APPROVED", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SaveSettings_RequiresCompleteMappingsBeforeProviderTraffic()
    {
        var repository = Repository();
        repository.MappingComplete = false;
        var service = Service(repository);
        var request = Request();
        request.ApprovedApiContractVersion = "pilot-v1";
        request.PushRatesEnabled = true;

        var result = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, request, Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Contains("GO_MMT_MAPPING_INCOMPLETE", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SaveSettings_MasksTokenReferenceAndClampsOperationalLimits()
    {
        var repository = Repository();
        var service = Service(repository);
        var request = Request();
        request.BookingPollingIntervalMinutes = 1;
        request.AriBatchSizeLimitBytes = 1;

        var result = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, request, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("configured", result.Data!.AccessTokenReference);
        Assert.Equal(5, result.Data.BookingPollingIntervalMinutes);
        Assert.Equal(10_000, result.Data.AriBatchSizeLimitBytes);
        Assert.True(result.Data.EnableMakeMyTrip);
        Assert.True(result.Data.EnableGoibibo);
    }

    [Fact]
    public async Task SaveSettings_AuditsMaskedTokenAndWebhookReferences()
    {
        var repository = Repository();
        var audit = new RecordingAuditLogService();
        var service = Service(repository, auditLogService: audit);

        var result = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, Request(), Guid.NewGuid());

        Assert.True(result.Success);
        var entry = Assert.Single(audit.Requests);
        Assert.Equal("GoMmtSettings", entry.EntityName);
        Assert.DoesNotContain("vault://", entry.NewValueJson, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"accessTokenReference\":\"configured\"", entry.NewValueJson, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"webhookSecretReference\":\"configured\"", entry.NewValueJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidateToken_ReturnsNotSupportedWithoutLeakingSecretWhenApiIsNotApproved()
    {
        var repository = Repository();
        var service = Service(repository);
        _ = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, Request(), Guid.NewGuid());

        var result = await service.ValidateTokenAsync(repository.Connection.OtaConnectionId, new GoMmtTokenValidationRequest(), Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Equal("NotSupported", result.Data!.Status);
        Assert.Equal("configured", result.Data.AccessTokenReference);
        Assert.DoesNotContain("vault://", result.Data.AccessTokenReference, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PullBookings_DoesNotAdvanceCheckpointWhenLiveEndpointIsNotConfigured()
    {
        var repository = Repository();
        repository.Connection.LastSuccessfulImportOnUtc = new DateTime(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc);
        repository.GoMmtSettings = new GoMmtConnectionSettingsRecord
        {
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            ChannelCode = "GO_MMT",
            ExternalHotelCode = "GOMMT100",
            ApprovedApiContractVersion = "pilot-v1",
            BookingImportEnabled = true,
            LastSuccessfulImportOnUtc = repository.Connection.LastSuccessfulImportOnUtc
        };
        var service = Service(repository, new GoMmtOptions { BookingPullApproved = true });

        var result = await service.PullBookingsAsync(
            repository.Connection.OtaConnectionId,
            new GoMmtBookingPullRequest
            {
                FromUtc = new DateTime(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc),
                ToUtc = new DateTime(2026, 6, 1, 10, 30, 0, DateTimeKind.Utc)
            },
            Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Equal("NotSupported", result.Data!.Status);
        Assert.Equal(new DateTime(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc), repository.Connection.LastSuccessfulImportOnUtc);
    }

    private static GoMmtIntegrationService Service(FakeOtaRepository repository, GoMmtOptions? options = null, RecordingAuditLogService? auditLogService = null) =>
        new(repository, Options.Create(options ?? new GoMmtOptions()), auditLogService);

    private static FakeOtaRepository Repository()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 4;
        repository.Connection.ChannelCode = "GO_MMT";
        repository.Connection.ChannelName = "MakeMyTrip / Goibibo";
        repository.Connection.ExternalHotelCode = "GOMMT100";
        repository.Connection.CredentialReference = "vault://go-mmt/token";
        repository.Connection.WebhookSecretReference = "vault://go-mmt/webhook";
        repository.Connection.ProviderMode = "Manual";
        repository.Connection.Status = "Active";
        return repository;
    }

    private static GoMmtConnectionSettingsRequest Request() => new()
    {
        ProviderMode = "Manual",
        BrandMappingMode = "PayloadBrand",
        ExternalHotelCode = "GOMMT100",
        AccessTokenReference = "vault://go-mmt/token",
        WebhookSecretReference = "vault://go-mmt/webhook",
        EnableMakeMyTrip = true,
        EnableGoibibo = true,
        BookingPollingIntervalMinutes = 5,
        AriBatchSizeLimitBytes = 1_000_000,
        ManualGstTrackingEnabled = true
    };
}
