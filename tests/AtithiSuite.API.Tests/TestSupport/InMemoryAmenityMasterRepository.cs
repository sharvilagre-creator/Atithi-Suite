using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemoryAmenityMasterRepository : IAmenityMasterRepository
{
    private readonly TestDataStore _store;

    public InMemoryAmenityMasterRepository(TestDataStore store) => _store = store;

    public Task<IReadOnlyList<AmenityCategory>> ListCategoriesAsync(string? search, string? sort, string languageCode, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AmenityCategory> rows = _store.AmenityCategories
            .Where(row => !row.IsDeleted)
            .Where(row => MatchesSearch(search, row.CategoryCode, row.CategoryName, row.Description))
            .OrderBy(row => row.DisplayOrder)
            .ThenBy(row => row.CategoryName)
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<AmenityCategory?> GetCategoryAsync(int id, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.AmenityCategories.FirstOrDefault(row => row.Id == id && !row.IsDeleted));

    public Task<bool> CategoryCodeExistsAsync(string categoryCode, int? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.AmenityCategories.Any(row => !row.IsDeleted && Same(row.CategoryCode, categoryCode) && row.Id != excludeId));

    public Task<int> CreateCategoryAsync(AmenityCategory category, CancellationToken cancellationToken = default)
    {
        category.Id = NextInt(_store.AmenityCategories.Select(row => row.Id));
        category.CreatedOnUtc = category.CreatedOnUtc == default ? DateTime.UtcNow : category.CreatedOnUtc;
        _store.AmenityCategories.Add(category);
        return Task.FromResult(category.Id);
    }

    public Task<bool> UpdateCategoryAsync(AmenityCategory category, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.AmenityCategories.Any(row => row.Id == category.Id && !row.IsDeleted));

    public Task<IReadOnlyList<AmenityMasterAmenityRow>> ListAmenitiesAsync(AmenityMasterAmenityListQuery query, string languageCode, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AmenityMasterAmenityRow> rows = _store.Amenities
            .Where(row => !row.IsDeleted)
            .Where(row => !query.CategoryId.HasValue || row.AmenityCategoryId == query.CategoryId.Value)
            .Where(row => string.IsNullOrWhiteSpace(query.Level) || Same(row.AmenityLevel, query.Level))
            .Where(row => string.IsNullOrWhiteSpace(query.Status) || Same(row.Status, query.Status))
            .Where(row => MatchesSearch(query.Search, row.AmenityCode, row.Name, row.Description))
            .OrderBy(row => row.DisplayOrder)
            .ThenBy(row => row.Name)
            .Select(ToAmenityRow)
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<AmenityMasterAmenityRow?> GetAmenityAsync(int id, string languageCode, CancellationToken cancellationToken = default)
    {
        var amenity = _store.Amenities.FirstOrDefault(row => row.AmenityId == id && !row.IsDeleted);
        return Task.FromResult(amenity is null ? null : ToAmenityRow(amenity));
    }

    public Task<bool> AmenityCodeExistsAsync(string amenityCode, int? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Amenities.Any(row => !row.IsDeleted && Same(row.AmenityCode, amenityCode) && row.AmenityId != excludeId));

    public Task<bool> ActiveCategoryExistsAsync(int categoryId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.AmenityCategories.Any(row => row.Id == categoryId && !row.IsDeleted && Same(row.Status, "Active")));

    public Task<int> CreateAmenityAsync(Amenity amenity, CancellationToken cancellationToken = default)
    {
        amenity.AmenityId = NextInt(_store.Amenities.Select(row => row.AmenityId));
        amenity.CreatedOnUtc = amenity.CreatedOnUtc == default ? DateTime.UtcNow : amenity.CreatedOnUtc;
        _store.Amenities.Add(amenity);
        return Task.FromResult(amenity.AmenityId);
    }

    public Task<bool> UpdateAmenityAsync(Amenity amenity, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Amenities.Any(row => row.AmenityId == amenity.AmenityId && !row.IsDeleted));

    public Task<bool> SoftDeleteAmenityAndAssignmentsAsync(int amenityId, DateTime modifiedOnUtc, Guid? modifiedBy, CancellationToken cancellationToken = default)
    {
        var amenity = _store.Amenities.FirstOrDefault(row => row.AmenityId == amenityId && !row.IsDeleted);
        if (amenity is null) return Task.FromResult(false);
        amenity.IsDeleted = true;
        amenity.Status = "Inactive";
        amenity.ModifiedBy = modifiedBy;
        amenity.ModifiedOnUtc = modifiedOnUtc;
        foreach (var row in _store.HotelAmenities.Where(row => row.AmenityId == amenityId && !row.IsDeleted))
        {
            row.IsDeleted = true;
            row.ModifiedBy = modifiedBy;
            row.ModifiedOnUtc = modifiedOnUtc;
        }

        foreach (var row in _store.RoomTypeAmenities.Where(row => row.AmenityId == amenityId && !row.IsDeleted))
        {
            row.IsDeleted = true;
            row.ModifiedBy = modifiedBy;
            row.ModifiedOnUtc = modifiedOnUtc;
        }

        foreach (var row in _store.RoomAmenities.Where(row => row.AmenityId == amenityId && !row.IsDeleted))
        {
            row.IsDeleted = true;
            row.ModifiedBy = modifiedBy;
            row.ModifiedOnUtc = modifiedOnUtc;
        }

        return Task.FromResult(true);
    }

    public Task<bool> HotelExistsAsync(Guid hotelId, AmenityMasterAccessScope accessScope, CancellationToken cancellationToken = default) =>
        Task.FromResult(AccessibleHotels(accessScope).Any(row => row.HotelId == hotelId));

    public Task<bool> RoomTypeExistsAsync(Guid roomTypeId, AmenityMasterAccessScope accessScope, CancellationToken cancellationToken = default) =>
        Task.FromResult(AccessibleRoomTypes(accessScope).Any(row => row.RoomTypeId == roomTypeId));

    public Task<IReadOnlyList<AmenityMasterAssignedAmenityRow>> ListHotelAmenitiesAsync(Guid hotelId, string? search, string? sort, string languageCode, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AmenityMasterAssignedAmenityRow> rows = _store.HotelAmenities
            .Where(row => row.HotelId == hotelId && !row.IsDeleted)
            .Select(row => ToAssignedAmenityRow(row.Id, row.AmenityId, row.IsAvailable, row.IsFree, row.ChargeAmount, row.Description, row.DisplayOrder, row.Status))
            .Where(row => MatchesSearch(search, row.AmenityCode, row.Name, row.Description))
            .OrderBy(row => row.DisplayOrder)
            .ThenBy(row => row.Name)
            .ToList();
        return Task.FromResult(rows);
    }

    public Task ReplaceHotelAmenitiesAsync(Guid hotelId, IReadOnlyList<AmenityMasterAssignmentWriteRow> assignments, DateTime modifiedOnUtc, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        foreach (var row in _store.HotelAmenities.Where(row => row.HotelId == hotelId && !row.IsDeleted))
        {
            row.IsDeleted = true;
            row.ModifiedBy = actorUserId;
            row.ModifiedOnUtc = modifiedOnUtc;
        }

        foreach (var assignment in assignments)
        {
            _store.HotelAmenities.Add(new HotelAmenity
            {
                Id = Guid.NewGuid(),
                HotelId = hotelId,
                AmenityId = assignment.AmenityId,
                IsAvailable = assignment.IsAvailable,
                IsFree = assignment.IsFree,
                ChargeAmount = assignment.ChargeAmount,
                Description = assignment.Description,
                DisplayOrder = assignment.DisplayOrder,
                Status = assignment.Status,
                CreatedBy = actorUserId,
                CreatedOnUtc = modifiedOnUtc
            });
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<AmenityMasterAssignedAmenityRow>> ListRoomTypeAmenitiesAsync(Guid roomTypeId, string? search, string? sort, string languageCode, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AmenityMasterAssignedAmenityRow> rows = _store.RoomTypeAmenities
            .Where(row => row.RoomTypeId == roomTypeId && !row.IsDeleted)
            .Select(row => ToAssignedAmenityRow(row.Id, row.AmenityId, row.IsAvailable, row.IsFree, row.ChargeAmount, row.Description, row.DisplayOrder, row.Status))
            .Where(row => MatchesSearch(search, row.AmenityCode, row.Name, row.Description))
            .OrderBy(row => row.DisplayOrder)
            .ThenBy(row => row.Name)
            .ToList();
        return Task.FromResult(rows);
    }

    public Task ReplaceRoomTypeAmenitiesAsync(Guid roomTypeId, IReadOnlyList<AmenityMasterAssignmentWriteRow> assignments, DateTime modifiedOnUtc, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        foreach (var row in _store.RoomTypeAmenities.Where(row => row.RoomTypeId == roomTypeId && !row.IsDeleted))
        {
            row.IsDeleted = true;
            row.ModifiedBy = actorUserId;
            row.ModifiedOnUtc = modifiedOnUtc;
        }

        foreach (var assignment in assignments)
        {
            _store.RoomTypeAmenities.Add(new RoomTypeAmenity
            {
                Id = Guid.NewGuid(),
                RoomTypeId = roomTypeId,
                AmenityId = assignment.AmenityId,
                IsAvailable = assignment.IsAvailable,
                IsFree = assignment.IsFree,
                ChargeAmount = assignment.ChargeAmount,
                Description = assignment.Description,
                DisplayOrder = assignment.DisplayOrder,
                Status = assignment.Status,
                CreatedBy = actorUserId,
                CreatedOnUtc = modifiedOnUtc
            });
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<AmenityMasterAmenityValidationRow>> ListActiveAmenitiesForAssignmentAsync(IReadOnlyCollection<int> amenityIds, CancellationToken cancellationToken = default)
    {
        var ids = amenityIds.ToHashSet();
        IReadOnlyList<AmenityMasterAmenityValidationRow> rows = _store.Amenities
            .Where(row => ids.Contains(row.AmenityId) && !row.IsDeleted && Same(row.Status, "Active"))
            .Select(row => new AmenityMasterAmenityValidationRow
            {
                AmenityId = row.AmenityId,
                AmenityLevel = row.AmenityLevel,
                DefaultChargeAmount = row.DefaultChargeAmount
            })
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<IReadOnlyList<AmenityMasterTargetRow>> ListHotelTargetsAsync(string? search, AmenityMasterAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AmenityMasterTargetRow> rows = AccessibleHotels(accessScope)
            .Where(row => MatchesSearch(search, row.HotelCode, row.Name))
            .OrderBy(row => row.Name)
            .Select(row => new AmenityMasterTargetRow { Id = row.HotelId, Label = row.Name, Status = row.Status })
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<IReadOnlyList<AmenityMasterTargetRow>> ListRoomTypeTargetsAsync(Guid? hotelId, string? search, AmenityMasterAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AmenityMasterTargetRow> rows = AccessibleRoomTypes(accessScope)
            .Where(row => !hotelId.HasValue || row.HotelId == hotelId.Value)
            .Where(row => MatchesSearch(search, row.RoomTypeCode, row.RoomTypeName, row.Name))
            .OrderBy(row => row.RoomTypeName)
            .Select(row => new AmenityMasterTargetRow
            {
                Id = row.RoomTypeId,
                Label = string.IsNullOrWhiteSpace(row.RoomTypeName) ? row.Name : row.RoomTypeName,
                Status = row.Status,
                ParentLabel = _store.Hotels.FirstOrDefault(hotel => hotel.HotelId == row.HotelId)?.Name
            })
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<IReadOnlyList<AmenityMasterTargetRow>> ListRoomTargetsAsync(Guid? hotelId, Guid? roomTypeId, string? search, AmenityMasterAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        IReadOnlyList<AmenityMasterTargetRow> rows = _store.Rooms
            .Where(row => !row.IsDeleted && RoomHotelId(row) is { } scopedHotelId && hotelIds.Contains(scopedHotelId))
            .Where(row => !hotelId.HasValue || RoomHotelId(row) == hotelId.Value)
            .Where(row => !roomTypeId.HasValue || row.RoomTypeId == roomTypeId.Value)
            .Where(row => MatchesSearch(search, row.RoomNumber, row.RoomName, row.RoomDisplayName))
            .OrderBy(row => row.RoomNumber)
            .Select(row => new AmenityMasterTargetRow
            {
                Id = row.RoomId,
                Label = string.IsNullOrWhiteSpace(row.RoomDisplayName) ? row.RoomNumber : row.RoomDisplayName,
                Status = row.OperationalStatus,
                ParentLabel = _store.RoomTypes.FirstOrDefault(type => type.RoomTypeId == row.RoomTypeId)?.RoomTypeName
            })
            .ToList();
        return Task.FromResult(rows);
    }

    private IEnumerable<Hotel> AccessibleHotels(AmenityMasterAccessScope accessScope)
    {
        var hotels = _store.Hotels.Where(row => !row.IsDeleted);
        if (accessScope.CanManageAll)
        {
            return hotels;
        }

        var accessIds = accessScope.HotelAccessIds?.ToHashSet() ?? [];
        return hotels.Where(row =>
            accessIds.Contains(row.HotelId) ||
            (accessScope.CurrentUserId.HasValue && row.OwnerId == accessScope.CurrentUserId.Value) ||
            _store.HotelStaffAssignments.Any(assignment =>
                accessScope.CurrentUserId.HasValue &&
                assignment.UserId == accessScope.CurrentUserId.Value &&
                assignment.HotelId == row.HotelId &&
                assignment.CanAccessHotel &&
                Same(assignment.Status, "Active")));
    }

    private IEnumerable<RoomType> AccessibleRoomTypes(AmenityMasterAccessScope accessScope)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        return _store.RoomTypes.Where(row => !row.IsDeleted && hotelIds.Contains(row.HotelId));
    }

    private Guid? RoomHotelId(Room room) =>
        room.HotelId ?? _store.RoomTypes.FirstOrDefault(row => row.RoomTypeId == room.RoomTypeId)?.HotelId;

    private AmenityMasterAmenityRow ToAmenityRow(Amenity row)
    {
        var category = row.AmenityCategoryId.HasValue
            ? _store.AmenityCategories.FirstOrDefault(item => item.Id == row.AmenityCategoryId.Value)
            : null;

        return new AmenityMasterAmenityRow
        {
            AmenityId = row.AmenityId,
            AmenityCode = row.AmenityCode,
            Name = row.Name,
            AmenityCategoryId = row.AmenityCategoryId,
            AmenityCategoryName = category?.CategoryName,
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
    }

    private AmenityMasterAssignedAmenityRow ToAssignedAmenityRow(
        Guid id,
        int amenityId,
        bool isAvailable,
        bool isFree,
        decimal? chargeAmount,
        string? description,
        int displayOrder,
        string status)
    {
        var amenity = _store.Amenities.First(row => row.AmenityId == amenityId);
        var category = amenity.AmenityCategoryId.HasValue
            ? _store.AmenityCategories.FirstOrDefault(item => item.Id == amenity.AmenityCategoryId.Value)
            : null;

        return new AmenityMasterAssignedAmenityRow
        {
            Id = id,
            AmenityId = amenity.AmenityId,
            AmenityCode = amenity.AmenityCode,
            Name = amenity.Name,
            AmenityCategoryId = amenity.AmenityCategoryId,
            AmenityCategoryName = category?.CategoryName,
            AmenityLevel = amenity.AmenityLevel,
            Icon = amenity.Icon,
            IsAvailable = isAvailable,
            IsFree = isFree,
            ChargeAmount = chargeAmount,
            Description = description,
            DisplayOrder = displayOrder,
            Status = status
        };
    }

    private static int NextInt(IEnumerable<int> values) =>
        values.DefaultIfEmpty(0).Max() + 1;

    private static bool MatchesSearch(string? search, params string?[] values)
    {
        if (string.IsNullOrWhiteSpace(search)) return true;
        var term = search.Trim();
        return values.Any(value => value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true);
    }

    private static bool Same(string? left, string? right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
