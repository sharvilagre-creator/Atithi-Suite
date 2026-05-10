using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IThemeMasterRepository
{
    IQueryable<Theme> Themes { get; }
    IQueryable<ThemeSetting> ThemeSettings { get; }
    IQueryable<ThemeVisualAsset> ThemeVisualAssets { get; }
    IQueryable<CurrentThemeSelection> CurrentThemeSelections { get; }

    void AddTheme(Theme theme);
    void AddThemeVisualAsset(ThemeVisualAsset asset);
    void AddCurrentThemeSelection(CurrentThemeSelection selection);
    void RemoveThemeSettings(IEnumerable<ThemeSetting> settings);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
