namespace AtithiSuite.Core.Entities;

public class Theme
{
    public Guid Id { get; set; }
    public string ThemeName { get; set; } = string.Empty;
    public string NormalizedThemeName { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }

    public ICollection<ThemeSetting> Settings { get; set; } = new List<ThemeSetting>();
    public ICollection<ThemeVisualAsset> Assets { get; set; } = new List<ThemeVisualAsset>();
}

public class ThemeSetting
{
    public Guid Id { get; set; }
    public Guid ThemeId { get; set; }
    public string SettingKey { get; set; } = string.Empty;
    public string SettingType { get; set; } = string.Empty;
    public string? SettingValue { get; set; }
    public int DisplayOrder { get; set; }
    public string GroupName { get; set; } = string.Empty;

    public Theme? Theme { get; set; }
}

public class ThemeVisualAsset
{
    public Guid Id { get; set; }
    public Guid ThemeId { get; set; }
    public string AssetKey { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string PublicUrl { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime CreatedOnUtc { get; set; }

    public Theme? Theme { get; set; }
}

public class CurrentThemeSelection
{
    public int Id { get; set; }
    public Guid ThemeId { get; set; }
    public Guid? SelectedBy { get; set; }
    public DateTime SelectedOnUtc { get; set; }

    public Theme? Theme { get; set; }
}
