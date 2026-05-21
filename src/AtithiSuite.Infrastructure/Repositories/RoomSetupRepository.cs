using System.Data;
using System.Text.Json;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public class RoomSetupRepository : IRoomSetupRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly AppDbContext _context;
    private readonly IDbConnectionFactory _db;

    public RoomSetupRepository(AppDbContext context, IDbConnectionFactory db)
    {
        _context = context;
        _db = db;
    }

    public IQueryable<BedType> BedTypes => _context.BedTypes;
    public IQueryable<RoomViewType> RoomViewTypes => _context.RoomViewTypes;
    public IQueryable<Building> Buildings => _context.Buildings;
    public IQueryable<Floor> Floors => _context.Floors;
    public IQueryable<RoomType> RoomTypes => _context.RoomTypes;
    public IQueryable<Room> Rooms => _context.Rooms;
    public IQueryable<BookingRoom> BookingRooms => _context.BookingRooms;

    public async Task<BedTypeListResult> ListBedTypesAsync(BedTypeListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<BedTypeDataRow>(new CommandDefinition(
            "dbo.sp_RoomSetup_BedTypes_List",
            new
            {
                command.LanguageCode,
                command.Search,
                command.Status,
                command.Sort,
                command.Page,
                PageSize = command.PageSize
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new BedTypeListResult
        {
            Items = rows,
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0
        };
    }

    public async Task<BedTypeDataRow> CreateBedTypeAsync(BedTypeWriteCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<BedTypeDataRow>(new CommandDefinition(
            "dbo.sp_RoomSetup_BedTypes_Create",
            new
            {
                command.BedTypeCode,
                command.BedTypeName,
                command.Description,
                command.DisplayOrder,
                command.Status
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateBedTypeAsync(BedTypeWriteCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_RoomSetup_BedTypes_Update",
            new
            {
                command.Id,
                command.LanguageCode,
                command.BedTypeCode,
                command.BedTypeName,
                command.Description,
                command.DisplayOrder,
                command.Status
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<bool> SoftDeleteBedTypeAsync(long id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_RoomSetup_BedTypes_Delete",
            new { Id = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<RoomViewTypeListResult> ListRoomViewTypesAsync(RoomViewTypeListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<RoomViewTypeDataRow>(new CommandDefinition(
            "dbo.sp_RoomSetup_RoomViewTypes_List",
            new
            {
                command.LanguageCode,
                command.Search,
                command.Status,
                command.Sort,
                command.Page,
                PageSize = command.PageSize
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new RoomViewTypeListResult
        {
            Items = rows,
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0
        };
    }

    public async Task<RoomViewTypeDataRow> CreateRoomViewTypeAsync(RoomViewTypeWriteCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<RoomViewTypeDataRow>(new CommandDefinition(
            "dbo.sp_RoomSetup_RoomViewTypes_Create",
            new
            {
                command.ViewTypeCode,
                command.ViewTypeName,
                command.Description,
                command.DisplayOrder,
                command.Status
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateRoomViewTypeAsync(RoomViewTypeWriteCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_RoomSetup_RoomViewTypes_Update",
            new
            {
                command.Id,
                command.LanguageCode,
                command.ViewTypeCode,
                command.ViewTypeName,
                command.Description,
                command.DisplayOrder,
                command.Status
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<bool> SoftDeleteRoomViewTypeAsync(long id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_RoomSetup_RoomViewTypes_Delete",
            new { Id = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<BuildingListResult> ListBuildingsAsync(BuildingListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<BuildingDataRow>(new CommandDefinition(
            "dbo.sp_PropertySetup_Buildings_List",
            new
            {
                command.HotelId,
                command.LanguageCode,
                command.Search,
                command.Status,
                command.Sort,
                command.Page,
                PageSize = command.PageSize
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new BuildingListResult
        {
            Items = rows,
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0
        };
    }

    public async Task<BuildingDataRow> CreateBuildingAsync(BuildingWriteCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<BuildingDataRow>(new CommandDefinition(
            "dbo.sp_PropertySetup_Buildings_Create",
            new
            {
                command.HotelId,
                command.BuildingCode,
                command.BuildingName,
                command.Description,
                command.DisplayOrder,
                command.Status,
                command.ActorUserId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateBuildingAsync(BuildingWriteCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_PropertySetup_Buildings_Update",
            new
            {
                command.Id,
                command.HotelId,
                command.LanguageCode,
                command.BuildingCode,
                command.BuildingName,
                command.Description,
                command.DisplayOrder,
                command.Status,
                command.ActorUserId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<bool> SoftDeleteBuildingAsync(long id, Guid hotelId, Guid? actorUserId = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_PropertySetup_Buildings_Delete",
            new { Id = id, HotelId = hotelId, ActorUserId = actorUserId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<FloorListResult> ListFloorsAsync(FloorListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<FloorDataRow>(new CommandDefinition(
            "dbo.sp_PropertySetup_Floors_List",
            new
            {
                command.HotelId,
                command.LanguageCode,
                command.Search,
                command.Status,
                command.Sort,
                command.Page,
                PageSize = command.PageSize
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new FloorListResult
        {
            Items = rows,
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0
        };
    }

    public async Task<FloorDataRow> CreateFloorAsync(FloorWriteCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<FloorDataRow>(new CommandDefinition(
            "dbo.sp_PropertySetup_Floors_Create",
            new
            {
                command.HotelId,
                command.BuildingId,
                command.FloorCode,
                command.FloorName,
                command.FloorNumber,
                command.Description,
                command.DisplayOrder,
                command.Status,
                command.ActorUserId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateFloorAsync(FloorWriteCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_PropertySetup_Floors_Update",
            new
            {
                command.Id,
                command.HotelId,
                command.BuildingId,
                command.LanguageCode,
                command.FloorCode,
                command.FloorName,
                command.FloorNumber,
                command.Description,
                command.DisplayOrder,
                command.Status,
                command.ActorUserId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<bool> SoftDeleteFloorAsync(long id, Guid hotelId, Guid? actorUserId = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_PropertySetup_Floors_Delete",
            new { Id = id, HotelId = hotelId, ActorUserId = actorUserId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<RoomTypeMasterListResult> ListRoomTypesAsync(RoomTypeMasterListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<RoomTypeMasterDataRow>(new CommandDefinition(
            "dbo.sp_RoomSetup_RoomTypes_List",
            new
            {
                command.HotelId,
                command.LanguageCode,
                command.Search,
                command.Status,
                command.Sort,
                command.Page,
                PageSize = command.PageSize
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new RoomTypeMasterListResult
        {
            Items = rows,
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0
        };
    }

    public async Task<RoomMasterListResult> ListRoomsAsync(RoomMasterListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<RoomMasterDataRow>(new CommandDefinition(
            "dbo.sp_RoomSetup_Rooms_List",
            new
            {
                command.HotelId,
                command.LanguageCode,
                command.Search,
                command.BuildingId,
                command.FloorId,
                command.RoomTypeId,
                command.OccupancyStatus,
                command.HousekeepingStatus,
                command.MaintenanceStatus,
                command.OperationalStatus,
                command.IsAvailableForBooking,
                command.Sort,
                command.Page,
                PageSize = command.PageSize
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new RoomMasterListResult
        {
            Items = rows,
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0
        };
    }

    public async Task<BulkRoomCreateResult> BulkCreateRoomsAsync(BulkRoomCreateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rowsJson = JsonSerializer.Serialize(command.Rooms, JsonOptions);
        var rows = (await connection.QueryAsync<BulkRoomCreateRow>(new CommandDefinition(
            "dbo.sp_RoomSetup_Rooms_BulkCreate",
            new
            {
                command.HotelId,
                command.BuildingId,
                command.FloorId,
                command.RoomTypeId,
                command.BedTypeId,
                command.RoomViewTypeId,
                command.RoomDescription,
                command.AreaSqFt,
                command.AreaSqMtr,
                command.SmokingAllowed,
                command.ExtraBedAllowed,
                command.MaxExtraBeds,
                command.OccupancyStatus,
                command.HousekeepingStatus,
                command.MaintenanceStatus,
                command.OperationalStatus,
                command.IsAvailableForBooking,
                command.IsFeatured,
                command.Remarks,
                RoomsJson = rowsJson
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new BulkRoomCreateResult { Rows = rows };
    }

    public async Task<RoomStatusUpdateResult> UpdateRoomStatusesAsync(RoomStatusUpdateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var roomIdsJson = JsonSerializer.Serialize(command.RoomIds, JsonOptions);
        var rows = (await connection.QueryAsync<RoomStatusUpdateRow>(new CommandDefinition(
            "dbo.sp_RoomSetup_Rooms_StatusUpdate",
            new
            {
                command.HotelId,
                RoomIdsJson = roomIdsJson,
                command.OccupancyStatus,
                command.HousekeepingStatus,
                command.MaintenanceStatus,
                command.OperationalStatus,
                command.IsAvailableForBooking,
                command.Reason,
                command.OverrideAllowed,
                command.ActorUserId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new RoomStatusUpdateResult { Rows = rows };
    }

    public void AddBedType(BedType bedType) => _context.BedTypes.Add(bedType);

    public void AddRoomViewType(RoomViewType roomViewType) => _context.RoomViewTypes.Add(roomViewType);

    public void AddFloor(Floor floor) => _context.Floors.Add(floor);

    public void AddRoomType(RoomType roomType) => _context.RoomTypes.Add(roomType);

    public void AddRoom(Room room) => _context.Rooms.Add(room);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
