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
}

public class RoomSetupService : IRoomSetupService
{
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
            MaxAdults = (byte)Math.Min(byte.MaxValue, Math.Max(1, request.MaxOccupancy)),
            MaxChildren = 0,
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
        roomType.MaxAdults = (byte)Math.Min(byte.MaxValue, Math.Max(1, request.MaxOccupancy));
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
            BaseRate = x.BaseRate,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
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
        BaseRate = roomType.BaseRate,
        DisplayOrder = roomType.DisplayOrder,
        Status = roomType.Status
    };
}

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
