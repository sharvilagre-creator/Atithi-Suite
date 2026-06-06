using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class PublicLocalizedContentTests
{
    [Fact]
    public void Customer_public_repository_projects_master_translations_with_language_fallback()
    {
        var repository = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Repositories", "CustomerBookingRepository.cs"));

        Assert.Contains("HotelContentTranslations", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoomTypeTranslations", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AmenityTranslations", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RatePlanTranslations", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CancellationPolicyTranslations", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("hct.LanguageCode = @LanguageCode", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("rtt.LanguageCode = @LanguageCode", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("COALESCE(NULLIF(rtt.RoomTypeName", repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("COALESCE(NULLIF(rpt.RatePlanName", repository, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Customer_booking_service_passes_current_request_language_to_public_repository()
    {
        var service = File.ReadAllText(Source("src", "AtithiSuite.Application", "Services", "CustomerBookingService.cs"));

        Assert.Contains("CurrentLanguageCode()", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("LanguageCode = languageCode", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("GetPublicHotelAsync(hotelId, CurrentLanguageCode()", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("GetPublicHotelRoomsAsync(hotelId, CurrentLanguageCode()", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("GetPublicHotelAmenitiesAsync(hotelId, CurrentLanguageCode()", service, StringComparison.OrdinalIgnoreCase);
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
