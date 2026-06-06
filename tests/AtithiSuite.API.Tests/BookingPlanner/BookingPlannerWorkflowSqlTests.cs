using AtithiSuite.Infrastructure.Repositories;
using Xunit;

namespace AtithiSuite.API.Tests.BookingPlanner;

public sealed class BookingPlannerWorkflowSqlTests
{
    [Fact]
    public void MoveProcedures_ValidateReadinessOverlapPolicyAndAuditInsideTransactions()
    {
        var sql = MutationSql();

        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_MovePreview", sql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_Move", sql);
        Assert.Contains("Booking does not belong to the selected hotel.", sql);
        Assert.Contains("Different room type move requires the room-type change workflow.", sql);
        Assert.Contains("EXEC dbo.sp_BookingPlanner_Resize", sql);
        Assert.Contains("@BookingRowVersion VARBINARY(8)", sql);
        Assert.Contains("RowVersion <> @BookingRowVersion", sql);
        Assert.Contains("OperationalStatus", sql);
        Assert.Contains("HousekeepingStatus", sql);
        Assert.Contains("MaintenanceStatus", sql);
        Assert.Contains("AssignedFromDate < @NewCheckoutDate", sql);
        Assert.Contains("AssignedToDate > @NewCheckInDate", sql);
        Assert.Contains("HotelOperationalSettings", sql);
        Assert.Contains("Stay does not satisfy hotel minimum booking nights.", sql);
        Assert.Contains("BEGIN TRANSACTION", sql);
        Assert.Contains("ROLLBACK TRANSACTION", sql);
        Assert.Contains("N'DragMove'", sql);
        Assert.Contains("BookingPlannerActionLogs", sql);
    }

    [Fact]
    public void ResizeProcedures_ProtectInventoryStayPolicyPaymentAndAuditRules()
    {
        var sql = MutationSql();

        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_ResizePreview", sql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_Resize", sql);
        Assert.Contains("@HotelId UNIQUEIDENTIFIER", sql);
        Assert.Contains("Booking does not belong to the selected hotel.", sql);
        Assert.Contains("Checked-in shorten stay must use early checkout.", sql);
        Assert.Contains("HotelOperationalSettings", sql);
        Assert.Contains("Stay exceeds hotel maximum booking nights.", sql);
        Assert.Contains("Inventory is not available for the resized dates.", sql);
        Assert.Contains("UPDATE ri WITH (UPDLOCK, HOLDLOCK)", sql);
        Assert.Contains("Failed to release inventory for removed dates.", sql);
        Assert.Contains("Failed to reserve inventory for added dates.", sql);
        Assert.Contains("Rate calendar is missing or stopped for one or more added dates.", sql);
        Assert.Contains("DELETE dbo.BookingDailyRates", sql);
        Assert.Contains("INSERT INTO dbo.BookingDailyRates", sql);
        Assert.Contains("UPDATE dbo.BookingRoomLines", sql);
        Assert.Contains("BalanceAmount = @NewBalanceAmount", sql);
        Assert.Contains("RefundDueAmount = @NewRefundDueAmount", sql);
        Assert.Contains("PaymentStatus = @NewPaymentStatus", sql);
        Assert.Contains("BookingModificationHistory", sql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_ModificationHistory", sql);
        Assert.Contains("ModifiedByName", sql);
        Assert.Contains("N'Resize'", sql);
        Assert.Contains("BookingPlannerActionLogs", sql);
    }

    [Fact]
    public void SplitMergeProcedures_UseSegmentMetadataAdjacencyRoomTypeAndAuditRules()
    {
        var sql = MutationSql();

        Assert.Contains("ParentAssignmentId", sql);
        Assert.Contains("SplitGroupId", sql);
        Assert.Contains("SegmentNumber", sql);
        Assert.Contains("IsSplitSegment", sql);
        Assert.Contains("IX_BookingRoomAssignments_SplitGroup", sql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_RoomSplitPreview", sql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_RoomSplit", sql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_RoomMergePreview", sql);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_RoomMerge", sql);
        Assert.Contains("a.HotelId = @HotelId", sql);
        Assert.Contains("b.HotelId = @HotelId", sql);
        Assert.Contains("Different room type split requires manager-approved price preview.", sql);
        Assert.Contains("RoomMoveHistories", sql);
        Assert.Contains("Selected room segments are not adjacent.", sql);
        Assert.Contains("Selected room segments have incompatible room types.", sql);
        Assert.Contains("AssignmentStatus = N'Changed'", sql);
        Assert.Contains("N'SplitRoom'", sql);
        Assert.Contains("N'MergeRoom'", sql);
        Assert.Contains("BookingPlannerActionLogs", sql);
    }

    [Fact]
    public void ApplyProcedures_WriteModificationHistoryForEveryPlannerWorkflow()
    {
        var sql = MutationSql();

        Assert.Equal(4, CountOccurrences(sql, "INSERT INTO dbo.BookingModificationHistory"));
        Assert.Contains("VALUES (@HotelId, @BookingId, N'DragMove'", sql);
        Assert.Contains("VALUES (@HotelId, @BookingId, N'Resize'", sql);
        Assert.Contains("N'SplitRoom'", sql);
        Assert.Contains("N'MergeRoom'", sql);
    }

    [Fact]
    public void PreviewAndApplyProcedures_CheckRowVersionForConcurrency()
    {
        var sql = MutationSql();

        Assert.True(CountOccurrences(sql, "RowVersion <> @BookingRowVersion") >= 8);
        Assert.True(CountOccurrences(sql, "Booking was changed by another user. Refresh the room rack and try again.") >= 8);
    }

    [Fact]
    public void RepositoryWrapsPlannerSqlConflictsForHttp409()
    {
        var source = File.ReadAllText(FindSourceFile("src", "AtithiSuite.Infrastructure", "Repositories", "BookingPlannerRepository.cs"));

        Assert.Contains("catch (SqlException ex) when (IsPlannerConflict(ex))", source);
        Assert.Contains("throw new BookingPlannerConflictException", source);
        Assert.Contains("exception.Number is >= 51000 and <= 51399", source);
    }

    [Fact]
    public void InfrastructureProject_EmbedsPlannerDeploymentSqlResources()
    {
        var resources = typeof(BookingPlannerRepository).Assembly.GetManifestResourceNames().ToHashSet(StringComparer.Ordinal);

        Assert.Contains("AtithiSuite.Infrastructure.Persistence.Sql.BookingPlanner.advanced-booking-planner-mutations.sql", resources);
        Assert.Contains("AtithiSuite.Infrastructure.Persistence.Sql.BookingPlanner.booking-planner-stored-procedures.sql", resources);
        Assert.Contains("AtithiSuite.Infrastructure.Persistence.Sql.IdentityAccess.identity-access-module.sql", resources);
    }

    private static string MutationSql() => File.ReadAllText(FindSourceFile(
        "src",
        "AtithiSuite.Infrastructure",
        "Persistence",
        "Sql",
        "BookingPlanner",
        "advanced-booking-planner-mutations.sql"));

    private static int CountOccurrences(string source, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = source.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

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
