using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Availability;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerMobileEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private static readonly Guid DeviceRegistrationId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid NotificationId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly AtithiSuiteApiFactory _factory;

    public CustomerMobileEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task AppConfig_AllowsAnonymousMobileHeaders()
    {
        var service = new RecordingCustomerBookingService();
        using var factory = WithBookingService(service);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-App-Version", "1.0.0");
        client.DefaultRequestHeaders.Add("X-Platform", "Android");

        var response = await client.GetAsync("/api/v1/mobile/app-config");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal("1.0.0", json.GetProperty("data").GetProperty("minimumAppVersion").GetString());
    }

    [Fact]
    public async Task DeviceRegistration_RequiresCustomerAndRejectsInvalidHeaders()
    {
        var service = new RecordingCustomerBookingService();
        using var factory = WithBookingService(service);

        var deniedClient = factory.CreateClient();
        deniedClient.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Admin");
        var denied = await deniedClient.PostAsJsonAsync("/api/v1/mobile/devices/register", DeviceRequest());

        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Equal(0, service.RegisterCallCount);

        var invalidHeaderClient = factory.CreateClient().WithCustomerIdentity();
        invalidHeaderClient.DefaultRequestHeaders.Add("X-Platform", "Desktop");
        var invalidHeader = await invalidHeaderClient.PostAsJsonAsync("/api/v1/mobile/devices/register", DeviceRequest());

        Assert.Equal(HttpStatusCode.BadRequest, invalidHeader.StatusCode);
        Assert.Equal(0, service.RegisterCallCount);
    }

    [Fact]
    public async Task DeviceRegistrationAndUnregister_ReturnCustomerResponsesAndSupportRetry()
    {
        var service = new RecordingCustomerBookingService();
        using var factory = WithBookingService(service);
        var client = factory.CreateClient().WithCustomerIdentity();
        client.DefaultRequestHeaders.Add("X-Platform", "Android");

        var first = await client.PostAsJsonAsync("/api/v1/mobile/devices/register", DeviceRequest());
        var retry = await client.PostAsJsonAsync("/api/v1/mobile/devices/register", DeviceRequest());
        var unregister = await client.PostAsJsonAsync("/api/v1/mobile/devices/unregister", new MobileDeviceUnregisterRequest { DeviceToken = "fcm-token" });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, unregister.StatusCode);
        Assert.Equal(2, service.RegisterCallCount);
        Assert.Equal(1, service.UnregisterCallCount);

        var firstJson = await ReadJsonAsync(first);
        var retryJson = await ReadJsonAsync(retry);
        Assert.Equal(DeviceRegistrationId.ToString(), firstJson.GetProperty("data").GetProperty("deviceRegistrationId").GetString());
        Assert.Equal(firstJson.GetProperty("data").GetProperty("deviceRegistrationId").GetString(), retryJson.GetProperty("data").GetProperty("deviceRegistrationId").GetString());
    }

    [Fact]
    public async Task Notifications_ReturnPagedInboxAndNonOwnedReadDenial()
    {
        var service = new RecordingCustomerBookingService();
        using var factory = WithBookingService(service);
        var client = factory.CreateClient().WithCustomerIdentity();

        var page = await client.GetAsync("/api/v1/mobile/notifications?unreadOnly=true&page=2&pageSize=5");
        var read = await client.PostAsync($"/api/v1/mobile/notifications/{NotificationId}/read", JsonContent.Create(new { }));

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(2, service.LastNotificationsQuery?.Page);
        Assert.Equal(5, service.LastNotificationsQuery?.PageSize);
        Assert.True(service.LastNotificationsQuery?.UnreadOnly);

        service.ReadException = new CustomerApiNotFoundException("Notification was not found.");
        var nonOwned = await client.PostAsync($"/api/v1/mobile/notifications/{Guid.Parse("33333333-3333-3333-3333-333333333333")}/read", JsonContent.Create(new { }));

        Assert.Equal(HttpStatusCode.NotFound, nonOwned.StatusCode);
    }

    private WebApplicationFactory<Program> WithBookingService(RecordingCustomerBookingService service) =>
        _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICustomerBookingService>();
                services.AddSingleton<ICustomerBookingService>(service);
            });
        });

    private static MobileDeviceRegistrationRequest DeviceRequest() => new()
    {
        DeviceToken = "fcm-token",
        Platform = "Android",
        DeviceId = "device-1",
        AppVersion = "1.0.0"
    };

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private sealed class RecordingCustomerBookingService : ICustomerBookingService
    {
        public int RegisterCallCount { get; private set; }
        public int UnregisterCallCount { get; private set; }
        public MobileNotificationsQuery? LastNotificationsQuery { get; private set; }
        public Exception? ReadException { get; set; }

        public Task<MobileAppConfigDto> GetMobileAppConfigAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new MobileAppConfigDto
            {
                MinimumAppVersion = "1.0.0",
                SupportedLanguages = ["en-IN", "mr-IN"],
                DefaultCurrency = "INR",
                Features = new MobileFeatureFlagsDto()
            });

        public Task<MobileDeviceRegistrationResponse> RegisterMobileDeviceAsync(MobileDeviceRegistrationRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            RegisterCallCount++;
            return Task.FromResult(new MobileDeviceRegistrationResponse
            {
                DeviceRegistrationId = DeviceRegistrationId,
                DeviceToken = request.DeviceToken,
                Platform = request.Platform,
                IsActive = true,
                LastSeenOnUtc = DateTime.UtcNow
            });
        }

        public Task UnregisterMobileDeviceAsync(MobileDeviceUnregisterRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            UnregisterCallCount++;
            return Task.CompletedTask;
        }

        public Task<CustomerPagedResult<CustomerNotificationDto>> ListNotificationsAsync(MobileNotificationsQuery query, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            LastNotificationsQuery = query;
            return Task.FromResult(new CustomerPagedResult<CustomerNotificationDto>
            {
                Items =
                [
                    new CustomerNotificationDto
                    {
                        NotificationId = NotificationId,
                        EventCode = "BookingConfirmed",
                        Title = "Booking confirmed",
                        Body = "Your booking is confirmed.",
                        Channel = "InApp",
                        IsRead = false,
                        CreatedOnUtc = DateTime.UtcNow
                    }
                ],
                TotalCount = 1,
                Page = query.Page,
                PageSize = query.PageSize
            });
        }

        public Task<MobileNotificationReadResponse> MarkNotificationReadAsync(Guid notificationId, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            if (ReadException is not null) throw ReadException;
            return Task.FromResult(new MobileNotificationReadResponse
            {
                NotificationId = notificationId,
                IsRead = true,
                ReadOnUtc = DateTime.UtcNow
            });
        }

        public Task<CustomerPagedResult<PublicHotelSummaryDto>> SearchPublicHotelsAsync(PublicHotelSearchQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicHotelDetailDto> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicRoomTypeDto> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerAvailabilitySearchResponse> SearchAvailabilityAsync(CustomerAvailabilitySearchRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerAvailabilityOptionDto> QuoteAsync(CustomerBookingQuoteRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingResponse> CreateBookingAsync(CustomerBookingCreateRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPagedResult<CustomerBookingSummaryDto>> ListBookingsAsync(CustomerBookingListQuery query, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingDetailDto> GetBookingAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingDetailDto> GetBookingByReferenceAsync(string bookingNumber, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerCancellationQuoteDto> QuoteCancellationAsync(Guid bookingId, CustomerCancellationQuoteRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingDetailDto> CancelAsync(Guid bookingId, CustomerCancelBookingRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionDto> InitiatePaymentAsync(Guid bookingId, CustomerPaymentInitiateRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionDto> ConfirmPaymentAsync(Guid bookingId, CustomerPaymentConfirmRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionDto> GetPaymentSessionAsync(Guid paymentSessionId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPaymentStatusDto> GetPaymentStatusAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CustomerPaymentHistoryDto>> GetPaymentHistoryAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
