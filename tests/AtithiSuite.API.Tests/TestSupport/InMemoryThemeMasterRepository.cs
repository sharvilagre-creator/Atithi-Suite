using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemoryThemeMasterRepository : IThemeMasterRepository
{
    private readonly TestDataStore _store;

    public InMemoryThemeMasterRepository(TestDataStore store) => _store = store;

    public Task<ThemeListRepositoryResult> ListThemesAsync(ThemeListRepositoryQuery query, CancellationToken cancellationToken = default)
    {
        var rows = _store.Themes
            .Where(row => !row.IsDeleted)
            .Where(row => string.IsNullOrWhiteSpace(query.Status) || Same(row.Status, query.Status))
            .Where(row => MatchesSearch(query.Search, row.ThemeName))
            .Select(AttachChildren)
            .ToList();

        rows = Sort(rows, query.Sort);
        var pageSize = Math.Clamp(query.Size <= 0 ? 20 : query.Size, 1, 100);
        var page = Math.Max(1, query.Page);
        return Task.FromResult(new ThemeListRepositoryResult(
            rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            rows.Count));
    }

    public Task<Theme?> GetThemeAsync(Guid id, bool activeOnly = false, CancellationToken cancellationToken = default)
    {
        var row = _store.Themes.FirstOrDefault(theme =>
            theme.Id == id &&
            !theme.IsDeleted &&
            (!activeOnly || Same(theme.Status, "Active")));
        return Task.FromResult(row is null ? null : AttachChildren(row));
    }

    public Task<bool> ThemeExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Themes.Any(row => row.Id == id && !row.IsDeleted));

    public Task<bool> DuplicateThemeNameExistsAsync(Guid? currentId, string normalizedThemeName, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Themes.Any(row =>
            !row.IsDeleted &&
            row.Id != currentId &&
            Same(row.NormalizedThemeName, normalizedThemeName)));

    public Task<Guid?> GetCurrentThemeIdAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.CurrentThemeSelections
            .OrderByDescending(row => row.SelectedOnUtc)
            .Select(row => (Guid?)row.ThemeId)
            .FirstOrDefault());

    public Task<bool> IsCurrentThemeAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.CurrentThemeSelections.Any(row => row.ThemeId == id));

    public Task CreateThemeAsync(Theme theme, IEnumerable<ThemeSetting> settings, CancellationToken cancellationToken = default)
    {
        theme.Settings = settings.ToList();
        _store.Themes.Add(theme);
        ReplaceSettings(theme.Id, theme.Settings);
        return Task.CompletedTask;
    }

    public Task<bool> UpdateThemeAsync(Theme theme, IEnumerable<ThemeSetting> settings, CancellationToken cancellationToken = default)
    {
        var row = _store.Themes.FirstOrDefault(item => item.Id == theme.Id && !item.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.ThemeName = theme.ThemeName;
        row.NormalizedThemeName = theme.NormalizedThemeName;
        row.Status = theme.Status;
        row.ModifiedBy = theme.ModifiedBy;
        row.ModifiedOnUtc = theme.ModifiedOnUtc;
        row.Settings = settings.ToList();
        ReplaceSettings(row.Id, row.Settings);
        return Task.FromResult(true);
    }

    public Task<bool> SoftDeleteThemeAsync(Guid id, DateTime modifiedOnUtc, CancellationToken cancellationToken = default)
    {
        var row = _store.Themes.FirstOrDefault(item => item.Id == id && !item.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.Status = "Inactive";
        row.ModifiedOnUtc = modifiedOnUtc;
        return Task.FromResult(true);
    }

    public Task<bool> ChangeThemeStatusAsync(Guid id, string status, DateTime modifiedOnUtc, CancellationToken cancellationToken = default)
    {
        var row = _store.Themes.FirstOrDefault(item => item.Id == id && !item.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.Status = status;
        row.ModifiedOnUtc = modifiedOnUtc;
        return Task.FromResult(true);
    }

    public Task UpsertCurrentThemeSelectionAsync(CurrentThemeSelection selection, CancellationToken cancellationToken = default)
    {
        var row = _store.CurrentThemeSelections.FirstOrDefault(item => item.Id == selection.Id);
        if (row is null)
        {
            _store.CurrentThemeSelections.Add(selection);
        }
        else
        {
            row.ThemeId = selection.ThemeId;
            row.SelectedBy = selection.SelectedBy;
            row.SelectedOnUtc = selection.SelectedOnUtc;
        }

        return Task.CompletedTask;
    }

    public Task AddThemeVisualAssetAsync(ThemeVisualAsset asset, CancellationToken cancellationToken = default)
    {
        _store.ThemeVisualAssets.Add(asset);
        var theme = _store.Themes.FirstOrDefault(row => row.Id == asset.ThemeId);
        theme?.Assets.Add(asset);
        return Task.CompletedTask;
    }

    private Theme AttachChildren(Theme theme)
    {
        theme.Settings = _store.ThemeSettings.Where(row => row.ThemeId == theme.Id).ToList();
        theme.Assets = _store.ThemeVisualAssets.Where(row => row.ThemeId == theme.Id).ToList();
        foreach (var setting in theme.Settings)
        {
            setting.Theme = theme;
        }

        foreach (var asset in theme.Assets)
        {
            asset.Theme = theme;
        }

        return theme;
    }

    private void ReplaceSettings(Guid themeId, IEnumerable<ThemeSetting> settings)
    {
        _store.ThemeSettings.RemoveAll(row => row.ThemeId == themeId);
        _store.ThemeSettings.AddRange(settings);
    }

    private static List<Theme> Sort(List<Theme> rows, string? sort) =>
        (sort?.Trim().ToLowerInvariant()) switch
        {
            "name_desc" => rows.OrderByDescending(row => row.ThemeName).ToList(),
            "status" => rows.OrderBy(row => row.Status).ThenBy(row => row.ThemeName).ToList(),
            "status_desc" => rows.OrderByDescending(row => row.Status).ThenBy(row => row.ThemeName).ToList(),
            _ => rows.OrderBy(row => row.ThemeName).ToList()
        };

    private static bool MatchesSearch(string? search, params string?[] values)
    {
        if (string.IsNullOrWhiteSpace(search)) return true;
        var term = search.Trim();
        return values.Any(value => value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true);
    }

    private static bool Same(string? left, string? right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
