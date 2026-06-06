using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtAriValidationTests
{
    [Fact]
    public async Task ValidateAsync_RecordsGoMmtConfigurationGateErrors()
    {
        var repository = GoMmtRepository();
        repository.Connection.Status = "Paused";
        repository.Connection.IsAriSyncEnabled = false;
        repository.GoMmtSettings = GoMmtSettings(repository.Connection);
        repository.GoMmtSettings.ApprovedApiContractVersion = null;
        repository.GoMmtSettings.AccessTokenReference = "";
        repository.GoMmtSettings.EnableMakeMyTrip = false;
        repository.GoMmtSettings.EnableGoibibo = false;
        var service = new OtaAriValidationService(repository);

        var result = await service.ValidateAsync(repository.Connection, Request("Rate"));

        Assert.Contains(result, error => error.ErrorCode == "GO_MMT_ARI_CONNECTION_INACTIVE");
        Assert.Contains(result, error => error.ErrorCode == "GO_MMT_API_NOT_APPROVED");
        Assert.Contains(result, error => error.ErrorCode == "GO_MMT_ACCESS_TOKEN_REQUIRED");
        Assert.Contains(result, error => error.ErrorCode == "GO_MMT_BRAND_DISABLED");
    }

    [Fact]
    public async Task ValidateAsync_RecordsGoMmtMappingRateCurrencyAndRestrictionErrors()
    {
        var repository = GoMmtRepository();
        repository.GoMmtSettings = GoMmtSettings(repository.Connection);
        var service = new OtaAriValidationService(repository);

        var result = await service.ValidateAsync(
            repository.Connection,
            Request(
                "Restriction",
                currency: "USD",
                roomCode: "",
                rateCode: "",
                packageCode: "",
                productCode: "",
                roomsToSell: -1,
                price: 0,
                minStay: 5,
                maxStay: 2));

        Assert.Contains(result, error => error.ErrorCode == "GO_MMT_CURRENCY_MISMATCH");
        Assert.Contains(result, error => error.ErrorCode == "GO_MMT_ROOM_MAPPING_MISSING");
        Assert.Contains(result, error => error.ErrorCode == "GO_MMT_NEGATIVE_AVAILABILITY");
        Assert.Contains(result, error => error.ErrorCode == "GO_MMT_RATE_INVALID");
        Assert.Contains(result, error => error.ErrorCode == "GO_MMT_RATE_MAPPING_MISSING");
        Assert.Contains(result, error => error.ErrorCode == "GO_MMT_PACKAGE_MAPPING_MISSING");
        Assert.Contains(result, error => error.ErrorCode == "GO_MMT_RESTRICTION_INVALID");
    }

    [Fact]
    public async Task BuildAsync_CarriesGoMmtPackageAndLinkedRateFields()
    {
        var repository = GoMmtRepository();
        var builder = new OtaAriModelBuilder(repository);

        var update = await builder.BuildAsync(repository.Connection, QueueItem("Rate"));
        var rate = update.Rooms.Single().Dates.Single().Rates.Single();

        Assert.Equal("DLX-BAR-BF", rate.ExternalPackageCode);
        Assert.Equal("Deluxe BAR Breakfast", rate.ExternalPackageName);
        Assert.Equal("BF", rate.ExternalMealPlanCode);
        Assert.Equal("BREAKFAST", rate.ExternalInclusionCode);
    }

    private static FakeOtaRepository GoMmtRepository()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 4;
        repository.Connection.ChannelCode = "GO_MMT";
        repository.Connection.ChannelName = "MakeMyTrip / Goibibo";
        repository.Connection.ExternalHotelCode = "GOMMT100";
        repository.Connection.ProviderMode = "Hybrid";
        repository.Connection.CredentialReference = "vault://go-mmt/access-token";
        repository.Connection.ApiBaseUrl = "https://go-mmt.test";
        repository.Connection.AriBatchSizeLimitBytes = 1_000_000;
        repository.Connection.IsAriSyncEnabled = true;
        repository.Connection.AutoSyncAvailability = true;
        repository.Connection.AutoSyncRates = true;
        repository.Connection.AutoSyncRestrictions = true;
        return repository;
    }

    private static GoMmtConnectionSettingsRecord GoMmtSettings(OtaHotelConnectionRecord connection) => new()
    {
        OtaConnectionId = connection.OtaConnectionId,
        HotelId = connection.HotelId,
        OtaChannelId = connection.OtaChannelId,
        ChannelCode = "GO_MMT",
        ExternalHotelCode = connection.ExternalHotelCode,
        ConnectionStatus = connection.Status,
        ProviderMode = "Hybrid",
        AccessTokenReference = connection.CredentialReference,
        ApprovedApiContractVersion = "pilot-2026-06",
        EnableMakeMyTrip = true,
        EnableGoibibo = true,
        PushAvailabilityEnabled = true,
        PushRatesEnabled = true,
        PushRestrictionsEnabled = true
    };

    private static OtaAriUpdateRequest Request(
        string syncType,
        string currency = "INR",
        string roomCode = "DLX",
        string rateCode = "BAR",
        string? packageCode = "DLX-BAR-BF",
        string? productCode = null,
        int roomsToSell = 2,
        decimal? price = 1000m,
        int? minStay = null,
        int? maxStay = null) => new()
    {
        HotelId = Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        OtaChannelId = 4,
        ExternalHotelCode = "GOMMT100",
        CurrencyCode = currency,
        SyncType = syncType,
        FromDate = new DateOnly(2026, 6, 1),
        ToDate = new DateOnly(2026, 6, 1),
        Rooms =
        [
            new()
            {
                RoomTypeId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                ExternalRoomTypeCode = roomCode,
                Dates =
                [
                    new()
                    {
                        Date = new DateOnly(2026, 6, 1),
                        RoomsToSell = roomsToSell,
                        Rates =
                        [
                            new()
                            {
                                RatePlanId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
                                ExternalRatePlanCode = rateCode,
                                ExternalPackageCode = packageCode,
                                ExternalProductCode = productCode,
                                Price = price,
                                MinimumStay = minStay,
                                MaximumStay = maxStay
                            }
                        ]
                    }
                ]
            }
        ]
    };

    private static OtaSyncQueueRecord QueueItem(string syncType) => new()
    {
        OtaConnectionId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OtaChannelId = 4,
        ChannelCode = "GO_MMT",
        SyncType = syncType,
        RoomTypeId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
        RatePlanId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
        FromDate = new DateOnly(2026, 6, 1),
        ToDate = new DateOnly(2026, 6, 1)
    };
}
