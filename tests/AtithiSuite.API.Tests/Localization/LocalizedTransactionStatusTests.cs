using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class LocalizedTransactionStatusTests
{
    [Fact]
    public void Localized_report_rows_keep_internal_transaction_status_codes()
    {
        var localizer = new ReportLabelLocalizationService();
        var report = new ReportResult
        {
            ReportCode = "operations-report",
            ReportName = "Operations Report",
            ReportCategory = "Housekeeping",
            Columns =
            [
                new ReportColumnResult { Key = "bookingStatus", Label = "Booking Status" },
                new ReportColumnResult { Key = "paymentStatus", Label = "Payment Status" },
                new ReportColumnResult { Key = "invoiceStatus", Label = "Invoice Status" },
                new ReportColumnResult { Key = "taskStatus", Label = "Task Status" },
                new ReportColumnResult { Key = "requestStatus", Label = "Request Status" }
            ],
            Rows =
            [
                new Dictionary<string, object?>
                {
                    ["bookingStatus"] = "CheckedOut",
                    ["paymentStatus"] = "RefundDue",
                    ["invoiceStatus"] = "Issued",
                    ["taskStatus"] = "Completed",
                    ["requestStatus"] = "InProgress"
                }
            ]
        };

        var row = localizer.LocalizeReport(report, "mr-IN").Rows.Single();

        Assert.Equal("CheckedOut", row["bookingStatus"]);
        Assert.Equal("RefundDue", row["paymentStatus"]);
        Assert.Equal("Issued", row["invoiceStatus"]);
        Assert.Equal("Completed", row["taskStatus"]);
        Assert.Equal("InProgress", row["requestStatus"]);
        Assert.Equal("चेक-आउट", row["bookingStatusLabel"]);
        Assert.Equal("परतावा बाकी", row["paymentStatusLabel"]);
        Assert.Equal("जारी", row["invoiceStatusLabel"]);
        Assert.Equal("पूर्ण", row["taskStatusLabel"]);
        Assert.Equal("प्रगतीत", row["requestStatusLabel"]);
    }

    [Fact]
    public void Transaction_services_still_assign_canonical_status_codes()
    {
        var checkoutRepository = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Repositories", "CheckoutRepository.cs"));
        var paymentService = File.ReadAllText(Source("src", "AtithiSuite.Application", "Services", "BookingPaymentService.cs"));
        var housekeepingService = File.ReadAllText(Source("src", "AtithiSuite.Application", "Services", "HousekeepingService.cs"));
        var maintenanceService = File.ReadAllText(Source("src", "AtithiSuite.Application", "Services", "MaintenanceService.cs"));

        Assert.Contains("BookingStatus = \"CheckedOut\"", checkoutRepository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("InvoiceStatus = invoiceStatus", checkoutRepository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("return \"RefundDue\"", paymentService, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"Pending\", \"Assigned\", \"InProgress\", \"Completed\"", housekeepingService, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"Open\", \"Assigned\", \"InProgress\", \"Completed\"", maintenanceService, StringComparison.OrdinalIgnoreCase);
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
