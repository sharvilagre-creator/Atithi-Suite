using System.Security.Claims;
using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1")]
public class AmenityMasterController : ControllerBase
{
    // TODO: Add scoped Admin/Owner/Manager authorization once hotel ownership policies are standardized.
    private static readonly string[] HotelAmenityLevels = ["Hotel", "Both"];
    private static readonly string[] RoomTypeAmenityLevels = ["RoomType", "Both"];
    private static readonly string[] RoomAmenityLevels = ["RoomType", "Both"];

    private readonly AppDbContext _context;

    public AmenityMasterController(AppDbContext context) => _context = context;

    private Guid? CurrentUserId
    {
        get
        {
            var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(rawUserId, out var userId) ? userId : null;
        }
    }

    [HttpGet("amenity-categories")]
    public async Task<IActionResult> GetAmenityCategories([FromQuery] ListQueryRequest query)
    {
        var categoriesQuery = _context.AmenityCategories
            .Where(x => !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            categoriesQuery = categoriesQuery.Where(x =>
                x.CategoryCode.ToLower().Contains(search) ||
                x.CategoryName.ToLower().Contains(search) ||
                (x.Description != null && x.Description.ToLower().Contains(search)) ||
                x.Status.ToLower().Contains(search));
        }

        categoriesQuery = ApplyCategorySort(categoriesQuery, query.Sort);

        var dtoQuery = categoriesQuery.Select(x => new AmenityCategoryDto
        {
            Id = x.Id,
            CategoryCode = x.CategoryCode,
            CategoryName = x.CategoryName,
            Description = x.Description,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        });

        return Ok(await ToListOrPagedAsync(dtoQuery, query));
    }

    [HttpPost("amenity-categories")]
    public async Task<IActionResult> CreateAmenityCategory([FromBody] CreateAmenityCategoryRequest request)
    {
        var validation = ValidateAmenityCategoryRequest(request);
        if (validation is not null) return BadRequest(validation);

        var categoryCode = NormalizeCode(request.CategoryCode);
        var exists = await _context.AmenityCategories.AnyAsync(x => x.CategoryCode == categoryCode);
        if (exists) return Conflict(new { message = $"Amenity category code '{categoryCode}' already exists." });

        var now = DateTime.UtcNow;
        var category = new AmenityCategory
        {
            CategoryCode = categoryCode,
            CategoryName = request.CategoryName.Trim(),
            Description = TrimToNull(request.Description),
            DisplayOrder = request.DisplayOrder,
            Status = NormalizeStatus(request.Status),
            CreatedBy = CurrentUserId,
            CreatedOnUtc = now,
            IsDeleted = false
        };

        _context.AmenityCategories.Add(category);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAmenityCategories), new { id = category.Id }, ToDto(category));
    }

    [HttpPut("amenity-categories/{id:int}")]
    public async Task<IActionResult> UpdateAmenityCategory(int id, [FromBody] UpdateAmenityCategoryRequest request)
    {
        var category = await _context.AmenityCategories.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (category is null) return NotFound();

        var validation = ValidateAmenityCategoryRequest(request);
        if (validation is not null) return BadRequest(validation);

        var categoryCode = NormalizeCode(request.CategoryCode);
        var duplicate = await _context.AmenityCategories
            .AnyAsync(x => x.Id != id && x.CategoryCode == categoryCode);
        if (duplicate) return Conflict(new { message = $"Amenity category code '{categoryCode}' already exists." });

        category.CategoryCode = categoryCode;
        category.CategoryName = request.CategoryName.Trim();
        category.Description = TrimToNull(request.Description);
        category.DisplayOrder = request.DisplayOrder;
        category.Status = NormalizeStatus(request.Status);
        category.ModifiedBy = CurrentUserId;
        category.ModifiedOnUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("amenities")]
    public async Task<IActionResult> GetAmenities(
        [FromQuery] int? categoryId,
        [FromQuery] string? level,
        [FromQuery] string? status,
        [FromQuery] ListQueryRequest listQuery)
    {
        var amenitiesQuery = _context.Amenities
            .Include(x => x.AmenityCategory)
            .Where(x => !x.IsDeleted);

        if (categoryId.HasValue)
        {
            amenitiesQuery = amenitiesQuery.Where(x => x.AmenityCategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(level))
        {
            var normalizedLevel = NormalizeAmenityLevel(level);
            amenitiesQuery = amenitiesQuery.Where(x => x.AmenityLevel == normalizedLevel || x.AmenityLevel == "Both");
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = NormalizeStatus(status);
            amenitiesQuery = amenitiesQuery.Where(x => x.Status == normalizedStatus);
        }

        if (!string.IsNullOrWhiteSpace(listQuery.Search))
        {
            var search = listQuery.Search.Trim().ToLower();
            amenitiesQuery = amenitiesQuery.Where(x =>
                x.AmenityCode.ToLower().Contains(search) ||
                x.Name.ToLower().Contains(search) ||
                x.AmenityLevel.ToLower().Contains(search) ||
                x.Status.ToLower().Contains(search) ||
                (x.Description != null && x.Description.ToLower().Contains(search)) ||
                (x.AmenityCategory != null && x.AmenityCategory.CategoryName.ToLower().Contains(search)));
        }

        amenitiesQuery = ApplyAmenitySort(amenitiesQuery, listQuery.Sort);

        var dtoQuery = amenitiesQuery.Select(x => new AmenityDto
        {
            AmenityId = x.AmenityId,
            AmenityCode = x.AmenityCode,
            Name = x.Name,
            AmenityCategoryId = x.AmenityCategoryId,
            AmenityCategoryName = x.AmenityCategory == null ? null : x.AmenityCategory.CategoryName,
            AmenityLevel = x.AmenityLevel,
            Icon = x.Icon,
            Description = x.Description,
            IsChargeable = x.IsChargeable,
            DefaultChargeAmount = x.DefaultChargeAmount,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        });

        return Ok(await ToListOrPagedAsync(dtoQuery, listQuery));
    }

    [HttpPost("amenities")]
    public async Task<IActionResult> CreateAmenity([FromBody] CreateAmenityRequest request)
    {
        var validation = await ValidateAmenityRequestAsync(request);
        if (validation is not null) return BadRequest(validation);

        var amenityCode = NormalizeCode(request.AmenityCode);
        var exists = await _context.Amenities.AnyAsync(x => x.AmenityCode == amenityCode);
        if (exists) return Conflict(new { message = $"Amenity code '{amenityCode}' already exists." });

        var now = DateTime.UtcNow;
        var amenity = new Amenity
        {
            AmenityCode = amenityCode,
            Name = request.Name.Trim(),
            AmenityCategoryId = request.AmenityCategoryId,
            AmenityLevel = NormalizeAmenityLevel(request.AmenityLevel),
            Icon = TrimToNull(request.Icon),
            Description = TrimToNull(request.Description),
            IsChargeable = request.IsChargeable,
            DefaultChargeAmount = request.IsChargeable ? request.DefaultChargeAmount : null,
            DisplayOrder = request.DisplayOrder,
            Status = NormalizeStatus(request.Status),
            CreatedBy = CurrentUserId,
            CreatedOnUtc = now,
            IsDeleted = false
        };

        _context.Amenities.Add(amenity);
        await _context.SaveChangesAsync();

        await _context.Entry(amenity).Reference(x => x.AmenityCategory).LoadAsync();
        return CreatedAtAction(nameof(GetAmenities), new { id = amenity.AmenityId }, ToDto(amenity));
    }

    [HttpPut("amenities/{id:int}")]
    public async Task<IActionResult> UpdateAmenity(int id, [FromBody] UpdateAmenityRequest request)
    {
        var amenity = await _context.Amenities.FirstOrDefaultAsync(x => x.AmenityId == id && !x.IsDeleted);
        if (amenity is null) return NotFound();

        var validation = await ValidateAmenityUpdateRequestAsync(id, request);
        if (validation is not null) return BadRequest(validation);

        if (!string.IsNullOrWhiteSpace(request.AmenityCode))
        {
            amenity.AmenityCode = NormalizeCode(request.AmenityCode);
        }

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            amenity.Name = request.Name.Trim();
        }

        if (request.AmenityCategoryId.HasValue)
        {
            amenity.AmenityCategoryId = request.AmenityCategoryId.Value;
        }

        if (!string.IsNullOrWhiteSpace(request.AmenityLevel))
        {
            amenity.AmenityLevel = NormalizeAmenityLevel(request.AmenityLevel);
        }

        if (request.Icon is not null) amenity.Icon = TrimToNull(request.Icon);
        if (request.Description is not null) amenity.Description = TrimToNull(request.Description);
        if (request.IsChargeable.HasValue) amenity.IsChargeable = request.IsChargeable.Value;
        if (request.DefaultChargeAmount.HasValue) amenity.DefaultChargeAmount = request.DefaultChargeAmount.Value;
        if (!amenity.IsChargeable) amenity.DefaultChargeAmount = null;
        if (request.DisplayOrder.HasValue) amenity.DisplayOrder = request.DisplayOrder.Value;
        if (!string.IsNullOrWhiteSpace(request.Status)) amenity.Status = NormalizeStatus(request.Status);

        amenity.ModifiedBy = CurrentUserId;
        amenity.ModifiedOnUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("amenities/{id:int}")]
    public async Task<IActionResult> DeleteAmenity(int id)
    {
        var amenity = await _context.Amenities.FirstOrDefaultAsync(x => x.AmenityId == id && !x.IsDeleted);
        if (amenity is null) return NotFound();

        var now = DateTime.UtcNow;
        var currentUserId = CurrentUserId;

        amenity.IsDeleted = true;
        amenity.Status = "Inactive";
        amenity.ModifiedBy = currentUserId;
        amenity.ModifiedOnUtc = now;

        await SoftDeleteAmenityAssignmentsAsync(id, now, currentUserId);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("hotels/{hotelId:guid}/amenities")]
    public async Task<IActionResult> GetHotelAmenities(Guid hotelId, [FromQuery] ListQueryRequest query)
    {
        var hotelExists = await _context.Hotels.AnyAsync(x => x.HotelId == hotelId && !x.IsDeleted);
        if (!hotelExists) return NotFound();

        var amenitiesQuery = _context.HotelAmenities
            .Include(x => x.Amenity)
            .ThenInclude(x => x.AmenityCategory)
            .Where(x => x.HotelId == hotelId && !x.IsDeleted && !x.Amenity.IsDeleted);

        amenitiesQuery = FilterAssignedAmenities(amenitiesQuery, query.Search);
        amenitiesQuery = ApplyHotelAssignedAmenitySort(amenitiesQuery, query.Sort);

        var dtoQuery = amenitiesQuery.Select(x => new AssignedAmenityDto
        {
            Id = x.Id,
            AmenityId = x.AmenityId,
            AmenityCode = x.Amenity.AmenityCode,
            Name = x.Amenity.Name,
            AmenityCategoryId = x.Amenity.AmenityCategoryId,
            AmenityCategoryName = x.Amenity.AmenityCategory == null ? null : x.Amenity.AmenityCategory.CategoryName,
            AmenityLevel = x.Amenity.AmenityLevel,
            Icon = x.Amenity.Icon,
            IsAvailable = x.IsAvailable,
            IsFree = x.IsFree,
            ChargeAmount = x.ChargeAmount,
            Description = x.Description,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        });

        return Ok(await ToListOrPagedAsync(dtoQuery, query));
    }

    [HttpPut("hotels/{hotelId:guid}/amenities")]
    public async Task<IActionResult> UpdateHotelAmenities(Guid hotelId, [FromBody] UpdateAmenityAssignmentsRequest request)
    {
        var hotelExists = await _context.Hotels.AnyAsync(x => x.HotelId == hotelId && !x.IsDeleted);
        if (!hotelExists) return NotFound();

        var validation = await ValidateAssignmentsAsync(request, HotelAmenityLevels);
        if (validation is not null) return BadRequest(validation);

        var assignments = NormalizeAssignments(request);
        var amenityMap = await GetAmenityMapAsync(assignments.Select(x => x.AmenityId));
        var now = DateTime.UtcNow;
        var currentUserId = CurrentUserId;

        var existing = await _context.HotelAmenities
            .Where(x => x.HotelId == hotelId && !x.IsDeleted)
            .ToListAsync();

        foreach (var item in existing)
        {
            item.IsDeleted = true;
            item.Status = "Inactive";
            item.ModifiedBy = currentUserId;
            item.ModifiedOnUtc = now;
        }

        _context.HotelAmenities.AddRange(assignments.Select((item, index) => new HotelAmenity
        {
            Id = Guid.NewGuid(),
            HotelId = hotelId,
            AmenityId = item.AmenityId,
            IsAvailable = item.IsAvailable,
            IsFree = item.IsFree,
            ChargeAmount = item.IsFree ? null : item.ChargeAmount ?? amenityMap[item.AmenityId].DefaultChargeAmount,
            Description = TrimToNull(item.Description),
            DisplayOrder = item.DisplayOrder > 0 ? item.DisplayOrder : index + 1,
            Status = NormalizeStatus(item.Status),
            CreatedBy = currentUserId,
            CreatedOnUtc = now,
            IsDeleted = false
        }));

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("room-types/{roomTypeId:guid}/amenities")]
    public async Task<IActionResult> GetRoomTypeAmenities(Guid roomTypeId, [FromQuery] ListQueryRequest query)
    {
        var roomTypeExists = await _context.RoomTypes.AnyAsync(x => x.RoomTypeId == roomTypeId);
        if (!roomTypeExists) return NotFound();

        var amenitiesQuery = _context.RoomTypeAmenities
            .Include(x => x.Amenity)
            .ThenInclude(x => x.AmenityCategory)
            .Where(x => x.RoomTypeId == roomTypeId && !x.IsDeleted && !x.Amenity.IsDeleted);

        amenitiesQuery = FilterAssignedAmenities(amenitiesQuery, query.Search);
        amenitiesQuery = ApplyRoomTypeAssignedAmenitySort(amenitiesQuery, query.Sort);

        var dtoQuery = amenitiesQuery.Select(x => new AssignedAmenityDto
        {
            Id = x.Id,
            AmenityId = x.AmenityId,
            AmenityCode = x.Amenity.AmenityCode,
            Name = x.Amenity.Name,
            AmenityCategoryId = x.Amenity.AmenityCategoryId,
            AmenityCategoryName = x.Amenity.AmenityCategory == null ? null : x.Amenity.AmenityCategory.CategoryName,
            AmenityLevel = x.Amenity.AmenityLevel,
            Icon = x.Amenity.Icon,
            IsAvailable = x.IsAvailable,
            IsFree = x.IsFree,
            ChargeAmount = x.ChargeAmount,
            Description = x.Description,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        });

        return Ok(await ToListOrPagedAsync(dtoQuery, query));
    }

    [HttpPut("room-types/{roomTypeId:guid}/amenities")]
    public async Task<IActionResult> UpdateRoomTypeAmenities(Guid roomTypeId, [FromBody] UpdateAmenityAssignmentsRequest request)
    {
        var roomTypeExists = await _context.RoomTypes.AnyAsync(x => x.RoomTypeId == roomTypeId);
        if (!roomTypeExists) return NotFound();

        var validation = await ValidateAssignmentsAsync(request, RoomTypeAmenityLevels);
        if (validation is not null) return BadRequest(validation);

        var assignments = NormalizeAssignments(request);
        var amenityMap = await GetAmenityMapAsync(assignments.Select(x => x.AmenityId));
        var now = DateTime.UtcNow;
        var currentUserId = CurrentUserId;

        var existing = await _context.RoomTypeAmenities
            .Where(x => x.RoomTypeId == roomTypeId && !x.IsDeleted)
            .ToListAsync();

        foreach (var item in existing)
        {
            item.IsDeleted = true;
            item.Status = "Inactive";
            item.ModifiedBy = currentUserId;
            item.ModifiedOnUtc = now;
        }

        _context.RoomTypeAmenities.AddRange(assignments.Select((item, index) => new RoomTypeAmenity
        {
            Id = Guid.NewGuid(),
            RoomTypeId = roomTypeId,
            AmenityId = item.AmenityId,
            IsAvailable = item.IsAvailable,
            IsFree = item.IsFree,
            ChargeAmount = item.IsFree ? null : item.ChargeAmount ?? amenityMap[item.AmenityId].DefaultChargeAmount,
            Description = TrimToNull(item.Description),
            DisplayOrder = item.DisplayOrder > 0 ? item.DisplayOrder : index + 1,
            Status = NormalizeStatus(item.Status),
            CreatedBy = currentUserId,
            CreatedOnUtc = now,
            IsDeleted = false
        }));

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("rooms/{roomId:guid}/amenities")]
    public async Task<IActionResult> GetRoomAmenities(Guid roomId, [FromQuery] ListQueryRequest query)
    {
        var roomExists = await _context.Rooms.AnyAsync(x => x.RoomId == roomId);
        if (!roomExists) return NotFound();

        var amenitiesQuery = _context.RoomAmenities
            .Include(x => x.Amenity)
            .ThenInclude(x => x.AmenityCategory)
            .Where(x => x.RoomId == roomId && !x.IsDeleted && !x.Amenity.IsDeleted);

        amenitiesQuery = FilterAssignedAmenities(amenitiesQuery, query.Search);
        amenitiesQuery = ApplyRoomAssignedAmenitySort(amenitiesQuery, query.Sort);

        var dtoQuery = amenitiesQuery.Select(x => new AssignedAmenityDto
        {
            Id = x.Id,
            AmenityId = x.AmenityId,
            AmenityCode = x.Amenity.AmenityCode,
            Name = x.Amenity.Name,
            AmenityCategoryId = x.Amenity.AmenityCategoryId,
            AmenityCategoryName = x.Amenity.AmenityCategory == null ? null : x.Amenity.AmenityCategory.CategoryName,
            AmenityLevel = x.Amenity.AmenityLevel,
            Icon = x.Amenity.Icon,
            IsAvailable = x.IsAvailable,
            IsFree = x.IsFree,
            ChargeAmount = x.ChargeAmount,
            Description = x.Description,
            DisplayOrder = 0,
            Status = x.Status
        });

        return Ok(await ToListOrPagedAsync(dtoQuery, query));
    }

    [HttpPut("rooms/{roomId:guid}/amenities")]
    public async Task<IActionResult> UpdateRoomAmenities(Guid roomId, [FromBody] UpdateAmenityAssignmentsRequest request)
    {
        var roomExists = await _context.Rooms.AnyAsync(x => x.RoomId == roomId);
        if (!roomExists) return NotFound();

        var validation = await ValidateAssignmentsAsync(request, RoomAmenityLevels);
        if (validation is not null) return BadRequest(validation);

        var assignments = NormalizeAssignments(request);
        var amenityMap = await GetAmenityMapAsync(assignments.Select(x => x.AmenityId));
        var now = DateTime.UtcNow;
        var currentUserId = CurrentUserId;

        var existing = await _context.RoomAmenities
            .Where(x => x.RoomId == roomId && !x.IsDeleted)
            .ToListAsync();

        foreach (var item in existing)
        {
            item.IsDeleted = true;
            item.Status = "Inactive";
            item.ModifiedBy = currentUserId;
            item.ModifiedOnUtc = now;
        }

        _context.RoomAmenities.AddRange(assignments.Select(item => new RoomAmenity
        {
            Id = Guid.NewGuid(),
            RoomId = roomId,
            AmenityId = item.AmenityId,
            IsAvailable = item.IsAvailable,
            IsFree = item.IsFree,
            ChargeAmount = item.IsFree ? null : item.ChargeAmount ?? amenityMap[item.AmenityId].DefaultChargeAmount,
            Description = TrimToNull(item.Description),
            Status = NormalizeStatus(item.Status),
            CreatedBy = currentUserId,
            CreatedOnUtc = now,
            IsDeleted = false
        }));

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("amenity-targets/hotels")]
    public async Task<IActionResult> GetHotelTargets([FromQuery] string? search)
    {
        var query = _context.Hotels.Where(x => !x.IsDeleted && x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToLower();
            query = query.Where(x => x.Name.ToLower().Contains(normalized) || x.HotelCode.ToLower().Contains(normalized));
        }

        var targets = await query
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Name)
            .Select(x => new TargetSelectorDto
            {
                Id = x.HotelId,
                Label = x.Name,
                Status = x.Status,
                ParentLabel = x.HotelCode
            })
            .ToListAsync();

        return Ok(targets);
    }

    [HttpGet("amenity-targets/room-types")]
    public async Task<IActionResult> GetRoomTypeTargets([FromQuery] Guid? hotelId, [FromQuery] string? search)
    {
        var query = _context.RoomTypes.Include(x => x.Hotel).Where(x => x.IsActive);
        if (hotelId.HasValue) query = query.Where(x => x.HotelId == hotelId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToLower();
            query = query.Where(x =>
                x.Name.ToLower().Contains(normalized) ||
                x.Hotel.Name.ToLower().Contains(normalized));
        }

        var targets = await query
            .OrderBy(x => x.Hotel.Name)
            .ThenBy(x => x.Name)
            .Select(x => new TargetSelectorDto
            {
                Id = x.RoomTypeId,
                Label = x.Name,
                Status = x.IsActive ? "Active" : "Inactive",
                ParentLabel = x.Hotel.Name
            })
            .ToListAsync();

        return Ok(targets);
    }

    [HttpGet("amenity-targets/rooms")]
    public async Task<IActionResult> GetRoomTargets([FromQuery] Guid? hotelId, [FromQuery] Guid? roomTypeId, [FromQuery] string? search)
    {
        var query = _context.Rooms
            .Include(x => x.RoomType)
            .ThenInclude(x => x.Hotel)
            .Where(x => x.IsActive);

        if (hotelId.HasValue) query = query.Where(x => x.RoomType.HotelId == hotelId.Value);
        if (roomTypeId.HasValue) query = query.Where(x => x.RoomTypeId == roomTypeId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToLower();
            query = query.Where(x =>
                x.RoomNumber.ToLower().Contains(normalized) ||
                x.RoomType.Name.ToLower().Contains(normalized) ||
                x.RoomType.Hotel.Name.ToLower().Contains(normalized));
        }

        var targets = await query
            .OrderBy(x => x.RoomType.Hotel.Name)
            .ThenBy(x => x.RoomType.Name)
            .ThenBy(x => x.RoomNumber)
            .Select(x => new TargetSelectorDto
            {
                Id = x.RoomId,
                Label = x.RoomNumber,
                Status = x.IsActive ? "Active" : "Inactive",
                ParentLabel = x.RoomType.Hotel.Name + " / " + x.RoomType.Name
            })
            .ToListAsync();

        return Ok(targets);
    }

    private static object? ValidateAmenityCategoryRequest(CreateAmenityCategoryRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CategoryCode)) return new { message = "CategoryCode is required." };
        if (string.IsNullOrWhiteSpace(request.CategoryName)) return new { message = "CategoryName is required." };
        if (request.DisplayOrder < 0) return new { message = "DisplayOrder cannot be negative." };
        return null;
    }

    private async Task<object?> ValidateAmenityRequestAsync(CreateAmenityRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.AmenityCode)) return new { message = "AmenityCode is required." };
        if (string.IsNullOrWhiteSpace(request.Name)) return new { message = "Name is required." };
        if (!IsValidAmenityLevel(request.AmenityLevel)) return new { message = "AmenityLevel must be Hotel, RoomType, or Both." };
        if (request.DisplayOrder < 0) return new { message = "DisplayOrder cannot be negative." };
        if (request.DefaultChargeAmount < 0) return new { message = "DefaultChargeAmount cannot be negative." };

        if (request.AmenityCategoryId.HasValue)
        {
            var categoryExists = await _context.AmenityCategories
                .AnyAsync(x => x.Id == request.AmenityCategoryId && !x.IsDeleted && x.Status == "Active");
            if (!categoryExists) return new { message = "AmenityCategoryId does not reference an active category." };
        }

        return null;
    }

    private async Task<object?> ValidateAmenityUpdateRequestAsync(int amenityId, UpdateAmenityRequest request)
    {
        if (request.AmenityCode is not null && string.IsNullOrWhiteSpace(request.AmenityCode)) return new { message = "AmenityCode cannot be blank." };
        if (request.Name is not null && string.IsNullOrWhiteSpace(request.Name)) return new { message = "Name cannot be blank." };
        if (!string.IsNullOrWhiteSpace(request.AmenityLevel) && !IsValidAmenityLevel(request.AmenityLevel)) return new { message = "AmenityLevel must be Hotel, RoomType, or Both." };
        if (request.DisplayOrder < 0) return new { message = "DisplayOrder cannot be negative." };
        if (request.DefaultChargeAmount < 0) return new { message = "DefaultChargeAmount cannot be negative." };

        if (!string.IsNullOrWhiteSpace(request.AmenityCode))
        {
            var code = NormalizeCode(request.AmenityCode);
            var duplicate = await _context.Amenities.AnyAsync(x => x.AmenityCode == code && x.AmenityId != amenityId);
            if (duplicate) return new { message = $"Amenity code '{code}' already exists." };
        }

        if (request.AmenityCategoryId.HasValue)
        {
            var categoryExists = await _context.AmenityCategories
                .AnyAsync(x => x.Id == request.AmenityCategoryId && !x.IsDeleted && x.Status == "Active");
            if (!categoryExists) return new { message = "AmenityCategoryId does not reference an active category." };
        }

        return null;
    }

    private async Task<object?> ValidateAssignmentsAsync(UpdateAmenityAssignmentsRequest request, string[] allowedLevels)
    {
        var assignments = NormalizeAssignments(request);
        if (assignments.Any(x => x.AmenityId <= 0)) return new { message = "Every assignment must include a valid AmenityId." };
        if (assignments.Any(x => x.ChargeAmount < 0)) return new { message = "ChargeAmount cannot be negative." };
        if (assignments.Any(x => x.DisplayOrder < 0)) return new { message = "DisplayOrder cannot be negative." };

        var duplicateIds = assignments
            .GroupBy(x => x.AmenityId)
            .Where(x => x.Count() > 1)
            .Select(x => x.Key)
            .ToArray();

        if (duplicateIds.Length > 0)
        {
            return new { message = $"Duplicate AmenityId values are not allowed: {string.Join(", ", duplicateIds)}." };
        }

        var requestedIds = assignments.Select(x => x.AmenityId).ToArray();
        var amenities = await _context.Amenities
            .Where(x => requestedIds.Contains(x.AmenityId) && !x.IsDeleted && x.Status == "Active")
            .Select(x => new { x.AmenityId, x.AmenityLevel, x.DefaultChargeAmount })
            .ToListAsync();

        var missingIds = requestedIds.Except(amenities.Select(x => x.AmenityId)).ToArray();
        if (missingIds.Length > 0)
        {
            return new { message = $"AmenityId values do not reference active amenities: {string.Join(", ", missingIds)}." };
        }

        var invalidLevelIds = amenities
            .Where(x => !allowedLevels.Contains(x.AmenityLevel))
            .Select(x => x.AmenityId)
            .ToArray();

        if (invalidLevelIds.Length > 0)
        {
            return new { message = $"AmenityId values are not valid for this assignment target: {string.Join(", ", invalidLevelIds)}." };
        }

        var amenityMap = amenities.ToDictionary(x => x.AmenityId);
        var missingPaidChargeIds = assignments
            .Where(x => !x.IsFree &&
                !x.ChargeAmount.HasValue &&
                (!amenityMap.TryGetValue(x.AmenityId, out var amenity) || !amenity.DefaultChargeAmount.HasValue))
            .Select(x => x.AmenityId)
            .ToArray();

        if (missingPaidChargeIds.Length > 0)
        {
            return new { message = $"Paid assignments require ChargeAmount or amenity default charge: {string.Join(", ", missingPaidChargeIds)}." };
        }

        return null;
    }

    private async Task<object> ToListOrPagedAsync<T>(IQueryable<T> query, ListQueryRequest request)
    {
        if (!UsesListQueryParams())
        {
            return await query.ToListAsync();
        }

        var page = request.Page < 1 ? 1 : request.Page;
        var requestedSize = request.PageSize ?? request.Size;
        var size = requestedSize < 1 ? 20 : Math.Min(requestedSize, 100);
        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync();

        return new PagedResultDto<T>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    private bool UsesListQueryParams()
    {
        return Request.Query.ContainsKey("page") ||
            Request.Query.ContainsKey("size") ||
            Request.Query.ContainsKey("pageSize") ||
            Request.Query.ContainsKey("sort") ||
            Request.Query.ContainsKey("search");
    }

    private static IQueryable<AmenityCategory> ApplyCategorySort(IQueryable<AmenityCategory> query, string? sort)
    {
        var (field, descending) = ParseSort(sort, "displayOrder");
        return field switch
        {
            "categorycode" or "code" => descending
                ? query.OrderByDescending(x => x.CategoryCode).ThenBy(x => x.CategoryName)
                : query.OrderBy(x => x.CategoryCode).ThenBy(x => x.CategoryName),
            "categoryname" or "name" => descending
                ? query.OrderByDescending(x => x.CategoryName).ThenBy(x => x.DisplayOrder)
                : query.OrderBy(x => x.CategoryName).ThenBy(x => x.DisplayOrder),
            "status" => descending
                ? query.OrderByDescending(x => x.Status).ThenBy(x => x.DisplayOrder)
                : query.OrderBy(x => x.Status).ThenBy(x => x.DisplayOrder),
            _ => descending
                ? query.OrderByDescending(x => x.DisplayOrder).ThenBy(x => x.CategoryName)
                : query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.CategoryName)
        };
    }

    private static IQueryable<Amenity> ApplyAmenitySort(IQueryable<Amenity> query, string? sort)
    {
        var (field, descending) = ParseSort(sort, "displayOrder");
        return field switch
        {
            "amenitycode" or "code" => descending
                ? query.OrderByDescending(x => x.AmenityCode).ThenBy(x => x.Name)
                : query.OrderBy(x => x.AmenityCode).ThenBy(x => x.Name),
            "name" => descending
                ? query.OrderByDescending(x => x.Name).ThenBy(x => x.DisplayOrder)
                : query.OrderBy(x => x.Name).ThenBy(x => x.DisplayOrder),
            "category" or "categoryname" or "amenitycategoryname" => descending
                ? query.OrderByDescending(x => x.AmenityCategory == null ? "" : x.AmenityCategory.CategoryName).ThenBy(x => x.Name)
                : query.OrderBy(x => x.AmenityCategory == null ? "" : x.AmenityCategory.CategoryName).ThenBy(x => x.Name),
            "level" or "amenitylevel" => descending
                ? query.OrderByDescending(x => x.AmenityLevel).ThenBy(x => x.Name)
                : query.OrderBy(x => x.AmenityLevel).ThenBy(x => x.Name),
            "status" => descending
                ? query.OrderByDescending(x => x.Status).ThenBy(x => x.DisplayOrder)
                : query.OrderBy(x => x.Status).ThenBy(x => x.DisplayOrder),
            _ => descending
                ? query.OrderByDescending(x => x.DisplayOrder).ThenBy(x => x.Name)
                : query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
        };
    }

    private static IQueryable<HotelAmenity> FilterAssignedAmenities(IQueryable<HotelAmenity> query, string? search)
    {
        if (string.IsNullOrWhiteSpace(search)) return query;

        var normalized = search.Trim().ToLower();
        return query.Where(x =>
            x.Amenity.AmenityCode.ToLower().Contains(normalized) ||
            x.Amenity.Name.ToLower().Contains(normalized) ||
            x.Status.ToLower().Contains(normalized) ||
            (x.Description != null && x.Description.ToLower().Contains(normalized)) ||
            (x.Amenity.AmenityCategory != null && x.Amenity.AmenityCategory.CategoryName.ToLower().Contains(normalized)));
    }

    private static IQueryable<RoomTypeAmenity> FilterAssignedAmenities(IQueryable<RoomTypeAmenity> query, string? search)
    {
        if (string.IsNullOrWhiteSpace(search)) return query;

        var normalized = search.Trim().ToLower();
        return query.Where(x =>
            x.Amenity.AmenityCode.ToLower().Contains(normalized) ||
            x.Amenity.Name.ToLower().Contains(normalized) ||
            x.Status.ToLower().Contains(normalized) ||
            (x.Description != null && x.Description.ToLower().Contains(normalized)) ||
            (x.Amenity.AmenityCategory != null && x.Amenity.AmenityCategory.CategoryName.ToLower().Contains(normalized)));
    }

    private static IQueryable<RoomAmenity> FilterAssignedAmenities(IQueryable<RoomAmenity> query, string? search)
    {
        if (string.IsNullOrWhiteSpace(search)) return query;

        var normalized = search.Trim().ToLower();
        return query.Where(x =>
            x.Amenity.AmenityCode.ToLower().Contains(normalized) ||
            x.Amenity.Name.ToLower().Contains(normalized) ||
            x.Status.ToLower().Contains(normalized) ||
            (x.Description != null && x.Description.ToLower().Contains(normalized)) ||
            (x.Amenity.AmenityCategory != null && x.Amenity.AmenityCategory.CategoryName.ToLower().Contains(normalized)));
    }

    private static IQueryable<HotelAmenity> ApplyHotelAssignedAmenitySort(IQueryable<HotelAmenity> query, string? sort)
    {
        var (field, descending) = ParseSort(sort, "displayOrder");
        return field switch
        {
            "code" or "amenitycode" => descending
                ? query.OrderByDescending(x => x.Amenity.AmenityCode).ThenBy(x => x.DisplayOrder)
                : query.OrderBy(x => x.Amenity.AmenityCode).ThenBy(x => x.DisplayOrder),
            "name" => descending
                ? query.OrderByDescending(x => x.Amenity.Name).ThenBy(x => x.DisplayOrder)
                : query.OrderBy(x => x.Amenity.Name).ThenBy(x => x.DisplayOrder),
            "status" => descending
                ? query.OrderByDescending(x => x.Status).ThenBy(x => x.DisplayOrder)
                : query.OrderBy(x => x.Status).ThenBy(x => x.DisplayOrder),
            "chargeamount" => descending
                ? query.OrderByDescending(x => x.ChargeAmount).ThenBy(x => x.DisplayOrder)
                : query.OrderBy(x => x.ChargeAmount).ThenBy(x => x.DisplayOrder),
            _ => descending
                ? query.OrderByDescending(x => x.DisplayOrder).ThenBy(x => x.Amenity.Name)
                : query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Amenity.Name)
        };
    }

    private static IQueryable<RoomTypeAmenity> ApplyRoomTypeAssignedAmenitySort(IQueryable<RoomTypeAmenity> query, string? sort)
    {
        var (field, descending) = ParseSort(sort, "displayOrder");
        return field switch
        {
            "code" or "amenitycode" => descending
                ? query.OrderByDescending(x => x.Amenity.AmenityCode).ThenBy(x => x.DisplayOrder)
                : query.OrderBy(x => x.Amenity.AmenityCode).ThenBy(x => x.DisplayOrder),
            "name" => descending
                ? query.OrderByDescending(x => x.Amenity.Name).ThenBy(x => x.DisplayOrder)
                : query.OrderBy(x => x.Amenity.Name).ThenBy(x => x.DisplayOrder),
            "status" => descending
                ? query.OrderByDescending(x => x.Status).ThenBy(x => x.DisplayOrder)
                : query.OrderBy(x => x.Status).ThenBy(x => x.DisplayOrder),
            "chargeamount" => descending
                ? query.OrderByDescending(x => x.ChargeAmount).ThenBy(x => x.DisplayOrder)
                : query.OrderBy(x => x.ChargeAmount).ThenBy(x => x.DisplayOrder),
            _ => descending
                ? query.OrderByDescending(x => x.DisplayOrder).ThenBy(x => x.Amenity.Name)
                : query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Amenity.Name)
        };
    }

    private static IQueryable<RoomAmenity> ApplyRoomAssignedAmenitySort(IQueryable<RoomAmenity> query, string? sort)
    {
        var (field, descending) = ParseSort(sort, "name");
        return field switch
        {
            "code" or "amenitycode" => descending
                ? query.OrderByDescending(x => x.Amenity.AmenityCode).ThenBy(x => x.Amenity.Name)
                : query.OrderBy(x => x.Amenity.AmenityCode).ThenBy(x => x.Amenity.Name),
            "status" => descending
                ? query.OrderByDescending(x => x.Status).ThenBy(x => x.Amenity.Name)
                : query.OrderBy(x => x.Status).ThenBy(x => x.Amenity.Name),
            "chargeamount" => descending
                ? query.OrderByDescending(x => x.ChargeAmount).ThenBy(x => x.Amenity.Name)
                : query.OrderBy(x => x.ChargeAmount).ThenBy(x => x.Amenity.Name),
            _ => descending
                ? query.OrderByDescending(x => x.Amenity.Name).ThenBy(x => x.Amenity.AmenityCode)
                : query.OrderBy(x => x.Amenity.Name).ThenBy(x => x.Amenity.AmenityCode)
        };
    }

    private static (string Field, bool Descending) ParseSort(string? sort, string defaultField)
    {
        if (string.IsNullOrWhiteSpace(sort)) return (defaultField.ToLowerInvariant(), false);

        var parts = sort.Split(':', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var field = parts.Length > 0 ? parts[0].Replace("_", "", StringComparison.Ordinal).ToLowerInvariant() : defaultField;
        var descending = parts.Length > 1 && parts[1].Equals("desc", StringComparison.OrdinalIgnoreCase);
        return (field, descending);
    }

    private async Task<Dictionary<int, Amenity>> GetAmenityMapAsync(IEnumerable<int> amenityIds)
    {
        var ids = amenityIds.ToArray();
        return await _context.Amenities
            .Where(x => ids.Contains(x.AmenityId))
            .ToDictionaryAsync(x => x.AmenityId);
    }

    private async Task SoftDeleteAmenityAssignmentsAsync(int amenityId, DateTime now, Guid? currentUserId)
    {
        var hotelAmenities = await _context.HotelAmenities
            .Where(x => x.AmenityId == amenityId && !x.IsDeleted)
            .ToListAsync();
        var roomTypeAmenities = await _context.RoomTypeAmenities
            .Where(x => x.AmenityId == amenityId && !x.IsDeleted)
            .ToListAsync();
        var roomAmenities = await _context.RoomAmenities
            .Where(x => x.AmenityId == amenityId && !x.IsDeleted)
            .ToListAsync();

        foreach (var item in hotelAmenities)
        {
            item.IsDeleted = true;
            item.Status = "Inactive";
            item.ModifiedBy = currentUserId;
            item.ModifiedOnUtc = now;
        }

        foreach (var item in roomTypeAmenities)
        {
            item.IsDeleted = true;
            item.Status = "Inactive";
            item.ModifiedBy = currentUserId;
            item.ModifiedOnUtc = now;
        }

        foreach (var item in roomAmenities)
        {
            item.IsDeleted = true;
            item.Status = "Inactive";
            item.ModifiedBy = currentUserId;
            item.ModifiedOnUtc = now;
        }
    }

    private static List<AssignedAmenityRequest> NormalizeAssignments(UpdateAmenityAssignmentsRequest request)
    {
        if (request.Amenities.Count > 0) return request.Amenities;

        return request.AmenityIds
            .Select((amenityId, index) => new AssignedAmenityRequest
            {
                AmenityId = amenityId,
                IsAvailable = true,
                IsFree = true,
                DisplayOrder = index + 1,
                Status = "Active"
            })
            .ToList();
    }

    private static AmenityCategoryDto ToDto(AmenityCategory category) => new()
    {
        Id = category.Id,
        CategoryCode = category.CategoryCode,
        CategoryName = category.CategoryName,
        Description = category.Description,
        DisplayOrder = category.DisplayOrder,
        Status = category.Status
    };

    private static AmenityDto ToDto(Amenity amenity) => new()
    {
        AmenityId = amenity.AmenityId,
        AmenityCode = amenity.AmenityCode,
        Name = amenity.Name,
        AmenityCategoryId = amenity.AmenityCategoryId,
        AmenityCategoryName = amenity.AmenityCategory?.CategoryName,
        AmenityLevel = amenity.AmenityLevel,
        Icon = amenity.Icon,
        Description = amenity.Description,
        IsChargeable = amenity.IsChargeable,
        DefaultChargeAmount = amenity.DefaultChargeAmount,
        DisplayOrder = amenity.DisplayOrder,
        Status = amenity.Status
    };

    private static string NormalizeCode(string value) => value.Trim().ToUpperInvariant();

    private static string NormalizeAmenityLevel(string? value)
    {
        return value?.Trim().ToUpperInvariant() switch
        {
            "HOTEL" => "Hotel",
            "ROOMTYPE" or "ROOM_TYPE" or "ROOM TYPE" => "RoomType",
            _ => "Both"
        };
    }

    private static bool IsValidAmenityLevel(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return true;

        return value.Trim().ToUpperInvariant() is "HOTEL" or "ROOMTYPE" or "ROOM_TYPE" or "ROOM TYPE" or "BOTH";
    }

    private static string NormalizeStatus(string? value)
    {
        return value?.Trim().Equals("Inactive", StringComparison.OrdinalIgnoreCase) == true
            ? "Inactive"
            : "Active";
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}

public class AmenityCategoryDto
{
    public int Id { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public class CreateAmenityCategoryRequest
{
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public class UpdateAmenityCategoryRequest : CreateAmenityCategoryRequest
{
}

public class AmenityDto
{
    public int AmenityId { get; set; }
    public string AmenityCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int? AmenityCategoryId { get; set; }
    public string? AmenityCategoryName { get; set; }
    public string AmenityLevel { get; set; } = "Both";
    public string? Icon { get; set; }
    public string? Description { get; set; }
    public bool IsChargeable { get; set; }
    public decimal? DefaultChargeAmount { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public class CreateAmenityRequest
{
    public string AmenityCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int? AmenityCategoryId { get; set; }
    public string AmenityLevel { get; set; } = "Both";
    public string? Icon { get; set; }
    public string? Description { get; set; }
    public bool IsChargeable { get; set; }
    public decimal? DefaultChargeAmount { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public class UpdateAmenityRequest
{
    public string? AmenityCode { get; set; }
    public string? Name { get; set; }
    public int? AmenityCategoryId { get; set; }
    public string? AmenityLevel { get; set; }
    public string? Icon { get; set; }
    public string? Description { get; set; }
    public bool? IsChargeable { get; set; }
    public decimal? DefaultChargeAmount { get; set; }
    public int? DisplayOrder { get; set; }
    public string? Status { get; set; }
}

public class UpdateAmenityAssignmentsRequest
{
    public List<int> AmenityIds { get; set; } = new();
    public List<AssignedAmenityRequest> Amenities { get; set; } = new();
}

public class AssignedAmenityRequest
{
    public int AmenityId { get; set; }
    public bool IsAvailable { get; set; } = true;
    public bool IsFree { get; set; } = true;
    public decimal? ChargeAmount { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public class AssignedAmenityDto
{
    public Guid Id { get; set; }
    public int AmenityId { get; set; }
    public string AmenityCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int? AmenityCategoryId { get; set; }
    public string? AmenityCategoryName { get; set; }
    public string AmenityLevel { get; set; } = "Both";
    public string? Icon { get; set; }
    public bool IsAvailable { get; set; }
    public bool IsFree { get; set; }
    public decimal? ChargeAmount { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public class ListQueryRequest
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 8;
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Search { get; set; }
}

public class PagedResultDto<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int Size { get; set; }
    public int PageSize { get; set; }
}

public class TargetSelectorDto
{
    public Guid Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public string? ParentLabel { get; set; }
}
