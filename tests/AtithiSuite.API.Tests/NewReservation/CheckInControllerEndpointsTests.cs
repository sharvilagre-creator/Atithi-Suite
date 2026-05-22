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

public sealed class CheckInControllerEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CheckInControllerEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Arrivals_ReturnsOperationalBookings()
    {
        var service = new StubCheckInService();
        var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICheckInService>();
                services.AddSingleton<ICheckInService>(service);
            });
        });

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Staff");
        var response = await client.GetAsync($"/api/v1/check-in/arrivals?hotelId={NewReservationTestData.HotelId}&date=2026-06-01&status=Confirmed");
        var payload = await response.Content.ReadFromJsonAsync<List<ArrivalBookingDto>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(payload);
        Assert.Single(payload);
        Assert.Equal(NewReservationTestData.BookingId, payload[0].BookingId);
        Assert.Equal(NewReservationTestData.HotelId, service.LastQuery?.HotelId);
        Assert.Equal(new DateOnly(2026, 6, 1), service.LastQuery?.Date);
    }

    [Fact]
    public async Task AssignRoom_UsesCurrentActor()
    {
        var service = new StubCheckInService();
        var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICheckInService>();
                services.AddSingleton<ICheckInService>(service);
            });
        });

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Staff");
        client.DefaultRequestHeaders.Add(TestAuthHandler.PermissionsHeader, ProductionPermissions.CheckInPerform);
        var response = await client.PostAsJsonAsync($"/api/v1/bookings/{NewReservationTestData.BookingId}/assign-room", new AssignRoomRequest
        {
            BookingRoomLineId = NewReservationTestData.BookingRoomLineId,
            RoomId = NewReservationTestData.RoomId,
            ReplaceExistingAssignment = true
        });
        var payload = await response.Content.ReadFromJsonAsync<RoomAssignmentResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(payload);
        Assert.Equal("101", payload.RoomNumber);
        Assert.Equal(AmenityTestData.OwnerId, service.LastActorUserId);
    }

    private sealed class StubCheckInService : ICheckInService
    {
        public CheckInListQuery? LastQuery { get; private set; }
        public Guid LastActorUserId { get; private set; }

        public Task<IReadOnlyList<ArrivalBookingDto>> GetArrivalsAsync(CheckInListQuery query, CancellationToken cancellationToken = default)
        {
            LastQuery = query;
            IReadOnlyList<ArrivalBookingDto> result =
            [
                new()
                {
                    BookingId = NewReservationTestData.BookingId,
                    BookingNumber = "BK-000777",
                    HotelId = NewReservationTestData.HotelId,
                    HotelName = "Sunshine Grand Hotel",
                    BookingStatus = "Confirmed",
                    PaymentStatus = "Unpaid",
                    CheckInDate = new DateOnly(2026, 6, 1),
                    CheckoutDate = new DateOnly(2026, 6, 3),
                    Nights = 2,
                    CustomerName = "Asha Patel",
                    PrimaryGuestName = "Asha Patel",
                    RequiredRooms = 1,
                    AssignedRooms = 0
                }
            ];
            return Task.FromResult(result);
        }

        public Task<ArrivalListResponse> GetHotelArrivalsAsync(Guid hotelId, CheckInListQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ArrivalListResponse
            {
                HotelId = hotelId,
                ArrivalDate = query.ArrivalDate ?? query.Date ?? new DateOnly(2026, 6, 1),
                Items = [],
                TotalCount = 0,
                PageNumber = 1,
                PageSize = 50
            });

        public Task<RoomAssignmentOptionsDto> GetRoomAssignmentOptionsAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<AssignableRoomDto>> GetAvailableRoomsAsync(Guid bookingId, AvailableRoomsRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AssignableRoomDto>>([]);

        public Task<RoomAssignmentResponse> AssignRoomAsync(Guid bookingId, AssignRoomRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            LastActorUserId = actorUserId;
            return Task.FromResult(new RoomAssignmentResponse
            {
                BookingId = bookingId,
                BookingNumber = "BK-000777",
                BookingStatus = "Confirmed",
                RoomNumber = "101",
                RequiredRooms = 1,
                AssignedRooms = 1,
                Message = "Room assigned successfully."
            });
        }

        public Task<OperationResponse> ReleaseRoomAssignmentAsync(Guid assignmentId, ReleaseRoomAssignmentRequest request, Guid actorUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OperationResponse { Success = true, Message = "Room assignment released." });

        public Task<CheckInReadinessDto> GetCheckInReadinessAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CheckInReadinessDto { BookingId = bookingId, BookingNumber = "BK-000777", CanCheckIn = true });

        public Task<CheckInResponse> CheckInAsync(Guid bookingId, CheckInRequest request, Guid actorUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<InHouseGuestsResponse> GetInHouseGuestsAsync(Guid hotelId, InHouseGuestsQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new InHouseGuestsResponse { HotelId = hotelId, Date = query.Date ?? new DateOnly(2026, 6, 1), Items = [], TotalCount = 0 });

        public Task<RegistrationCardDto> GetRegistrationCardAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new RegistrationCardDto { BookingNumber = "BK-000777", GuestName = "Asha Patel" });
    }
}
