using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class LocalizedReportTests
{
    [Fact]
    public void Report_localizer_translates_columns_and_status_display_labels()
    {
        var localizer = new ReportLabelLocalizationService();
        var report = new ReportResult
        {
            ReportCode = "booking-report",
            ReportName = "Booking Report",
            ReportCategory = "Reservation",
            Columns =
            [
                new ReportColumnResult { Key = "bookingNumber", Label = "Booking Number" },
                new ReportColumnResult { Key = "bookingStatus", Label = "Booking Status" },
                new ReportColumnResult { Key = "paymentStatus", Label = "Payment Status" }
            ],
            Rows =
            [
                new Dictionary<string, object?>
                {
                    ["bookingNumber"] = "BK-1001",
                    ["bookingStatus"] = "Confirmed",
                    ["paymentStatus"] = "Paid"
                }
            ],
            Summary = new ReportSummaryResult { TotalRecords = 1 },
            TotalCount = 1
        };

        var localized = localizer.LocalizeReport(report, "mr-IN");
        var row = localized.Rows.Single();

        Assert.Equal("बुकिंग क्रमांक", localized.Columns[0].Label);
        Assert.Equal("बुकिंग स्थिती", localized.Columns[1].Label);
        Assert.Equal("Confirmed", row["bookingStatus"]);
        Assert.Equal("निश्चित", row["bookingStatusLabel"]);
        Assert.Equal("Paid", row["paymentStatus"]);
        Assert.Equal("भरलेले", row["paymentStatusLabel"]);
    }

    [Fact]
    public void Report_export_contract_carries_language_and_headers()
    {
        var service = File.ReadAllText(Source("src", "AtithiSuite.Application", "Services", "ReportsDashboardService.cs"));
        var repository = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Repositories", "ReportsDashboardRepository.cs"));
        var sql = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Reports", "reports-dashboard-stored-procedures.sql"));

        Assert.Contains("LanguageCode = languageCode", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("headers =", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("command.LanguageCode", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@LanguageCode NVARCHAR(10) = 'en-IN'", sql, StringComparison.OrdinalIgnoreCase);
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
