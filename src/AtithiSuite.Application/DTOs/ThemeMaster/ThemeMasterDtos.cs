namespace AtithiSuite.Application.DTOs.ThemeMaster;

public sealed class ThemeListQuery
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public int Page { get; set; } = 1;
    public int? PageSize { get; set; }
    public int Size { get; set; } = 20;
    public string? Sort { get; set; }
}

public sealed class ThemePagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int Size { get; set; }
    public int PageSize { get; set; }
}

public class ThemeListItemDto
{
    public Guid Id { get; set; }
    public string ThemeName { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public bool IsCurrent { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
}

public sealed class ThemeDetailDto : ThemeListItemDto
{
    public IReadOnlyList<ThemeSettingDto> Settings { get; set; } = [];
    public IReadOnlyList<ThemeAssetDto> Assets { get; set; } = [];
}

public sealed class UpsertThemeRequest
{
    public string? ThemeName { get; set; }
    public string? Status { get; set; } = "Active";
    public IReadOnlyList<ThemeSettingValueDto>? Settings { get; set; }
}

public sealed class ThemeStatusRequest
{
    public string? Status { get; set; }
}

public sealed class ThemeSettingValueDto
{
    public string Key { get; set; } = string.Empty;
    public string? Value { get; set; }
}

public sealed class ThemeSettingDto
{
    public string Key { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? Value { get; set; }
    public string Label { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
}

public class ThemeAssetDto
{
    public string Key { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string PublicUrl { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
}

public sealed class ThemeAssetUploadResultDto : ThemeAssetDto;

public sealed class ThemeLookupsDto
{
    public IReadOnlyList<string> Statuses { get; set; } = [];
    public IReadOnlyList<string> FontFamilies { get; set; } = [];
    public IReadOnlyList<string> FontWeights { get; set; } = [];
    public IReadOnlyList<string> FontSizes { get; set; } = [];
    public IReadOnlyList<ThemeSettingGuidanceDto> SettingGuidance { get; set; } = [];
}

public sealed class ThemeSettingGuidanceDto
{
    public int Number { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? DefaultValue { get; set; }
}

public sealed class CurrentThemeDto
{
    public Guid? Id { get; set; }
    public string ThemeName { get; set; } = "Default";
    public string TitleText { get; set; } = "Atithi Suite";
    public Dictionary<string, string> CssVariables { get; set; } = [];
    public ThemeCurrentAssetsDto Assets { get; set; } = new();
    public Dictionary<string, TileBackgroundDto> TileBackgrounds { get; set; } = [];
}

public sealed class ThemeCurrentAssetsDto
{
    public string? SiteLogoUrl { get; set; }
    public string? SiteBackgroundImageUrl { get; set; }
    public string? FaviconUrl { get; set; }
}

public sealed class TileBackgroundDto
{
    public string? Color { get; set; }
    public string? ImageUrl { get; set; }
}

public sealed class ThemeErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string[]> Errors { get; set; } = [];
}
