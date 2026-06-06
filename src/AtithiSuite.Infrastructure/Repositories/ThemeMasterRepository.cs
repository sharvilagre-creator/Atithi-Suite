using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class ThemeMasterRepository : IThemeMasterRepository
{
    private const int CurrentThemeSelectionId = 1;
    private readonly IDbConnectionFactory _db;

    public ThemeMasterRepository(IDbConnectionFactory db) => _db = db;

    public async Task<ThemeListRepositoryResult> ListThemesAsync(
        ThemeListRepositoryQuery query,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_ThemeMaster_Themes_List",
            new
            {
                query.Search,
                query.Status,
                query.Sort,
                query.Page,
                query.Size
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var items = (await multi.ReadAsync<Theme>()).ToList();
        var total = await multi.ReadSingleAsync<int>();
        return new ThemeListRepositoryResult(items, total);
    }

    public async Task<Theme?> GetThemeAsync(Guid id, bool activeOnly = false, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_ThemeMaster_Themes_Get",
            new { Id = id, ActiveOnly = activeOnly },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var theme = await multi.ReadSingleOrDefaultAsync<Theme>();
        if (theme is null)
        {
            return null;
        }

        theme.Settings = (await multi.ReadAsync<ThemeSetting>()).ToList();
        theme.Assets = (await multi.ReadAsync<ThemeVisualAsset>()).ToList();
        return theme;
    }

    public async Task<bool> ThemeExistsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_ThemeMaster_Themes_Exists",
            new { Id = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> DuplicateThemeNameExistsAsync(
        Guid? currentId,
        string normalizedThemeName,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_ThemeMaster_Themes_DuplicateNameExists",
            new { CurrentId = currentId, NormalizedThemeName = normalizedThemeName },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<Guid?> GetCurrentThemeIdAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(
            "dbo.sp_ThemeMaster_CurrentTheme_Get",
            new { Id = CurrentThemeSelectionId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> IsCurrentThemeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_ThemeMaster_CurrentTheme_IsSelected",
            new { Id = CurrentThemeSelectionId, ThemeId = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task CreateThemeAsync(
        Theme theme,
        IEnumerable<ThemeSetting> settings,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "dbo.sp_ThemeMaster_Themes_Create",
                ToThemeParameters(theme),
                transaction,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

            foreach (var setting in settings)
            {
                await UpsertSettingAsync(connection, transaction, setting, cancellationToken);
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdateThemeAsync(
        Theme theme,
        IEnumerable<ThemeSetting> settings,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
                "dbo.sp_ThemeMaster_Themes_Update",
                ToThemeParameters(theme),
                transaction,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

            if (affected == 0)
            {
                transaction.Rollback();
                return false;
            }

            await connection.ExecuteAsync(new CommandDefinition(
                "dbo.sp_ThemeMaster_Settings_DeleteForTheme",
                new { ThemeId = theme.Id },
                transaction,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

            foreach (var setting in settings)
            {
                await UpsertSettingAsync(connection, transaction, setting, cancellationToken);
            }

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> SoftDeleteThemeAsync(Guid id, DateTime modifiedOnUtc, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_ThemeMaster_Themes_Delete",
            new { Id = id, ModifiedOnUtc = modifiedOnUtc },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<bool> ChangeThemeStatusAsync(
        Guid id,
        string status,
        DateTime modifiedOnUtc,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_ThemeMaster_Themes_ChangeStatus",
            new { Id = id, Status = status, ModifiedOnUtc = modifiedOnUtc },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task UpsertCurrentThemeSelectionAsync(
        CurrentThemeSelection selection,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_ThemeMaster_CurrentTheme_Upsert",
            new
            {
                Id = CurrentThemeSelectionId,
                selection.ThemeId,
                selection.SelectedBy,
                selection.SelectedOnUtc
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task AddThemeVisualAssetAsync(ThemeVisualAsset asset, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_ThemeMaster_ThemeAssets_Create",
            new
            {
                asset.Id,
                asset.ThemeId,
                asset.AssetKey,
                asset.FileName,
                asset.OriginalFileName,
                asset.ContentType,
                asset.PublicUrl,
                asset.SizeBytes,
                asset.CreatedOnUtc
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    private static object ToThemeParameters(Theme theme) => new
    {
        theme.Id,
        theme.ThemeName,
        theme.NormalizedThemeName,
        theme.Status,
        theme.CreatedBy,
        theme.CreatedOnUtc,
        theme.ModifiedBy,
        theme.ModifiedOnUtc,
        theme.IsDeleted
    };

    private static Task UpsertSettingAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        ThemeSetting setting,
        CancellationToken cancellationToken) =>
        connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_ThemeMaster_Settings_Upsert",
            new
            {
                setting.Id,
                setting.ThemeId,
                setting.SettingKey,
                setting.SettingType,
                setting.SettingValue,
                setting.DisplayOrder,
                setting.GroupName
            },
            transaction,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
}
