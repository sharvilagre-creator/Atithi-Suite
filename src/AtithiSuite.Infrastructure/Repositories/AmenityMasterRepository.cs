using System.Data;
using System.Text.Json;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class AmenityMasterRepository : IAmenityMasterRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IDbConnectionFactory _db;

    public AmenityMasterRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IReadOnlyList<AmenityCategory>> ListCategoriesAsync(
        string? search,
        string? sort,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AmenityCategory>(new CommandDefinition(
            "dbo.sp_Amenities_AmenityCategories_List",
            new { Search = search, Sort = sort },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<AmenityCategory?> GetCategoryAsync(int id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<AmenityCategory>(new CommandDefinition(
            "dbo.sp_Amenities_AmenityCategories_Get",
            new { Id = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> CategoryCodeExistsAsync(string categoryCode, int? excludeId = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_Amenities_AmenityCategories_CodeExists",
            new { CategoryCode = categoryCode, ExcludeId = excludeId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<int> CreateCategoryAsync(AmenityCategory category, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_Amenities_AmenityCategories_Create",
            ToCategoryParameters(category),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateCategoryAsync(AmenityCategory category, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_Amenities_AmenityCategories_Update",
            ToCategoryParameters(category),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<IReadOnlyList<AmenityMasterAmenityRow>> ListAmenitiesAsync(
        AmenityMasterAmenityListQuery query,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AmenityMasterAmenityRow>(new CommandDefinition(
            "dbo.sp_Amenities_Amenities_List",
            query,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<AmenityMasterAmenityRow?> GetAmenityAsync(int id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<AmenityMasterAmenityRow>(new CommandDefinition(
            "dbo.sp_Amenities_Amenities_Get",
            new { AmenityId = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> AmenityCodeExistsAsync(string amenityCode, int? excludeId = null, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_Amenities_Amenities_CodeExists",
            new { AmenityCode = amenityCode, ExcludeId = excludeId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> ActiveCategoryExistsAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_Amenities_AmenityCategories_ActiveExists",
            new { Id = categoryId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<int> CreateAmenityAsync(Amenity amenity, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_Amenities_Amenities_Create",
            ToAmenityParameters(amenity),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateAmenityAsync(Amenity amenity, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_Amenities_Amenities_Update",
            ToAmenityParameters(amenity),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<bool> SoftDeleteAmenityAndAssignmentsAsync(
        int amenityId,
        DateTime modifiedOnUtc,
        Guid? modifiedBy,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_Amenities_Amenities_DeleteWithAssignments",
            new { AmenityId = amenityId, ModifiedOnUtc = modifiedOnUtc, ModifiedBy = modifiedBy },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<bool> HotelExistsAsync(Guid hotelId, AmenityMasterAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_Amenities_Hotels_Exists",
            AccessParameters(accessScope, new { HotelId = hotelId }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> RoomTypeExistsAsync(Guid roomTypeId, AmenityMasterAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_Amenities_RoomTypes_Exists",
            AccessParameters(accessScope, new { RoomTypeId = roomTypeId }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<AmenityMasterAssignedAmenityRow>> ListHotelAmenitiesAsync(
        Guid hotelId,
        string? search,
        string? sort,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AmenityMasterAssignedAmenityRow>(new CommandDefinition(
            "dbo.sp_Amenities_HotelAssignments_List",
            new { HotelId = hotelId, Search = search, Sort = sort },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task ReplaceHotelAmenitiesAsync(
        Guid hotelId,
        IReadOnlyList<AmenityMasterAssignmentWriteRow> assignments,
        DateTime modifiedOnUtc,
        Guid? actorUserId,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_Amenities_HotelAssignments_Replace",
            new
            {
                HotelId = hotelId,
                AssignmentsJson = JsonSerializer.Serialize(assignments, JsonOptions),
                ModifiedOnUtc = modifiedOnUtc,
                ActorUserId = actorUserId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<AmenityMasterAssignedAmenityRow>> ListRoomTypeAmenitiesAsync(
        Guid roomTypeId,
        string? search,
        string? sort,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AmenityMasterAssignedAmenityRow>(new CommandDefinition(
            "dbo.sp_Amenities_RoomTypeAssignments_List",
            new { RoomTypeId = roomTypeId, Search = search, Sort = sort },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task ReplaceRoomTypeAmenitiesAsync(
        Guid roomTypeId,
        IReadOnlyList<AmenityMasterAssignmentWriteRow> assignments,
        DateTime modifiedOnUtc,
        Guid? actorUserId,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_Amenities_RoomTypeAssignments_Replace",
            new
            {
                RoomTypeId = roomTypeId,
                AssignmentsJson = JsonSerializer.Serialize(assignments, JsonOptions),
                ModifiedOnUtc = modifiedOnUtc,
                ActorUserId = actorUserId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<AmenityMasterAmenityValidationRow>> ListActiveAmenitiesForAssignmentAsync(
        IReadOnlyCollection<int> amenityIds,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AmenityMasterAmenityValidationRow>(new CommandDefinition(
            "dbo.sp_Amenities_Assignments_ActiveAmenities_List",
            new { AmenityIdsCsv = ToCsv(amenityIds) },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<IReadOnlyList<AmenityMasterTargetRow>> ListHotelTargetsAsync(
        string? search,
        AmenityMasterAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AmenityMasterTargetRow>(new CommandDefinition(
            "dbo.sp_Amenities_HotelTargets_List",
            AccessParameters(accessScope, new { Search = search }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<IReadOnlyList<AmenityMasterTargetRow>> ListRoomTypeTargetsAsync(
        Guid? hotelId,
        string? search,
        AmenityMasterAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AmenityMasterTargetRow>(new CommandDefinition(
            "dbo.sp_Amenities_RoomTypeTargets_List",
            AccessParameters(accessScope, new { HotelId = hotelId, Search = search }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<IReadOnlyList<AmenityMasterTargetRow>> ListRoomTargetsAsync(
        Guid? hotelId,
        Guid? roomTypeId,
        string? search,
        AmenityMasterAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AmenityMasterTargetRow>(new CommandDefinition(
            "dbo.sp_Amenities_RoomTargets_List",
            AccessParameters(accessScope, new { HotelId = hotelId, RoomTypeId = roomTypeId, Search = search }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    private static object ToCategoryParameters(AmenityCategory category) => new
    {
        category.Id,
        category.CategoryCode,
        category.CategoryName,
        category.Description,
        category.DisplayOrder,
        category.Status,
        category.CreatedBy,
        category.CreatedOnUtc,
        category.ModifiedBy,
        category.ModifiedOnUtc,
        category.IsDeleted
    };

    private static object ToAmenityParameters(Amenity amenity) => new
    {
        amenity.AmenityId,
        amenity.AmenityCode,
        amenity.Name,
        amenity.AmenityCategoryId,
        amenity.AmenityLevel,
        amenity.Icon,
        amenity.Description,
        amenity.IsChargeable,
        amenity.DefaultChargeAmount,
        amenity.DisplayOrder,
        amenity.Status,
        amenity.CreatedBy,
        amenity.CreatedOnUtc,
        amenity.ModifiedBy,
        amenity.ModifiedOnUtc,
        amenity.IsDeleted
    };

    private static DynamicParameters AccessParameters(AmenityMasterAccessScope accessScope, object? values = null)
    {
        var parameters = new DynamicParameters(values);
        parameters.Add("CurrentUserId", accessScope.CurrentUserId);
        parameters.Add("CanManageAll", accessScope.CanManageAll);
        parameters.Add("HotelAccessIdsCsv", ToCsv(accessScope.HotelAccessIds));
        return parameters;
    }

    private static string? ToCsv(IEnumerable<Guid>? values)
    {
        var ids = values?
            .Where(value => value != Guid.Empty)
            .Distinct()
            .Select(value => value.ToString("D"))
            .ToArray();

        return ids is { Length: > 0 } ? string.Join(",", ids) : null;
    }

    private static string? ToCsv(IEnumerable<int>? values)
    {
        var ids = values?
            .Where(value => value > 0)
            .Distinct()
            .Select(value => value.ToString())
            .ToArray();

        return ids is { Length: > 0 } ? string.Join(",", ids) : null;
    }
}
