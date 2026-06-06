using System.Globalization;
using System.Net;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class MobileLocalizationContractTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public MobileLocalizationContractTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Mobile_shaped_public_requests_return_same_localized_seo_fallback_contract()
    {
        var fake = new RecordingLocalizedCustomerBookingService();
        using var client = WithBookingService(fake).CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("mr-IN");
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-Platform", "Android");

        var response = await client.GetAsync("/api/v1/public/hotels?destination=Pune&page=1&pageSize=5");
        using var json = await ReadJsonAsync(response);
        var item = json.RootElement.GetProperty("data").GetProperty("items")[0];

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("mr-IN", response.Content.Headers.ContentLanguage);
        Assert.Equal("mr-IN", fake.LastCulture);
        Assert.Equal("mr-IN", item.GetProperty("languageCode").GetString());
        Assert.True(item.GetProperty("translationFallbackUsed").GetBoolean());
        Assert.Equal("atithi-customer-test-hotel", item.GetProperty("slug").GetString());
        Assert.Equal("Marathi public SEO title", item.GetProperty("seoTitle").GetString());
        Assert.Equal("Marathi public SEO description.", item.GetProperty("seoDescription").GetString());
    }

    [Fact]
    public async Task Mobile_app_config_uses_accept_language_and_documents_supported_languages()
    {
        var fake = new RecordingLocalizedCustomerBookingService();
        using var client = WithBookingService(fake).CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("mr-IN");
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-Platform", "Android");

        var response = await client.GetAsync("/api/v1/mobile/app-config");
        using var json = await ReadJsonAsync(response);
        var data = json.RootElement.GetProperty("data");
        var languages = data.GetProperty("supportedLanguages").EnumerateArray().Select(item => item.GetString()).ToArray();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("mr-IN", response.Content.Headers.ContentLanguage);
        Assert.Equal("mr-IN", fake.LastCulture);
        Assert.Equal("en-IN", data.GetProperty("defaultLanguage").GetString());
        Assert.Contains("mr-IN", languages);
    }

    private WebApplicationFactory<Program> WithBookingService(RecordingLocalizedCustomerBookingService service) =>
        _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICustomerBookingService>();
                services.AddSingleton<ICustomerBookingService>(service);
            });
        });

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response)
    {
        var stream = await response.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(stream);
    }

    private sealed class RecordingLocalizedCustomerBookingService : ICustomerBookingService
    {
        public string? LastCulture { get; private set; }

        public Task<CustomerPagedResult<PublicHotelSummaryDto>> SearchPublicHotelsAsync(PublicHotelSearchQuery query, CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            return Task.FromResult(new CustomerPagedResult<PublicHotelSummaryDto>
            {
                Items =
                [
                    new PublicHotelSummaryDto
                    {
                        HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        Slug = "atithi-customer-test-hotel",
                        HotelName = "Marathi public hotel name",
                        Description = "Marathi public hotel description.",
                        LanguageCode = "mr-IN",
                        TranslationFallbackUsed = true,
                        SeoTitle = "Marathi public SEO title",
                        SeoDescription = "Marathi public SEO description.",
                        City = "Pune",
                        Country = "India",
                        CurrencyCode = "INR",
                        LowestPricePerNight = 4200,
                        ImageUrls = ["/assets/test-hotel.jpg"],
                        Amenities = ["Wi-Fi"],
                        PayAtHotelAvailable = true,
                        OnlinePaymentAvailable = true
                    }
                ],
                TotalCount = 1,
                Page = query.Page,
                PageSize = query.PageSize
            });
        }

        public Task<PublicHotelDetailDto> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            return Task.FromResult(new PublicHotelDetailDto
            {
                HotelId = hotelId,
                Slug = "atithi-customer-test-hotel",
                HotelName = "Marathi public hotel name",
                Description = "Marathi public hotel description.",
                LanguageCode = "mr-IN",
                TranslationFallbackUsed = false,
                SeoTitle = "Marathi public SEO title",
                SeoDescription = "Marathi public SEO description.",
                CurrencyCode = "INR",
                LowestPricePerNight = 4200,
                PayAtHotelAvailable = true,
                OnlinePaymentAvailable = true,
                RoomTypes = [Room(hotelId)]
            });
        }

        public Task<PublicRoomTypeDto> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            return Task.FromResult(Room(hotelId));
        }

        public Task<MobileAppConfigDto> GetMobileAppConfigAsync(CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            return Task.FromResult(new MobileAppConfigDto
            {
                MinimumAppVersion = "1.0.0",
                SupportedLanguages = ["en-IN", "mr-IN"],
                DefaultLanguage = "en-IN",
                DefaultCurrency = "INR",
                Features = new MobileFeatureFlagsDto(),
                MaintenanceMode = false
            });
        }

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

        private static PublicRoomTypeDto Room(Guid hotelId) => new()
        {
            RoomTypeId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            HotelId = hotelId,
            Slug = "deluxe-room",
            RoomTypeName = "Marathi room name",
            Description = "Marathi room description.",
            LanguageCode = "mr-IN",
            TranslationFallbackUsed = true,
            SeoTitle = "Marathi room SEO title",
            SeoDescription = "Marathi room SEO description.",
            BaseOccupancy = 2,
            MaxOccupancy = 3,
            MaxAdults = 2,
            MaxChildren = 1,
            BaseRate = 4200,
            AvailableRooms = 4,
            ImageUrls = ["/assets/test-room.jpg"],
            Amenities = ["Wi-Fi"],
            RatePlans = []
        };
    }
}
