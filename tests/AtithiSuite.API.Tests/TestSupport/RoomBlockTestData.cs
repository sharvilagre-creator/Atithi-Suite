using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public static class RoomBlockTestData
{
    public static CreateRoomBlockCommand ActiveOwnerBlockCommand(
        Guid hotelId,
        Guid roomId,
        DateOnly fromDate,
        DateOnly toDate,
        Guid actorUserId) =>
        new()
        {
            HotelId = hotelId,
            RoomId = roomId,
            BlockType = "OwnerBlocked",
            Reason = "Legacy manual block",
            FromDate = fromDate,
            ToDate = toDate,
            ActorUserId = actorUserId
        };

    public static RoomMaintenanceBlockResult ActiveOwnerBlockResult(
        Guid hotelId,
        Guid roomId,
        DateOnly fromDate,
        DateOnly toDate) =>
        new()
        {
            Id = Guid.NewGuid(),
            HotelId = hotelId,
            RoomId = roomId,
            BlockType = "OwnerBlocked",
            Reason = "Legacy manual block",
            FromDate = fromDate,
            ToDate = toDate,
            BlockStatus = "Active"
        };
}
