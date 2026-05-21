using System.Text.Json;
using System.Text.RegularExpressions;
using AtithiSuite.Application.DTOs.ThemeMaster;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IThemeMasterService
{
    Task<ThemeLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);
    Task<ThemePagedResult<ThemeListItemDto>> GetThemesAsync(ThemeListQuery query, CancellationToken cancellationToken = default);
    Task<ThemeDetailDto?> GetThemeAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ThemeDetailDto> CreateThemeAsync(UpsertThemeRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateThemeAsync(Guid id, UpsertThemeRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteThemeAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ChangeThemeStatusAsync(Guid id, ThemeStatusRequest request, CancellationToken cancellationToken = default);
    Task<bool> SelectCurrentThemeAsync(Guid id, Guid? selectedBy = null, CancellationToken cancellationToken = default);
    Task<CurrentThemeDto> GetCurrentThemeAsync(CancellationToken cancellationToken = default);
    Task<CurrentThemeDto?> GetThemePreviewAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ThemeAssetUploadResultDto> UploadAssetAsync(Guid id, string assetKey, Stream stream, string fileName, string contentType, long sizeBytes, CancellationToken cancellationToken = default);
}

public sealed partial class ThemeMasterService : IThemeMasterService
{
    private const int CurrentThemeSelectionId = 1;
    private const long MaxAssetBytes = 2 * 1024 * 1024;
    private static readonly string[] Statuses = ["Active", "Inactive"];
    private static readonly string[] FontFamilies = ["Raleway", "Arial", "Verdana", "Tahoma", "Trebuchet MS", "Georgia"];
    private static readonly string[] FontWeights = ["300", "400", "500", "600", "700", "800"];
    private static readonly string[] FontSizes = ["10", "11", "12", "13", "14", "15", "16", "18", "20", "24", "30"];
    private static readonly string[] SupportedContentTypes = ["image/png", "image/jpeg", "image/jpg", "image/gif", "image/webp", "image/x-icon", "image/vnd.microsoft.icon"];
    private static readonly HashSet<string> AssetKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "site.background.image",
        "site.logo",
        "branding.favicon",
        "tile.clients.background",
        "tile.accounts.background",
        "tile.privileges.background",
        "tile.devices.background",
        "tile.reports.background",
        "tile.roles.background",
        "tile.administration.background",
        "tile.appearance.background",
        "tile.tools.background",
        "tile.payroll.background",
        "tile.auditLog.background",
        "tile.help.background"
    };

    private static readonly ThemeSettingDefinition[] SettingDefinitions =
    [
        new(1, "site.background.color", "Color", "Site background color", "Header", "#E0E0E0"),
        new(2, "site.background.image", "Asset", "Site background image", "Header", null),
        new(3, "site.logo", "Asset", "Site logo", "Header", "/assets/brand/atithi-logo-hz.png"),
        new(4, "header.background.color", "Color", "Header background color", "Header", "#062c55"),
        new(5, "header.font", "FontGroup", "Header font style", "Header", FontGroup("Raleway", "18", "400", "#ffffff")),
        new(6, "menu.background.color", "Color", "Menu background color", "Navigation", "#E0E0E0"),
        new(7, "menu.font", "FontGroup", "Menu font style", "Navigation", FontGroup("Raleway", "14", "400", "#606060")),
        new(8, "submenu.background.color", "Color", "Submenu background color", "Navigation", "#F3F3F3"),
        new(9, "submenu.font", "FontGroup", "Submenu font style", "Navigation", FontGroup("Raleway", "13", "400", "#606060")),
        new(10, "tile.clients.background", "TileBackground", "Clients tile background", "Dashboard Tiles", "#88C69C"),
        new(11, "tile.accounts.background", "TileBackground", "Accounts tile background", "Dashboard Tiles", "#008EC4"),
        new(12, "tile.privileges.background", "TileBackground", "Privileges tile background", "Dashboard Tiles", "#8FA9C8"),
        new(13, "tile.devices.background", "TileBackground", "Devices tile background", "Dashboard Tiles", "#0069B4"),
        new(14, "tile.reports.background", "TileBackground", "Reports tile background", "Dashboard Tiles", "#7E91AA"),
        new(15, "tile.roles.background", "TileBackground", "Roles tile background", "Dashboard Tiles", "#89C69C"),
        new(16, "tile.administration.background", "TileBackground", "Administration tile background", "Dashboard Tiles", "#374A59"),
        new(17, "tile.appearance.background", "TileBackground", "Appearance tile background", "Dashboard Tiles", "#5B91A5"),
        new(18, "tile.tools.background", "TileBackground", "Tools tile background", "Dashboard Tiles", "#F44336"),
        new(19, "tile.payroll.background", "TileBackground", "Payroll tile background", "Dashboard Tiles", "#F27C22"),
        new(20, "tile.auditLog.background", "TileBackground", "Audit Log tile background", "Dashboard Tiles", "#E73EA7"),
        new(21, "tile.help.background", "TileBackground", "Help tile background", "Dashboard Tiles", "#F05A28"),
        new(22, "form.header.font", "FontGroup", "Form header font style", "Forms", FontGroup("Raleway", "18", "600", "#ffffff")),
        new(23, "form.label.font", "FontGroup", "Form label font style", "Forms", FontGroup("Raleway", "14", "400", "#000000")),
        new(24, "form.control.font", "FontGroup", "Form control font style", "Forms", FontGroup("Raleway", "13", "400", "#282422")),
        new(25, "form.control.background.color", "Color", "Form control background color", "Forms", "#ffffff"),
        new(26, "form.control.border.color", "Color", "Form control border color", "Forms", "#A9A9A9"),
        new(27, "grid.header.background.color", "Color", "Grid header background color", "Grid", "#062c55"),
        new(28, "grid.footer.background.color", "Color", "Grid footer background color", "Grid", "#062c55"),
        new(29, "grid.row.background.color", "Color", "Grid row background color", "Grid", "#EEEEEE"),
        new(30, "grid.rowAlternate.background.color", "Color", "Grid alternate row background color", "Grid", "#E0E0E0"),
        new(31, "branding.favicon", "Asset", "Title image or favicon", "Branding", "/favicon.ico"),
        new(32, "branding.titleText", "Text", "Browser or application title text", "Branding", "Atithi Suite")
    ];

    private static readonly Dictionary<string, ThemeSettingDefinition> DefinitionsByKey =
        SettingDefinitions.ToDictionary(x => x.Key, StringComparer.OrdinalIgnoreCase);

    private readonly IThemeMasterRepository _repo;
    private readonly IConfiguration _config;
    private readonly ILogger<ThemeMasterService> _logger;

    public ThemeMasterService(IThemeMasterRepository repo, IConfiguration config, ILogger<ThemeMasterService> logger)
    {
        _repo = repo;
        _config = config;
        _logger = logger;
    }

    public Task<ThemeLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new ThemeLookupsDto
        {
            Statuses = Statuses,
            FontFamilies = FontFamilies,
            FontWeights = FontWeights,
            FontSizes = FontSizes,
            SettingGuidance = SettingDefinitions.Select(x => new ThemeSettingGuidanceDto
            {
                Number = x.Number,
                Key = x.Key,
                Label = x.Label,
                Group = x.Group,
                Type = x.Type,
                DefaultValue = x.DefaultValue
            }).ToList()
        });

    public async Task<ThemePagedResult<ThemeListItemDto>> GetThemesAsync(ThemeListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = _repo.Themes.Where(x => !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            rows = rows.Where(x => x.ThemeName.ToLower().Contains(search) || x.Id.ToString().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = NormalizeChoice(query.Status, Statuses, "status");
            rows = rows.Where(x => x.Status == status);
        }

        rows = ApplySort(rows, query.Sort);
        var currentThemeId = await GetCurrentThemeIdAsync(cancellationToken);
        var page = Math.Max(1, query.Page);
        var requestedSize = query.PageSize ?? query.Size;
        var size = Math.Clamp(requestedSize <= 0 ? 20 : requestedSize, 1, 100);
        var total = await rows.CountAsync(cancellationToken);
        var items = await rows
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new ThemeListItemDto
            {
                Id = x.Id,
                ThemeName = x.ThemeName,
                Status = x.Status,
                IsCurrent = currentThemeId.HasValue && x.Id == currentThemeId.Value,
                ModifiedOnUtc = x.ModifiedOnUtc
            })
            .ToListAsync(cancellationToken);

        return new ThemePagedResult<ThemeListItemDto>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    public async Task<ThemeDetailDto?> GetThemeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var theme = await _repo.Themes
            .Include(x => x.Settings)
            .Include(x => x.Assets)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (theme is null) return null;
        return await ToDetailDtoAsync(theme, cancellationToken);
    }

    public async Task<ThemeDetailDto> CreateThemeAsync(UpsertThemeRequest request, CancellationToken cancellationToken = default)
    {
        ValidateThemeRequest(request);
        var name = request.ThemeName!.Trim();
        var normalizedName = NormalizeThemeName(name);
        if (await DuplicateThemeNameExistsAsync(null, normalizedName, cancellationToken))
        {
            throw ThemeMasterConflictException.For("themeName", $"Theme name '{name}' already exists.");
        }

        var theme = new Theme
        {
            Id = Guid.NewGuid(),
            ThemeName = name,
            NormalizedThemeName = normalizedName,
            Status = NormalizeChoice(request.Status, Statuses, "status"),
            CreatedOnUtc = DateTime.UtcNow
        };
        foreach (var setting in BuildSettings(theme.Id, request.Settings))
        {
            theme.Settings.Add(setting);
        }

        _repo.AddTheme(theme);
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Theme {ThemeName} created", theme.ThemeName);
        return await ToDetailDtoAsync(theme, cancellationToken);
    }

    public async Task<bool> UpdateThemeAsync(Guid id, UpsertThemeRequest request, CancellationToken cancellationToken = default)
    {
        var theme = await _repo.Themes
            .Include(x => x.Settings)
            .Include(x => x.Assets)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (theme is null) return false;

        ValidateThemeRequest(request);
        var name = request.ThemeName!.Trim();
        var normalizedName = NormalizeThemeName(name);
        if (await DuplicateThemeNameExistsAsync(id, normalizedName, cancellationToken))
        {
            throw ThemeMasterConflictException.For("themeName", $"Theme name '{name}' already exists.");
        }

        var status = NormalizeChoice(request.Status, Statuses, "status");
        if (status == "Inactive" && await IsCurrentThemeAsync(id, cancellationToken))
        {
            throw ThemeMasterConflictException.For("status", "Current theme cannot be deactivated. Select another active theme first.");
        }

        theme.ThemeName = name;
        theme.NormalizedThemeName = normalizedName;
        theme.Status = status;
        theme.ModifiedOnUtc = DateTime.UtcNow;

        ApplySettings(theme, request.Settings);
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Theme {ThemeName} updated", theme.ThemeName);
        return true;
    }

    public async Task<bool> DeleteThemeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var theme = await _repo.Themes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (theme is null) return false;
        if (await IsCurrentThemeAsync(id, cancellationToken))
        {
            throw ThemeMasterConflictException.For("theme", "Current theme cannot be deleted. Select another active theme first.");
        }

        theme.IsDeleted = true;
        theme.Status = "Inactive";
        theme.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Theme {ThemeName} soft deleted", theme.ThemeName);
        return true;
    }

    public async Task<bool> ChangeThemeStatusAsync(Guid id, ThemeStatusRequest request, CancellationToken cancellationToken = default)
    {
        var theme = await _repo.Themes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (theme is null) return false;
        var status = NormalizeChoice(request.Status, Statuses, "status");
        if (status == "Inactive" && await IsCurrentThemeAsync(id, cancellationToken))
        {
            throw ThemeMasterConflictException.For("status", "Current theme cannot be deactivated. Select another active theme first.");
        }

        theme.Status = status;
        theme.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Theme {ThemeName} status changed to {Status}", theme.ThemeName, status);
        return true;
    }

    public async Task<bool> SelectCurrentThemeAsync(Guid id, Guid? selectedBy = null, CancellationToken cancellationToken = default)
    {
        var theme = await _repo.Themes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (theme is null) return false;
        if (theme.Status != "Active")
        {
            throw ThemeMasterConflictException.For("theme", "Inactive themes cannot be selected as current.");
        }

        var selection = await _repo.CurrentThemeSelections.FirstOrDefaultAsync(x => x.Id == CurrentThemeSelectionId, cancellationToken);
        if (selection is null)
        {
            _repo.AddCurrentThemeSelection(new CurrentThemeSelection
            {
                Id = CurrentThemeSelectionId,
                ThemeId = id,
                SelectedBy = selectedBy,
                SelectedOnUtc = DateTime.UtcNow
            });
        }
        else
        {
            selection.ThemeId = id;
            selection.SelectedBy = selectedBy;
            selection.SelectedOnUtc = DateTime.UtcNow;
        }

        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Theme {ThemeName} selected as current", theme.ThemeName);
        return true;
    }

    public async Task<CurrentThemeDto> GetCurrentThemeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var currentThemeId = await GetCurrentThemeIdAsync(cancellationToken);
            if (!currentThemeId.HasValue) return BuildDefaultCurrentTheme();

            var theme = await _repo.Themes
                .Include(x => x.Settings)
                .Include(x => x.Assets)
                .FirstOrDefaultAsync(x => x.Id == currentThemeId.Value && !x.IsDeleted && x.Status == "Active", cancellationToken);
            return theme is null ? BuildDefaultCurrentTheme() : BuildCurrentTheme(theme);
        }
        catch (OperationCanceledException ex)
        {
            _logger.LogWarning(ex, "Current theme lookup was cancelled. Returning the default theme.");
            return BuildDefaultCurrentTheme();
        }
    }

    public async Task<CurrentThemeDto?> GetThemePreviewAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var theme = await _repo.Themes
            .Include(x => x.Settings)
            .Include(x => x.Assets)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        return theme is null ? null : BuildCurrentTheme(theme);
    }

    public async Task<ThemeAssetUploadResultDto> UploadAssetAsync(Guid id, string assetKey, Stream stream, string fileName, string contentType, long sizeBytes, CancellationToken cancellationToken = default)
    {
        var theme = await _repo.Themes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (theme is null)
        {
            throw ThemeMasterValidationException.For("theme", "Theme is required.");
        }

        ValidateAsset(assetKey, fileName, contentType, sizeBytes);
        var extension = NormalizeExtension(Path.GetExtension(fileName), contentType);
        var safeKey = InvalidFileNameCharsRegex().Replace(assetKey, "-");
        var storedFileName = $"{id:N}-{safeKey}-{Guid.NewGuid():N}{extension}";
        var root = GetAssetRootPath();
        Directory.CreateDirectory(root);
        var fullPath = Path.Combine(root, storedFileName);

        await using (var fileStream = File.Create(fullPath))
        {
            await stream.CopyToAsync(fileStream, cancellationToken);
        }

        var publicPath = GetAssetPublicPath();
        var asset = new ThemeVisualAsset
        {
            Id = Guid.NewGuid(),
            ThemeId = id,
            AssetKey = assetKey,
            FileName = storedFileName,
            OriginalFileName = Path.GetFileName(fileName),
            ContentType = contentType,
            PublicUrl = $"{publicPath.TrimEnd('/')}/{storedFileName}",
            SizeBytes = sizeBytes,
            CreatedOnUtc = DateTime.UtcNow
        };
        _repo.AddThemeVisualAsset(asset);
        await _repo.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Theme asset {AssetKey} uploaded for theme {ThemeId}", assetKey, id);

        return new ThemeAssetUploadResultDto
        {
            Key = asset.AssetKey,
            FileName = asset.FileName,
            OriginalFileName = asset.OriginalFileName,
            PublicUrl = asset.PublicUrl,
            ContentType = asset.ContentType,
            SizeBytes = asset.SizeBytes
        };
    }

    private async Task<ThemeDetailDto> ToDetailDtoAsync(Theme theme, CancellationToken cancellationToken)
    {
        var currentThemeId = await GetCurrentThemeIdAsync(cancellationToken);
        var settings = BuildSettingDtos(theme.Settings);
        return new ThemeDetailDto
        {
            Id = theme.Id,
            ThemeName = theme.ThemeName,
            Status = theme.Status,
            IsCurrent = currentThemeId.HasValue && theme.Id == currentThemeId.Value,
            ModifiedOnUtc = theme.ModifiedOnUtc,
            Settings = settings,
            Assets = theme.Assets
                .OrderBy(x => x.AssetKey)
                .ThenByDescending(x => x.CreatedOnUtc)
                .Select(ToAssetDto)
                .ToList()
        };
    }

    private static List<ThemeSettingDto> BuildSettingDtos(IEnumerable<ThemeSetting> settings)
    {
        var values = settings
            .GroupBy(x => x.SettingKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.OrderByDescending(s => s.Id).First().SettingValue, StringComparer.OrdinalIgnoreCase);

        return SettingDefinitions.Select(def => new ThemeSettingDto
        {
            Key = def.Key,
            Type = def.Type,
            Label = def.Label,
            Group = def.Group,
            DisplayOrder = def.Number,
            Value = values.TryGetValue(def.Key, out var value) ? value : def.DefaultValue
        }).ToList();
    }

    private static ThemeAssetDto ToAssetDto(ThemeVisualAsset asset) => new()
    {
        Key = asset.AssetKey,
        FileName = asset.FileName,
        OriginalFileName = asset.OriginalFileName,
        PublicUrl = asset.PublicUrl,
        ContentType = asset.ContentType,
        SizeBytes = asset.SizeBytes
    };

    private static IEnumerable<ThemeSetting> BuildSettings(Guid themeId, IReadOnlyList<ThemeSettingValueDto>? requestedSettings)
    {
        var requested = requestedSettings?
            .GroupBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.Last().Value, StringComparer.OrdinalIgnoreCase)
            ?? [];

        foreach (var incomingKey in requested.Keys)
        {
            if (!DefinitionsByKey.ContainsKey(incomingKey))
            {
                throw ThemeMasterValidationException.For("settings", $"Unsupported theme setting '{incomingKey}'.");
            }
        }

        foreach (var definition in SettingDefinitions)
        {
            var value = requested.TryGetValue(definition.Key, out var requestedValue)
                ? requestedValue
                : definition.DefaultValue;
            value = ValidateSettingValue(definition, value);
            yield return new ThemeSetting
            {
                Id = Guid.NewGuid(),
                ThemeId = themeId,
                SettingKey = definition.Key,
                SettingType = definition.Type,
                SettingValue = value,
                DisplayOrder = definition.Number,
                GroupName = definition.Group
            };
        }
    }

    private static void ApplySettings(Theme theme, IReadOnlyList<ThemeSettingValueDto>? requestedSettings)
    {
        var existing = theme.Settings
            .GroupBy(x => x.SettingKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.OrderByDescending(setting => setting.Id).First(), StringComparer.OrdinalIgnoreCase);

        foreach (var next in BuildSettings(theme.Id, requestedSettings))
        {
            if (existing.TryGetValue(next.SettingKey, out var current))
            {
                current.SettingType = next.SettingType;
                current.SettingValue = next.SettingValue;
                current.DisplayOrder = next.DisplayOrder;
                current.GroupName = next.GroupName;
            }
            else
            {
                theme.Settings.Add(next);
            }
        }
    }

    private static string? ValidateSettingValue(ThemeSettingDefinition definition, string? value)
    {
        value = TrimToNull(value) ?? definition.DefaultValue;
        if (value is null) return null;

        return definition.Type switch
        {
            "Color" => ValidateColor(definition.Key, value),
            "TileBackground" => ValidateTileBackground(definition.Key, value),
            "FontGroup" => ValidateFontGroup(definition.Key, value),
            "Text" => ValidateTitleText(value),
            "Asset" => value,
            _ => value
        };
    }

    private static string ValidateColor(string key, string value)
    {
        value = value.Trim();
        if (!HexColorRegex().IsMatch(value))
        {
            throw ThemeMasterValidationException.For(key, $"{key} must be a valid hex color.");
        }
        return value;
    }

    private static string ValidateTileBackground(string key, string value)
    {
        value = value.Trim();
        if (value.StartsWith('#')) return ValidateColor(key, value);
        if (Uri.TryCreate(value, UriKind.RelativeOrAbsolute, out _)) return value;
        throw ThemeMasterValidationException.For(key, $"{key} must be a valid hex color or asset URL.");
    }

    private static string ValidateFontGroup(string key, string value)
    {
        try
        {
            var font = JsonSerializer.Deserialize<ThemeFontSetting>(value, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new ThemeFontSetting();
            var family = NormalizeChoice(font.Family, FontFamilies, key);
            var size = NormalizeChoice(font.Size, FontSizes, key);
            var weight = NormalizeChoice(font.Weight, FontWeights, key);
            var color = ValidateColor(key, font.Color ?? "#000000");
            return JsonSerializer.Serialize(new ThemeFontSetting(family, size, weight, color));
        }
        catch (JsonException)
        {
            throw ThemeMasterValidationException.For(key, $"{key} must be a valid font setting.");
        }
    }

    private static string ValidateTitleText(string value)
    {
        value = value.Trim();
        if (value.Length > 120)
        {
            throw ThemeMasterValidationException.For("branding.titleText", "Title text must be 120 characters or fewer.");
        }
        return value.Length == 0 ? "Atithi Suite" : value;
    }

    private static void ValidateThemeRequest(UpsertThemeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ThemeName))
        {
            throw ThemeMasterValidationException.For("themeName", "Theme name is required.");
        }
        if (request.ThemeName.Trim().Length > 80)
        {
            throw ThemeMasterValidationException.For("themeName", "Theme name must be 80 characters or fewer.");
        }
        NormalizeChoice(request.Status, Statuses, "status");
    }

    private static void ValidateAsset(string assetKey, string fileName, string contentType, long sizeBytes)
    {
        if (!AssetKeys.Contains(assetKey))
        {
            throw ThemeMasterValidationException.For("assetKey", $"Unsupported theme asset '{assetKey}'.");
        }
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw ThemeMasterValidationException.For("file", "File is required.");
        }
        if (sizeBytes <= 0)
        {
            throw ThemeMasterValidationException.For("file", "File is required.");
        }
        if (sizeBytes > MaxAssetBytes)
        {
            throw ThemeMasterValidationException.For("file", "Theme asset must be 2 MB or smaller.");
        }
        if (!SupportedContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
        {
            throw ThemeMasterValidationException.For("file", "Only image files are allowed.");
        }
    }

    private async Task<bool> DuplicateThemeNameExistsAsync(Guid? currentId, string normalizedName, CancellationToken cancellationToken) =>
        await _repo.Themes.AnyAsync(x =>
            !x.IsDeleted &&
            x.NormalizedThemeName == normalizedName &&
            (!currentId.HasValue || x.Id != currentId.Value),
            cancellationToken);

    private async Task<Guid?> GetCurrentThemeIdAsync(CancellationToken cancellationToken) =>
        await _repo.CurrentThemeSelections
            .Where(x => x.Id == CurrentThemeSelectionId)
            .Select(x => (Guid?)x.ThemeId)
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<bool> IsCurrentThemeAsync(Guid id, CancellationToken cancellationToken) =>
        await _repo.CurrentThemeSelections.AnyAsync(x => x.Id == CurrentThemeSelectionId && x.ThemeId == id, cancellationToken);

    private CurrentThemeDto BuildCurrentTheme(Theme theme)
    {
        var settings = BuildSettingDtos(theme.Settings).ToDictionary(x => x.Key, x => x.Value, StringComparer.OrdinalIgnoreCase);
        var latestAssets = theme.Assets
            .GroupBy(x => x.AssetKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.OrderByDescending(asset => asset.CreatedOnUtc).First().PublicUrl, StringComparer.OrdinalIgnoreCase);

        string? value(string key) => settings.TryGetValue(key, out var setting) ? setting : DefinitionsByKey[key].DefaultValue;
        string? asset(string key)
        {
            if (latestAssets.TryGetValue(key, out var url)) return url;
            var setting = value(key);
            return string.IsNullOrWhiteSpace(setting) ? null : setting;
        }

        var cssVariables = BuildCssVariables(settings);
        var tileBackgrounds = BuildTileBackgrounds(settings, latestAssets);
        return new CurrentThemeDto
        {
            Id = theme.Id,
            ThemeName = theme.ThemeName,
            TitleText = value("branding.titleText") ?? "Atithi Suite",
            CssVariables = cssVariables,
            Assets = new ThemeCurrentAssetsDto
            {
                SiteLogoUrl = asset("site.logo"),
                SiteBackgroundImageUrl = asset("site.background.image"),
                FaviconUrl = asset("branding.favicon")
            },
            TileBackgrounds = tileBackgrounds
        };
    }

    private static CurrentThemeDto BuildDefaultCurrentTheme()
    {
        var settings = SettingDefinitions.ToDictionary(x => x.Key, x => x.DefaultValue, StringComparer.OrdinalIgnoreCase);
        return new CurrentThemeDto
        {
            ThemeName = "Default",
            TitleText = settings["branding.titleText"] ?? "Atithi Suite",
            CssVariables = BuildCssVariables(settings),
            Assets = new ThemeCurrentAssetsDto
            {
                SiteLogoUrl = settings["site.logo"],
                SiteBackgroundImageUrl = settings["site.background.image"],
                FaviconUrl = settings["branding.favicon"]
            },
            TileBackgrounds = BuildTileBackgrounds(settings, new Dictionary<string, string>())
        };
    }

    private static Dictionary<string, string> BuildCssVariables(IReadOnlyDictionary<string, string?> settings)
    {
        string get(string key) => settings.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value!
            : DefinitionsByKey[key].DefaultValue ?? string.Empty;
        var variables = new Dictionary<string, string>
        {
            ["--atithi-site-background-color"] = get("site.background.color"),
            ["--atithi-header-background-color"] = get("header.background.color"),
            ["--atithi-menu-background-color"] = get("menu.background.color"),
            ["--atithi-submenu-background-color"] = get("submenu.background.color"),
            ["--atithi-form-control-background-color"] = get("form.control.background.color"),
            ["--atithi-form-control-border-color"] = get("form.control.border.color"),
            ["--atithi-grid-header-background-color"] = get("grid.header.background.color"),
            ["--atithi-grid-footer-background-color"] = get("grid.footer.background.color"),
            ["--atithi-grid-row-background-color"] = get("grid.row.background.color"),
            ["--atithi-grid-row-alt-background-color"] = get("grid.rowAlternate.background.color"),
            ["--atithi-navy"] = get("header.background.color"),
            ["--amenity-navy"] = get("grid.header.background.color"),
            ["--amenity-row-gray"] = get("grid.row.background.color"),
            ["--amenity-row-gray-alt"] = get("grid.rowAlternate.background.color")
        };
        AddFontVariables(variables, "header", get("header.font"));
        AddFontVariables(variables, "menu", get("menu.font"));
        AddFontVariables(variables, "submenu", get("submenu.font"));
        AddFontVariables(variables, "form-header", get("form.header.font"));
        AddFontVariables(variables, "form-label", get("form.label.font"));
        AddFontVariables(variables, "form-control", get("form.control.font"));
        return variables;
    }

    private static void AddFontVariables(IDictionary<string, string> variables, string prefix, string value)
    {
        try
        {
            var font = JsonSerializer.Deserialize<ThemeFontSetting>(value, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new ThemeFontSetting();
            variables[$"--atithi-{prefix}-font-family"] = font.Family ?? "Raleway";
            variables[$"--atithi-{prefix}-font-size"] = $"{font.Size ?? "14"}px";
            variables[$"--atithi-{prefix}-font-weight"] = font.Weight ?? "400";
            variables[$"--atithi-{prefix}-font-color"] = font.Color ?? "#000000";
        }
        catch (JsonException)
        {
            variables[$"--atithi-{prefix}-font-family"] = "Raleway";
            variables[$"--atithi-{prefix}-font-size"] = "14px";
            variables[$"--atithi-{prefix}-font-weight"] = "400";
            variables[$"--atithi-{prefix}-font-color"] = "#000000";
        }
    }

    private static Dictionary<string, TileBackgroundDto> BuildTileBackgrounds(IReadOnlyDictionary<string, string?> settings, IReadOnlyDictionary<string, string> assets)
    {
        var result = new Dictionary<string, TileBackgroundDto>(StringComparer.OrdinalIgnoreCase);
        foreach (var definition in SettingDefinitions.Where(x => x.Type == "TileBackground"))
        {
            var name = definition.Key.Replace("tile.", string.Empty).Replace(".background", string.Empty);
            assets.TryGetValue(definition.Key, out var imageUrl);
            settings.TryGetValue(definition.Key, out var raw);
            result[name] = new TileBackgroundDto
            {
                Color = raw?.StartsWith('#') == true ? raw : definition.DefaultValue,
                ImageUrl = imageUrl ?? (raw?.StartsWith('#') == false ? raw : null)
            };
        }
        return result;
    }

    private static IQueryable<Theme> ApplySort(IQueryable<Theme> rows, string? sort) =>
        (sort?.Trim().ToLowerInvariant()) switch
        {
            "id" => rows.OrderBy(x => x.Id),
            "name" or "themename" => rows.OrderBy(x => x.ThemeName),
            "status" => rows.OrderBy(x => x.Status).ThenBy(x => x.ThemeName),
            "modified" or "modifiedonutc" => rows.OrderByDescending(x => x.ModifiedOnUtc ?? x.CreatedOnUtc),
            _ => rows.OrderBy(x => x.ThemeName)
        };

    private string GetAssetRootPath()
    {
        var configured = _config["ThemeAssets:RootPath"];
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return Path.IsPathRooted(configured) ? configured : Path.GetFullPath(configured);
        }

        return Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "theme-assets");
    }

    private string GetAssetPublicPath() => string.IsNullOrWhiteSpace(_config["ThemeAssets:RequestPath"])
        ? "/theme-assets"
        : _config["ThemeAssets:RequestPath"]!;

    private static string NormalizeThemeName(string value) => value.Trim().ToUpperInvariant();
    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NormalizeExtension(string extension, string contentType)
    {
        extension = extension.ToLowerInvariant();
        if (extension is ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".ico") return extension;
        return contentType.ToLowerInvariant() switch
        {
            "image/png" => ".png",
            "image/jpeg" or "image/jpg" => ".jpg",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            _ => ".ico"
        };
    }

    private static string NormalizeChoice(string? value, IReadOnlyCollection<string> allowed, string field)
    {
        var candidate = string.IsNullOrWhiteSpace(value) ? allowed.First() : value.Trim();
        var normalized = allowed.FirstOrDefault(x => x.Equals(candidate, StringComparison.OrdinalIgnoreCase));
        if (normalized is null)
        {
            throw ThemeMasterValidationException.For(field, $"{field} must be one of: {string.Join(", ", allowed)}.");
        }
        return normalized;
    }

    private static string FontGroup(string family, string size, string weight, string color) =>
        JsonSerializer.Serialize(new ThemeFontSetting(family, size, weight, color));

    [GeneratedRegex("^#(?:[0-9a-fA-F]{3}){1,2}$")]
    private static partial Regex HexColorRegex();

    [GeneratedRegex("[^a-zA-Z0-9_.-]")]
    private static partial Regex InvalidFileNameCharsRegex();

    private sealed record ThemeSettingDefinition(int Number, string Key, string Type, string Label, string Group, string? DefaultValue);

    private sealed record ThemeFontSetting(string? Family = "Raleway", string? Size = "14", string? Weight = "400", string? Color = "#000000");
}

public class ThemeMasterValidationException : Exception
{
    public ThemeMasterValidationException(Dictionary<string, string[]> errors, string message) : base(message) => Errors = errors;

    public Dictionary<string, string[]> Errors { get; }

    public static ThemeMasterValidationException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}

public sealed class ThemeMasterConflictException : ThemeMasterValidationException
{
    private ThemeMasterConflictException(Dictionary<string, string[]> errors, string message) : base(errors, message) { }

    public static new ThemeMasterConflictException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}
