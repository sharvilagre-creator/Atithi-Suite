using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class AgodaConnectionEndpointsTests
{
    [Fact]
    public async Task AgodaSettings_ReturnsSettings()
    {
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), new FakeAgodaIntegrationService());

        var result = await controller.AgodaSettings(Guid.NewGuid(), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var settings = Assert.IsType<AgodaConnectionSettingsResponse>(ok.Value);
        Assert.Equal("AGODA", settings.ChannelCode);
    }

    [Fact]
    public async Task UpdateAgodaSettings_ReturnsBadRequestWhenValidationFailsInService()
    {
        var service = new FakeAgodaIntegrationService { SaveSucceeds = false };
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), service);

        var result = await controller.UpdateAgodaSettings(Guid.NewGuid(), Request(), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task RefreshAgodaToken_ReturnsOk()
    {
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), new FakeAgodaIntegrationService());

        var result = await controller.RefreshAgodaToken(Guid.NewGuid(), new AgodaTokenRefreshRequest { ForceRefresh = true }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaApiResponse<AgodaTokenStatusResponse>>(ok.Value);
        Assert.Equal("Active", body.Data!.Status);
    }

    [Fact]
    public async Task PullAgodaBookings_ReturnsAccepted()
    {
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), new FakeAgodaIntegrationService());

        var result = await controller.PullAgodaBookings(Guid.NewGuid(), new AgodaBookingPullRequest
        {
            FromUtc = DateTime.UtcNow.AddHours(-1),
            ToUtc = DateTime.UtcNow
        }, CancellationToken.None);

        Assert.IsType<AcceptedResult>(result);
    }

    private static AgodaConnectionSettingsRequest Request() => new()
    {
        ProviderMode = "YCS",
        AgodaApiVersion = "YCS5",
        ExternalHotelCode = "AGH100",
        OAuthClientIdReference = "vault://agoda/client-id",
        OAuthClientSecretReference = "vault://agoda/client-secret",
        BookingPollingIntervalMinutes = 5
    };
}

internal sealed class FakeAgodaIntegrationService : IAgodaIntegrationService
{
    public bool SaveSucceeds { get; set; } = true;

    public Task<AgodaConnectionSettingsResponse?> GetSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<AgodaConnectionSettingsResponse?>(Settings(connectionId));

    public Task<OtaApiResponse<AgodaConnectionSettingsResponse>> SaveSettingsAsync(Guid connectionId, AgodaConnectionSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<AgodaConnectionSettingsResponse>
        {
            Success = SaveSucceeds,
            Message = SaveSucceeds ? "Saved" : "Failed",
            Data = SaveSucceeds ? Settings(connectionId) : null
        });

    public Task<OtaApiResponse<AgodaTokenStatusResponse>> RefreshTokenAsync(Guid connectionId, AgodaTokenRefreshRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<AgodaTokenStatusResponse>
        {
            Success = true,
            Message = "Refreshed",
            Data = new AgodaTokenStatusResponse { Status = "Active", TokenType = "Bearer" }
        });

    public Task<OtaApiResponse<AgodaProductFetchResponse>> FetchProductsAsync(Guid connectionId, AgodaProductFetchRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<AgodaProductFetchResponse>
        {
            Success = true,
            Message = "Fetched",
            Data = new AgodaProductFetchResponse { Items = [new() { ExternalProductCode = "AGH100-DLX-BAR" }] }
        });

    public Task<OtaApiResponse<AgodaBookingPullResponse>> PullBookingsAsync(Guid connectionId, AgodaBookingPullRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaApiResponse<AgodaBookingPullResponse>
        {
            Success = true,
            Message = "Pulled",
            Data = new AgodaBookingPullResponse { FetchedCount = 1, PullWindowFromUtc = request.FromUtc, PullWindowToUtc = request.ToUtc }
        });

    public Task<AgodaHealthPage> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new AgodaHealthPage { Items = [new() { ConnectionId = Guid.NewGuid(), ProviderMode = "YCS", TokenStatus = "Active" }], TotalCount = 1 });

    private static AgodaConnectionSettingsResponse Settings(Guid connectionId) => new()
    {
        ConnectionId = connectionId,
        HotelId = Guid.NewGuid(),
        OtaChannelId = 2,
        ChannelCode = "AGODA",
        ProviderMode = "YCS",
        AgodaApiVersion = "YCS5",
        ExternalHotelCode = "AGH100",
        OAuthClientIdReference = "configured",
        OAuthClientSecretReference = "configured",
        BookingPollingIntervalMinutes = 5,
        TokenStatus = new AgodaTokenStatusResponse { Status = "Active", TokenType = "Bearer" }
    };
}
