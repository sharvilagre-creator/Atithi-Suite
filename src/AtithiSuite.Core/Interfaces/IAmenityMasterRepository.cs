using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IAmenityMasterRepository
{
    Task<IReadOnlyList<AmenityCategory>> ListCategoriesAsync(string? search, string? sort, string languageCode, CancellationToken cancellationToken = default);
    Task<AmenityCategory?> GetCategoryAsync(int id, string languageCode, CancellationToken cancellationToken = default);
    Task<bool> CategoryCodeExistsAsync(string categoryCode, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<int> CreateCategoryAsync(AmenityCategory category, CancellationToken cancellationToken = default);
    Task<bool> UpdateCategoryAsync(AmenityCategory category, string languageCode, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AmenityMasterAmenityRow>> ListAmenitiesAsync(AmenityMasterAmenityListQuery query, string languageCode, CancellationToken cancellationToken = default);
    Task<AmenityMasterAmenityRow?> GetAmenityAsync(int id, string languageCode, CancellationToken cancellationToken = default);
    Task<bool> AmenityCodeExistsAsync(string amenityCode, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> ActiveCategoryExistsAsync(int categoryId, CancellationToken cancellationToken = default);
    Task<int> CreateAmenityAsync(Amenity amenity, CancellationToken cancellationToken = default);
    Task<bool> UpdateAmenityAsync(Amenity amenity, string languageCode, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteAmenityAndAssignmentsAsync(int amenityId, DateTime modifiedOnUtc, Guid? modifiedBy, CancellationToken cancellationToken = default);

    Task<bool> HotelExistsAsync(Guid hotelId, AmenityMasterAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> RoomTypeExistsAsync(Guid roomTypeId, AmenityMasterAccessScope accessScope, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AmenityMasterAssignedAmenityRow>> ListHotelAmenitiesAsync(Guid hotelId, string? search, string? sort, string languageCode, CancellationToken cancellationToken = default);
    Task ReplaceHotelAmenitiesAsync(Guid hotelId, IReadOnlyList<AmenityMasterAssignmentWriteRow> assignments, DateTime modifiedOnUtc, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AmenityMasterAssignedAmenityRow>> ListRoomTypeAmenitiesAsync(Guid roomTypeId, string? search, string? sort, string languageCode, CancellationToken cancellationToken = default);
    Task ReplaceRoomTypeAmenitiesAsync(Guid roomTypeId, IReadOnlyList<AmenityMasterAssignmentWriteRow> assignments, DateTime modifiedOnUtc, Guid? actorUserId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AmenityMasterAmenityValidationRow>> ListActiveAmenitiesForAssignmentAsync(IReadOnlyCollection<int> amenityIds, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AmenityMasterTargetRow>> ListHotelTargetsAsync(string? search, AmenityMasterAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AmenityMasterTargetRow>> ListRoomTypeTargetsAsync(Guid? hotelId, string? search, AmenityMasterAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AmenityMasterTargetRow>> ListRoomTargetsAsync(Guid? hotelId, Guid? roomTypeId, string? search, AmenityMasterAccessScope accessScope, CancellationToken cancellationToken = default);
}

public sealed record AmenityMasterAccessScope(
    Guid? CurrentUserId,
    bool CanManageAll,
    IReadOnlyCollection<Guid>? HotelAccessIds);

public sealed record AmenityMasterAmenityListQuery(
    int? CategoryId,
    string? Level,
    string? Status,
    string? Search,
    string? Sort);

public sealed class AmenityMasterAmenityRow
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
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
}

public sealed class AmenityMasterAssignedAmenityRow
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

public sealed class AmenityMasterAssignmentWriteRow
{
    public int AmenityId { get; set; }
    public bool IsAvailable { get; set; } = true;
    public bool IsFree { get; set; } = true;
    public decimal? ChargeAmount { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class AmenityMasterAmenityValidationRow
{
    public int AmenityId { get; set; }
    public string AmenityLevel { get; set; } = "Both";
    public decimal? DefaultChargeAmount { get; set; }
}

public sealed class AmenityMasterTargetRow
{
    public Guid Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public string? ParentLabel { get; set; }
}
