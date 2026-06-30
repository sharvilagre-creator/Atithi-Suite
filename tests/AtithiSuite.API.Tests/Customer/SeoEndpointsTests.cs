using System.Net;
using System.Xml.Linq;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class SeoEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid RoomTypeId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly AtithiSuiteApiFactory _factory;

    public SeoEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SitemapXml_IncludesStaticHotelAndRoomUrls()
    {
        using var client = CreateSeoClient();

        var response = await client.GetAsync("/sitemap.xml");
        var body = await response.Content.ReadAsStringAsync();
        var document = XDocument.Parse(body);
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var locations = document.Descendants(ns + "loc").Select(element => element.Value).ToList();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/xml", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("https://seo.example.test/", locations);
        Assert.Contains($"https://seo.example.test/hotels/atithi-seo-hotel--{HotelId:D}", locations);
        Assert.Contains("https://seo.example.test/accommodation/ocean-view-suite", locations);
        Assert.DoesNotContain("https://seo.example.test/booking-search", locations);
        Assert.All(document.Descendants(ns + "lastmod"), element => Assert.Matches(@"^\d{4}-\d{2}-\d{2}$", element.Value));
    }

    [Fact]
    public async Task RobotsTxt_PointsToDynamicSitemapAndBlocksPrivateRoutes()
    {
        using var client = CreateSeoClient();

        var response = await client.GetAsync("/robots.txt");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Disallow: /admin/", body);
        Assert.Contains("Disallow: /owner/", body);
        Assert.Contains("Disallow: /booking-search", body);
        Assert.Contains("Sitemap: https://seo.example.test/sitemap.xml", body);
    }

    private HttpClient CreateSeoClient()
    {
        var testFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Seo:SiteUrl"] = "https://seo.example.test",
                ["Seo:SitemapPageSize"] = "10",
                ["Seo:SitemapMaxHotels"] = "100"
            }));

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICustomerBookingService>();
                services.AddSingleton<ICustomerBookingService>(new FakeCustomerBookingService());
            });
        });

        return testFactory.CreateClient();
    }

    private sealed class FakeCustomerBookingService : ICustomerBookingService
    {
        public Task<CustomerPagedResult<PublicHotelSummaryDto>> SearchPublicHotelsAsync(PublicHotelSearchQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CustomerPagedResult<PublicHotelSummaryDto>
            {
                Items =
                [
                    new PublicHotelSummaryDto
                    {
                        HotelId = HotelId,
                        Slug = "atithi-seo-hotel",
                        HotelName = "Atithi SEO Hotel",
                        Description = "Crawler-safe public hotel.",
                        City = "Mumbai",
                        State = "Maharashtra",
                        Country = "India",
                        CurrencyCode = "INR",
                        LowestPricePerNight = 7500,
                        ImageUrls = ["/assets/hotel.jpg"],
                        Amenities = ["Breakfast"],
                        PayAtHotelAvailable = true,
                        OnlinePaymentAvailable = true
                    }
                ],
                TotalCount = 1,
                Page = query.Page,
                PageSize = query.PageSize
            });

        public Task<PublicHotelDetailDto> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PublicHotelDetailDto
            {
                HotelId = hotelId,
                Slug = "atithi-seo-hotel",
                HotelName = "Atithi SEO Hotel",
                City = "Mumbai",
                Country = "India",
                CurrencyCode = "INR",
                LowestPricePerNight = 7500,
                ImageUrls = ["/assets/hotel.jpg"],
                PayAtHotelAvailable = true,
                OnlinePaymentAvailable = true,
                RoomTypes =
                [
                    new PublicRoomTypeDto
                    {
                        HotelId = hotelId,
                        RoomTypeId = RoomTypeId,
                        Slug = "ocean-view-suite",
                        RoomTypeName = "Ocean View Suite",
                        BaseOccupancy = 2,
                        MaxOccupancy = 3,
                        MaxAdults = 2,
                        MaxChildren = 1,
                        BaseRate = 9500,
                        AvailableRooms = 2,
                        ImageUrls = ["/assets/room.jpg"],
                        Amenities = ["Sea view"]
                    }
                ]
            });

        public Task<PublicRoomTypeDto> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CustomerAvailabilitySearchResponse> SearchAvailabilityAsync(CustomerAvailabilitySearchRequest request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CustomerAvailabilityOptionDto> QuoteAsync(CustomerBookingQuoteRequest request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CustomerBookingResponse> CreateBookingAsync(CustomerBookingCreateRequest request, Guid actorUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CustomerPagedResult<CustomerBookingSummaryDto>> ListBookingsAsync(CustomerBookingListQuery query, Guid actorUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CustomerBookingDetailDto> GetBookingAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CustomerBookingDetailDto> GetBookingByReferenceAsync(string bookingNumber, Guid actorUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CustomerCancellationQuoteDto> QuoteCancellationAsync(Guid bookingId, CustomerCancellationQuoteRequest request, Guid actorUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CustomerBookingDetailDto> CancelAsync(Guid bookingId, CustomerCancelBookingRequest request, Guid actorUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CustomerPaymentSessionDto> InitiatePaymentAsync(Guid bookingId, CustomerPaymentInitiateRequest request, Guid actorUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CustomerPaymentSessionDto> ConfirmPaymentAsync(Guid bookingId, CustomerPaymentConfirmRequest request, Guid actorUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CustomerPaymentSessionDto> GetPaymentSessionAsync(Guid paymentSessionId, Guid actorUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<BookingPaymentStatusDto> GetPaymentStatusAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<CustomerPaymentHistoryDto>> GetPaymentHistoryAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
