using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class LocalizationRepositoryTests
{
    [Fact]
    public void Master_translation_procedures_apply_english_fallback_metadata()
    {
        var sql = File.ReadAllText(LocalizationSqlPath());

        string[] translatedTables =
        [
            "RoomTypeTranslations",
            "AmenityTranslations",
            "MealPlanTranslations",
            "RatePlanTranslations",
            "CancellationPolicyTranslations",
            "ChargeTypeTranslations",
            "HotelContentTranslations"
        ];

        foreach (var table in translatedTables)
        {
            Assert.Contains(table, sql, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("CASE WHEN t.Id IS NULL THEN N'en-IN' ELSE @LanguageCode END AS LanguageCode", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("TranslationFallbackUsed", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("COALESCE(NULLIF(t.RoomTypeName", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("COALESCE(NULLIF(t.AmenityName", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("COALESCE(NULLIF(t.RatePlanName", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("COALESCE(NULLIF(t.DisplayName", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Generic_entity_translation_repository_uses_unique_entity_language_key()
    {
        var sql = File.ReadAllText(LocalizationSqlPath());

        Assert.Contains("CREATE UNIQUE INDEX UX_EntityTranslations", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("EntityType, EntityId, FieldName, LanguageCode", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_Localization_EntityTranslation_Save", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static string LocalizationSqlPath() =>
        Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Localization", "localization-tables.sql");

    private static string Source(params string[] parts) => Path.Combine([RepoRoot(), .. parts]);

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Unable to locate repository root.");
    }
}
