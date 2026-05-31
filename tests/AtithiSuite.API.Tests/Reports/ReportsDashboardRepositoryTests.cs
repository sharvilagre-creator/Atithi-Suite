using Xunit;

namespace AtithiSuite.API.Tests.Reports;

public sealed class ReportsDashboardRepositoryTests
{
    private static readonly string RepositorySource = File.ReadAllText(FindRepositorySource());

    [Theory]
    [InlineData("dbo.sp_Dashboard_Management")]
    [InlineData("dbo.sp_Dashboard_FrontDesk")]
    [InlineData("dbo.sp_Dashboard_Revenue")]
    [InlineData("dbo.sp_Dashboard_HousekeepingSummary")]
    [InlineData("dbo.sp_Dashboard_MaintenanceSummary")]
    [InlineData("dbo.sp_Report_AggregateDailyHotelStatistics")]
    [InlineData("dbo.sp_Report_GetDefinitions")]
    [InlineData("dbo.sp_Report_Execute")]
    [InlineData("dbo.sp_Report_CreateExportHistory")]
    [InlineData("dbo.sp_PlannerOverlays_Get")]
    public void Repository_UsesStoredProcedures(string storedProcedureName)
    {
        Assert.Contains(storedProcedureName, RepositorySource);
    }

    [Fact]
    public void Repository_UsesStoredProcedureCommandTypeForEveryCall()
    {
        var procedureReferences = CountOccurrences(RepositorySource, "dbo.sp_");
        var commandTypeReferences = CountOccurrences(RepositorySource, "commandType: CommandType.StoredProcedure");

        Assert.Equal(procedureReferences, commandTypeReferences);
    }

    [Fact]
    public void Repository_MapsReportRowsToCamelCaseDictionaries()
    {
        Assert.Contains("dynamicRows.Select(ToDictionary).ToList()", RepositorySource);
        Assert.Contains("ToCamelCase(pair.Key)", RepositorySource);
        Assert.Contains("char.ToLowerInvariant(value[0]) + value[1..]", RepositorySource);
    }

    [Fact]
    public void Repository_FiltersReportsAgainstDemandCalendarDates()
    {
        Assert.Contains("ResolveDemandCalendarScopeAsync", RepositorySource);
        Assert.Contains("FilterReportRows", RepositorySource);
        Assert.Contains("scope.Dates.Contains", RepositorySource);
        Assert.Contains("DemandWarnings", RepositorySource);
    }

    private static int CountOccurrences(string value, string pattern) =>
        value.Split(pattern, StringSplitOptions.None).Length - 1;

    private static string FindRepositorySource()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "src",
                "AtithiSuite.Infrastructure",
                "Repositories",
                "ReportsDashboardRepository.cs");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("Could not locate ReportsDashboardRepository.cs from the test output directory.");
    }
}
