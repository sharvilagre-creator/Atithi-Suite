using AtithiSuite.Application.DTOs.RoomSetup;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AtithiSuite.Application.Services;

public interface IRoomSetupService
{
    Task<bool> IsReadyAsync(CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<BedTypeDto>> GetBedTypesAsync(RoomSetupListQuery query, CancellationToken cancellationToken = default);
    Task<BedTypeDto> CreateBedTypeAsync(UpsertBedTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateBedTypeAsync(long id, UpsertBedTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteBedTypeAsync(long id, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomViewTypeDto>> GetRoomViewTypesAsync(RoomSetupListQuery query, CancellationToken cancellationToken = default);
    Task<RoomViewTypeDto> CreateRoomViewTypeAsync(UpsertRoomViewTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomViewTypeAsync(long id, UpsertRoomViewTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteRoomViewTypeAsync(long id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BuildingSelectorDto>> GetBuildingsAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<FloorDto>> GetFloorsAsync(Guid hotelId, RoomSetupListQuery query, CancellationToken cancellationToken = default);
    Task<FloorDto> CreateFloorAsync(Guid hotelId, UpsertFloorRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateFloorAsync(Guid hotelId, long id, UpsertFloorRequest request, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteFloorAsync(Guid hotelId, long id, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomTypeMasterDto>> GetRoomTypesAsync(Guid hotelId, RoomSetupListQuery query, CancellationToken cancellationToken = default);
    Task<RoomTypeMasterDto> CreateRoomTypeAsync(Guid hotelId, UpsertRoomTypeMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomTypeAsync(Guid hotelId, Guid roomTypeId, UpsertRoomTypeMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomMasterDto>> GetRoomsAsync(Guid hotelId, RoomMasterListQuery query, CancellationToken cancellationToken = default);
    Task<RoomMasterDto?> GetRoomAsync(Guid roomId, CancellationToken cancellationToken = default);
    Task<RoomMasterDto> CreateRoomAsync(UpsertRoomMasterRequest request, CancellationToken cancellationToken = default);
    Task<RoomMasterDto> CreateRoomAsync(Guid hotelId, UpsertRoomMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomAsync(Guid roomId, UpsertRoomMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomAsync(Guid hotelId, Guid roomId, UpsertRoomMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteRoomAsync(Guid roomId, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteRoomAsync(Guid hotelId, Guid roomId, CancellationToken cancellationToken = default);
}

public class RoomSetupService : IRoomSetupService
{
    private static readonly string[] OccupancyStatuses = ["Vacant", "Occupied", "Reserved", "DueIn", "DueOut", "CheckedOut"];
    private static readonly string[] HousekeepingStatuses = ["Clean", "Dirty", "InCleaning", "Inspected", "Blocked"];
    private static readonly string[] MaintenanceStatuses = ["None", "UnderMaintenance", "OutOfService", "OutOfOrder"];
    private static readonly string[] OperationalStatuses = ["Active", "Inactive"];

    private readonly IRoomSetupRepository _roomSetupRepository;

    public RoomSetupService(IRoomSetupRepository roomSetupRepository) =>
        _roomSetupRepository = roomSetupRepository;

    public Task<bool> IsReadyAsync(CancellationToken cancellationToken = default)
    {
        _ = _roomSetupRepository.Rooms;
        return Task.FromResult(true);
    }

    public async Task<RoomSetupPagedResult<BedTypeDto>> GetBedTypesAsync(RoomSetupListQuery query, CancellationToken cancellationToken = default)
    {
        var bedTypes = _roomSetupRepository.BedTypes.Where(x => !x.IsDeleted);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            bedTypes = bedTypes.Where(x =>
                x.BedTypeCode.ToLower().Contains(search) ||
                x.BedTypeName.ToLower().Contains(search) ||
                (x.Description != null && x.Description.ToLower().Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = RoomSetupValidation.NormalizeStatus(query.Status);
            bedTypes = bedTypes.Where(x => x.Status == status);
        }

        bedTypes = ApplyMasterSort(bedTypes, query.Sort, x => x.BedTypeCode, x => x.BedTypeName);
        return await ToPagedResultAsync(bedTypes.Select(ToBedTypeDtoExpression()), query, cancellationToken);
    }

    public async Task<BedTypeDto> CreateBedTypeAsync(UpsertBedTypeRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.BedTypeCode, "Bed type code is required.");
        ValidateRequired(request.BedTypeName, "Bed type name is required.");

        var code = RoomSetupValidation.NormalizeCode(request.BedTypeCode);
        if (await _roomSetupRepository.BedTypes.AnyAsync(x => !x.IsDeleted && x.BedTypeCode == code, cancellationToken))
        {
            throw RoomSetupConflictException.For("bedTypeCode", $"Bed type code '{code}' already exists.");
        }

        var bedType = new BedType
        {
            BedTypeCode = code,
            BedTypeName = request.BedTypeName.Trim(),
            Description = RoomSetupValidation.TrimToNull(request.Description),
            DisplayOrder = request.DisplayOrder,
            Status = RoomSetupValidation.NormalizeStatus(request.Status),
            CreatedOnUtc = DateTime.UtcNow
        };

        _roomSetupRepository.AddBedType(bedType);
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        return ToDto(bedType);
    }

    public async Task<bool> UpdateBedTypeAsync(long id, UpsertBedTypeRequest request, CancellationToken cancellationToken = default)
    {
        var bedType = await _roomSetupRepository.BedTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (bedType is null) return false;

        ValidateRequired(request.BedTypeCode, "Bed type code is required.");
        ValidateRequired(request.BedTypeName, "Bed type name is required.");

        var code = RoomSetupValidation.NormalizeCode(request.BedTypeCode);
        if (await _roomSetupRepository.BedTypes.AnyAsync(x => x.Id != id && !x.IsDeleted && x.BedTypeCode == code, cancellationToken))
        {
            throw RoomSetupConflictException.For("bedTypeCode", $"Bed type code '{code}' already exists.");
        }

        bedType.BedTypeCode = code;
        bedType.BedTypeName = request.BedTypeName.Trim();
        bedType.Description = RoomSetupValidation.TrimToNull(request.Description);
        bedType.DisplayOrder = request.DisplayOrder;
        bedType.Status = RoomSetupValidation.NormalizeStatus(request.Status);
        bedType.ModifiedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SoftDeleteBedTypeAsync(long id, CancellationToken cancellationToken = default)
    {
        var bedType = await _roomSetupRepository.BedTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (bedType is null) return false;

        bedType.IsDeleted = true;
        bedType.Status = "Inactive";
        bedType.DeletedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<RoomSetupPagedResult<RoomViewTypeDto>> GetRoomViewTypesAsync(RoomSetupListQuery query, CancellationToken cancellationToken = default)
    {
        var viewTypes = _roomSetupRepository.RoomViewTypes.Where(x => !x.IsDeleted);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            viewTypes = viewTypes.Where(x =>
                x.ViewTypeCode.ToLower().Contains(search) ||
                x.ViewTypeName.ToLower().Contains(search) ||
                (x.Description != null && x.Description.ToLower().Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = RoomSetupValidation.NormalizeStatus(query.Status);
            viewTypes = viewTypes.Where(x => x.Status == status);
        }

        viewTypes = ApplyMasterSort(viewTypes, query.Sort, x => x.ViewTypeCode, x => x.ViewTypeName);
        return await ToPagedResultAsync(viewTypes.Select(ToRoomViewTypeDtoExpression()), query, cancellationToken);
    }

    public async Task<RoomViewTypeDto> CreateRoomViewTypeAsync(UpsertRoomViewTypeRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.ViewTypeCode, "Room view type code is required.");
        ValidateRequired(request.ViewTypeName, "Room view type name is required.");

        var code = RoomSetupValidation.NormalizeCode(request.ViewTypeCode);
        if (await _roomSetupRepository.RoomViewTypes.AnyAsync(x => !x.IsDeleted && x.ViewTypeCode == code, cancellationToken))
        {
            throw RoomSetupConflictException.For("viewTypeCode", $"Room view type code '{code}' already exists.");
        }

        var viewType = new RoomViewType
        {
            ViewTypeCode = code,
            ViewTypeName = request.ViewTypeName.Trim(),
            Description = RoomSetupValidation.TrimToNull(request.Description),
            DisplayOrder = request.DisplayOrder,
            Status = RoomSetupValidation.NormalizeStatus(request.Status),
            CreatedOnUtc = DateTime.UtcNow
        };

        _roomSetupRepository.AddRoomViewType(viewType);
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        return ToDto(viewType);
    }

    public async Task<bool> UpdateRoomViewTypeAsync(long id, UpsertRoomViewTypeRequest request, CancellationToken cancellationToken = default)
    {
        var viewType = await _roomSetupRepository.RoomViewTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (viewType is null) return false;

        ValidateRequired(request.ViewTypeCode, "Room view type code is required.");
        ValidateRequired(request.ViewTypeName, "Room view type name is required.");

        var code = RoomSetupValidation.NormalizeCode(request.ViewTypeCode);
        if (await _roomSetupRepository.RoomViewTypes.AnyAsync(x => x.Id != id && !x.IsDeleted && x.ViewTypeCode == code, cancellationToken))
        {
            throw RoomSetupConflictException.For("viewTypeCode", $"Room view type code '{code}' already exists.");
        }

        viewType.ViewTypeCode = code;
        viewType.ViewTypeName = request.ViewTypeName.Trim();
        viewType.Description = RoomSetupValidation.TrimToNull(request.Description);
        viewType.DisplayOrder = request.DisplayOrder;
        viewType.Status = RoomSetupValidation.NormalizeStatus(request.Status);
        viewType.ModifiedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SoftDeleteRoomViewTypeAsync(long id, CancellationToken cancellationToken = default)
    {
        var viewType = await _roomSetupRepository.RoomViewTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (viewType is null) return false;

        viewType.IsDeleted = true;
        viewType.Status = "Inactive";
        viewType.DeletedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<BuildingSelectorDto>> GetBuildingsAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        await _roomSetupRepository.Buildings
            .Where(x => x.HotelId == hotelId && !x.IsDeleted)
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.BuildingName)
            .Select(x => new BuildingSelectorDto
            {
                Id = x.Id,
                HotelId = x.HotelId,
                BuildingCode = x.BuildingCode,
                BuildingName = x.BuildingName,
                Status = x.Status
            })
            .ToListAsync(cancellationToken);

    public async Task<RoomSetupPagedResult<FloorDto>> GetFloorsAsync(Guid hotelId, RoomSetupListQuery query, CancellationToken cancellationToken = default)
    {
        var floors = _roomSetupRepository.Floors
            .Include(x => x.Building)
            .Where(x => x.HotelId == hotelId && !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            floors = floors.Where(x =>
                x.FloorCode.ToLower().Contains(search) ||
                x.FloorName.ToLower().Contains(search) ||
                x.Building.BuildingName.ToLower().Contains(search) ||
                (x.Description != null && x.Description.ToLower().Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = RoomSetupValidation.NormalizeStatus(query.Status);
            floors = floors.Where(x => x.Status == status);
        }

        floors = floors.OrderBy(x => x.DisplayOrder).ThenBy(x => x.FloorNumber).ThenBy(x => x.FloorName);
        return await ToPagedResultAsync(floors.Select(x => new FloorDto
        {
            Id = x.Id,
            HotelId = x.HotelId,
            BuildingId = x.BuildingId,
            BuildingName = x.Building.BuildingName,
            FloorCode = x.FloorCode,
            FloorName = x.FloorName,
            FloorNumber = x.FloorNumber,
            Description = x.Description,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        }), query, cancellationToken);
    }

    public async Task<FloorDto> CreateFloorAsync(Guid hotelId, UpsertFloorRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateFloorRequestAsync(hotelId, request, null, cancellationToken);
        var floor = new Floor
        {
            HotelId = hotelId,
            BuildingId = request.BuildingId,
            FloorCode = RoomSetupValidation.NormalizeCode(request.FloorCode),
            FloorName = request.FloorName.Trim(),
            FloorNumber = request.FloorNumber,
            Description = RoomSetupValidation.TrimToNull(request.Description),
            DisplayOrder = request.DisplayOrder,
            Status = RoomSetupValidation.NormalizeStatus(request.Status),
            CreatedOnUtc = DateTime.UtcNow
        };

        _roomSetupRepository.AddFloor(floor);
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        var buildingName = await _roomSetupRepository.Buildings
            .Where(x => x.Id == floor.BuildingId)
            .Select(x => x.BuildingName)
            .FirstAsync(cancellationToken);
        return ToDto(floor, buildingName);
    }

    public async Task<bool> UpdateFloorAsync(Guid hotelId, long id, UpsertFloorRequest request, CancellationToken cancellationToken = default)
    {
        var floor = await _roomSetupRepository.Floors.FirstOrDefaultAsync(x => x.Id == id && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (floor is null) return false;

        await ValidateFloorRequestAsync(hotelId, request, id, cancellationToken);
        floor.BuildingId = request.BuildingId;
        floor.FloorCode = RoomSetupValidation.NormalizeCode(request.FloorCode);
        floor.FloorName = request.FloorName.Trim();
        floor.FloorNumber = request.FloorNumber;
        floor.Description = RoomSetupValidation.TrimToNull(request.Description);
        floor.DisplayOrder = request.DisplayOrder;
        floor.Status = RoomSetupValidation.NormalizeStatus(request.Status);
        floor.ModifiedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SoftDeleteFloorAsync(Guid hotelId, long id, CancellationToken cancellationToken = default)
    {
        var floor = await _roomSetupRepository.Floors.FirstOrDefaultAsync(x => x.Id == id && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (floor is null) return false;

        floor.IsDeleted = true;
        floor.Status = "Inactive";
        floor.DeletedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<RoomSetupPagedResult<RoomTypeMasterDto>> GetRoomTypesAsync(Guid hotelId, RoomSetupListQuery query, CancellationToken cancellationToken = default)
    {
        var roomTypes = _roomSetupRepository.RoomTypes.Where(x => x.HotelId == hotelId && !x.IsDeleted);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            roomTypes = roomTypes.Where(x =>
                x.RoomTypeCode.ToLower().Contains(search) ||
                x.RoomTypeName.ToLower().Contains(search) ||
                x.Name.ToLower().Contains(search) ||
                (x.Description != null && x.Description.ToLower().Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = RoomSetupValidation.NormalizeStatus(query.Status);
            roomTypes = roomTypes.Where(x => x.Status == status);
        }

        roomTypes = roomTypes.OrderBy(x => x.DisplayOrder).ThenBy(x => x.RoomTypeName);
        return await ToPagedResultAsync(roomTypes.Select(ToRoomTypeDtoExpression()), query, cancellationToken);
    }

    public async Task<RoomTypeMasterDto> CreateRoomTypeAsync(Guid hotelId, UpsertRoomTypeMasterRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateRoomTypeRequestAsync(hotelId, request, null, cancellationToken);
        var roomType = new RoomType
        {
            RoomTypeId = Guid.NewGuid(),
            HotelId = hotelId,
            RoomTypeCode = RoomSetupValidation.NormalizeCode(request.RoomTypeCode),
            RoomTypeName = request.RoomTypeName.Trim(),
            Name = request.RoomTypeName.Trim(),
            Description = RoomSetupValidation.TrimToNull(request.Description),
            BaseOccupancy = request.BaseOccupancy,
            MaxOccupancy = request.MaxOccupancy,
            MaxAdults = (byte)request.MaxAdults,
            MaxChildren = (byte)request.MaxChildren,
            BaseRate = request.BaseRate,
            BasePrice = request.BaseRate ?? 0,
            DisplayOrder = request.DisplayOrder,
            Status = RoomSetupValidation.NormalizeStatus(request.Status),
            IsActive = RoomSetupValidation.NormalizeStatus(request.Status) == "Active",
            CreatedOnUtc = DateTime.UtcNow
        };

        _roomSetupRepository.AddRoomType(roomType);
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        return ToDto(roomType);
    }

    public async Task<bool> UpdateRoomTypeAsync(Guid hotelId, Guid roomTypeId, UpsertRoomTypeMasterRequest request, CancellationToken cancellationToken = default)
    {
        var roomType = await _roomSetupRepository.RoomTypes.FirstOrDefaultAsync(x => x.RoomTypeId == roomTypeId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (roomType is null) return false;

        await ValidateRoomTypeRequestAsync(hotelId, request, roomTypeId, cancellationToken);
        var status = RoomSetupValidation.NormalizeStatus(request.Status);
        roomType.RoomTypeCode = RoomSetupValidation.NormalizeCode(request.RoomTypeCode);
        roomType.RoomTypeName = request.RoomTypeName.Trim();
        roomType.Name = request.RoomTypeName.Trim();
        roomType.Description = RoomSetupValidation.TrimToNull(request.Description);
        roomType.BaseOccupancy = request.BaseOccupancy;
        roomType.MaxOccupancy = request.MaxOccupancy;
        roomType.MaxAdults = (byte)request.MaxAdults;
        roomType.MaxChildren = (byte)request.MaxChildren;
        roomType.BaseRate = request.BaseRate;
        roomType.BasePrice = request.BaseRate ?? 0;
        roomType.DisplayOrder = request.DisplayOrder;
        roomType.Status = status;
        roomType.IsActive = status == "Active";
        roomType.ModifiedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SoftDeleteRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default)
    {
        var roomType = await _roomSetupRepository.RoomTypes.FirstOrDefaultAsync(x => x.RoomTypeId == roomTypeId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (roomType is null) return false;

        roomType.IsDeleted = true;
        roomType.Status = "Inactive";
        roomType.IsActive = false;
        roomType.DeletedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<RoomSetupPagedResult<RoomMasterDto>> GetRoomsAsync(Guid hotelId, RoomMasterListQuery query, CancellationToken cancellationToken = default)
    {
        var rooms = _roomSetupRepository.Rooms
            .Include(x => x.Hotel)
            .Include(x => x.Building)
            .Include(x => x.FloorMaster)
            .Include(x => x.RoomType)
            .Include(x => x.BedType)
            .Include(x => x.RoomViewType)
            .Where(x => x.HotelId == hotelId && !x.IsDeleted);

        if (query.BuildingId is > 0)
        {
            rooms = rooms.Where(x => x.BuildingId == query.BuildingId.Value);
        }

        if (query.FloorId is > 0)
        {
            rooms = rooms.Where(x => x.FloorId == query.FloorId.Value);
        }

        if (query.RoomTypeId is { } roomTypeId && roomTypeId != Guid.Empty)
        {
            rooms = rooms.Where(x => x.RoomTypeId == roomTypeId);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            rooms = rooms.Where(x =>
                x.RoomNumber.ToLower().Contains(search) ||
                (x.RoomName != null && x.RoomName.ToLower().Contains(search)) ||
                (x.RoomDisplayName != null && x.RoomDisplayName.ToLower().Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(query.OccupancyStatus))
        {
            var status = NormalizeRoomStatus(query.OccupancyStatus, OccupancyStatuses, "occupancyStatus");
            rooms = rooms.Where(x => x.OccupancyStatus == status);
        }

        if (!string.IsNullOrWhiteSpace(query.HousekeepingStatus))
        {
            var status = NormalizeRoomStatus(query.HousekeepingStatus, HousekeepingStatuses, "housekeepingStatus");
            rooms = rooms.Where(x => x.HousekeepingStatus == status);
        }

        if (!string.IsNullOrWhiteSpace(query.MaintenanceStatus))
        {
            var status = NormalizeRoomStatus(query.MaintenanceStatus, MaintenanceStatuses, "maintenanceStatus");
            rooms = rooms.Where(x => x.MaintenanceStatus == status);
        }

        if (!string.IsNullOrWhiteSpace(query.OperationalStatus))
        {
            var status = NormalizeRoomStatus(query.OperationalStatus, OperationalStatuses, "operationalStatus");
            rooms = rooms.Where(x => x.OperationalStatus == status);
        }

        if (query.IsAvailableForBooking.HasValue)
        {
            rooms = rooms.Where(x => x.IsAvailableForBooking == query.IsAvailableForBooking.Value);
        }

        rooms = ApplyRoomSort(rooms, query.Sort);
        return await ToPagedResultAsync(rooms.Select(ToRoomDtoExpression()), ToListQuery(query), cancellationToken);
    }

    public async Task<RoomMasterDto?> GetRoomAsync(Guid roomId, CancellationToken cancellationToken = default) =>
        await _roomSetupRepository.Rooms
            .Include(x => x.Hotel)
            .Include(x => x.Building)
            .Include(x => x.FloorMaster)
            .Include(x => x.RoomType)
            .Include(x => x.BedType)
            .Include(x => x.RoomViewType)
            .Where(x => x.RoomId == roomId && !x.IsDeleted)
            .Select(ToRoomDtoExpression())
            .FirstOrDefaultAsync(cancellationToken);

    public Task<RoomMasterDto> CreateRoomAsync(UpsertRoomMasterRequest request, CancellationToken cancellationToken = default)
    {
        var hotelId = RequireRequestHotelId(request);
        return CreateRoomAsync(hotelId, request, cancellationToken);
    }

    public async Task<RoomMasterDto> CreateRoomAsync(Guid hotelId, UpsertRoomMasterRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRouteHotelMatch(hotelId, request.HotelId);
        var context = await ValidateRoomRequestAsync(hotelId, request, null, cancellationToken);
        var statuses = NormalizeRoomStatuses(request);
        var room = new Room
        {
            RoomId = Guid.NewGuid(),
            HotelId = hotelId,
            BuildingId = request.BuildingId,
            FloorId = request.FloorId,
            Floor = ToLegacyFloorNumber(context.Floor.FloorNumber),
            RoomTypeId = request.RoomTypeId,
            RoomNumber = request.RoomNumber.Trim(),
            RoomName = RoomSetupValidation.TrimToNull(request.RoomName),
            RoomDisplayName = RoomSetupValidation.TrimToNull(request.RoomDisplayName),
            RoomDescription = RoomSetupValidation.TrimToNull(request.RoomDescription),
            BedTypeId = request.BedTypeId,
            RoomViewTypeId = request.RoomViewTypeId,
            PhoneExtension = RoomSetupValidation.TrimToNull(request.PhoneExtension),
            KeyCardNumber = RoomSetupValidation.TrimToNull(request.KeyCardNumber),
            AreaSqFt = request.AreaSqFt,
            AreaSqMtr = request.AreaSqMtr,
            SmokingAllowed = request.SmokingAllowed,
            ExtraBedAllowed = request.ExtraBedAllowed,
            MaxExtraBeds = request.ExtraBedAllowed ? request.MaxExtraBeds : 0,
            OccupancyStatus = statuses.OccupancyStatus,
            HousekeepingStatus = statuses.HousekeepingStatus,
            MaintenanceStatus = statuses.MaintenanceStatus,
            OperationalStatus = statuses.OperationalStatus,
            IsAvailableForBooking = request.IsAvailableForBooking,
            IsFeatured = request.IsFeatured,
            DisplayOrder = request.DisplayOrder,
            Remarks = RoomSetupValidation.TrimToNull(request.Remarks),
            IsActive = statuses.OperationalStatus == "Active",
            CreatedOnUtc = DateTime.UtcNow
        };

        _roomSetupRepository.AddRoom(room);
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        room.Hotel = context.Hotel;
        room.Building = context.Building;
        room.FloorMaster = context.Floor;
        room.RoomType = context.RoomType;
        room.BedType = context.BedType;
        room.RoomViewType = context.RoomViewType;
        return ToDto(room);
    }

    public async Task<bool> UpdateRoomAsync(Guid roomId, UpsertRoomMasterRequest request, CancellationToken cancellationToken = default)
    {
        var room = await _roomSetupRepository.Rooms.FirstOrDefaultAsync(x => x.RoomId == roomId && !x.IsDeleted, cancellationToken);
        if (room is null) return false;
        if (!room.HotelId.HasValue)
        {
            throw RoomSetupValidationException.For("hotelId", "Room must belong to a hotel.");
        }

        return await UpdateRoomAsync(room.HotelId.Value, roomId, request, cancellationToken);
    }

    public async Task<bool> UpdateRoomAsync(Guid hotelId, Guid roomId, UpsertRoomMasterRequest request, CancellationToken cancellationToken = default)
    {
        var room = await _roomSetupRepository.Rooms.FirstOrDefaultAsync(x => x.RoomId == roomId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (room is null) return false;

        ValidateRouteHotelMatch(hotelId, request.HotelId);
        if (room.RoomTypeId != request.RoomTypeId && await HasFutureRoomAssignmentAsync(roomId, cancellationToken))
        {
            throw RoomSetupConflictException.For("roomTypeId", "Room type cannot change when the room has future assignments.");
        }

        var context = await ValidateRoomRequestAsync(hotelId, request, roomId, cancellationToken);
        var statuses = NormalizeRoomStatuses(request);
        room.BuildingId = request.BuildingId;
        room.FloorId = request.FloorId;
        room.Floor = ToLegacyFloorNumber(context.Floor.FloorNumber);
        room.RoomTypeId = request.RoomTypeId;
        room.RoomNumber = request.RoomNumber.Trim();
        room.RoomName = RoomSetupValidation.TrimToNull(request.RoomName);
        room.RoomDisplayName = RoomSetupValidation.TrimToNull(request.RoomDisplayName);
        room.RoomDescription = RoomSetupValidation.TrimToNull(request.RoomDescription);
        room.BedTypeId = request.BedTypeId;
        room.RoomViewTypeId = request.RoomViewTypeId;
        room.PhoneExtension = RoomSetupValidation.TrimToNull(request.PhoneExtension);
        room.KeyCardNumber = RoomSetupValidation.TrimToNull(request.KeyCardNumber);
        room.AreaSqFt = request.AreaSqFt;
        room.AreaSqMtr = request.AreaSqMtr;
        room.SmokingAllowed = request.SmokingAllowed;
        room.ExtraBedAllowed = request.ExtraBedAllowed;
        room.MaxExtraBeds = request.ExtraBedAllowed ? request.MaxExtraBeds : 0;
        room.OccupancyStatus = statuses.OccupancyStatus;
        room.HousekeepingStatus = statuses.HousekeepingStatus;
        room.MaintenanceStatus = statuses.MaintenanceStatus;
        room.OperationalStatus = statuses.OperationalStatus;
        room.IsAvailableForBooking = request.IsAvailableForBooking;
        room.IsFeatured = request.IsFeatured;
        room.DisplayOrder = request.DisplayOrder;
        room.Remarks = RoomSetupValidation.TrimToNull(request.Remarks);
        room.IsActive = statuses.OperationalStatus == "Active";
        room.ModifiedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SoftDeleteRoomAsync(Guid roomId, CancellationToken cancellationToken = default)
    {
        var room = await _roomSetupRepository.Rooms.FirstOrDefaultAsync(x => x.RoomId == roomId && !x.IsDeleted, cancellationToken);
        if (room is null) return false;
        if (!room.HotelId.HasValue)
        {
            throw RoomSetupValidationException.For("hotelId", "Room must belong to a hotel.");
        }

        return await SoftDeleteRoomAsync(room.HotelId.Value, roomId, cancellationToken);
    }

    public async Task<bool> SoftDeleteRoomAsync(Guid hotelId, Guid roomId, CancellationToken cancellationToken = default)
    {
        var room = await _roomSetupRepository.Rooms.FirstOrDefaultAsync(x => x.RoomId == roomId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (room is null) return false;
        if (await _roomSetupRepository.BookingRooms.AnyAsync(x => x.RoomId == roomId, cancellationToken))
        {
            throw RoomSetupConflictException.For("roomId", "Room has booking history and cannot be deleted.");
        }

        room.IsDeleted = true;
        room.IsActive = false;
        room.OperationalStatus = "Inactive";
        room.IsAvailableForBooking = false;
        room.DeletedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<RoomValidationContext> ValidateRoomRequestAsync(Guid hotelId, UpsertRoomMasterRequest request, Guid? roomId, CancellationToken cancellationToken)
    {
        ValidateRequired(request.RoomNumber, "Room number is required.");
        if (request.BuildingId <= 0)
        {
            throw RoomSetupValidationException.For("buildingId", "Building / Wing is required.");
        }

        if (request.FloorId <= 0)
        {
            throw RoomSetupValidationException.For("floorId", "Floor is required.");
        }

        if (request.RoomTypeId == Guid.Empty)
        {
            throw RoomSetupValidationException.For("roomTypeId", "Room type is required.");
        }

        if (request.MaxExtraBeds < 0)
        {
            throw RoomSetupValidationException.For("maxExtraBeds", "Max extra beds cannot be negative.");
        }

        if (request.AreaSqFt is <= 0)
        {
            throw RoomSetupValidationException.For("areaSqFt", "Area sq ft must be greater than zero.");
        }

        if (request.AreaSqMtr is <= 0)
        {
            throw RoomSetupValidationException.For("areaSqMtr", "Area sq mtr must be greater than zero.");
        }

        _ = NormalizeRoomStatuses(request);
        var roomNumber = request.RoomNumber.Trim();
        var duplicate = await _roomSetupRepository.Rooms.AnyAsync(x =>
            x.RoomId != roomId &&
            x.HotelId == hotelId &&
            !x.IsDeleted &&
            x.RoomNumber.ToLower() == roomNumber.ToLower(),
            cancellationToken);
        if (duplicate)
        {
            throw RoomSetupConflictException.For("roomNumber", $"Room number '{roomNumber}' already exists for this hotel.");
        }

        var hotel = await _roomSetupRepository.Buildings
            .Where(x => x.HotelId == hotelId && !x.IsDeleted)
            .Select(x => x.Hotel)
            .FirstOrDefaultAsync(cancellationToken);
        if (hotel is null)
        {
            throw RoomSetupValidationException.For("hotelId", "Hotel is required.");
        }

        var building = await _roomSetupRepository.Buildings
            .FirstOrDefaultAsync(x => x.Id == request.BuildingId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (building is null)
        {
            throw RoomSetupValidationException.For("buildingId", "Building / Wing must belong to the selected hotel.");
        }

        var floor = await _roomSetupRepository.Floors
            .FirstOrDefaultAsync(x =>
                x.Id == request.FloorId &&
                x.HotelId == hotelId &&
                x.BuildingId == request.BuildingId &&
                !x.IsDeleted,
                cancellationToken);
        if (floor is null)
        {
            throw RoomSetupValidationException.For("floorId", "Floor must belong to the selected hotel and building.");
        }

        var roomType = await _roomSetupRepository.RoomTypes
            .FirstOrDefaultAsync(x => x.RoomTypeId == request.RoomTypeId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (roomType is null)
        {
            throw RoomSetupValidationException.For("roomTypeId", "Room type must belong to the selected hotel.");
        }

        BedType? bedType = null;
        if (request.BedTypeId is > 0)
        {
            bedType = await _roomSetupRepository.BedTypes
                .FirstOrDefaultAsync(x => x.Id == request.BedTypeId.Value && !x.IsDeleted, cancellationToken);
            if (bedType is null)
            {
                throw RoomSetupValidationException.For("bedTypeId", "Bed type is invalid.");
            }
        }

        RoomViewType? roomViewType = null;
        if (request.RoomViewTypeId is > 0)
        {
            roomViewType = await _roomSetupRepository.RoomViewTypes
                .FirstOrDefaultAsync(x => x.Id == request.RoomViewTypeId.Value && !x.IsDeleted, cancellationToken);
            if (roomViewType is null)
            {
                throw RoomSetupValidationException.For("roomViewTypeId", "Room view type is invalid.");
            }
        }

        return new RoomValidationContext(hotel, building, floor, roomType, bedType, roomViewType);
    }

    private async Task<bool> HasFutureRoomAssignmentAsync(Guid roomId, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return await _roomSetupRepository.BookingRooms
            .AnyAsync(x => x.RoomId == roomId && x.Booking.CheckOutDate >= today, cancellationToken);
    }

    private static Guid RequireRequestHotelId(UpsertRoomMasterRequest request)
    {
        if (request.HotelId is not { } hotelId || hotelId == Guid.Empty)
        {
            throw RoomSetupValidationException.For("hotelId", "Hotel is required.");
        }

        return hotelId;
    }

    private static void ValidateRouteHotelMatch(Guid hotelId, Guid? requestHotelId)
    {
        if (requestHotelId.HasValue && requestHotelId.Value != Guid.Empty && requestHotelId.Value != hotelId)
        {
            throw RoomSetupValidationException.For("hotelId", "Hotel in the request must match the route hotel.");
        }
    }

    private static RoomStatusValues NormalizeRoomStatuses(UpsertRoomMasterRequest request) => new(
        NormalizeRoomStatus(request.OccupancyStatus, OccupancyStatuses, "occupancyStatus"),
        NormalizeRoomStatus(request.HousekeepingStatus, HousekeepingStatuses, "housekeepingStatus"),
        NormalizeRoomStatus(request.MaintenanceStatus, MaintenanceStatuses, "maintenanceStatus"),
        NormalizeRoomStatus(request.OperationalStatus, OperationalStatuses, "operationalStatus"));

    private static string NormalizeRoomStatus(string? value, IReadOnlyCollection<string> allowed, string field)
    {
        var status = string.IsNullOrWhiteSpace(value) ? allowed.First() : value.Trim();
        var normalized = allowed.FirstOrDefault(x => x.Equals(status, StringComparison.OrdinalIgnoreCase));
        if (normalized is null)
        {
            throw RoomSetupValidationException.For(field, $"{field} must be one of: {string.Join(", ", allowed)}.");
        }

        return normalized;
    }

    private static byte? ToLegacyFloorNumber(int? floorNumber) =>
        floorNumber is >= byte.MinValue and <= byte.MaxValue ? (byte)floorNumber.Value : null;

    private static IQueryable<Room> ApplyRoomSort(IQueryable<Room> query, string? sort) =>
        sort?.Trim().ToLowerInvariant() switch
        {
            "roomnumber:desc" => query.OrderByDescending(x => x.RoomNumber),
            "roomnumber:asc" => query.OrderBy(x => x.RoomNumber),
            "roomtype:desc" or "roomtypename:desc" => query.OrderByDescending(x => x.RoomType.RoomTypeName).ThenBy(x => x.RoomNumber),
            "roomtype:asc" or "roomtypename:asc" => query.OrderBy(x => x.RoomType.RoomTypeName).ThenBy(x => x.RoomNumber),
            _ => query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.RoomNumber)
        };

    private static RoomSetupListQuery ToListQuery(RoomMasterListQuery query) => new()
    {
        Page = query.Page,
        Size = query.Size,
        Sort = query.Sort,
        Search = query.Search
    };

    private async Task ValidateFloorRequestAsync(Guid hotelId, UpsertFloorRequest request, long? id, CancellationToken cancellationToken)
    {
        ValidateRequired(request.FloorCode, "Floor code is required.");
        ValidateRequired(request.FloorName, "Floor name is required.");
        if (request.BuildingId <= 0)
        {
            throw RoomSetupValidationException.For("buildingId", "Building is required.");
        }

        var buildingBelongsToHotel = await _roomSetupRepository.Buildings
            .AnyAsync(x => x.Id == request.BuildingId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (!buildingBelongsToHotel)
        {
            throw RoomSetupValidationException.For("buildingId", "Building must belong to the selected hotel.");
        }

        var code = RoomSetupValidation.NormalizeCode(request.FloorCode);
        var duplicate = await _roomSetupRepository.Floors.AnyAsync(x =>
            x.Id != id &&
            x.HotelId == hotelId &&
            !x.IsDeleted &&
            x.FloorCode == code,
            cancellationToken);
        if (duplicate)
        {
            throw RoomSetupConflictException.For("floorCode", $"Floor code '{code}' already exists for this hotel.");
        }
    }

    private async Task ValidateRoomTypeRequestAsync(Guid hotelId, UpsertRoomTypeMasterRequest request, Guid? roomTypeId, CancellationToken cancellationToken)
    {
        ValidateRequired(request.RoomTypeCode, "Room type code is required.");
        ValidateRequired(request.RoomTypeName, "Room type name is required.");
        if (request.BaseOccupancy < 1)
        {
            throw RoomSetupValidationException.For("baseOccupancy", "Base occupancy must be at least 1.");
        }

        if (request.MaxOccupancy < request.BaseOccupancy)
        {
            throw RoomSetupValidationException.For("maxOccupancy", "Max occupancy must be greater than or equal to base occupancy.");
        }

        if (request.MaxAdults < 1)
        {
            throw RoomSetupValidationException.For("maxAdults", "Max adults must be at least 1.");
        }

        if (request.MaxChildren < 0)
        {
            throw RoomSetupValidationException.For("maxChildren", "Max children cannot be negative.");
        }

        if (request.MaxAdults > request.MaxOccupancy)
        {
            throw RoomSetupValidationException.For("maxAdults", "Max adults cannot exceed max occupancy.");
        }

        if (request.MaxChildren > request.MaxOccupancy)
        {
            throw RoomSetupValidationException.For("maxChildren", "Max children cannot exceed max occupancy.");
        }

        if (request.MaxAdults > byte.MaxValue)
        {
            throw RoomSetupValidationException.For("maxAdults", $"Max adults cannot exceed {byte.MaxValue}.");
        }

        if (request.MaxChildren > byte.MaxValue)
        {
            throw RoomSetupValidationException.For("maxChildren", $"Max children cannot exceed {byte.MaxValue}.");
        }

        if (request.BaseRate < 0)
        {
            throw RoomSetupValidationException.For("baseRate", "Base rate cannot be negative.");
        }

        var code = RoomSetupValidation.NormalizeCode(request.RoomTypeCode);
        var duplicate = await _roomSetupRepository.RoomTypes.AnyAsync(x =>
            x.RoomTypeId != roomTypeId &&
            x.HotelId == hotelId &&
            !x.IsDeleted &&
            x.RoomTypeCode == code,
            cancellationToken);
        if (duplicate)
        {
            throw RoomSetupConflictException.For("roomTypeCode", $"Room type code '{code}' already exists for this hotel.");
        }
    }

    private static void ValidateRequired(string? value, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw RoomSetupValidationException.For("required", message);
        }
    }

    private static IQueryable<T> ApplyMasterSort<T>(
        IQueryable<T> query,
        string? sort,
        System.Linq.Expressions.Expression<Func<T, string>> code,
        System.Linq.Expressions.Expression<Func<T, string>> name)
        where T : class
    {
        return sort?.Trim().ToLowerInvariant() switch
        {
            "name:desc" or "bedtypename:desc" or "viewtypename:desc" => query.OrderByDescending(name),
            "name:asc" or "bedtypename:asc" or "viewtypename:asc" => query.OrderBy(name),
            "code:desc" or "bedtypecode:desc" or "viewtypecode:desc" => query.OrderByDescending(code),
            _ => query.OrderBy(x => EF.Property<int>(x, "DisplayOrder")).ThenBy(name)
        };
    }

    private static async Task<RoomSetupPagedResult<T>> ToPagedResultAsync<T>(
        IQueryable<T> query,
        RoomSetupListQuery listQuery,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, listQuery.Page);
        var size = Math.Clamp(listQuery.Size, 1, 100);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);
        return new RoomSetupPagedResult<T>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    private static System.Linq.Expressions.Expression<Func<BedType, BedTypeDto>> ToBedTypeDtoExpression() =>
        x => new BedTypeDto
        {
            Id = x.Id,
            BedTypeCode = x.BedTypeCode,
            BedTypeName = x.BedTypeName,
            Description = x.Description,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        };

    private static System.Linq.Expressions.Expression<Func<RoomViewType, RoomViewTypeDto>> ToRoomViewTypeDtoExpression() =>
        x => new RoomViewTypeDto
        {
            Id = x.Id,
            ViewTypeCode = x.ViewTypeCode,
            ViewTypeName = x.ViewTypeName,
            Description = x.Description,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        };

    private static System.Linq.Expressions.Expression<Func<RoomType, RoomTypeMasterDto>> ToRoomTypeDtoExpression() =>
        x => new RoomTypeMasterDto
        {
            RoomTypeId = x.RoomTypeId,
            HotelId = x.HotelId,
            RoomTypeCode = x.RoomTypeCode,
            RoomTypeName = x.RoomTypeName,
            Description = x.Description,
            BaseOccupancy = x.BaseOccupancy,
            MaxOccupancy = x.MaxOccupancy,
            MaxAdults = x.MaxAdults,
            MaxChildren = x.MaxChildren,
            BaseRate = x.BaseRate,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        };

    private static System.Linq.Expressions.Expression<Func<Room, RoomMasterDto>> ToRoomDtoExpression() =>
        x => new RoomMasterDto
        {
            RoomId = x.RoomId,
            HotelId = x.HotelId!.Value,
            HotelName = x.Hotel != null ? x.Hotel.Name : string.Empty,
            BuildingId = x.BuildingId ?? 0,
            BuildingName = x.Building != null ? x.Building.BuildingName : string.Empty,
            FloorId = x.FloorId ?? 0,
            FloorName = x.FloorMaster != null ? x.FloorMaster.FloorName : string.Empty,
            RoomTypeId = x.RoomTypeId,
            RoomTypeName = x.RoomType.RoomTypeName,
            RoomNumber = x.RoomNumber,
            RoomName = x.RoomName,
            RoomDisplayName = x.RoomDisplayName,
            RoomDescription = x.RoomDescription,
            BedTypeId = x.BedTypeId,
            BedTypeName = x.BedType != null ? x.BedType.BedTypeName : null,
            RoomViewTypeId = x.RoomViewTypeId,
            RoomViewTypeName = x.RoomViewType != null ? x.RoomViewType.ViewTypeName : null,
            PhoneExtension = x.PhoneExtension,
            KeyCardNumber = x.KeyCardNumber,
            AreaSqFt = x.AreaSqFt,
            AreaSqMtr = x.AreaSqMtr,
            SmokingAllowed = x.SmokingAllowed,
            ExtraBedAllowed = x.ExtraBedAllowed,
            MaxExtraBeds = x.MaxExtraBeds,
            OccupancyStatus = x.OccupancyStatus,
            HousekeepingStatus = x.HousekeepingStatus,
            MaintenanceStatus = x.MaintenanceStatus,
            OperationalStatus = x.OperationalStatus,
            IsAvailableForBooking = x.IsAvailableForBooking,
            IsFeatured = x.IsFeatured,
            DisplayOrder = x.DisplayOrder,
            Remarks = x.Remarks
        };

    private static BedTypeDto ToDto(BedType bedType) => new()
    {
        Id = bedType.Id,
        BedTypeCode = bedType.BedTypeCode,
        BedTypeName = bedType.BedTypeName,
        Description = bedType.Description,
        DisplayOrder = bedType.DisplayOrder,
        Status = bedType.Status
    };

    private static RoomViewTypeDto ToDto(RoomViewType roomViewType) => new()
    {
        Id = roomViewType.Id,
        ViewTypeCode = roomViewType.ViewTypeCode,
        ViewTypeName = roomViewType.ViewTypeName,
        Description = roomViewType.Description,
        DisplayOrder = roomViewType.DisplayOrder,
        Status = roomViewType.Status
    };

    private static FloorDto ToDto(Floor floor, string? buildingName) => new()
    {
        Id = floor.Id,
        HotelId = floor.HotelId,
        BuildingId = floor.BuildingId,
        BuildingName = buildingName,
        FloorCode = floor.FloorCode,
        FloorName = floor.FloorName,
        FloorNumber = floor.FloorNumber,
        Description = floor.Description,
        DisplayOrder = floor.DisplayOrder,
        Status = floor.Status
    };

    private static RoomTypeMasterDto ToDto(RoomType roomType) => new()
    {
        RoomTypeId = roomType.RoomTypeId,
        HotelId = roomType.HotelId,
        RoomTypeCode = roomType.RoomTypeCode,
        RoomTypeName = roomType.RoomTypeName,
        Description = roomType.Description,
        BaseOccupancy = roomType.BaseOccupancy,
        MaxOccupancy = roomType.MaxOccupancy,
        MaxAdults = roomType.MaxAdults,
        MaxChildren = roomType.MaxChildren,
        BaseRate = roomType.BaseRate,
        DisplayOrder = roomType.DisplayOrder,
        Status = roomType.Status
    };

    private static RoomMasterDto ToDto(Room room) => new()
    {
        RoomId = room.RoomId,
        HotelId = room.HotelId!.Value,
        HotelName = room.Hotel?.Name ?? string.Empty,
        BuildingId = room.BuildingId ?? 0,
        BuildingName = room.Building?.BuildingName ?? string.Empty,
        FloorId = room.FloorId ?? 0,
        FloorName = room.FloorMaster?.FloorName ?? string.Empty,
        RoomTypeId = room.RoomTypeId,
        RoomTypeName = room.RoomType.RoomTypeName,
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
        Remarks = room.Remarks
    };
}

internal sealed record RoomValidationContext(
    Hotel Hotel,
    Building Building,
    Floor Floor,
    RoomType RoomType,
    BedType? BedType,
    RoomViewType? RoomViewType);

internal sealed record RoomStatusValues(
    string OccupancyStatus,
    string HousekeepingStatus,
    string MaintenanceStatus,
    string OperationalStatus);

public class RoomSetupValidationException : Exception
{
    public RoomSetupValidationException(Dictionary<string, string[]> errors, string message) : base(message) =>
        Errors = errors;

    public Dictionary<string, string[]> Errors { get; }

    public static RoomSetupValidationException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}

public sealed class RoomSetupConflictException : RoomSetupValidationException
{
    private RoomSetupConflictException(Dictionary<string, string[]> errors, string message) : base(errors, message) { }

    public static new RoomSetupConflictException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}
