using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerWebsiteMobileSqlTests
{
    [Fact]
    public void CustomerWebsiteMobileSql_IsAdditiveAndIdempotent()
    {
        var sql = Sql();

        var additiveObjects = new[]
        {
            "IF OBJECT_ID(N'dbo.CustomerAccounts', N'U') IS NULL",
            "IF OBJECT_ID(N'dbo.CustomerOtpRequests', N'U') IS NULL",
            "IF OBJECT_ID(N'dbo.CustomerSessions', N'U') IS NULL",
            "IF OBJECT_ID(N'dbo.ApiIdempotencyKeys', N'U') IS NULL",
            "IF OBJECT_ID(N'dbo.UserNotificationDevices', N'U') IS NULL",
            "IF OBJECT_ID(N'dbo.CustomerReviews', N'U') IS NULL",
            "IF OBJECT_ID(N'dbo.BookingHolds', N'U') IS NULL",
            "IF OBJECT_ID(N'dbo.CustomerPaymentSessions', N'U') IS NULL",
            "COL_LENGTH('dbo.GuestDocuments', 'FileStoragePath') IS NULL"
        };

        foreach (var item in additiveObjects)
        {
            Assert.Contains(item, sql, StringComparison.OrdinalIgnoreCase);
        }

        Assert.DoesNotContain("DROP TABLE", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("TRUNCATE TABLE", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CustomerWebsiteMobileSql_CoversIndexesForQueryPlansAndHoldExpiry()
    {
        var sql = Sql();
        var requiredIndexes = new[]
        {
            "IX_CustomerAccounts_Mobile",
            "IX_CustomerAccounts_Email",
            "IX_CustomerOtpRequests_TargetPurpose",
            "UX_ApiIdempotencyKeys_KeyEndpoint",
            "IX_ApiIdempotencyKeys_Expiry",
            "IX_ApiIdempotencyKeys_AccountEndpoint",
            "IX_BookingHolds_Expiry",
            "IX_BookingHolds_BookingActive",
            "IX_CustomerPaymentSessions_Booking",
            "IX_CustomerPaymentSessions_Expiry",
            "UX_CustomerPaymentSessions_Idempotency",
            "IX_Bookings_CustomerApi_HoldExpiry",
            "IX_Bookings_CustomerApi_Customer",
            "IX_Bookings_CustomerApi_Number",
            "IX_Bookings_CustomerApi_CancellationState",
            "IX_GuestDocuments_CustomerApi_PrivateStorage",
            "IX_UserNotificationDevices_DeviceId",
            "IX_InAppNotifications_CustomerApi_UserCreated"
        };

        foreach (var index in requiredIndexes)
        {
            Assert.Contains(index, sql, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("RoomInventories ri WITH (UPDLOCK, HOLDLOCK)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ri.BookedRooms - rl.NumberOfRooms", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Room" + "Availability", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("HoldExpiresOnUtc <= @UtcNow", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CustomerWebsiteMobileSql_CoversIdempotencyConstraintsAndRetention()
    {
        var sql = Sql();

        Assert.Contains("CREATE UNIQUE INDEX UX_ApiIdempotencyKeys_KeyEndpoint", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RequestHash NVARCHAR(128) NOT NULL", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ResponseStatusCode INT NULL", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ResponseBody NVARCHAR(MAX) NULL", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ExpiresOnUtc DATETIME2(7) NOT NULL", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DELETE FROM dbo.ApiIdempotencyKeys", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WHERE ExpiresOnUtc <= SYSUTCDATETIME()", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UX_CustomerPaymentSessions_Idempotency", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WHERE IdempotencyKey IS NOT NULL", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CustomerWebsiteMobileSql_CoversPrivateDocumentMetadataAndMasking()
    {
        var sql = Sql();

        foreach (var column in new[] { "ContentType", "FileSizeInBytes", "FileStoragePath", "FileName", "FileUrl" })
        {
            Assert.Contains($"COL_LENGTH('dbo.GuestDocuments', '{column}')", sql, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("FileStoragePath", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FileUrl", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_CustomerApi_Document_AddIdProof", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_CustomerApi_Document_DeleteOwned", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CONCAT(COALESCE(dt.DocumentTypeName, 'Document'), ' ending ', RIGHT(gd.DocumentNumber, 4))", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RIGHT(gd.DocumentNumber, 4)", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CustomerWebsiteMobileSql_CoversMobileDeviceTokenUniquenessAndOwnedNotifications()
    {
        var sql = Sql();

        Assert.Contains("CREATE UNIQUE INDEX UX_UserNotificationDevices_Token", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DeviceToken", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_CustomerApi_MobileDevice_Upsert", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WITH (UPDLOCK, HOLDLOCK)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_CustomerApi_Notifications_List", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_CustomerApi_Notifications_MarkReadOwned", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@UserId UNIQUEIDENTIFIER", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WHERE UserId = @UserId", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static string Sql() => File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Customer", "customer-website-mobile-api.sql"));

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
