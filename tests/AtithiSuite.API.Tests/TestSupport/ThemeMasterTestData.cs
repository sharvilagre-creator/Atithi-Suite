using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.API.Tests.TestSupport;

public static class ThemeMasterTestData
{
    public static readonly Guid ActiveThemeId = Guid.Parse("51515151-5151-5151-5151-515151515151");
    public static readonly Guid AlternateThemeId = Guid.Parse("62626262-6262-6262-6262-626262626262");
    public static readonly Guid InactiveThemeId = Guid.Parse("73737373-7373-7373-7373-737373737373");

    public static void SeedThemeMaster(AppDbContext context)
    {
        var now = DateTime.UtcNow;
        if (!context.Themes.Any(x => x.Id == ActiveThemeId))
        {
            context.Themes.Add(new Theme
            {
                Id = ActiveThemeId,
                ThemeName = "Ocean Blue",
                NormalizedThemeName = "OCEAN BLUE",
                Status = "Active",
                CreatedOnUtc = now.AddMinutes(-20)
            });
            context.ThemeSettings.AddRange(
                Setting(ActiveThemeId, "site.background.color", "Color", "#112233", 1, "Header"),
                Setting(ActiveThemeId, "header.background.color", "Color", "#004477", 4, "Header"),
                Setting(ActiveThemeId, "branding.titleText", "Text", "Ocean Console", 32, "Branding"),
                Setting(ActiveThemeId, "tile.clients.background", "TileBackground", "#abcdef", 10, "Dashboard Tiles"));
            context.ThemeVisualAssets.Add(new ThemeVisualAsset
            {
                Id = Guid.Parse("84848484-8484-8484-8484-848484848484"),
                ThemeId = ActiveThemeId,
                AssetKey = "site.logo",
                FileName = "ocean-logo.png",
                OriginalFileName = "logo.png",
                ContentType = "image/png",
                PublicUrl = "/theme-assets/ocean-logo.png",
                SizeBytes = 1024,
                CreatedOnUtc = now.AddMinutes(-10)
            });
        }

        if (!context.Themes.Any(x => x.Id == AlternateThemeId))
        {
            context.Themes.Add(new Theme
            {
                Id = AlternateThemeId,
                ThemeName = "Amber Desk",
                NormalizedThemeName = "AMBER DESK",
                Status = "Active",
                CreatedOnUtc = now.AddMinutes(-15)
            });
        }

        if (!context.Themes.Any(x => x.Id == InactiveThemeId))
        {
            context.Themes.Add(new Theme
            {
                Id = InactiveThemeId,
                ThemeName = "Archive Gray",
                NormalizedThemeName = "ARCHIVE GRAY",
                Status = "Inactive",
                CreatedOnUtc = now.AddMinutes(-5)
            });
        }

        if (!context.CurrentThemeSelections.Any(x => x.Id == 1))
        {
            context.CurrentThemeSelections.Add(new CurrentThemeSelection
            {
                Id = 1,
                ThemeId = ActiveThemeId,
                SelectedOnUtc = now
            });
        }
    }

    private static ThemeSetting Setting(Guid themeId, string key, string type, string? value, int order, string group) => new()
    {
        Id = Guid.NewGuid(),
        ThemeId = themeId,
        SettingKey = key,
        SettingType = type,
        SettingValue = value,
        DisplayOrder = order,
        GroupName = group
    };
}
