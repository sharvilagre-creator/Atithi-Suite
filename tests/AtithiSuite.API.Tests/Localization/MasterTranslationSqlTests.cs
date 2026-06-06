using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class MasterTranslationSqlTests
{
    [Fact]
    public void Localization_schema_enforces_unique_entity_language_translations()
    {
        var sql = File.ReadAllText(LocalizationSqlPath());

        string[] indexes =
        [
            "UX_RoomTypeTranslations_RoomType_Language",
            "UX_AmenityTranslations_Amenity_Language",
            "UX_MealPlanTranslations_MealPlan_Language",
            "UX_RatePlanTranslations_RatePlan_Language",
            "UX_CancellationPolicyTranslations_Policy_Language",
            "UX_ChargeTypeTranslations_ChargeType_Language",
            "UX_HotelContentTranslations_Hotel_Language",
            "UX_EntityTranslations"
        ];

        foreach (var index in indexes)
        {
            Assert.Contains(index, sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Localization_schema_uses_unicode_columns_for_translated_text()
    {
        var sql = File.ReadAllText(LocalizationSqlPath());

        Assert.Contains("RoomTypeName NVARCHAR(150)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AmenityName NVARCHAR(150)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("MealPlanName NVARCHAR(150)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RatePlanName NVARCHAR(150)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("TermsText NVARCHAR(MAX)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DisplayName NVARCHAR(200)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("TranslatedValue NVARCHAR(MAX)", sql, StringComparison.OrdinalIgnoreCase);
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
