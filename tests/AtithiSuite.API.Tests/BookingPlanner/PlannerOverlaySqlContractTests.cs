using Xunit;

namespace AtithiSuite.API.Tests.BookingPlanner;

public sealed class PlannerOverlaySqlContractTests
{
    [Fact]
    public void SqlArtifact_DefinesDemandCalendarTablesAndPlannerOverlayProcedure()
    {
        var sql = File.ReadAllText(FindSourceFile(
            "src",
            "AtithiSuite.Infrastructure",
            "Persistence",
            "Sql",
            "BookingPlanner",
            "holiday-season-overlays.sql"));

        Assert.Contains("CREATE TABLE dbo.HolidayCalendars", sql);
        Assert.Contains("CREATE TABLE dbo.HolidayCalendarItems", sql);
        Assert.Contains("CREATE TABLE dbo.HotelHolidayCalendarMappings", sql);
        Assert.Contains("CREATE TABLE dbo.Seasons", sql);
        Assert.Contains("CREATE TABLE dbo.SeasonDateRanges", sql);
        Assert.Contains("CREATE TABLE dbo.SeasonRateRules", sql);
        Assert.Contains("CREATE TABLE dbo.HolidayImportBatches", sql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_PlannerOverlays_Get", sql);
        Assert.Contains("mapping.ApplyToPlanner = 1", sql);
        Assert.Contains("item.ReviewStatus = N'Confirmed'", sql);
        Assert.Contains("IX_HolidayCalendarItems_Date", sql);
        Assert.Contains("IX_SeasonDateRanges_Date", sql);
        Assert.DoesNotContain(") rule", sql);
        Assert.Contains(") rateRule", sql);
        Assert.Contains(") overlays", sql);
        Assert.Contains("ORDER BY COALESCE(overlays.[Date], overlays.FromDate)", sql);
    }

    private static string FindSourceFile(params string[] parts)
    {
        var current = Directory.GetCurrentDirectory();
        while (!string.IsNullOrEmpty(current))
        {
            var candidate = Path.Combine(new[] { current }.Concat(parts).ToArray());
            if (File.Exists(candidate)) return candidate;
            current = Directory.GetParent(current)?.FullName ?? string.Empty;
        }

        throw new FileNotFoundException($"Could not locate {Path.Combine(parts)}");
    }
}
