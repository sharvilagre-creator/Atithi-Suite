using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Persistence;

public sealed class RepositoryContractGuardTests
{
    private static readonly string QueryablePattern = "IQueryable" + "<|" + "Save" + "ChangesAsync";
    private static readonly HashSet<string> CurrentQueryableAllowlist = new(StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void Core_repository_queryables_are_only_in_the_current_conversion_allowlist()
    {
        RepositorySourceAssertions.AssertNoMatchesOutsideAllowlist(
            "src/AtithiSuite.Core/Interfaces",
            QueryablePattern,
            CurrentQueryableAllowlist);
    }

    [Fact]
    public void US2_customer_and_payment_contracts_use_explicit_hotel_scoped_methods()
    {
        var customerContract = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Core",
            "Interfaces",
            "ICustomerBookingRepository.cs");
        var bookingPaymentContract = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Core",
            "Interfaces",
            "IBookingPaymentRepository.cs");
        var paymentGatewayContract = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Core",
            "Interfaces",
            "IPaymentGatewayRepository.cs");

        RepositorySourceAssertions.AssertContainsAll(customerContract, "Guid hotelId", "GetPublicHotelRoomsAsync", "GetOwnedBookingAsync");
        RepositorySourceAssertions.AssertContainsAll(bookingPaymentContract, "Guid HotelId", "BookingPaymentDueCommand", "PaymentHistoryCommand");
        RepositorySourceAssertions.AssertContainsAll(paymentGatewayContract, "Guid HotelId", "SavePaymentGatewaySettingCommand", "CreatePaymentSessionCommand");
    }
}
