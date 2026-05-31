using System.Data;
using System.Text.Json;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.EntityFrameworkCore;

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
    public IQueryable<Hotel> Hotels => _context.Hotels;
    public IQueryable<RoomType> RoomTypes => _context.RoomTypes;
    public IQueryable<Room> Rooms => _context.Rooms;
    public IQueryable<RoomStatusHistory> RoomStatusHistories => _context.RoomStatusHistory;
    public IQueryable<RoomMediaAsset> RoomMediaAssets => _context.RoomMediaAssets;
    public IQueryable<Amenity> Amenities => _context.Amenities;
    public IQueryable<RoomAmenity> RoomAmenities => _context.RoomAmenities;
    public IQueryable<BookingRoom> BookingRooms => _context.BookingRooms;

    public async Task<BedTypeListResult> ListBedTypesAsync(BedTypeListCommand command, CancellationToken cancellationToken = default)
    {
        if (!UsesStoredProcedures)
        {
            return await ListBedTypesFromContextAsync(command, cancellationToken);
        }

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
        if (!UsesStoredProcedures)
        {
            var bedType = new BedType
            {
                Id = await NextBedTypeIdAsync(cancellationToken),
                BedTypeCode = command.BedTypeCode,
                BedTypeName = command.BedTypeName,
                Description = command.Description,
                DisplayOrder = command.DisplayOrder,
                Status = command.Status,
                CreatedOnUtc = DateTime.UtcNow
            };

            _context.BedTypes.Add(bedType);
            await _context.SaveChangesAsync(cancellationToken);
            return ToDataRow(bedType, totalCount: 1);
        }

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
        if (!UsesStoredProcedures)
        {
            var bedType = await _context.BedTypes.FirstOrDefaultAsync(x => x.Id == command.Id && !x.IsDeleted, cancellationToken);
            if (bedType is null) return false;

            bedType.BedTypeCode = command.BedTypeCode;
            bedType.BedTypeName = command.BedTypeName;
            bedType.Description = command.Description;
            bedType.DisplayOrder = command.DisplayOrder;
            bedType.Status = command.Status;
            bedType.ModifiedOnUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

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
        if (!UsesStoredProcedures)
        {
            var bedType = await _context.BedTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
            if (bedType is null) return false;

            bedType.IsDeleted = true;
            bedType.Status = "Inactive";
            bedType.DeletedOnUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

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
        if (!UsesStoredProcedures)
        {
            return await ListRoomViewTypesFromContextAsync(command, cancellationToken);
        }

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
        if (!UsesStoredProcedures)
        {
            var roomViewType = new RoomViewType
            {
                Id = await NextRoomViewTypeIdAsync(cancellationToken),
                ViewTypeCode = command.ViewTypeCode,
                ViewTypeName = command.ViewTypeName,
                Description = command.Description,
                DisplayOrder = command.DisplayOrder,
                Status = command.Status,
                CreatedOnUtc = DateTime.UtcNow
            };

            _context.RoomViewTypes.Add(roomViewType);
            await _context.SaveChangesAsync(cancellationToken);
            return ToDataRow(roomViewType, totalCount: 1);
        }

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
        if (!UsesStoredProcedures)
        {
            var roomViewType = await _context.RoomViewTypes.FirstOrDefaultAsync(x => x.Id == command.Id && !x.IsDeleted, cancellationToken);
            if (roomViewType is null) return false;

            roomViewType.ViewTypeCode = command.ViewTypeCode;
            roomViewType.ViewTypeName = command.ViewTypeName;
            roomViewType.Description = command.Description;
            roomViewType.DisplayOrder = command.DisplayOrder;
            roomViewType.Status = command.Status;
            roomViewType.ModifiedOnUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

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
        if (!UsesStoredProcedures)
        {
            var roomViewType = await _context.RoomViewTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
            if (roomViewType is null) return false;

            roomViewType.IsDeleted = true;
            roomViewType.Status = "Inactive";
            roomViewType.DeletedOnUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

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
        if (!UsesStoredProcedures)
        {
            return await ListBuildingsFromContextAsync(command, cancellationToken);
        }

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
        if (!UsesStoredProcedures)
        {
            var building = new Building
            {
                Id = await NextBuildingIdAsync(cancellationToken),
                HotelId = command.HotelId,
                BuildingCode = command.BuildingCode,
                BuildingName = command.BuildingName,
                Description = command.Description,
                DisplayOrder = command.DisplayOrder,
                Status = command.Status,
                CreatedBy = command.ActorUserId,
                CreatedOnUtc = DateTime.UtcNow
            };

            _context.Buildings.Add(building);
            await _context.SaveChangesAsync(cancellationToken);
            return await ToBuildingDataRowAsync(building, totalCount: 1, cancellationToken);
        }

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
        if (!UsesStoredProcedures)
        {
            var building = await _context.Buildings.FirstOrDefaultAsync(
                x => x.Id == command.Id && x.HotelId == command.HotelId && !x.IsDeleted,
                cancellationToken);
            if (building is null) return false;

            building.BuildingCode = command.BuildingCode;
            building.BuildingName = command.BuildingName;
            building.Description = command.Description;
            building.DisplayOrder = command.DisplayOrder;
            building.Status = command.Status;
            building.ModifiedBy = command.ActorUserId;
            building.ModifiedOnUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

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
        if (!UsesStoredProcedures)
        {
            var building = await _context.Buildings.FirstOrDefaultAsync(
                x => x.Id == id && x.HotelId == hotelId && !x.IsDeleted,
                cancellationToken);
            if (building is null) return false;

            building.IsDeleted = true;
            building.Status = "Inactive";
            building.DeletedBy = actorUserId;
            building.DeletedOnUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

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
        if (!UsesStoredProcedures)
        {
            return await ListFloorsFromContextAsync(command, cancellationToken);
        }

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
        if (!UsesStoredProcedures)
        {
            var floor = new Floor
            {
                Id = await NextFloorIdAsync(cancellationToken),
                HotelId = command.HotelId,
                BuildingId = command.BuildingId,
                FloorCode = command.FloorCode,
                FloorName = command.FloorName,
                FloorNumber = command.FloorNumber,
                Description = command.Description,
                DisplayOrder = command.DisplayOrder,
                Status = command.Status,
                CreatedBy = command.ActorUserId,
                CreatedOnUtc = DateTime.UtcNow
            };

            _context.Floors.Add(floor);
            await _context.SaveChangesAsync(cancellationToken);
            return await ToFloorDataRowAsync(floor, totalCount: 1, cancellationToken);
        }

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
        if (!UsesStoredProcedures)
        {
            var floor = await _context.Floors.FirstOrDefaultAsync(
                x => x.Id == command.Id && x.HotelId == command.HotelId && !x.IsDeleted,
                cancellationToken);
            if (floor is null) return false;

            floor.BuildingId = command.BuildingId;
            floor.FloorCode = command.FloorCode;
            floor.FloorName = command.FloorName;
            floor.FloorNumber = command.FloorNumber;
            floor.Description = command.Description;
            floor.DisplayOrder = command.DisplayOrder;
            floor.Status = command.Status;
            floor.ModifiedBy = command.ActorUserId;
            floor.ModifiedOnUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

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
        if (!UsesStoredProcedures)
        {
            var floor = await _context.Floors.FirstOrDefaultAsync(
                x => x.Id == id && x.HotelId == hotelId && !x.IsDeleted,
                cancellationToken);
            if (floor is null) return false;

            floor.IsDeleted = true;
            floor.Status = "Inactive";
            floor.DeletedBy = actorUserId;
            floor.DeletedOnUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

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
        if (!UsesStoredProcedures)
        {
            return await ListRoomTypesFromContextAsync(command, cancellationToken);
        }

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
        if (!UsesStoredProcedures)
        {
            return await ListRoomsFromContextAsync(command, cancellationToken);
        }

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
        if (!UsesStoredProcedures)
        {
            return await BulkCreateRoomsFromContextAsync(command, cancellationToken);
        }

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

    public async Task AddRoomImportBatchAsync(RoomImportBatch batch, CancellationToken cancellationToken = default)
    {
        _context.RoomImportBatches.Add(batch);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<RoomImportBatch?> GetRoomImportBatchAsync(Guid batchId, CancellationToken cancellationToken = default) =>
        await _context.RoomImportBatches
            .Include(x => x.Rows)
            .FirstOrDefaultAsync(x => x.Id == batchId, cancellationToken);

    public async Task<RoomStatusUpdateResult> UpdateRoomStatusesAsync(RoomStatusUpdateCommand command, CancellationToken cancellationToken = default)
    {
        if (!UsesStoredProcedures)
        {
            return await UpdateRoomStatusesFromContextAsync(command, cancellationToken);
        }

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

    public async Task<IReadOnlyList<Room>> ListRoomsForReportsAsync(RoomReportQueryCommand command, CancellationToken cancellationToken = default)
    {
        var query = ApplyRoomReportFilters(_context.Rooms
            .AsNoTracking()
            .Include(x => x.Hotel)
            .Include(x => x.Building)
            .Include(x => x.FloorMaster)
            .Include(x => x.RoomType)
            .Where(x => !x.IsDeleted), command);

        return await ApplyRoomReportSort(query, command.Sort).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RoomStatusHistory>> ListRoomStatusHistoryForReportsAsync(RoomReportQueryCommand command, CancellationToken cancellationToken = default)
    {
        var query = _context.RoomStatusHistory
            .AsNoTracking()
            .Include(x => x.Room)
            .ThenInclude(x => x.Hotel)
            .Include(x => x.Room)
            .ThenInclude(x => x.Building)
            .Include(x => x.Room)
            .ThenInclude(x => x.FloorMaster)
            .Include(x => x.Room)
            .ThenInclude(x => x.RoomType)
            .Where(x => !x.Room.IsDeleted);

        if (command.HotelId.HasValue) query = query.Where(x => x.Room.HotelId == command.HotelId.Value);
        if (command.BuildingId is > 0) query = query.Where(x => x.Room.BuildingId == command.BuildingId);
        if (command.FloorId is > 0) query = query.Where(x => x.Room.FloorId == command.FloorId);
        if (command.RoomTypeId is { } roomTypeId && roomTypeId != Guid.Empty) query = query.Where(x => x.Room.RoomTypeId == roomTypeId);
        if (command.FromDate.HasValue)
        {
            var from = command.FromDate.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(x => x.CreatedOnUtc >= from);
        }

        if (command.ToDate.HasValue)
        {
            var to = command.ToDate.Value.ToDateTime(TimeOnly.MaxValue);
            query = query.Where(x => x.CreatedOnUtc <= to);
        }

        return await query.OrderByDescending(x => x.CreatedOnUtc).ThenBy(x => x.Room.RoomNumber).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BookingRoom>> ListRoomAssignmentsForReportsAsync(RoomReportQueryCommand command, CancellationToken cancellationToken = default)
    {
        var query = _context.BookingRooms
            .AsNoTracking()
            .Include(x => x.Booking)
            .ThenInclude(x => x.User)
            .Include(x => x.Room)
            .ThenInclude(x => x.Hotel)
            .Include(x => x.Room)
            .ThenInclude(x => x.RoomType)
            .Include(x => x.Room)
            .ThenInclude(x => x.Building)
            .Include(x => x.Room)
            .ThenInclude(x => x.FloorMaster)
            .Where(x => !x.Room.IsDeleted);

        if (command.HotelId.HasValue) query = query.Where(x => x.Room.HotelId == command.HotelId.Value);
        if (command.BuildingId is > 0) query = query.Where(x => x.Room.BuildingId == command.BuildingId);
        if (command.FloorId is > 0) query = query.Where(x => x.Room.FloorId == command.FloorId);
        if (command.RoomTypeId is { } roomTypeId && roomTypeId != Guid.Empty) query = query.Where(x => x.Room.RoomTypeId == roomTypeId);
        if (command.FromDate.HasValue) query = query.Where(x => x.Booking.CheckInDate >= command.FromDate.Value);
        if (command.ToDate.HasValue) query = query.Where(x => x.Booking.CheckOutDate <= command.ToDate.Value);
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            var search = command.Search.Trim().ToLower();
            query = query.Where(x =>
                x.Room.RoomNumber.ToLower().Contains(search) ||
                x.Room.RoomType.Name.ToLower().Contains(search) ||
                x.Booking.BookingStatus.ToLower().Contains(search) ||
                x.Booking.User.FirstName.ToLower().Contains(search) ||
                (x.Booking.User.LastName != null && x.Booking.User.LastName.ToLower().Contains(search)));
        }

        return await query
            .OrderByDescending(x => x.Booking.CheckInDate)
            .ThenBy(x => x.Room.RoomNumber)
            .ToListAsync(cancellationToken);
    }

    public async Task AdjustFutureRoomInventoryAsync(Guid hotelId, Guid roomTypeId, int totalRoomsDelta, DateOnly fromDate, CancellationToken cancellationToken = default)
    {
        if (totalRoomsDelta == 0)
        {
            return;
        }

        var rows = await _context.RoomInventories
            .Where(x => x.HotelId == hotelId && x.RoomTypeId == roomTypeId && x.InventoryDate >= fromDate)
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
        {
            return;
        }

        var now = DateTime.UtcNow;
        foreach (var row in rows)
        {
            var minimumTotal = row.BookedRooms + row.BlockedRooms;
            row.TotalRooms = Math.Max(minimumTotal, row.TotalRooms + totalRoomsDelta);
            row.ModifiedOnUtc = now;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public void AddBedType(BedType bedType) => _context.BedTypes.Add(bedType);

    public void AddRoomViewType(RoomViewType roomViewType) => _context.RoomViewTypes.Add(roomViewType);

    public void AddFloor(Floor floor) => _context.Floors.Add(floor);

    public void AddRoomType(RoomType roomType) => _context.RoomTypes.Add(roomType);

    public void AddRoom(Room room) => _context.Rooms.Add(room);

    public void AddRoomStatusHistory(RoomStatusHistory history) => _context.RoomStatusHistory.Add(history);

    public void AddRoomMediaAsset(RoomMediaAsset asset) => _context.RoomMediaAssets.Add(asset);

    public void AddRoomAmenity(RoomAmenity amenity) => _context.RoomAmenities.Add(amenity);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);

    private bool UsesStoredProcedures => _context.Database.IsRelational();

    private async Task<BedTypeListResult> ListBedTypesFromContextAsync(BedTypeListCommand command, CancellationToken cancellationToken)
    {
        var rows = await _context.BedTypes.AsNoTracking()
            .Where(x => !x.IsDeleted)
            .ToListAsync(cancellationToken);

        var filtered = rows.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            filtered = filtered.Where(x =>
                Contains(x.BedTypeCode, command.Search) ||
                Contains(x.BedTypeName, command.Search) ||
                Contains(x.Description, command.Search));
        }

        if (!string.IsNullOrWhiteSpace(command.Status))
        {
            filtered = filtered.Where(x => EqualsIgnoreCase(x.Status, command.Status));
        }

        filtered = command.Sort?.Trim().ToLowerInvariant() switch
        {
            "name:desc" or "bedtypename:desc" => filtered.OrderByDescending(x => x.BedTypeName),
            "name:asc" or "bedtypename:asc" => filtered.OrderBy(x => x.BedTypeName),
            "code:desc" or "bedtypecode:desc" => filtered.OrderByDescending(x => x.BedTypeCode),
            "code:asc" or "bedtypecode:asc" => filtered.OrderBy(x => x.BedTypeCode),
            _ => filtered.OrderBy(x => x.DisplayOrder).ThenBy(x => x.BedTypeName)
        };

        var total = filtered.Count();
        var items = Page(filtered, command.Page, command.PageSize)
            .Select(x => ToDataRow(x, total))
            .ToList();

        return new BedTypeListResult { Items = items, TotalCount = total };
    }

    private async Task<RoomViewTypeListResult> ListRoomViewTypesFromContextAsync(RoomViewTypeListCommand command, CancellationToken cancellationToken)
    {
        var rows = await _context.RoomViewTypes.AsNoTracking()
            .Where(x => !x.IsDeleted)
            .ToListAsync(cancellationToken);

        var filtered = rows.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            filtered = filtered.Where(x =>
                Contains(x.ViewTypeCode, command.Search) ||
                Contains(x.ViewTypeName, command.Search) ||
                Contains(x.Description, command.Search));
        }

        if (!string.IsNullOrWhiteSpace(command.Status))
        {
            filtered = filtered.Where(x => EqualsIgnoreCase(x.Status, command.Status));
        }

        filtered = command.Sort?.Trim().ToLowerInvariant() switch
        {
            "name:desc" or "viewtypename:desc" => filtered.OrderByDescending(x => x.ViewTypeName),
            "name:asc" or "viewtypename:asc" => filtered.OrderBy(x => x.ViewTypeName),
            "code:desc" or "viewtypecode:desc" => filtered.OrderByDescending(x => x.ViewTypeCode),
            "code:asc" or "viewtypecode:asc" => filtered.OrderBy(x => x.ViewTypeCode),
            _ => filtered.OrderBy(x => x.DisplayOrder).ThenBy(x => x.ViewTypeName)
        };

        var total = filtered.Count();
        var items = Page(filtered, command.Page, command.PageSize)
            .Select(x => ToDataRow(x, total))
            .ToList();

        return new RoomViewTypeListResult { Items = items, TotalCount = total };
    }

    private async Task<BuildingListResult> ListBuildingsFromContextAsync(BuildingListCommand command, CancellationToken cancellationToken)
    {
        var rows = await _context.Buildings.AsNoTracking()
            .Include(x => x.Hotel)
            .Where(x => !x.IsDeleted)
            .ToListAsync(cancellationToken);

        var filtered = rows.AsEnumerable();
        if (command.HotelId.HasValue)
        {
            filtered = filtered.Where(x => x.HotelId == command.HotelId.Value);
        }

        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            filtered = filtered.Where(x =>
                Contains(x.BuildingCode, command.Search) ||
                Contains(x.BuildingName, command.Search) ||
                Contains(x.Description, command.Search));
        }

        if (!string.IsNullOrWhiteSpace(command.Status))
        {
            filtered = filtered.Where(x => EqualsIgnoreCase(x.Status, command.Status));
        }

        filtered = command.Sort?.Trim().ToLowerInvariant() switch
        {
            "name:desc" or "buildingname:desc" => filtered.OrderByDescending(x => x.BuildingName),
            "name:asc" or "buildingname:asc" => filtered.OrderBy(x => x.BuildingName),
            "code:desc" or "buildingcode:desc" => filtered.OrderByDescending(x => x.BuildingCode),
            "code:asc" or "buildingcode:asc" => filtered.OrderBy(x => x.BuildingCode),
            _ => filtered.OrderBy(x => x.DisplayOrder).ThenBy(x => x.BuildingName)
        };

        var total = filtered.Count();
        var items = Page(filtered, command.Page, command.PageSize)
            .Select(x => ToDataRow(x, total))
            .ToList();

        return new BuildingListResult { Items = items, TotalCount = total };
    }

    private async Task<FloorListResult> ListFloorsFromContextAsync(FloorListCommand command, CancellationToken cancellationToken)
    {
        var rows = await _context.Floors.AsNoTracking()
            .Include(x => x.Building)
            .Where(x => !x.IsDeleted && x.HotelId == command.HotelId)
            .ToListAsync(cancellationToken);

        var filtered = rows.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            filtered = filtered.Where(x =>
                Contains(x.FloorCode, command.Search) ||
                Contains(x.FloorName, command.Search) ||
                Contains(x.Description, command.Search) ||
                Contains(x.Building?.BuildingName, command.Search));
        }

        if (!string.IsNullOrWhiteSpace(command.Status))
        {
            filtered = filtered.Where(x => EqualsIgnoreCase(x.Status, command.Status));
        }

        filtered = command.Sort?.Trim().ToLowerInvariant() switch
        {
            "name:desc" or "floorname:desc" => filtered.OrderByDescending(x => x.FloorName),
            "name:asc" or "floorname:asc" => filtered.OrderBy(x => x.FloorName),
            "code:desc" or "floorcode:desc" => filtered.OrderByDescending(x => x.FloorCode),
            "code:asc" or "floorcode:asc" => filtered.OrderBy(x => x.FloorCode),
            _ => filtered.OrderBy(x => x.DisplayOrder).ThenBy(x => x.FloorNumber).ThenBy(x => x.FloorName)
        };

        var total = filtered.Count();
        var items = Page(filtered, command.Page, command.PageSize)
            .Select(x => ToDataRow(x, total))
            .ToList();

        return new FloorListResult { Items = items, TotalCount = total };
    }

    private async Task<RoomTypeMasterListResult> ListRoomTypesFromContextAsync(RoomTypeMasterListCommand command, CancellationToken cancellationToken)
    {
        var rows = await _context.RoomTypes.AsNoTracking()
            .Where(x => !x.IsDeleted && x.HotelId == command.HotelId)
            .ToListAsync(cancellationToken);

        var filtered = rows.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            filtered = filtered.Where(x =>
                Contains(x.RoomTypeCode, command.Search) ||
                Contains(x.RoomTypeName, command.Search) ||
                Contains(x.Name, command.Search) ||
                Contains(x.Description, command.Search));
        }

        if (!string.IsNullOrWhiteSpace(command.Status))
        {
            filtered = filtered.Where(x => EqualsIgnoreCase(x.Status, command.Status));
        }

        filtered = command.Sort?.Trim().ToLowerInvariant() switch
        {
            "name:desc" or "roomtypename:desc" => filtered.OrderByDescending(x => x.RoomTypeName),
            "name:asc" or "roomtypename:asc" => filtered.OrderBy(x => x.RoomTypeName),
            "code:desc" or "roomtypecode:desc" => filtered.OrderByDescending(x => x.RoomTypeCode),
            "code:asc" or "roomtypecode:asc" => filtered.OrderBy(x => x.RoomTypeCode),
            _ => filtered.OrderBy(x => x.DisplayOrder).ThenBy(x => x.RoomTypeName)
        };

        var total = filtered.Count();
        var items = Page(filtered, command.Page, command.PageSize)
            .Select(x => ToDataRow(x, total))
            .ToList();

        return new RoomTypeMasterListResult { Items = items, TotalCount = total };
    }

    private async Task<RoomMasterListResult> ListRoomsFromContextAsync(RoomMasterListCommand command, CancellationToken cancellationToken)
    {
        var rows = await _context.Rooms.AsNoTracking()
            .Include(x => x.Hotel)
            .Include(x => x.Building)
            .Include(x => x.FloorMaster)
            .Include(x => x.RoomType)
            .Include(x => x.BedType)
            .Include(x => x.RoomViewType)
            .Where(x => !x.IsDeleted && x.HotelId == command.HotelId)
            .ToListAsync(cancellationToken);

        var filtered = rows.AsEnumerable();
        if (command.BuildingId.HasValue)
        {
            filtered = filtered.Where(x => x.BuildingId == command.BuildingId.Value);
        }

        if (command.FloorId.HasValue)
        {
            filtered = filtered.Where(x => x.FloorId == command.FloorId.Value);
        }

        if (command.RoomTypeId.HasValue)
        {
            filtered = filtered.Where(x => x.RoomTypeId == command.RoomTypeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(command.OccupancyStatus))
        {
            filtered = filtered.Where(x => EqualsIgnoreCase(x.OccupancyStatus, command.OccupancyStatus));
        }

        if (!string.IsNullOrWhiteSpace(command.HousekeepingStatus))
        {
            filtered = filtered.Where(x => EqualsIgnoreCase(x.HousekeepingStatus, command.HousekeepingStatus));
        }

        if (!string.IsNullOrWhiteSpace(command.MaintenanceStatus))
        {
            filtered = filtered.Where(x => EqualsIgnoreCase(x.MaintenanceStatus, command.MaintenanceStatus));
        }

        if (!string.IsNullOrWhiteSpace(command.OperationalStatus))
        {
            filtered = filtered.Where(x => EqualsIgnoreCase(x.OperationalStatus, command.OperationalStatus));
        }

        if (command.IsAvailableForBooking.HasValue)
        {
            filtered = filtered.Where(x => x.IsAvailableForBooking == command.IsAvailableForBooking.Value);
        }

        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            filtered = filtered.Where(x =>
                Contains(x.RoomNumber, command.Search) ||
                Contains(x.RoomName, command.Search) ||
                Contains(x.RoomDisplayName, command.Search) ||
                Contains(x.Building?.BuildingName, command.Search) ||
                Contains(x.FloorMaster?.FloorName, command.Search) ||
                Contains(x.RoomType?.RoomTypeName, command.Search));
        }

        filtered = command.Sort?.Trim().ToLowerInvariant() switch
        {
            "roomnumber:desc" => filtered.OrderByDescending(x => x.RoomNumber),
            "roomnumber:asc" => filtered.OrderBy(x => x.RoomNumber),
            "roomtype:desc" or "roomtypename:desc" => filtered.OrderByDescending(x => x.RoomType.RoomTypeName).ThenBy(x => x.RoomNumber),
            "roomtype:asc" or "roomtypename:asc" => filtered.OrderBy(x => x.RoomType.RoomTypeName).ThenBy(x => x.RoomNumber),
            _ => filtered.OrderBy(x => x.DisplayOrder).ThenBy(x => x.RoomNumber)
        };

        var total = filtered.Count();
        var items = Page(filtered, command.Page, command.PageSize)
            .Select(x => ToDataRow(x, total))
            .ToList();

        return new RoomMasterListResult { Items = items, TotalCount = total };
    }

    private async Task<BulkRoomCreateResult> BulkCreateRoomsFromContextAsync(BulkRoomCreateCommand command, CancellationToken cancellationToken)
    {
        var floor = await _context.Floors.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == command.FloorId && x.HotelId == command.HotelId, cancellationToken);
        var existingNumbers = await _context.Rooms.AsNoTracking()
            .Where(x => x.HotelId == command.HotelId && !x.IsDeleted)
            .Select(x => x.RoomNumber)
            .ToListAsync(cancellationToken);

        var existing = new HashSet<string>(existingNumbers, StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var now = DateTime.UtcNow;
        var rows = new List<BulkRoomCreateRow>();

        foreach (var item in command.Rooms)
        {
            if (!seen.Add(item.RoomNumber))
            {
                rows.Add(new BulkRoomCreateRow
                {
                    RoomNumber = item.RoomNumber,
                    ResultCode = "DuplicateInRequest",
                    ResultMessage = "Room number is duplicated in the batch."
                });
                continue;
            }

            if (existing.Contains(item.RoomNumber))
            {
                rows.Add(new BulkRoomCreateRow
                {
                    RoomNumber = item.RoomNumber,
                    ResultCode = "AlreadyExists",
                    ResultMessage = "Room number already exists for this hotel."
                });
                continue;
            }

            var room = new Room
            {
                RoomId = Guid.NewGuid(),
                HotelId = command.HotelId,
                BuildingId = command.BuildingId,
                FloorId = command.FloorId,
                Floor = floor?.FloorNumber is >= byte.MinValue and <= byte.MaxValue
                    ? (byte)floor.FloorNumber.Value
                    : null,
                RoomTypeId = command.RoomTypeId,
                BedTypeId = command.BedTypeId,
                RoomViewTypeId = command.RoomViewTypeId,
                RoomNumber = item.RoomNumber,
                RoomName = item.RoomName,
                RoomDisplayName = item.RoomDisplayName,
                RoomDescription = command.RoomDescription,
                PhoneExtension = item.PhoneExtension,
                KeyCardNumber = item.KeyCardNumber,
                AreaSqFt = command.AreaSqFt,
                AreaSqMtr = command.AreaSqMtr,
                SmokingAllowed = command.SmokingAllowed,
                ExtraBedAllowed = command.ExtraBedAllowed,
                MaxExtraBeds = command.MaxExtraBeds,
                OccupancyStatus = command.OccupancyStatus,
                HousekeepingStatus = command.HousekeepingStatus,
                MaintenanceStatus = command.MaintenanceStatus,
                OperationalStatus = command.OperationalStatus,
                IsAvailableForBooking = command.IsAvailableForBooking,
                IsFeatured = command.IsFeatured,
                DisplayOrder = item.DisplayOrder,
                Remarks = command.Remarks,
                IsActive = string.Equals(command.OperationalStatus, "Active", StringComparison.OrdinalIgnoreCase),
                CreatedOnUtc = now
            };

            _context.Rooms.Add(room);
            existing.Add(item.RoomNumber);
            rows.Add(new BulkRoomCreateRow
            {
                RoomId = room.RoomId,
                RoomNumber = room.RoomNumber,
                ResultCode = "Created",
                ResultMessage = "Created"
            });
        }

        if (rows.Any(x => string.Equals(x.ResultCode, "Created", StringComparison.OrdinalIgnoreCase)))
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        return new BulkRoomCreateResult { Rows = rows };
    }

    private async Task<RoomStatusUpdateResult> UpdateRoomStatusesFromContextAsync(RoomStatusUpdateCommand command, CancellationToken cancellationToken)
    {
        var rows = new List<RoomStatusUpdateRow>();
        var seen = new HashSet<Guid>();
        var now = DateTime.UtcNow;
        var index = 0;

        foreach (var roomId in command.RoomIds)
        {
            index++;
            if (roomId == Guid.Empty)
            {
                rows.Add(new RoomStatusUpdateRow
                {
                    RoomNumber = string.Empty,
                    ResultCode = "InvalidRoomId",
                    ResultMessage = "Room id is invalid."
                });
                continue;
            }

            if (!seen.Add(roomId))
            {
                rows.Add(new RoomStatusUpdateRow
                {
                    RoomId = roomId,
                    RoomNumber = roomId.ToString(),
                    ResultCode = "DuplicateInRequest",
                    ResultMessage = "Duplicate room in this update."
                });
                continue;
            }

            var room = await _context.Rooms.FirstOrDefaultAsync(x =>
                x.RoomId == roomId &&
                x.HotelId == command.HotelId &&
                !x.IsDeleted,
                cancellationToken);
            if (room is null)
            {
                rows.Add(new RoomStatusUpdateRow
                {
                    RoomId = roomId,
                    RoomNumber = roomId.ToString(),
                    ResultCode = "NotFound",
                    ResultMessage = "Room was not found for this hotel."
                });
                continue;
            }

            var previousOccupancy = room.OccupancyStatus;
            var previousHousekeeping = room.HousekeepingStatus;
            var previousMaintenance = room.MaintenanceStatus;
            var previousOperational = room.OperationalStatus;
            var previousAvailable = room.IsAvailableForBooking;
            var nextOccupancy = command.OccupancyStatus ?? room.OccupancyStatus;
            var nextHousekeeping = command.HousekeepingStatus ?? room.HousekeepingStatus;
            var nextMaintenance = command.MaintenanceStatus ?? room.MaintenanceStatus;
            var nextOperational = command.OperationalStatus ?? room.OperationalStatus;
            var nextAvailable = command.IsAvailableForBooking ?? room.IsAvailableForBooking;
            var changed =
                !EqualsIgnoreCase(previousOccupancy, nextOccupancy) ||
                !EqualsIgnoreCase(previousHousekeeping, nextHousekeeping) ||
                !EqualsIgnoreCase(previousMaintenance, nextMaintenance) ||
                !EqualsIgnoreCase(previousOperational, nextOperational) ||
                previousAvailable != nextAvailable;

            if (!changed)
            {
                rows.Add(new RoomStatusUpdateRow
                {
                    RoomId = room.RoomId,
                    RoomNumber = room.RoomNumber,
                    ResultCode = "NoChange",
                    ResultMessage = "Room already has the requested status."
                });
                continue;
            }

            room.OccupancyStatus = nextOccupancy;
            room.HousekeepingStatus = nextHousekeeping;
            room.MaintenanceStatus = nextMaintenance;
            room.OperationalStatus = nextOperational;
            room.IsAvailableForBooking = nextAvailable;
            room.IsActive = string.Equals(nextOperational, "Active", StringComparison.OrdinalIgnoreCase);
            room.ModifiedBy = command.ActorUserId;
            room.ModifiedOnUtc = now;
            _context.RoomStatusHistory.Add(new RoomStatusHistory
            {
                Id = Guid.NewGuid(),
                RoomId = room.RoomId,
                PreviousOccupancyStatus = previousOccupancy,
                NewOccupancyStatus = nextOccupancy,
                PreviousHousekeepingStatus = previousHousekeeping,
                NewHousekeepingStatus = nextHousekeeping,
                PreviousMaintenanceStatus = previousMaintenance,
                NewMaintenanceStatus = nextMaintenance,
                PreviousOperationalStatus = previousOperational,
                NewOperationalStatus = nextOperational,
                PreviousIsAvailableForBooking = previousAvailable,
                NewIsAvailableForBooking = nextAvailable,
                EffectiveFrom = DateOnly.FromDateTime(now),
                Reason = command.Reason ?? "Room status updated from Room Setup.",
                OverrideAllowed = command.OverrideAllowed,
                CreatedBy = command.ActorUserId,
                CreatedOnUtc = now,
                CorrelationId = $"{command.HotelId:N}:{index}"
            });
            rows.Add(new RoomStatusUpdateRow
            {
                RoomId = room.RoomId,
                RoomNumber = room.RoomNumber,
                ResultCode = "Updated",
                ResultMessage = "Room status updated."
            });
        }

        if (rows.Any(x => string.Equals(x.ResultCode, "Updated", StringComparison.OrdinalIgnoreCase)))
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        return new RoomStatusUpdateResult { Rows = rows };
    }

    private async Task<long> NextBedTypeIdAsync(CancellationToken cancellationToken) =>
        (await _context.BedTypes.Select(x => (long?)x.Id).MaxAsync(cancellationToken) ?? 0) + 1;

    private async Task<long> NextRoomViewTypeIdAsync(CancellationToken cancellationToken) =>
        (await _context.RoomViewTypes.Select(x => (long?)x.Id).MaxAsync(cancellationToken) ?? 0) + 1;

    private async Task<long> NextBuildingIdAsync(CancellationToken cancellationToken) =>
        (await _context.Buildings.Select(x => (long?)x.Id).MaxAsync(cancellationToken) ?? 0) + 1;

    private async Task<long> NextFloorIdAsync(CancellationToken cancellationToken) =>
        (await _context.Floors.Select(x => (long?)x.Id).MaxAsync(cancellationToken) ?? 0) + 1;

    private static IQueryable<Room> ApplyRoomReportFilters(IQueryable<Room> query, RoomReportQueryCommand command)
    {
        if (command.HotelId.HasValue) query = query.Where(x => x.HotelId == command.HotelId.Value);
        if (command.BuildingId is > 0) query = query.Where(x => x.BuildingId == command.BuildingId);
        if (command.FloorId is > 0) query = query.Where(x => x.FloorId == command.FloorId);
        if (command.RoomTypeId is { } roomTypeId && roomTypeId != Guid.Empty) query = query.Where(x => x.RoomTypeId == roomTypeId);
        if (!string.IsNullOrWhiteSpace(command.OccupancyStatus)) query = query.Where(x => x.OccupancyStatus == command.OccupancyStatus);
        if (!string.IsNullOrWhiteSpace(command.HousekeepingStatus)) query = query.Where(x => x.HousekeepingStatus == command.HousekeepingStatus);
        if (!string.IsNullOrWhiteSpace(command.MaintenanceStatus)) query = query.Where(x => x.MaintenanceStatus == command.MaintenanceStatus);
        if (!string.IsNullOrWhiteSpace(command.OperationalStatus)) query = query.Where(x => x.OperationalStatus == command.OperationalStatus);
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            var search = command.Search.Trim().ToLower();
            query = query.Where(x =>
                x.RoomNumber.ToLower().Contains(search) ||
                (x.RoomName != null && x.RoomName.ToLower().Contains(search)) ||
                (x.Hotel != null && x.Hotel.Name.ToLower().Contains(search)) ||
                (x.Building != null && x.Building.BuildingName.ToLower().Contains(search)) ||
                (x.FloorMaster != null && x.FloorMaster.FloorName.ToLower().Contains(search)) ||
                x.RoomType.Name.ToLower().Contains(search));
        }

        return query;
    }

    private static IQueryable<Room> ApplyRoomReportSort(IQueryable<Room> query, string? sort)
    {
        return sort?.Trim().ToLowerInvariant() switch
        {
            "roomnumber:desc" or "number:desc" => query.OrderByDescending(x => x.RoomNumber),
            "roomnumber:asc" or "number:asc" => query.OrderBy(x => x.RoomNumber),
            "roomtype:desc" or "roomtypename:desc" => query.OrderByDescending(x => x.RoomType.Name).ThenBy(x => x.RoomNumber),
            "roomtype:asc" or "roomtypename:asc" => query.OrderBy(x => x.RoomType.Name).ThenBy(x => x.RoomNumber),
            "floor:desc" or "floorname:desc" => query.OrderByDescending(x => x.FloorMaster == null ? "" : x.FloorMaster.FloorName).ThenBy(x => x.RoomNumber),
            "floor:asc" or "floorname:asc" => query.OrderBy(x => x.FloorMaster == null ? "" : x.FloorMaster.FloorName).ThenBy(x => x.RoomNumber),
            _ => query.OrderBy(x => x.Hotel == null ? "" : x.Hotel.Name).ThenBy(x => x.Building == null ? "" : x.Building.BuildingName).ThenBy(x => x.FloorMaster == null ? "" : x.FloorMaster.FloorName).ThenBy(x => x.RoomNumber)
        };
    }

    private static IEnumerable<T> Page<T>(IEnumerable<T> source, int page, int pageSize)
    {
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 100);
        return source.Skip((safePage - 1) * safeSize).Take(safeSize);
    }

    private static bool Contains(string? value, string? search) =>
        !string.IsNullOrWhiteSpace(value) &&
        !string.IsNullOrWhiteSpace(search) &&
        value.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase);

    private static bool EqualsIgnoreCase(string? value, string? expected) =>
        string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);

    private static BedTypeDataRow ToDataRow(BedType bedType, int totalCount) => new()
    {
        Id = bedType.Id,
        BedTypeCode = bedType.BedTypeCode,
        BedTypeName = bedType.BedTypeName,
        Description = bedType.Description,
        DisplayOrder = bedType.DisplayOrder,
        Status = bedType.Status,
        TotalCount = totalCount
    };

    private static RoomViewTypeDataRow ToDataRow(RoomViewType roomViewType, int totalCount) => new()
    {
        Id = roomViewType.Id,
        ViewTypeCode = roomViewType.ViewTypeCode,
        ViewTypeName = roomViewType.ViewTypeName,
        Description = roomViewType.Description,
        DisplayOrder = roomViewType.DisplayOrder,
        Status = roomViewType.Status,
        TotalCount = totalCount
    };

    private static BuildingDataRow ToDataRow(Building building, int totalCount) => new()
    {
        Id = building.Id,
        HotelId = building.HotelId,
        HotelCode = building.Hotel?.HotelCode ?? string.Empty,
        HotelName = building.Hotel?.Name ?? string.Empty,
        BuildingCode = building.BuildingCode,
        BuildingName = building.BuildingName,
        Description = building.Description,
        DisplayOrder = building.DisplayOrder,
        Status = building.Status,
        TotalCount = totalCount
    };

    private async Task<BuildingDataRow> ToBuildingDataRowAsync(Building building, int totalCount, CancellationToken cancellationToken)
    {
        building.Hotel ??= await _context.Hotels.AsNoTracking().FirstAsync(x => x.HotelId == building.HotelId, cancellationToken);
        return ToDataRow(building, totalCount);
    }

    private static FloorDataRow ToDataRow(Floor floor, int totalCount) => new()
    {
        Id = floor.Id,
        HotelId = floor.HotelId,
        BuildingId = floor.BuildingId,
        BuildingName = floor.Building?.BuildingName,
        FloorCode = floor.FloorCode,
        FloorName = floor.FloorName,
        FloorNumber = floor.FloorNumber,
        Description = floor.Description,
        DisplayOrder = floor.DisplayOrder,
        Status = floor.Status,
        TotalCount = totalCount
    };

    private async Task<FloorDataRow> ToFloorDataRowAsync(Floor floor, int totalCount, CancellationToken cancellationToken)
    {
        floor.Building ??= await _context.Buildings.AsNoTracking().FirstAsync(x => x.Id == floor.BuildingId, cancellationToken);
        return ToDataRow(floor, totalCount);
    }

    private static RoomTypeMasterDataRow ToDataRow(RoomType roomType, int totalCount) => new()
    {
        RoomTypeId = roomType.RoomTypeId,
        HotelId = roomType.HotelId,
        RoomTypeCode = roomType.RoomTypeCode,
        RoomTypeName = string.IsNullOrWhiteSpace(roomType.RoomTypeName) ? roomType.Name : roomType.RoomTypeName,
        Description = roomType.Description,
        BaseOccupancy = roomType.BaseOccupancy,
        MaxOccupancy = roomType.MaxOccupancy,
        MaxAdults = roomType.MaxAdults,
        MaxChildren = roomType.MaxChildren,
        BaseRate = roomType.BaseRate,
        DisplayOrder = roomType.DisplayOrder,
        Status = roomType.Status,
        TotalCount = totalCount
    };

    private static RoomMasterDataRow ToDataRow(Room room, int totalCount) => new()
    {
        RoomId = room.RoomId,
        HotelId = room.HotelId ?? Guid.Empty,
        HotelName = room.Hotel?.Name ?? string.Empty,
        BuildingId = room.BuildingId ?? 0,
        BuildingName = room.Building?.BuildingName ?? string.Empty,
        FloorId = room.FloorId ?? 0,
        FloorName = room.FloorMaster?.FloorName ?? string.Empty,
        RoomTypeId = room.RoomTypeId,
        RoomTypeName = room.RoomType?.RoomTypeName ?? room.RoomType?.Name ?? string.Empty,
        RoomNumber = room.RoomNumber,
        RoomName = room.RoomName,
        RoomDisplayName = room.RoomDisplayName,
        RoomDescription = room.RoomDescription,
        BedTypeId = room.BedTypeId,
        BedTypeName = room.BedType?.BedTypeName,
        RoomViewTypeId = room.RoomViewTypeId,
        RoomViewTypeName = room.RoomViewType?.ViewTypeName,
        PhoneExtension = room.PhoneExtension,
        KeyCardNumber = room.KeyCardNumber,
        AreaSqFt = room.AreaSqFt,
        AreaSqMtr = room.AreaSqMtr,
        SmokingAllowed = room.SmokingAllowed,
        ExtraBedAllowed = room.ExtraBedAllowed,
        MaxExtraBeds = room.MaxExtraBeds,
        OccupancyStatus = room.OccupancyStatus,
        HousekeepingStatus = room.HousekeepingStatus,
        MaintenanceStatus = room.MaintenanceStatus,
        OperationalStatus = room.OperationalStatus,
        IsAvailableForBooking = room.IsAvailableForBooking,
        IsFeatured = room.IsFeatured,
        DisplayOrder = room.DisplayOrder,
        Remarks = room.Remarks,
        TotalCount = totalCount
    };
}
