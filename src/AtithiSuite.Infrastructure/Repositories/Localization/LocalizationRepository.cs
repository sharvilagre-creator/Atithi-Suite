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
        return await connection.QueryFirstOrDefaultAsync<LanguagePreferenceRecord>(new CommandDefinition(
            "dbo.sp_Localization_UserLanguagePreference_Get",
            new { UserId = userId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<LanguagePreferenceRecord?> SaveUserLanguagePreferenceAsync(Guid userId, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<LanguagePreferenceRecord>(new CommandDefinition(
            "dbo.sp_Localization_UserLanguagePreference_Save",
            new { UserId = userId, LanguageCode = languageCode },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerLanguagePreferenceRecord?> GetCustomerLanguagePreferenceAsync(Guid customerAccountId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<CustomerLanguagePreferenceRecord>(new CommandDefinition(
            "dbo.sp_Localization_CustomerLanguagePreference_Get",
            new { CustomerAccountId = customerAccountId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerLanguagePreferenceRecord?> SaveCustomerLanguagePreferenceAsync(Guid customerAccountId, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<CustomerLanguagePreferenceRecord>(new CommandDefinition(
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
        return await connection.QueryFirstOrDefaultAsync<EntityTranslationRecord>(new CommandDefinition(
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
        return await connection.QueryFirstOrDefaultAsync<EntityTranslationRecord>(new CommandDefinition(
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
