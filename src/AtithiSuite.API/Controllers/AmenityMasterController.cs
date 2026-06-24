using System.Globalization;
using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Localization;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
[RequirePermission(ProductionPermissions.AdminManage)]
public class AmenityMasterController : ControllerBase
{
    private static readonly string[] HotelAmenityLevels = ["Hotel", "Both"];
    private static readonly string[] RoomTypeAmenityLevels = ["RoomType", "Both"];
    private static readonly string[] RoomAmenityLevels = ["RoomType", "Both"];

    private readonly IAmenityMasterRepository _repo;
    private readonly ILocalizationService _localizationService;

    public AmenityMasterController(IAmenityMasterRepository repo, ILocalizationService localizationService)
    {
        _repo = repo;
        _localizationService = localizationService;
    }

    private Guid? CurrentUserId
    {
        get
        {
            var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            return Guid.TryParse(rawUserId, out var userId) ? userId : null;
        }
    }

    private bool CanManageAll => User.IsInRole("Admin");

    [HttpGet("amenity-categories")]
    public async Task<IActionResult> GetAmenityCategories([FromQuery] ListQueryRequest query)
    {
        var categories = (await _repo.ListCategoriesAsync(query.Search, query.Sort, CurrentLanguageCode())).Select(ToDto).ToList();
        return Ok(ToListOrPaged(categories, query));
    }

    [HttpPost("amenity-categories")]
    public async Task<IActionResult> CreateAmenityCategory([FromBody] CreateAmenityCategoryRequest request)
    {
        var validation = ValidateAmenityCategoryRequest(request);
        if (validation is not null) return BadRequest(validation);

        var categoryCode = NormalizeCode(request.CategoryCode);
        var exists = await _repo.CategoryCodeExistsAsync(categoryCode);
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

        category.Id = await _repo.CreateCategoryAsync(category);

        return CreatedAtAction(nameof(GetAmenityCategories), new { id = category.Id }, ToDto(category));
    }

    [HttpPut("amenity-categories/{id:int}")]
    public async Task<IActionResult> UpdateAmenityCategory(int id, [FromBody] UpdateAmenityCategoryRequest request)
    {
        var languageCode = CurrentLanguageCode();
        var category = await _repo.GetCategoryAsync(id, languageCode);
        if (category is null) return NotFound();

        var validation = ValidateAmenityCategoryRequest(request);
        if (validation is not null) return BadRequest(validation);

        var categoryCode = NormalizeCode(request.CategoryCode);
        var duplicate = await _repo.CategoryCodeExistsAsync(categoryCode, id);
        if (duplicate) return Conflict(new { message = $"Amenity category code '{categoryCode}' already exists." });

        category.CategoryCode = categoryCode;
        category.CategoryName = request.CategoryName.Trim();
        category.Description = TrimToNull(request.Description);
        category.DisplayOrder = request.DisplayOrder;
        category.Status = NormalizeStatus(request.Status);
        category.ModifiedBy = CurrentUserId;
        category.ModifiedOnUtc = DateTime.UtcNow;

        await _repo.UpdateCategoryAsync(category, languageCode);
        return NoContent();
    }

    [HttpGet("amenities")]
    public async Task<IActionResult> GetAmenities(
        [FromQuery] int? categoryId,
        [FromQuery] string? level,
        [FromQuery] string? status,
        [FromQuery] ListQueryRequest listQuery)
    {
        var rows = await _repo.ListAmenitiesAsync(new AmenityMasterAmenityListQuery(
            categoryId,
            string.IsNullOrWhiteSpace(level) ? null : NormalizeAmenityLevel(level),
            string.IsNullOrWhiteSpace(status) ? null : NormalizeStatus(status),
            listQuery.Search,
            listQuery.Sort),
            CurrentLanguageCode());
        return Ok(ToListOrPaged(rows.Select(ToDto).ToList(), listQuery));
    }

    [HttpPost("amenities")]
    public async Task<IActionResult> CreateAmenity([FromBody] CreateAmenityRequest request)
    {
        var validation = await ValidateAmenityRequestAsync(request);
        if (validation is not null) return BadRequest(validation);

        var amenityCode = NormalizeCode(request.AmenityCode);
        var exists = await _repo.AmenityCodeExistsAsync(amenityCode);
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

        amenity.AmenityId = await _repo.CreateAmenityAsync(amenity);
        var created = await _repo.GetAmenityAsync(amenity.AmenityId, CurrentLanguageCode());
        return CreatedAtAction(nameof(GetAmenities), new { id = amenity.AmenityId }, ToDto(created ?? ToRow(amenity)));
    }

    [HttpPut("amenities/{id:int}")]
    public async Task<IActionResult> UpdateAmenity(int id, [FromBody] UpdateAmenityRequest request)
    {
        var languageCode = CurrentLanguageCode();
        var existing = await _repo.GetAmenityAsync(id, languageCode);
        if (existing is null) return NotFound();
        var amenity = ToEntity(existing);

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

        await _repo.UpdateAmenityAsync(amenity, languageCode);
        return NoContent();
    }

    [HttpDelete("amenities/{id:int}")]
    public async Task<IActionResult> DeleteAmenity(int id)
    {
        var amenity = await _repo.GetAmenityAsync(id, LocalizationService.DefaultLanguageCode);
        if (amenity is null) return NotFound();

        await _repo.SoftDeleteAmenityAndAssignmentsAsync(id, DateTime.UtcNow, CurrentUserId);
        return NoContent();
    }

    [HttpGet("amenities/{id:int}/translations")]
    [ProducesResponseType(typeof(AmenityTranslationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAmenityTranslation(int id, [FromQuery] string languageCode = "en-IN", CancellationToken cancellationToken = default)
    {
        var result = await _localizationService.GetAmenityTranslationAsync(id, languageCode, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("amenities/{id:int}/translations")]
    [ProducesResponseType(typeof(AmenityTranslationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveAmenityTranslation(int id, [FromBody] AmenityTranslationUpsertRequest request, CancellationToken cancellationToken)
    {
        var result = await _localizationService.SaveAmenityTranslationAsync(id, request, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("hotels/{hotelId:guid}/amenities")]
    public async Task<IActionResult> GetHotelAmenities(Guid hotelId, [FromQuery] ListQueryRequest query)
    {
        var hotelExists = await _repo.HotelExistsAsync(hotelId, AccessScope());
        if (!hotelExists) return NotFound();

        var rows = await _repo.ListHotelAmenitiesAsync(hotelId, query.Search, query.Sort, CurrentLanguageCode());
        return Ok(ToListOrPaged(rows.Select(ToDto).ToList(), query));
    }

    [HttpPut("hotels/{hotelId:guid}/amenities")]
    public async Task<IActionResult> UpdateHotelAmenities(Guid hotelId, [FromBody] UpdateAmenityAssignmentsRequest request)
    {
        var hotelExists = await _repo.HotelExistsAsync(hotelId, AccessScope());
        if (!hotelExists) return NotFound();

        var validation = await ValidateAssignmentsAsync(request, HotelAmenityLevels);
        if (validation is not null) return BadRequest(validation);

        var assignments = await BuildAssignmentRowsAsync(request);
        var now = DateTime.UtcNow;
        await _repo.ReplaceHotelAmenitiesAsync(hotelId, assignments, now, CurrentUserId);
        return NoContent();
    }

    [HttpGet("room-types/{roomTypeId:guid}/amenities")]
    public async Task<IActionResult> GetRoomTypeAmenities(Guid roomTypeId, [FromQuery] ListQueryRequest query)
    {
        var roomTypeExists = await _repo.RoomTypeExistsAsync(roomTypeId, AccessScope());
        if (!roomTypeExists) return NotFound();

        var rows = await _repo.ListRoomTypeAmenitiesAsync(roomTypeId, query.Search, query.Sort, CurrentLanguageCode());
        return Ok(ToListOrPaged(rows.Select(ToDto).ToList(), query));
    }

    [HttpPut("room-types/{roomTypeId:guid}/amenities")]
    public async Task<IActionResult> UpdateRoomTypeAmenities(Guid roomTypeId, [FromBody] UpdateAmenityAssignmentsRequest request)
    {
        var roomTypeExists = await _repo.RoomTypeExistsAsync(roomTypeId, AccessScope());
        if (!roomTypeExists) return NotFound();

        var validation = await ValidateAssignmentsAsync(request, RoomTypeAmenityLevels);
        if (validation is not null) return BadRequest(validation);

        var assignments = await BuildAssignmentRowsAsync(request);
        var now = DateTime.UtcNow;
        await _repo.ReplaceRoomTypeAmenitiesAsync(roomTypeId, assignments, now, CurrentUserId);
        return NoContent();
    }

    [HttpGet("amenity-targets/hotels")]
    public async Task<IActionResult> GetHotelTargets([FromQuery] string? search)
    {
        var targets = await _repo.ListHotelTargetsAsync(search, AccessScope());
        return Ok(targets.Select(ToDto).ToList());
    }

    [HttpGet("amenity-targets/room-types")]
    public async Task<IActionResult> GetRoomTypeTargets([FromQuery] Guid? hotelId, [FromQuery] string? search)
    {
        var targets = await _repo.ListRoomTypeTargetsAsync(hotelId, search, AccessScope());
        return Ok(targets.Select(ToDto).ToList());
    }

    [HttpGet("amenity-targets/rooms")]
    public async Task<IActionResult> GetRoomTargets([FromQuery] Guid? hotelId, [FromQuery] Guid? roomTypeId, [FromQuery] string? search)
    {
        var targets = await _repo.ListRoomTargetsAsync(hotelId, roomTypeId, search, AccessScope());
        return Ok(targets.Select(ToDto).ToList());
    }

    private AmenityMasterAccessScope AccessScope() =>
        new(CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds());

    private static string CurrentLanguageCode() =>
        string.Equals(CultureInfo.CurrentUICulture.Name, LocalizationService.MarathiLanguageCode, StringComparison.OrdinalIgnoreCase)
            ? LocalizationService.MarathiLanguageCode
            : LocalizationService.DefaultLanguageCode;

    private Guid[] CurrentHotelAccessClaimIds() =>
        User.Claims
            .Where(claim => claim.Type is "hotel_id" or "hotel_access" or "hotel")
            .SelectMany(claim => claim.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Select(value => Guid.TryParse(value, out var hotelId) ? hotelId : Guid.Empty)
            .Where(hotelId => hotelId != Guid.Empty)
            .Distinct()
            .ToArray();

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
            var categoryExists = await _repo.ActiveCategoryExistsAsync(request.AmenityCategoryId.Value);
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
            var duplicate = await _repo.AmenityCodeExistsAsync(code, amenityId);
            if (duplicate) return new { message = $"Amenity code '{code}' already exists." };
        }

        if (request.AmenityCategoryId.HasValue)
        {
            var categoryExists = await _repo.ActiveCategoryExistsAsync(request.AmenityCategoryId.Value);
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
        var amenities = await _repo.ListActiveAmenitiesForAssignmentAsync(requestedIds);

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

    private object ToListOrPaged<T>(IReadOnlyList<T> items, ListQueryRequest request)
    {
        if (!UsesListQueryParams())
        {
            return items;
        }

        var page = request.Page < 1 ? 1 : request.Page;
        var requestedSize = request.PageSize ?? request.Size;
        var size = requestedSize < 1 ? 20 : Math.Min(requestedSize, 100);
        var pagedItems = items
            .Skip((page - 1) * size)
            .Take(size)
            .ToList();

        return new PagedResultDto<T>
        {
            Items = pagedItems,
            TotalCount = items.Count,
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

    private async Task<IReadOnlyList<AmenityMasterAssignmentWriteRow>> BuildAssignmentRowsAsync(UpdateAmenityAssignmentsRequest request)
    {
        var assignments = NormalizeAssignments(request);
        var amenities = await _repo.ListActiveAmenitiesForAssignmentAsync(assignments.Select(x => x.AmenityId).ToArray());
        var amenityMap = amenities.ToDictionary(x => x.AmenityId);

        return assignments.Select((item, index) => new AmenityMasterAssignmentWriteRow
        {
            AmenityId = item.AmenityId,
            IsAvailable = item.IsAvailable,
            IsFree = item.IsFree,
            ChargeAmount = item.IsFree ? null : item.ChargeAmount ?? amenityMap[item.AmenityId].DefaultChargeAmount,
            Description = TrimToNull(item.Description),
            DisplayOrder = item.DisplayOrder > 0 ? item.DisplayOrder : index + 1,
            Status = NormalizeStatus(item.Status)
        }).ToList();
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

    private static AmenityDto ToDto(AmenityMasterAmenityRow amenity) => new()
    {
        AmenityId = amenity.AmenityId,
        AmenityCode = amenity.AmenityCode,
        Name = amenity.Name,
        AmenityCategoryId = amenity.AmenityCategoryId,
        AmenityCategoryName = amenity.AmenityCategoryName,
        AmenityLevel = amenity.AmenityLevel,
        Icon = amenity.Icon,
        Description = amenity.Description,
        IsChargeable = amenity.IsChargeable,
        DefaultChargeAmount = amenity.DefaultChargeAmount,
        DisplayOrder = amenity.DisplayOrder,
        Status = amenity.Status
    };

    private static AssignedAmenityDto ToDto(AmenityMasterAssignedAmenityRow amenity) => new()
    {
        Id = amenity.Id,
        AmenityId = amenity.AmenityId,
        AmenityCode = amenity.AmenityCode,
        Name = amenity.Name,
        AmenityCategoryId = amenity.AmenityCategoryId,
        AmenityCategoryName = amenity.AmenityCategoryName,
        AmenityLevel = amenity.AmenityLevel,
        Icon = amenity.Icon,
        IsAvailable = amenity.IsAvailable,
        IsFree = amenity.IsFree,
        ChargeAmount = amenity.ChargeAmount,
        Description = amenity.Description,
        DisplayOrder = amenity.DisplayOrder,
        Status = amenity.Status
    };

    private static TargetSelectorDto ToDto(AmenityMasterTargetRow target) => new()
    {
        Id = target.Id,
        Label = target.Label,
        Status = target.Status,
        ParentLabel = target.ParentLabel
    };

    private static Amenity ToEntity(AmenityMasterAmenityRow row) => new()
    {
        AmenityId = row.AmenityId,
        AmenityCode = row.AmenityCode,
        Name = row.Name,
        AmenityCategoryId = row.AmenityCategoryId,
        AmenityLevel = row.AmenityLevel,
        Icon = row.Icon,
        Description = row.Description,
        IsChargeable = row.IsChargeable,
        DefaultChargeAmount = row.DefaultChargeAmount,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status,
        CreatedBy = row.CreatedBy,
        CreatedOnUtc = row.CreatedOnUtc,
        ModifiedBy = row.ModifiedBy,
        ModifiedOnUtc = row.ModifiedOnUtc,
        IsDeleted = row.IsDeleted
    };

    private static AmenityMasterAmenityRow ToRow(Amenity row) => new()
    {
        AmenityId = row.AmenityId,
        AmenityCode = row.AmenityCode,
        Name = row.Name,
        AmenityCategoryId = row.AmenityCategoryId,
        AmenityLevel = row.AmenityLevel,
        Icon = row.Icon,
        Description = row.Description,
        IsChargeable = row.IsChargeable,
        DefaultChargeAmount = row.DefaultChargeAmount,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status,
        CreatedBy = row.CreatedBy,
        CreatedOnUtc = row.CreatedOnUtc,
        ModifiedBy = row.ModifiedBy,
        ModifiedOnUtc = row.ModifiedOnUtc,
        IsDeleted = row.IsDeleted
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
