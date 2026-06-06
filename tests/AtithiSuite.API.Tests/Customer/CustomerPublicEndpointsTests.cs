using System.Globalization;
using System.Net;
using System.Text.Json;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerPublicEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CustomerPublicEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SearchHotels_AllowsAnonymousAccessAndReturnsStandardEnvelope()
    {
        var fake = new FakeCustomerBookingService();
        using var client = CreatePublicClient(fake);

        var response = await client.GetAsync("/api/v1/public/hotels?destination=Pune&page=1&pageSize=5");
        using var json = await ReadJsonAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(json.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal("OK", json.RootElement.GetProperty("messageCode").GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString()));
        Assert.Equal("Atithi Customer Test Hotel", json.RootElement.GetProperty("data").GetProperty("items")[0].GetProperty("hotelName").GetString());
    }

    [Fact]
    public async Task SearchHotels_ExposesOnlyActivePublicResults()
    {
        var fake = new FakeCustomerBookingService();
        using var client = CreatePublicClient(fake);

        var response = await client.GetAsync("/api/v1/public/hotels");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Atithi Customer Test Hotel", body);
        Assert.DoesNotContain("Inactive Test Hotel", body);
    }

    [Fact]
    public async Task AcceptLanguageHeader_SetsLocalizedCultureForPublicEndpoints()
    {
        var fake = new FakeCustomerBookingService();
        using var client = CreatePublicClient(fake);
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("mr-IN");

        var response = await client.GetAsync("/api/v1/public/languages");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("mr-IN", fake.LastCulture);
    }

    [Fact]
    public async Task ValidationErrors_ReturnCustomerEnvelope()
    {
        var fake = new FakeCustomerBookingService { ThrowValidation = true };
        using var client = CreatePublicClient(fake);

        var response = await client.GetAsync("/api/v1/public/hotels?adults=0");
        using var json = await ReadJsonAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(json.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal("VALIDATION_ERROR", json.RootElement.GetProperty("messageCode").GetString());
        Assert.Equal("Invalid public search.", json.RootElement.GetProperty("message").GetString());
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("adults", out _));
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task PublicRateLimit_ReturnsCustomerEnvelopeWhenExceeded()
    {
        var fake = new FakeCustomerBookingService();
        using var client = CreatePublicClient(fake, new Dictionary<string, string?>
        {
            [$"RateLimiting:{ProductionRatePolicies.PublicApi}:PermitLimit"] = "1",
            [$"RateLimiting:{ProductionRatePolicies.PublicApi}:WindowSeconds"] = "60"
        });

        var first = await client.GetAsync("/api/v1/public/hotels");
        var second = await client.GetAsync("/api/v1/public/hotels");
        using var json = await ReadJsonAsync(second);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal((HttpStatusCode)429, second.StatusCode);
        Assert.False(json.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal("RATE_LIMITED", json.RootElement.GetProperty("messageCode").GetString());
    }

    private HttpClient CreatePublicClient(
        FakeCustomerBookingService fake,
        Dictionary<string, string?>? configuration = null)
    {
        var testFactory = _factory.WithWebHostBuilder(builder =>
        {
            if (configuration is not null)
            {
                builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(configuration));
            }

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICustomerBookingService>();
                services.AddSingleton<ICustomerBookingService>(fake);
            });
        });

        return testFactory.CreateClient();
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response)
    {
        var stream = await response.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(stream);
    }

    private sealed class FakeCustomerBookingService : ICustomerBookingService
    {
        public string? LastCulture { get; private set; }
        public bool ThrowValidation { get; set; }

        public Task<CustomerPagedResult<PublicHotelSummaryDto>> SearchPublicHotelsAsync(PublicHotelSearchQuery query, CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            if (ThrowValidation)
            {
                throw new CustomerApiValidationException("Invalid public search.", new Dictionary<string, string[]> { ["adults"] = ["Adults must be at least 1."] });
            }

            return Task.FromResult(new CustomerPagedResult<PublicHotelSummaryDto>
            {
                Items =
                [
                    new PublicHotelSummaryDto
                    {
                        HotelId = CustomerApiTestData.PublicHotelId,
                        HotelName = "Atithi Customer Test Hotel",
                        Description = "Customer-safe public hotel fixture.",
                        City = "Pune",
                        State = "Maharashtra",
                        Country = "India",
                        StarRating = 4,
                        CurrencyCode = "INR",
                        LowestPricePerNight = 4200,
                        Amenities = ["Free Wi-Fi", "Swimming Pool"],
                        ImageUrls = ["/assets/test-hotel.jpg"],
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
                HotelName = "Atithi Customer Test Hotel",
                City = "Pune",
                Country = "India",
                CurrencyCode = "INR",
                LowestPricePerNight = 4200,
                PayAtHotelAvailable = true,
                OnlinePaymentAvailable = true,
                Address = new PublicAddressDto { AddressLine1 = "Customer Road", City = "Pune", Country = "India" },
                RoomTypes = [Room()],
                Policies = ["Flexible cancellation"]
            });
        }

        public Task<IReadOnlyList<PublicRoomTypeDto>> GetPublicHotelRoomsAsync(Guid hotelId, CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            return Task.FromResult<IReadOnlyList<PublicRoomTypeDto>>([Room()]);
        }

        public Task<PublicRoomTypeDto> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            return Task.FromResult(Room());
        }

        public Task<IReadOnlyList<string>> GetPublicHotelAmenitiesAsync(Guid hotelId, CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            return Task.FromResult<IReadOnlyList<string>>(["Free Wi-Fi", "Swimming Pool"]);
        }

        public Task<IReadOnlyList<string>> GetPublicHotelPoliciesAsync(Guid hotelId, CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            return Task.FromResult<IReadOnlyList<string>>(["Flexible cancellation"]);
        }

        public Task<IReadOnlyList<string>> GetPublicHotelGalleryAsync(Guid hotelId, CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            return Task.FromResult<IReadOnlyList<string>>(["/assets/test-hotel.jpg"]);
        }

        public Task<PublicThemeDto> GetPublicThemeAsync(Guid? hotelId = null, CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            return Task.FromResult(new PublicThemeDto { PrimaryColor = "#0f766e", SecondaryColor = "#f59e0b" });
        }

        public async Task<PublicSiteConfigDto> GetPublicSiteConfigAsync(CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            return new PublicSiteConfigDto
            {
                DefaultLanguage = "en-IN",
                SupportedLanguages = await GetPublicLanguagesAsync(cancellationToken),
                Theme = await GetPublicThemeAsync(null, cancellationToken)
            };
        }

        public Task<IReadOnlyList<PublicLanguageDto>> GetPublicLanguagesAsync(CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            return Task.FromResult<IReadOnlyList<PublicLanguageDto>>(
            [
                new PublicLanguageDto { LanguageCode = "en-IN", DisplayName = "English (India)", IsDefault = true },
                new PublicLanguageDto { LanguageCode = "mr-IN", DisplayName = "Marathi" }
            ]);
        }

        public Task<PublicReviewSummaryDto> GetPublicHotelReviewsAsync(Guid hotelId, CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            return Task.FromResult(new PublicReviewSummaryDto
            {
                AverageRating = 4.5m,
                TotalReviews = 1,
                RecentReviews =
                [
                    new PublicReviewDto
                    {
                        ReviewId = Guid.Parse("67676767-6767-6767-6767-676767676767"),
                        HotelId = hotelId,
                        ReviewerName = "Asha",
                        Rating = 5,
                        Comment = "Great stay.",
                        SubmittedOnUtc = DateTime.UtcNow
                    }
                ]
            });
        }

        public Task<CustomerAvailabilitySearchResponse> SearchAvailabilityAsync(CustomerAvailabilitySearchRequest request, CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            return Task.FromResult(new CustomerAvailabilitySearchResponse
            {
                HotelId = request.HotelId,
                CheckInDate = request.CheckInDate,
                CheckoutDate = request.CheckoutDate,
                Nights = 2,
                RoomsRequested = request.Rooms,
                Adults = request.Adults,
                Children = request.Children,
                Options = [Quote()]
            });
        }

        public Task<CustomerAvailabilityOptionDto> QuoteAsync(CustomerBookingQuoteRequest request, CancellationToken cancellationToken = default)
        {
            LastCulture = CultureInfo.CurrentUICulture.Name;
            return Task.FromResult(Quote());
        }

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

        private static PublicRoomTypeDto Room() => new()
        {
            RoomTypeId = CustomerApiTestData.PublicRoomTypeId,
            HotelId = CustomerApiTestData.PublicHotelId,
            RoomTypeName = "Customer Deluxe Room",
            BaseOccupancy = 2,
            MaxOccupancy = 3,
            MaxAdults = 2,
            MaxChildren = 1,
            BaseRate = 4200,
            AvailableRooms = 5,
            Amenities = ["Free Wi-Fi"],
            ImageUrls = ["/assets/test-room.jpg"],
            RatePlans =
            [
                new PublicRatePlanDto
                {
                    RatePlanId = CustomerApiTestData.PublicRatePlanId,
                    RatePlanName = "Customer Best Available Rate",
                    IsRefundable = true,
                    PayAtHotelAllowed = true
                }
            ]
        };

        private static CustomerAvailabilityOptionDto Quote() => new()
        {
            OptionId = "opt_customer_public",
            QuoteId = "quote_customer_public",
            HotelId = CustomerApiTestData.PublicHotelId,
            RoomTypeId = CustomerApiTestData.PublicRoomTypeId,
            RoomTypeName = "Customer Deluxe Room",
            RatePlanId = CustomerApiTestData.PublicRatePlanId,
            RatePlanName = "Customer Best Available Rate",
            AvailableRooms = 5,
            Nights = 2,
            Rooms = 1,
            Adults = 2,
            CurrencyCode = "INR",
            RoomCharges = 8400,
            TaxAmount = 1008,
            GrandTotalAmount = 9408,
            BalanceAmount = 9408,
            CancellationPolicy = new CustomerPolicySummaryDto { PolicyName = "Customer Flexible", RefundAllowed = true }
        };
    }
}
