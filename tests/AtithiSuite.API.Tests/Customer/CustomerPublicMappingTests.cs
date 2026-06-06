using System.Reflection;
using AtithiSuite.Application.DTOs.Customer;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerPublicMappingTests
{
    private static readonly string[] ForbiddenPublicFieldFragments =
    [
        "RoomNumber",
        "StaffNote",
        "StaffNotes",
        "InternalRate",
        "OtaCommission",
        "CommissionAmount",
        "CommissionApplicable",
        "Audit",
        "Report",
        "Override",
        "CreatedBy",
        "CreatedOnUtc",
        "ModifiedBy",
        "ModifiedOnUtc",
        "DeletedBy",
        "DeletedOnUtc",
        "RowVersion"
    ];

    [Fact]
    public void PublicCustomerDtos_DoNotExposeAdministrativeFields()
    {
        var dtoTypes = new[]
        {
            typeof(PublicHotelSummaryDto),
            typeof(PublicHotelDetailDto),
            typeof(PublicAddressDto),
            typeof(PublicRoomTypeDto),
            typeof(PublicRatePlanDto),
            typeof(PublicReviewSummaryDto),
            typeof(PublicReviewDto),
            typeof(CustomerAvailabilitySearchResponse),
            typeof(CustomerAvailabilityOptionDto),
            typeof(CustomerPolicySummaryDto),
            typeof(CustomerPromoSummaryDto)
        };

        foreach (var property in dtoTypes.SelectMany(type => type.GetProperties(BindingFlags.Instance | BindingFlags.Public)))
        {
            Assert.DoesNotContain(ForbiddenPublicFieldFragments, fragment => property.Name.Contains(fragment, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void CustomerBookingService_PublicMappersOnlyAssignSafeFields()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.Application", "Services", "CustomerBookingService.cs"));
        var publicMapperBlock = Extract(source, "private static PublicHotelSummaryDto MapSummary", "private static CustomerBookingResponse MapCreated");

        foreach (var fragment in ForbiddenPublicFieldFragments)
        {
            Assert.DoesNotContain(fragment, publicMapperBlock, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("ReviewerName = string.IsNullOrWhiteSpace(record.ReviewerName) ? \"Guest\" : record.ReviewerName", publicMapperBlock, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoomTypes = record.RoomTypes.Select(MapRoom).ToList()", publicMapperBlock, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RatePlans = record.RatePlans.Select(MapRatePlan).ToList()", publicMapperBlock, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CustomerBookingRepository_PublicRoomQueriesExcludeRoomNumbersAndInternalCommercialFields()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Repositories", "CustomerBookingRepository.cs"));
        var roomQuery = Extract(source, "private static async Task<IReadOnlyList<PublicRoomTypeRecord>> GetRoomTypesAsync", "private static async Task<IReadOnlyList<PublicRatePlanRecord>> GetRatePlansAsync");
        var ratePlanQuery = Extract(source, "private static async Task<IReadOnlyList<PublicRatePlanRecord>> GetRatePlansAsync", "private static async Task<IReadOnlyList<string>> GetHotelImagesAsync");
        var publicQueryBlock = roomQuery + ratePlanQuery;

        foreach (var fragment in ForbiddenPublicFieldFragments)
        {
            Assert.DoesNotContain(fragment, publicQueryBlock, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("ISNULL(r.IsDeleted, 0) = 0", roomQuery, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ISNULL(r.IsActive, 1) = 1", roomQuery, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ISNULL(r.IsAvailableForBooking, 1) = 1", roomQuery, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ISNULL(rp.IsDeleted, 0) = 0", ratePlanQuery, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ISNULL(rp.Status, 'Active') = 'Active'", ratePlanQuery, StringComparison.OrdinalIgnoreCase);
    }

    private static string Extract(string source, string startMarker, string endMarker)
    {
        var start = source.IndexOf(startMarker, StringComparison.OrdinalIgnoreCase);
        Assert.True(start >= 0, $"Missing start marker: {startMarker}");

        var end = source.IndexOf(endMarker, start + startMarker.Length, StringComparison.OrdinalIgnoreCase);
        Assert.True(end > start, $"Missing end marker: {endMarker}");

        return source[start..end];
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
