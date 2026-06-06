using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Persistence;

public sealed class EntityFrameworkRemovalGuardTests
{
    private static readonly string EfPattern = string.Join(
        "|",
        "EntityFramework" + "Core",
        "App" + "Db" + "Context",
        "Db" + "Context",
        "Db" + "Set<",
        "IQueryable" + "<",
        "Save" + "ChangesAsync",
        "ToList" + "Async",
        "First" + "OrDefaultAsync",
        "Include\\(",
        "AsNoTracking\\(");

    private static readonly string EfCore = "Microsoft.EntityFramework" + "Core";
    private static readonly HashSet<string> CurrentProductionAllowlist = new(StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void Production_EF_references_are_only_in_the_current_conversion_allowlist()
    {
        RepositorySourceAssertions.AssertNoMatchesOutsideAllowlist("src", EfPattern, CurrentProductionAllowlist);
    }

    [Fact]
    public void US2_hotel_specific_customer_and_payment_paths_are_not_in_the_EF_allowlist()
    {
        var customerSource = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Infrastructure",
            "Repositories",
            "CustomerBookingRepository.cs");
        var bookingPaymentSource = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Infrastructure",
            "Repositories",
            "BookingPaymentRepository.cs");
        var paymentGatewaySource = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Infrastructure",
            "Repositories",
            "PaymentGatewayRepository.cs");

        RepositorySourceAssertions.AssertNotContainsAny(customerSource, "TestDataStore", EfCore);
        RepositorySourceAssertions.AssertNotContainsAny(bookingPaymentSource, "TestDataStore", EfCore);
        RepositorySourceAssertions.AssertNotContainsAny(paymentGatewaySource, "TestDataStore", EfCore);
    }
}
