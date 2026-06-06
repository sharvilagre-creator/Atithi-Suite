using System.Net;
using System.Net.Http.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Core.Entities;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomStatusInventoryEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomStatusInventoryEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task OutOfOrderStatus_ReducesFutureRoomTypeInventory()
    {
        await _factory.ResetDatabaseAsync(context =>
        {
            RoomSetupTestData.SeedRoomSetup(context);
            context.RoomInventories.Add(new RoomInventory
            {
                Id = Guid.Parse("99999999-0000-0000-0000-000000000001"),
                HotelId = RoomSetupTestData.HotelId,
                RoomTypeId = RoomSetupTestData.RoomTypeId,
                InventoryDate = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(1)),
                TotalRooms = 5,
                BookedRooms = 1,
                BlockedRooms = 0,
                Status = "Active",
                CreatedOnUtc = DateTime.UtcNow
            });
        });
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}/status", new
        {
            maintenanceStatus = "OutOfOrder",
            reason = "Leak repair"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<TestDataStore>();
        var inventory = context.RoomInventories.Single(x =>
            x.HotelId == RoomSetupTestData.HotelId &&
            x.RoomTypeId == RoomSetupTestData.RoomTypeId);
        Assert.Equal(4, inventory.TotalRooms);
    }
}
