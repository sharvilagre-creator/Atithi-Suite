using AtithiSuite.API.Tests.IdentityAccess;
using Xunit;

namespace AtithiSuite.API.Tests.Housekeeping;

public sealed class LinenLaundrySqlScriptTests
{
    [Fact]
    public void Script_creates_linen_stock_tables_and_posting_procedure()
    {
        var sql = File.ReadAllText(SqlPath());

        string[] requiredObjects =
        [
            "dbo.LinenItemCategories",
            "dbo.LinenItems",
            "dbo.LinenLocations",
            "dbo.LinenStockBalances",
            "dbo.LinenStockTransactionHeaders",
            "dbo.LinenStockTransactionLines",
            "dbo.DirtyLinenCollections",
            "dbo.LaundryOutwards",
            "dbo.LaundryInwards",
            "dbo.LinenIssues",
            "dbo.LinenDamageLosses",
            "dbo.LinenStockAdjustments",
            "dbo.LinenStockPostingLineType",
            "dbo.sp_LinenStock_PostTransaction"
        ];

        foreach (var requiredObject in requiredObjects)
        {
            Assert.Contains(requiredObject, sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Script_seeds_linen_permissions_and_role_grants()
    {
        var sql = File.ReadAllText(SqlPath());

        string[] permissions =
        [
            "linen.dashboard.view",
            "linen.item.manage",
            "linen.location.manage",
            "linen.stock.adjust",
            "linen.dirty-collection.post",
            "linen.laundry-outward.post",
            "linen.laundry-inward.post",
            "linen.issue.post",
            "linen.damage-loss.approve",
            "linen.damage-loss.create-guest-charge",
            "linen.report.view"
        ];

        foreach (var permission in permissions)
        {
            Assert.Contains(permission, sql, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("HOUSEKEEPING_STAFF", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("N'HOUSEKEEPING_STAFF', N'linen.dashboard.view'", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("N'HOUSEKEEPING_SUPERVISOR', N'linen.stock.adjust'", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("N'ACCOUNTANT', N'linen.laundry-inward.view'", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("N'GENERAL_MANAGER', N'linen.damage-loss.approve'", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("INSERT INTO dbo.RolePermissions", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Script_seeds_linen_number_sequences()
    {
        var sql = File.ReadAllText(SqlPath());

        string[] sequenceTypes =
        [
            "LINEN_ITEM",
            "LINEN_COLLECTION",
            "LAUNDRY_OUTWARD",
            "LAUNDRY_INWARD",
            "LINEN_ISSUE",
            "LINEN_DAMAGE",
            "LINEN_ADJUSTMENT",
            "LINEN_STOCK_TXN"
        ];

        foreach (var sequenceType in sequenceTypes)
        {
            Assert.Contains(sequenceType, sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Script_seeds_standard_linen_master_values()
    {
        var sql = File.ReadAllText(SqlPath());

        string[] seedTokens =
        [
            "@StandardLinenCategories",
            "@StandardLinenItems",
            "@StandardLinenLocations",
            "@StandardLaundryProviders",
            "@StandardMainStorePars",
            "N'BEDDING'",
            "N'BATH'",
            "N'FNB'",
            "N'BED-SHEET-Q'",
            "N'PILLOW-COVER'",
            "N'BATH-TOWEL'",
            "N'TABLE-NAPKIN'",
            "N'MAIN-LINEN'",
            "N'DIRTY-LINEN'",
            "N'INHOUSE-LAUNDRY'",
            "N'Preferred External Laundry'",
            "INSERT INTO dbo.LinenParLevels"
        ];

        foreach (var token in seedTokens)
        {
            Assert.Contains(token, sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Standard_linen_seed_is_idempotent_and_hotel_scoped()
    {
        var sql = File.ReadAllText(SqlPath());

        Assert.Contains("WHERE COALESCE(h.IsDeleted, 0) = 0", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("existing.HotelId = h.HotelId", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("existing.CategoryCode = seed.CategoryCode", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("existing.ItemCode = seed.ItemCode", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("existing.LocationCode = seed.LocationCode", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("existing.ProviderName = seed.ProviderName", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("existing.LinenLocationId = location.LinenLocationId", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("existing.LinenItemId = item.LinenItemId", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static string SqlPath() =>
        IdentityAccessTestPaths.Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Housekeeping", "linen-laundry-management.sql");
}
