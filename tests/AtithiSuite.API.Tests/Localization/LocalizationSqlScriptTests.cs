using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class LocalizationSqlScriptTests
{
    [Fact]
    public void Migration_creates_required_localization_tables_and_constraints()
    {
        var sql = File.ReadAllText(LocalizationSqlPath());

        string[] requiredTables =
        [
            "dbo.Languages",
            "dbo.UserLanguagePreferences",
            "dbo.CustomerLanguagePreferences",
            "dbo.MenuTranslations",
            "dbo.RoomTypeTranslations",
            "dbo.AmenityTranslations",
            "dbo.MealPlanTranslations",
            "dbo.RatePlanTranslations",
            "dbo.CancellationPolicyTranslations",
            "dbo.ChargeTypeTranslations",
            "dbo.HotelContentTranslations",
            "dbo.EntityTranslations",
            "dbo.MissingTranslationLogs"
        ];

        foreach (var table in requiredTables)
        {
            Assert.Contains(table, sql, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("LanguageCode NVARCHAR(10)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FK_Invoices_Languages", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UX_NotificationTemplates_Global_Code_Channel_Language", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UX_NotificationTemplates_Hotel_Code_Channel_Language", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("IX_MissingTranslationLogs_Language_Key", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UX_UserLanguagePreferences_User", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UX_CustomerLanguagePreferences_Customer", sql, StringComparison.OrdinalIgnoreCase);

        string[] requiredTranslationIndexes =
        [
            "UX_MenuTranslations_Menu_Language",
            "UX_RoomTypeTranslations_RoomType_Language",
            "UX_AmenityTranslations_Amenity_Language",
            "UX_MealPlanTranslations_MealPlan_Language",
            "UX_RatePlanTranslations_RatePlan_Language",
            "UX_CancellationPolicyTranslations_Policy_Language",
            "UX_ChargeTypeTranslations_ChargeType_Language",
            "UX_HotelContentTranslations_Hotel_Language",
            "UX_EntityTranslations"
        ];

        foreach (var indexName in requiredTranslationIndexes)
        {
            Assert.Contains(indexName, sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Migration_exposes_localization_stored_procedures()
    {
        var sql = File.ReadAllText(LocalizationSqlPath());

        string[] requiredProcedures =
        [
            "sp_Localization_Languages_List",
            "sp_Localization_UserLanguagePreference_Get",
            "sp_Localization_UserLanguagePreference_Save",
            "sp_Localization_CustomerLanguagePreference_Get",
            "sp_Localization_CustomerLanguagePreference_Save",
            "sp_Localization_MissingTranslationLog_Insert",
            "sp_Localization_MissingTranslationLog_List",
            "sp_Localization_EntityTranslation_Get",
            "sp_Localization_EntityTranslation_Save",
            "sp_Localization_MenuTranslations_List",
            "sp_Localization_MenuTranslation_Save",
            "sp_Localization_RoomTypeTranslation_Get",
            "sp_Localization_RoomTypeTranslation_Save",
            "sp_Localization_AmenityTranslation_Get",
            "sp_Localization_AmenityTranslation_Save",
            "sp_Localization_MealPlanTranslation_Get",
            "sp_Localization_MealPlanTranslation_Save",
            "sp_Localization_RatePlanTranslation_Get",
            "sp_Localization_RatePlanTranslation_Save",
            "sp_Localization_CancellationPolicyTranslation_Get",
            "sp_Localization_CancellationPolicyTranslation_Save",
            "sp_Localization_ChargeTypeTranslation_Get",
            "sp_Localization_ChargeTypeTranslation_Save",
            "sp_Localization_HotelContentTranslation_Get",
            "sp_Localization_HotelContentTranslation_Save"
        ];

        foreach (var procedure in requiredProcedures)
        {
            Assert.Contains($"PROCEDURE dbo.{procedure}", sql, StringComparison.OrdinalIgnoreCase);
        }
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
