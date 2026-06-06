using AtithiSuite.Application.Services;
using AtithiSuite.Application.Tests.TestSupport;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class ExpediaAriValidationTests
{
    [Fact]
    public async Task ValidateAsync_RecordsExpediaConnectionModeMappingAndRateModelErrors()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaAriValidationService(repository);
        var connection = ExpediaConnection();
        connection.Status = "Paused";
        connection.IsAriSyncEnabled = false;
        connection.IsReservationImportEnabled = false;
        connection.ProviderMode = "";
        connection.ReservationManagementMode = "";

        var result = await service.ValidateAsync(connection, Request("Rate", roomCode: "", rateCode: "", rateTransmissionType: "BadMode", price: 0));

        Assert.Contains(result, error => error.ErrorCode == "EXPEDIA_ARI_CONNECTION_INACTIVE");
        Assert.Contains(result, error => error.ErrorCode == "EXPEDIA_PROVIDER_MODE_REQUIRED");
        Assert.Contains(result, error => error.ErrorCode == "EXPEDIA_RESERVATION_MODE_REQUIRED");
        Assert.Contains(result, error => error.ErrorCode == "EXPEDIA_RESERVATION_MANAGEMENT_REQUIRED");
        Assert.Contains(result, error => error.ErrorCode == "EXPEDIA_ROOM_MAPPING_MISSING");
        Assert.Contains(result, error => error.ErrorCode == "EXPEDIA_RATE_MAPPING_MISSING");
        Assert.Contains(result, error => error.ErrorCode == "EXPEDIA_RATE_INVALID");
        Assert.Contains(result, error => error.ErrorCode == "EXPEDIA_RATE_TRANSMISSION_INVALID");
    }

    [Fact]
    public async Task ValidateAsync_RecordsExpediaCurrencyAndRestrictionConflicts()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaAriValidationService(repository);

        var result = await service.ValidateAsync(ExpediaConnection(), Request("Restriction", currency: "USD", minStay: 5, maxStay: 2));

        Assert.Contains(result, error => error.ErrorCode == "OTA_ARI_CURRENCY_MISMATCH");
        Assert.Contains(result, error => error.ErrorCode == "EXPEDIA_RESTRICTION_CONFLICT");
        Assert.Contains(result, error => error.ErrorCode == "OTA_ARI_RESTRICTION_CONFLICT");
    }

    [Fact]
    public async Task BuildAsync_UsesExpediaRateTransmissionTypeFromMapping()
    {
        var repository = new FakeOtaRepository();
        repository.Connection = ExpediaConnection();
        repository.Connection.RateSyncMode = "NetRate";
        var builder = new OtaAriModelBuilder(repository, CreateRateInventoryRepository(repository.Connection.HotelId));

        var update = await builder.BuildAsync(repository.Connection, QueueItem("Rate"));

        Assert.Equal("NetRate", update.Rooms.Single().Dates.Single().Rates.Single().RateTransmissionType);
    }

    private static OtaHotelConnectionRecord ExpediaConnection() => new()
    {
        OtaConnectionId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OtaChannelId = 3,
        ChannelCode = "EXPEDIA",
        ChannelName = "Expedia",
        ExternalHotelCode = "EXP100",
        ProviderMode = "EXPEDIA_CONNECT",
        ReservationManagementMode = "BookingNotification",
        CredentialReference = "vault://expedia/credentials",
        Status = "Active",
        IsAriSyncEnabled = true,
        IsReservationImportEnabled = true,
        AutoSyncAvailability = true,
        AutoSyncRates = true,
        AutoSyncRestrictions = true,
        RateSyncMode = "NetRate",
        AriBatchSizeLimitBytes = 1_000_000
    };

    private static OtaAriUpdateRequest Request(
        string syncType,
        string currency = "INR",
        string roomCode = "DLX",
        string rateCode = "BAR",
        string rateTransmissionType = "SellRate",
        decimal? price = 1000m,
        int? minStay = null,
        int? maxStay = null) => new()
    {
        HotelId = Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        OtaChannelId = 3,
        ExternalHotelCode = "EXP100",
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
                        RoomsToSell = 2,
                        Rates =
                        [
                            new()
                            {
                                RatePlanId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
                                ExternalRatePlanCode = rateCode,
                                RateTransmissionType = rateTransmissionType,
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
        OtaChannelId = 3,
        SyncType = syncType,
        RoomTypeId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
        RatePlanId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
        FromDate = new DateOnly(2026, 6, 1),
        ToDate = new DateOnly(2026, 6, 1)
    };

    private static InMemoryRateInventoryRepository CreateRateInventoryRepository(Guid hotelId) =>
        new(
            new[]
            {
                new RoomInventoryRepositoryRow
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    RoomTypeId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                    InventoryDate = new DateOnly(2026, 6, 1),
                    TotalRooms = 5,
                    Status = "Active"
                }
            },
            new[]
            {
                new RoomRateCalendarRepositoryRow
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    RoomTypeId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                    RatePlanId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
                    RateDate = new DateOnly(2026, 6, 1),
                    BaseRate = 1200,
                    Status = "Active"
                }
            });
}
