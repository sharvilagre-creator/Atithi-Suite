using System.Reflection;
using AtithiSuite.API.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.BookingPlanner;

public sealed class BookingPlannerApiTests
{
    [Fact]
    public void Controller_ExposesPlannerSummaryRoutesAndRoleAuthorization()
    {
        var authorize = typeof(BookingPlannerController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorize);
        Assert.Equal("Admin,Manager,Staff", authorize!.Roles);
        Assert.Equal("/api/v1/hotels/{hotelId:guid}/booking-planner", RouteFor(nameof(BookingPlannerController.GetPlanner)));
        Assert.Equal("/api/v1/hotels/{hotelId:guid}/booking-summary/day", RouteFor(nameof(BookingPlannerController.GetDaySummary)));
        Assert.Equal("/api/v1/hotels/{hotelId:guid}/booking-summary/month", RouteFor(nameof(BookingPlannerController.GetMonthSummary)));
    }

    [Fact]
    public void StoredProcedure_UsesOverlapFiltersAndReturnsPlannerResultSets()
    {
        var sql = File.ReadAllText(FindSourceFile(
            "src",
            "AtithiSuite.Infrastructure",
            "Persistence",
            "Sql",
            "BookingPlanner",
            "booking-planner-stored-procedures.sql"));

        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_Get", sql);
        Assert.Contains("b.CheckInDate <= @ToDate", sql);
        Assert.Contains("b.CheckoutDate > @FromDate", sql);
        Assert.Contains("SELECT * FROM #PlannerRooms", sql);
        Assert.Contains("SELECT * FROM #PlannerBookings", sql);
        Assert.Contains("SELECT * FROM #PlannerBlocks WHERE BlockType IN", sql);
        Assert.Contains("SELECT * FROM #PlannerBlocks WHERE BlockType <>", sql);
        Assert.Contains("SELECT * FROM #DailySummaries", sql);
        Assert.Contains("BuildingName", sql);
        Assert.Contains("CanAssign", sql);
    }

    [Fact]
    public void Repository_UsesDapperQueryMultipleAndStoredProcedureCommandType()
    {
        var source = File.ReadAllText(FindSourceFile(
            "src",
            "AtithiSuite.Infrastructure",
            "Repositories",
            "BookingPlannerRepository.cs"));

        Assert.Contains("QueryMultipleAsync", source);
        Assert.Contains("\"dbo.sp_BookingPlanner_Get\"", source);
        Assert.Contains("commandType: CommandType.StoredProcedure", source);
        Assert.Contains("ReadAsync<BookingPlannerRoomRecord>", source);
        Assert.Contains("ReadAsync<BookingPlannerBookingRecord>", source);
        Assert.Contains("ReadAsync<BookingPlannerBlockRecord>", source);
        Assert.Contains("ReadAsync<BookingPlannerDailySummaryRecord>", source);
        Assert.Contains("ReadFirstOrDefaultAsync<BookingPlannerSummaryRecord>", source);
    }

    private static string? RouteFor(string methodName) =>
        typeof(BookingPlannerController)
            .GetMethod(methodName)
            ?.GetCustomAttribute<HttpGetAttribute>()
            ?.Template;

    private static string FindSourceFile(params string[] parts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine([directory.FullName, .. parts]);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Could not locate {Path.Combine(parts)} from the test output directory.");
    }
}
