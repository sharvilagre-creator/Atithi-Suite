using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class ThemeMasterRepository : IThemeMasterRepository
{
    private readonly AppDbContext _context;

    public ThemeMasterRepository(AppDbContext context) => _context = context;

    public IQueryable<Theme> Themes => _context.Themes;
    public IQueryable<ThemeSetting> ThemeSettings => _context.ThemeSettings;
    public IQueryable<ThemeVisualAsset> ThemeVisualAssets => _context.ThemeVisualAssets;
    public IQueryable<CurrentThemeSelection> CurrentThemeSelections => _context.CurrentThemeSelections;

    public void AddTheme(Theme theme) => _context.Themes.Add(theme);

    public void AddThemeVisualAsset(ThemeVisualAsset asset) => _context.ThemeVisualAssets.Add(asset);

    public void AddCurrentThemeSelection(CurrentThemeSelection selection) => _context.CurrentThemeSelections.Add(selection);

    public void RemoveThemeSettings(IEnumerable<ThemeSetting> settings) => _context.ThemeSettings.RemoveRange(settings);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => _context.SaveChangesAsync(cancellationToken);
}
