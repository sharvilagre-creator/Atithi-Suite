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
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AmenityCategory>(new CommandDefinition(
            "dbo.sp_Amenities_AmenityCategories_List",
            new { Search = search, Sort = sort, LanguageCode = languageCode },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<AmenityCategory?> GetCategoryAsync(int id, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<AmenityCategory>(new CommandDefinition(
            "dbo.sp_Amenities_AmenityCategories_Get",
            new { Id = id, LanguageCode = languageCode },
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

    public async Task<bool> UpdateCategoryAsync(AmenityCategory category, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_Amenities_AmenityCategories_Update",
            ToCategoryParameters(category, languageCode),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<IReadOnlyList<AmenityMasterAmenityRow>> ListAmenitiesAsync(
        AmenityMasterAmenityListQuery query,
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AmenityMasterAmenityRow>(new CommandDefinition(
            "dbo.sp_Amenities_Amenities_List",
            new
            {
                query.CategoryId,
                query.Level,
                query.Status,
                query.Search,
                query.Sort,
                LanguageCode = languageCode
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<AmenityMasterAmenityRow?> GetAmenityAsync(int id, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<AmenityMasterAmenityRow>(new CommandDefinition(
            "dbo.sp_Amenities_Amenities_Get",
            new { AmenityId = id, LanguageCode = languageCode },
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

    public async Task<bool> UpdateAmenityAsync(Amenity amenity, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_Amenities_Amenities_Update",
            ToAmenityParameters(amenity, languageCode),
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
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AmenityMasterAssignedAmenityRow>(new CommandDefinition(
            "dbo.sp_Amenities_HotelAssignments_List",
            new { HotelId = hotelId, Search = search, Sort = sort, LanguageCode = languageCode },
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
        string languageCode,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<AmenityMasterAssignedAmenityRow>(new CommandDefinition(
            "dbo.sp_Amenities_RoomTypeAssignments_List",
            new { RoomTypeId = roomTypeId, Search = search, Sort = sort, LanguageCode = languageCode },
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

    private static DynamicParameters ToCategoryParameters(AmenityCategory category, string? languageCode = null)
    {
        var parameters = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(languageCode)) parameters.Add("LanguageCode", languageCode);
        parameters.Add("Id", category.Id);
        parameters.Add("CategoryCode", category.CategoryCode);
        parameters.Add("CategoryName", category.CategoryName);
        parameters.Add("Description", category.Description);
        parameters.Add("DisplayOrder", category.DisplayOrder);
        parameters.Add("Status", category.Status);
        parameters.Add("CreatedBy", category.CreatedBy);
        parameters.Add("CreatedOnUtc", category.CreatedOnUtc);
        parameters.Add("ModifiedBy", category.ModifiedBy);
        parameters.Add("ModifiedOnUtc", category.ModifiedOnUtc);
        parameters.Add("IsDeleted", category.IsDeleted);
        return parameters;
    }

    private static DynamicParameters ToAmenityParameters(Amenity amenity, string? languageCode = null)
    {
        var parameters = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(languageCode)) parameters.Add("LanguageCode", languageCode);
        parameters.Add("AmenityId", amenity.AmenityId);
        parameters.Add("AmenityCode", amenity.AmenityCode);
        parameters.Add("Name", amenity.Name);
        parameters.Add("AmenityCategoryId", amenity.AmenityCategoryId);
        parameters.Add("AmenityLevel", amenity.AmenityLevel);
        parameters.Add("Icon", amenity.Icon);
        parameters.Add("Description", amenity.Description);
        parameters.Add("IsChargeable", amenity.IsChargeable);
        parameters.Add("DefaultChargeAmount", amenity.DefaultChargeAmount);
        parameters.Add("DisplayOrder", amenity.DisplayOrder);
        parameters.Add("Status", amenity.Status);
        parameters.Add("CreatedBy", amenity.CreatedBy);
        parameters.Add("CreatedOnUtc", amenity.CreatedOnUtc);
        parameters.Add("ModifiedBy", amenity.ModifiedBy);
        parameters.Add("ModifiedOnUtc", amenity.ModifiedOnUtc);
        parameters.Add("IsDeleted", amenity.IsDeleted);
        return parameters;
    }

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
