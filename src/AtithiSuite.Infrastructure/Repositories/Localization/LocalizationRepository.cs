using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class LocalizationRepository : ILocalizationRepository
{
    private readonly IDbConnectionFactory _db;

    public LocalizationRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IReadOnlyList<LanguageRecord>> GetLanguagesAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<LanguageRecord>(new CommandDefinition(
            "dbo.sp_Localization_Languages_List",
            new { IncludeInactive = includeInactive },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<LanguagePreferenceRecord?> GetUserLanguagePreferenceAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<LanguagePreferenceRecord>(new CommandDefinition(
            "dbo.sp_Localization_UserLanguagePreference_Get",
            new { UserId = userId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<LanguagePreferenceRecord?> SaveUserLanguagePreferenceAsync(Guid userId, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<LanguagePreferenceRecord>(new CommandDefinition(
            "dbo.sp_Localization_UserLanguagePreference_Save",
            new { UserId = userId, LanguageCode = languageCode },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerLanguagePreferenceRecord?> GetCustomerLanguagePreferenceAsync(Guid customerAccountId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CustomerLanguagePreferenceRecord>(new CommandDefinition(
            "dbo.sp_Localization_CustomerLanguagePreference_Get",
            new { CustomerAccountId = customerAccountId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerLanguagePreferenceRecord?> SaveCustomerLanguagePreferenceAsync(Guid customerAccountId, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CustomerLanguagePreferenceRecord>(new CommandDefinition(
            "dbo.sp_Localization_CustomerLanguagePreference_Save",
            new { CustomerAccountId = customerAccountId, LanguageCode = languageCode },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task InsertMissingTranslationLogAsync(MissingTranslationLogCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_Localization_MissingTranslationLog_Insert",
            new
            {
                command.LanguageCode,
                command.ResourceType,
                command.ResourceKey,
                command.ModuleName
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<MissingTranslationLogListResult> GetMissingTranslationLogsAsync(MissingTranslationLogListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<MissingTranslationLogRecord>(new CommandDefinition(
            "dbo.sp_Localization_MissingTranslationLog_List",
            new
            {
                command.LanguageCode,
                command.ResourceType,
                command.ModuleName,
                command.Search,
                FromUtc = (DateTime?)null,
                ToUtc = (DateTime?)null,
                command.Page,
                command.PageSize
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new MissingTranslationLogListResult
        {
            Items = rows,
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? rows.Count
        };
    }

    public async Task<EntityTranslationRecord?> GetEntityTranslationAsync(EntityTranslationKey key, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<EntityTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_EntityTranslation_Get",
            new
            {
                key.EntityType,
                key.EntityId,
                key.FieldName,
                key.LanguageCode
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<EntityTranslationRecord?> SaveEntityTranslationAsync(EntityTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<EntityTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_EntityTranslation_Save",
            new
            {
                command.EntityType,
                command.EntityId,
                command.FieldName,
                command.LanguageCode,
                command.TranslatedValue
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<MenuTranslationRecord>> GetMenuTranslationsAsync(string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<MenuTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_MenuTranslations_List",
            new { LanguageCode = languageCode },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return NormalizeMenuTranslations(rows);
    }

    public async Task<IReadOnlyList<MenuTranslationRecord>> SaveMenuTranslationAsync(MenuTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<MenuTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_MenuTranslation_Save",
            new
            {
                command.MenuId,
                command.LanguageCode,
                command.MenuName
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return NormalizeMenuTranslations(rows);
    }

    public async Task<RoomTypeTranslationRecord?> GetRoomTypeTranslationAsync(Guid roomTypeId, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<RoomTypeTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_RoomTypeTranslation_Get",
            new { RoomTypeId = roomTypeId, LanguageCode = languageCode },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<RoomTypeTranslationRecord?> SaveRoomTypeTranslationAsync(RoomTypeTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<RoomTypeTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_RoomTypeTranslation_Save",
            new
            {
                command.RoomTypeId,
                command.LanguageCode,
                command.RoomTypeName,
                command.Description,
                command.SeoTitle,
                command.SeoDescription,
                command.ActorUserId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<AmenityTranslationRecord?> GetAmenityTranslationAsync(int amenityId, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<AmenityTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_AmenityTranslation_Get",
            new { AmenityId = amenityId, LanguageCode = languageCode },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<AmenityTranslationRecord?> SaveAmenityTranslationAsync(AmenityTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<AmenityTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_AmenityTranslation_Save",
            new { command.AmenityId, command.LanguageCode, command.AmenityName, command.Description },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<MealPlanTranslationRecord?> GetMealPlanTranslationAsync(int mealPlanId, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<MealPlanTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_MealPlanTranslation_Get",
            new { MealPlanId = mealPlanId, LanguageCode = languageCode },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<MealPlanTranslationRecord?> SaveMealPlanTranslationAsync(MealPlanTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<MealPlanTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_MealPlanTranslation_Save",
            new { command.MealPlanId, command.LanguageCode, command.MealPlanName, command.Description },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<RatePlanTranslationRecord?> GetRatePlanTranslationAsync(Guid ratePlanId, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<RatePlanTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_RatePlanTranslation_Get",
            new { RatePlanId = ratePlanId, LanguageCode = languageCode },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<RatePlanTranslationRecord?> SaveRatePlanTranslationAsync(RatePlanTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<RatePlanTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_RatePlanTranslation_Save",
            new { command.RatePlanId, command.LanguageCode, command.RatePlanName, command.Description, command.TermsText },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<CancellationPolicyTranslationRecord?> GetCancellationPolicyTranslationAsync(int policyId, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CancellationPolicyTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_CancellationPolicyTranslation_Get",
            new { PolicyId = policyId, LanguageCode = languageCode },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<CancellationPolicyTranslationRecord?> SaveCancellationPolicyTranslationAsync(CancellationPolicyTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CancellationPolicyTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_CancellationPolicyTranslation_Save",
            new { command.PolicyId, command.LanguageCode, command.PolicyName, command.Description, command.TermsText },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<ChargeTypeTranslationRecord?> GetChargeTypeTranslationAsync(int chargeTypeId, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<ChargeTypeTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_ChargeTypeTranslation_Get",
            new { ChargeTypeId = chargeTypeId, LanguageCode = languageCode },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<ChargeTypeTranslationRecord?> SaveChargeTypeTranslationAsync(ChargeTypeTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<ChargeTypeTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_ChargeTypeTranslation_Save",
            new { command.ChargeTypeId, command.LanguageCode, command.ChargeTypeName, command.Description },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<HotelContentTranslationRecord?> GetHotelContentTranslationAsync(Guid hotelId, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<HotelContentTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_HotelContentTranslation_Get",
            new { HotelId = hotelId, LanguageCode = languageCode },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<HotelContentTranslationRecord?> SaveHotelContentTranslationAsync(HotelContentTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<HotelContentTranslationRecord>(new CommandDefinition(
            "dbo.sp_Localization_HotelContentTranslation_Save",
            new
            {
                command.HotelId,
                command.LanguageCode,
                command.DisplayName,
                command.ShortDescription,
                command.LongDescription,
                command.TermsAndConditions,
                command.PrivacyPolicyText,
                command.HouseRulesText,
                command.SeoTitle,
                command.SeoDescription
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    private static IReadOnlyList<MenuTranslationRecord> NormalizeMenuTranslations(IEnumerable<MenuTranslationRecord> rows)
    {
        var list = rows.ToList();
        foreach (var item in list)
        {
            item.MenuName = string.IsNullOrWhiteSpace(item.MenuName) ? item.TranslatedName : item.MenuName;
        }

        return list;
    }
}
