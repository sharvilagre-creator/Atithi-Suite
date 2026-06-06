using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class LocalizedSeoTests
{
    [Fact]
    public void Public_customer_dtos_expose_localized_seo_contract_fields()
    {
        AssertPublicSeoContract(typeof(PublicHotelSummaryDto));
        AssertPublicSeoContract(typeof(PublicHotelDetailDto));
        AssertPublicSeoContract(typeof(PublicRoomTypeDto));
        AssertPublicSeoContract(typeof(PublicHotelRecord));
        AssertPublicSeoContract(typeof(PublicRoomTypeRecord));
    }

    [Fact]
    public void Customer_public_repository_projects_localized_seo_and_stable_slugs()
    {
        var repository = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Repositories", "CustomerBookingRepository.cs"));
        var sql = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Customer", "customer-booking-api.sql"));

        foreach (var source in new[] { repository, sql })
        {
            Assert.Contains("AS Slug", source, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("@LanguageCode AS LanguageCode", source, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("TranslationFallbackUsed", source, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("COALESCE(NULLIF(hct.SeoTitle", source, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("COALESCE(NULLIF(hct.SeoDescription", source, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("COALESCE(NULLIF(rtt.SeoTitle", source, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("COALESCE(NULLIF(rtt.SeoDescription", source, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Customer_booking_service_maps_seo_fields_with_safe_fallbacks()
    {
        var service = File.ReadAllText(Source("src", "AtithiSuite.Application", "Services", "CustomerBookingService.cs"));

        Assert.Contains("Slug = ValueOrDefault(record.Slug", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("LanguageCode = ValueOrDefault(record.LanguageCode", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("TranslationFallbackUsed = record.TranslationFallbackUsed", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("SeoTitle = ValueOrDefault(record.SeoTitle", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("SeoDescription = ValueOrDefault(record.SeoDescription", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("StableSlug", service, StringComparison.OrdinalIgnoreCase);
    }

    private static void AssertPublicSeoContract(Type type)
    {
        var names = type.GetProperties().Select(property => property.Name).ToHashSet(StringComparer.Ordinal);
        Assert.Contains("Slug", names);
        Assert.Contains("LanguageCode", names);
        Assert.Contains("TranslationFallbackUsed", names);
        Assert.Contains("SeoTitle", names);
        Assert.Contains("SeoDescription", names);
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
