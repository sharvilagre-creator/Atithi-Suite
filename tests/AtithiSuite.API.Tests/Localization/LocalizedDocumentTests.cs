using AtithiSuite.Application.Services.Localization;
using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class LocalizedDocumentTests
{
    [Fact]
    public void Invoice_and_receipt_labels_are_available_in_marathi()
    {
        var localizer = new ReportLabelLocalizationService();

        var invoiceLabels = localizer.DocumentLabels("invoice", "mr-IN");
        var receiptLabels = localizer.DocumentLabels("receipt", "mr-IN");

        Assert.Equal("चलन क्रमांक", invoiceLabels["invoiceNumber"]);
        Assert.Equal("एकूण रक्कम", invoiceLabels["grandTotalAmount"]);
        Assert.Equal("पावती क्रमांक", receiptLabels["receiptNumber"]);
        Assert.Equal("पेमेंट पद्धत", receiptLabels["paymentMethod"]);
    }

    [Fact]
    public void Invoice_and_receipt_repositories_persist_language_code()
    {
        var checkoutRepository = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Repositories", "CheckoutRepository.cs"));
        var paymentRepository = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Repositories", "BookingPaymentRepository.cs"));
        var localizationSql = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Localization", "localization-tables.sql"));

        Assert.Contains("preview.LanguageCode", checkoutRepository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ISNULL(i.LanguageCode, 'en-IN') AS LanguageCode", checkoutRepository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AddInsert(columns, insertColumns, values, \"LanguageCode\", \"@LanguageCode\")", paymentRepository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ALTER TABLE dbo.BookingPayments ADD LanguageCode", localizationSql, StringComparison.OrdinalIgnoreCase);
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
