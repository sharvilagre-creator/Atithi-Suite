using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Communication;

public sealed class NotificationEventWiringTests
{
    [Fact]
    public void PaymentAndAccountingServices_PublishFailureAndSuccessNotificationEvents()
    {
        var bookingPayments = RepositorySourceAssertions.ReadSource("src", "AtithiSuite.Application", "Services", "BookingPaymentService.cs");
        var accountingPosting = RepositorySourceAssertions.ReadSource("src", "AtithiSuite.Application", "Services", "AccountingPostingService.cs");

        Assert.Contains("PAYMENT_RECEIVED", bookingPayments, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PublishPaymentNotificationAsync", bookingPayments, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PAYMENT_FAILED", bookingPayments, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PublishPaymentFailedNotificationAsync", bookingPayments, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ACCOUNTING_POSTING_FAILED", accountingPosting, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("INotificationEventPublisher", accountingPosting, StringComparison.OrdinalIgnoreCase);
    }
}
