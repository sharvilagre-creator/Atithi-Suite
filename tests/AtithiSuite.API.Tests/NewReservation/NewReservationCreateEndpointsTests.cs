using System.Net;
using System.Net.Http.Json;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public class NewReservationCreateEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public NewReservationCreateEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Create_ReturnsCreatedResponseWithBookingNumber()
    {
        var service = new StubNewReservationService();
        var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<INewReservationService>();
                services.AddSingleton<INewReservationService>(service);
            });
        });
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Staff");
        client.DefaultRequestHeaders.Add(TestAuthHandler.PermissionsHeader, ProductionPermissions.BookingCreate);
        client.DefaultRequestHeaders.Add(TestAuthHandler.HotelAccessHeader, NewReservationTestData.HotelId.ToString());

        var response = await client.PostAsJsonAsync("/api/v1/bookings", NewReservationTestData.Request());
        var payload = await response.Content.ReadFromJsonAsync<NewReservationResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/v1/bookings/{service.Response.BookingId}", response.Headers.Location?.ToString());
        Assert.NotNull(payload);
        Assert.Equal(service.Response.BookingId, payload.BookingId);
        Assert.Equal("BK-000777", payload.BookingNumber);
        Assert.Equal("Confirmed", payload.BookingStatus);
        Assert.Equal("PartiallyPaid", payload.PaymentStatus);
        Assert.Equal(15792m, payload.GrandTotalAmount);
        Assert.Equal(2000m, payload.PaidAmount);
        Assert.Equal(13792m, payload.BalanceAmount);
        Assert.Equal(NewReservationTestData.RoomTypeId, service.LastCreateRequest?.RoomTypeId);
        Assert.Equal(AmenityTestData.OwnerId, service.LastActorUserId);
    }

    private sealed class StubNewReservationService : INewReservationService
    {
        public NewReservationRequest? LastCreateRequest { get; private set; }
        public Guid LastActorUserId { get; private set; }

        public NewReservationResponse Response { get; } = new()
        {
            BookingId = NewReservationTestData.BookingId,
            BookingNumber = "BK-000777",
            HotelId = NewReservationTestData.HotelId,
            CustomerId = NewReservationTestData.CustomerId,
            BookingStatus = "Confirmed",
            PaymentStatus = "PartiallyPaid",
            CheckInDate = new DateOnly(2026, 6, 1),
            CheckoutDate = new DateOnly(2026, 6, 4),
            Nights = 3,
            TotalNights = 3,
            CurrencyCode = "INR",
            GrandTotalAmount = 15792m,
            PaidAmount = 2000m,
            BalanceAmount = 13792m,
            Message = "Reservation created successfully."
        };

        public Task<NewReservationResponse> CreateAsync(NewReservationRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            LastCreateRequest = request;
            LastActorUserId = actorUserId;
            return Task.FromResult(Response);
        }

        public Task<ConfirmReservationResponse> ConfirmAsync(Guid bookingId, ConfirmReservationRequest request, Guid actorUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
