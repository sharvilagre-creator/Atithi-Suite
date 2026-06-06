using System.Data;
using System.Globalization;
using System.Text.Json;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Polly;

namespace AtithiSuite.Infrastructure.Repositories;

public class RoomRepository : IRoomRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IDbConnectionFactory _db;
    private readonly IAsyncPolicy _retry;

    public RoomRepository(IDbConnectionFactory db, IAsyncPolicy retry)
    {
        _db = db;
        _retry = retry;
    }

    public Task<RoomType?> GetRoomTypeByIdAsync(Guid roomTypeId) =>
        _retry.ExecuteAsync(async () =>
        {
            using var connection = _db.CreateConnection();
            using var grid = await connection.QueryMultipleAsync(new CommandDefinition(
                "dbo.sp_RoomSetup_RoomTypes_Get",
                new { RoomTypeId = roomTypeId },
                commandType: CommandType.StoredProcedure));

            var roomType = await grid.ReadSingleOrDefaultAsync<RoomType>();
            if (roomType is null)
            {
                return null;
            }

            roomType.Rooms = (await grid.ReadAsync<Room>()).ToList();
            return roomType;
        });

    public Task<List<RoomType>> GetRoomTypesByHotelAsync(Guid hotelId) =>
        _retry.ExecuteAsync(async () =>
        {
            using var connection = _db.CreateConnection();
            using var grid = await connection.QueryMultipleAsync(new CommandDefinition(
                "dbo.sp_RoomSetup_RoomTypes_ListByHotel",
                new { HotelId = hotelId },
                commandType: CommandType.StoredProcedure));

            var roomTypes = (await grid.ReadAsync<RoomType>()).ToList();
            var rooms = (await grid.ReadAsync<Room>()).ToList();
            var roomsByType = rooms
                .GroupBy(room => room.RoomTypeId)
                .ToDictionary(group => group.Key, group => (ICollection<Room>)group.ToList());

            foreach (var roomType in roomTypes)
            {
                roomType.Rooms = roomsByType.TryGetValue(roomType.RoomTypeId, out var roomTypeRooms)
                    ? roomTypeRooms
                    : new List<Room>();
            }

            return roomTypes;
        });

    public Task<Guid> CreateRoomTypeAsync(RoomType roomType) =>
        _retry.ExecuteAsync(async () =>
        {
            using var connection = _db.CreateConnection();
            return await connection.QuerySingleAsync<Guid>(new CommandDefinition(
                "dbo.sp_RoomSetup_RoomTypes_CreateLegacy",
                new
                {
                    roomType.RoomTypeId,
                    roomType.HotelId,
                    roomType.Name,
                    roomType.MaxAdults,
                    roomType.MaxChildren,
                    roomType.BasePrice,
                    roomType.IsActive,
                    roomType.RoomTypeCode,
                    roomType.RoomTypeName,
                    roomType.Description,
                    roomType.BaseOccupancy,
                    roomType.MaxOccupancy,
                    roomType.BaseRate,
                    roomType.DisplayOrder,
                    roomType.Status,
                    roomType.CreatedBy
                },
                commandType: CommandType.StoredProcedure));
        });

    public Task<Room?> GetRoomByIdAsync(Guid roomId) =>
        _retry.ExecuteAsync(async () =>
        {
            using var connection = _db.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<Room>(new CommandDefinition(
                "dbo.sp_RoomSetup_Rooms_Get",
                new { RoomId = roomId },
                commandType: CommandType.StoredProcedure));
        });

    public Task<Guid> CreateRoomAsync(Room room) =>
        _retry.ExecuteAsync(async () =>
        {
            using var connection = _db.CreateConnection();
            return await connection.QuerySingleAsync<Guid>(new CommandDefinition(
                "dbo.sp_RoomSetup_Rooms_CreateLegacy",
                new
                {
                    room.RoomId,
                    room.RoomTypeId,
                    room.RoomNumber,
                    room.Floor,
                    room.IsActive,
                    room.HotelId,
                    room.BuildingId,
                    room.FloorId,
                    room.RoomName,
                    room.RoomDisplayName,
                    room.RoomDescription,
                    room.BedTypeId,
                    room.RoomViewTypeId,
                    room.PhoneExtension,
                    room.KeyCardNumber,
                    room.DoorLockReference,
                    room.AreaSqFt,
                    room.AreaSqMtr,
                    room.SmokingAllowed,
                    room.ExtraBedAllowed,
                    room.MaxExtraBeds,
                    room.OccupancyStatus,
                    room.HousekeepingStatus,
                    room.MaintenanceStatus,
                    room.OperationalStatus,
                    room.IsAvailableForBooking,
                    room.IsFeatured,
                    room.DisplayOrder,
                    room.Remarks,
                    room.CreatedBy
                },
                commandType: CommandType.StoredProcedure));
        });

    public Task GenerateAvailabilityAsync(Guid roomId, int days = 365) =>
        _retry.ExecuteAsync(async () =>
        {
            using var connection = _db.CreateConnection();
            await connection.ExecuteAsync(new CommandDefinition(
                "dbo.sp_RoomSetup_RoomAvailability_Generate",
                new { RoomId = roomId, StartDate = DateTime.UtcNow.Date, Days = days },
                commandType: CommandType.StoredProcedure));
        });

    public Task BlockDatesAsync(Guid roomId, IEnumerable<DateOnly> dates) =>
        SetAvailabilityAsync(roomId, dates, isBooked: true);

    public Task UnblockDatesAsync(Guid roomId, IEnumerable<DateOnly> dates) =>
        SetAvailabilityAsync(roomId, dates, isBooked: false);

    private Task SetAvailabilityAsync(Guid roomId, IEnumerable<DateOnly> dates, bool isBooked) =>
        _retry.ExecuteAsync(async () =>
        {
            var normalizedDates = dates
                .Distinct()
                .Select(date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                .ToArray();

            if (normalizedDates.Length == 0)
            {
                return;
            }

            using var connection = _db.CreateConnection();
            await connection.ExecuteAsync(new CommandDefinition(
                "dbo.sp_RoomSetup_RoomAvailability_SetBooked",
                new
                {
                    RoomId = roomId,
                    DatesJson = JsonSerializer.Serialize(normalizedDates, JsonOptions),
                    IsBooked = isBooked
                },
                commandType: CommandType.StoredProcedure));
        });
}
