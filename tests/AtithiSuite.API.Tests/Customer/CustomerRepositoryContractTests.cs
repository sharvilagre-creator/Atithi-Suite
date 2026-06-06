using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerRepositoryContractTests
{
    [Fact]
    public void CustomerBookingRepositoryContract_CoversCustomerWebsiteAndMobileFoundation()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.Core", "Interfaces", "ICustomerBookingRepository.cs"));

        var requiredContracts = new[]
        {
            "SearchPublicHotelsAsync",
            "GetPublicHotelRoomsAsync",
            "GetOrCreateCustomerAccountAsync",
            "CreateCustomerOtpAsync",
            "GetCustomerOtpAsync",
            "MarkCustomerOtpAttemptAsync",
            "CreateCustomerSessionAsync",
            "GetCustomerSessionAsync",
            "RevokeCustomerSessionAsync",
            "TryCreateApiIdempotencyKeyAsync",
            "GetApiIdempotencyKeyAsync",
            "CompleteApiIdempotencyKeyAsync",
            "UpsertMobileDeviceAsync",
            "ListNotificationsAsync",
            "MarkNotificationReadAsync",
            "SubmitReviewAsync"
        };

        foreach (var contract in requiredContracts)
        {
            Assert.Contains(contract, source, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void CustomerWebsiteMobileSql_CoversBookingCreationLookupAndIdempotencyObjects()
    {
        var sql = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Customer", "customer-website-mobile-api.sql"));

        var requiredObjects = new[]
        {
            "IX_CustomerAccounts_CustomerGuest",
            "IX_ApiIdempotencyKeys_AccountEndpoint",
            "IX_BookingSources_CustomerApi_Public",
            "sp_CustomerApi_BookingSource_GetPublic",
            "sp_CustomerApi_Profile_Lookup",
            "sp_CustomerApi_Idempotency_TryCreate",
            "sp_CustomerApi_Idempotency_Get",
            "sp_CustomerApi_Idempotency_Complete",
            "IX_BookingHolds_BookingActive",
            "IX_CustomerPaymentSessions_Expiry",
            "UX_CustomerPaymentSessions_Idempotency",
            "IX_Bookings_CustomerApi_HoldExpiry",
            "sp_CustomerApi_PaymentSession_CreateOrReplay",
            "sp_CustomerApi_PaymentSession_Succeed",
            "sp_CustomerApi_PaymentSession_Fail",
            "sp_CustomerApi_BookingHold_Expire",
            "IX_Bookings_CustomerApi_Number",
            "IX_BookingPayments_CustomerApi_Booking",
            "IX_Invoices_CustomerApi_Booking",
            "IX_GuestDocuments_CustomerApi_Guest",
            "IX_InAppNotifications_CustomerApi_UserRead",
            "IX_Bookings_CustomerApi_CancellationState",
            "sp_CustomerApi_Booking_ListOwned",
            "sp_CustomerApi_Booking_GetOwned",
            "sp_CustomerApi_BookingRooms_GetOwned",
            "sp_CustomerApi_BookingPayments_GetOwned",
            "sp_CustomerApi_Documents_ListOwned",
            "sp_CustomerApi_Invoices_GetOwned",
            "sp_CustomerApi_Receipts_GetOwned",
            "sp_CustomerApi_Cancellation_StateGetOwned",
            "sp_CustomerApi_Cancellation_CancelOwned",
            "IX_GuestDocuments_CustomerApi_PrivateStorage",
            "CK_CustomerReviews_Status",
            "sp_CustomerApi_Document_BookingStateGetOwned",
            "sp_CustomerApi_Document_AddIdProof",
            "sp_CustomerApi_Document_DeleteOwned",
            "sp_CustomerApi_Review_SubmitOwned",
            "sp_CustomerApi_Review_GetOwned",
            "sp_CustomerApi_Reviews_PublicApproved",
            "IX_UserNotificationDevices_DeviceId",
            "IX_InAppNotifications_CustomerApi_UserCreated",
            "sp_CustomerApi_MobileDevice_Upsert",
            "sp_CustomerApi_MobileDevice_Unregister",
            "sp_CustomerApi_Notifications_List",
            "sp_CustomerApi_Notifications_MarkReadOwned",
            "RoomInventories ri WITH (UPDLOCK, HOLDLOCK)",
            "ri.BookedRooms - rl.NumberOfRooms",
            "WITH (UPDLOCK, HOLDLOCK)",
            "ResponseStatusCode",
            "ResponseBody"
        };

        foreach (var requiredObject in requiredObjects)
        {
            Assert.Contains(requiredObject, sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void CustomerBookingRepository_CoversPaymentSessionReplayExpirySuccessFailureAndRelease()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Repositories", "CustomerBookingRepository.cs"));

        var requiredObjects = new[]
        {
            "CreatePaymentSessionAsync",
            "IdempotencyKey",
            "CAST(1 AS bit) AS Replayed",
            "WITH (UPDLOCK, HOLDLOCK)",
            "MarkCustomerPaymentSessionSucceededAsync",
            "MarkCustomerPaymentSessionFailedAsync",
            "ExpireCustomerPaymentHoldsAsync",
            "ReleaseInventoryForBookingsAsync",
            "RoomInventories ri WITH (UPDLOCK, HOLDLOCK)",
            "ri.BookedRooms - rl.NumberOfRooms",
            "BookingStatus = 'Confirmed'",
            "BookingStatus = 'Expired'",
            "Status = 'Failed'",
            "Status = 'Expired'"
        };

        foreach (var requiredObject in requiredObjects)
        {
            Assert.Contains(requiredObject, source, StringComparison.OrdinalIgnoreCase);
        }
    }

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
