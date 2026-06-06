using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IThemeMasterRepository
{
    Task<ThemeListRepositoryResult> ListThemesAsync(ThemeListRepositoryQuery query, CancellationToken cancellationToken = default);
    Task<Theme?> GetThemeAsync(Guid id, bool activeOnly = false, CancellationToken cancellationToken = default);
    Task<bool> ThemeExistsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> DuplicateThemeNameExistsAsync(Guid? currentId, string normalizedThemeName, CancellationToken cancellationToken = default);
    Task<Guid?> GetCurrentThemeIdAsync(CancellationToken cancellationToken = default);
    Task<bool> IsCurrentThemeAsync(Guid id, CancellationToken cancellationToken = default);
    Task CreateThemeAsync(Theme theme, IEnumerable<ThemeSetting> settings, CancellationToken cancellationToken = default);
    Task<bool> UpdateThemeAsync(Theme theme, IEnumerable<ThemeSetting> settings, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteThemeAsync(Guid id, DateTime modifiedOnUtc, CancellationToken cancellationToken = default);
    Task<bool> ChangeThemeStatusAsync(Guid id, string status, DateTime modifiedOnUtc, CancellationToken cancellationToken = default);
    Task UpsertCurrentThemeSelectionAsync(CurrentThemeSelection selection, CancellationToken cancellationToken = default);
    Task AddThemeVisualAssetAsync(ThemeVisualAsset asset, CancellationToken cancellationToken = default);
}

public sealed record ThemeListRepositoryQuery(
    string? Search,
    string? Status,
    string? Sort,
    int Page,
    int Size);

public sealed record ThemeListRepositoryResult(
    IReadOnlyList<Theme> Items,
    int TotalCount);
