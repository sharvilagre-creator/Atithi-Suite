using AtithiSuite.Application.DTOs.Availability;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Core.Queries;
using Xunit;

namespace AtithiSuite.API.Tests.Availability;

public class AvailabilitySearchBookingHandoffTests
{
    [Fact]
    public async Task CreateAsync_RevalidatesAvailabilityAndDoesNotCreateBooking_WhenNoOptionIsAvailable()
    {
        var hotelId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var roomTypeId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var customerId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var bookingRepository = new RecordingBookingRepository();
        var availabilityService = new RecordingAvailabilitySearchService(new AvailabilitySearchResponse
        {
            HotelId = hotelId,
            CheckInDate = new DateOnly(2026, 6, 1),
            CheckoutDate = new DateOnly(2026, 6, 4),
            Items = []
        });
        var roomRepository = new StubRoomRepository(new RoomType
        {
            RoomTypeId = roomTypeId,
            HotelId = hotelId,
            IsActive = true,
            Status = "Active",
            MaxAdults = 2,
            MaxChildren = 1,
            MaxOccupancy = 3
        });
        var service = new BookingService(
            bookingRepository,
            new StubHotelRepository(),
            roomRepository,
            availabilityService,
            new StubBookingQuoteService());

        var result = await service.CreateAsync(new CreateBookingRequest
        {
            HotelId = hotelId,
            RoomTypeId = roomTypeId,
            CheckInDate = new DateOnly(2026, 6, 1),
            CheckOutDate = new DateOnly(2026, 6, 4),
            Adults = 2
        }, customerId);

        Assert.Null(result);
        var availabilityRequest = Assert.Single(availabilityService.Requests);
        Assert.Equal(hotelId, availabilityRequest.HotelId);
        Assert.Equal(roomTypeId, availabilityRequest.RoomTypeId);
        Assert.Equal(new DateOnly(2026, 6, 1), availabilityRequest.CheckInDate);
        Assert.Equal(new DateOnly(2026, 6, 4), availabilityRequest.CheckoutDate);
        Assert.Equal(0, bookingRepository.CreateCalls);
    }

    private sealed class RecordingAvailabilitySearchService : IAvailabilitySearchService
    {
        private readonly AvailabilitySearchResponse _response;

        public RecordingAvailabilitySearchService(AvailabilitySearchResponse response) => _response = response;

        public List<AvailabilitySearchRequest> Requests { get; } = [];

        public Task<AvailabilitySearchResponse> SearchAsync(AvailabilitySearchRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            return Task.FromResult(_response);
        }
    }

    private sealed class RecordingBookingRepository : IBookingRepository
    {
        public int CreateCalls { get; private set; }

        public Task<Guid> CreateAsync(Booking booking, Guid roomTypeId)
        {
            CreateCalls++;
            return Task.FromResult(Guid.NewGuid());
        }

        public Task<int> ExpirePendingBookingsAsync(DateTime olderThanUtc) => Task.FromResult(0);
        public Task<Booking?> GetByIdAsync(Guid bookingId) => Task.FromResult<Booking?>(null);
        public Task<List<Booking>> GetByCustomerAsync(Guid customerId) => Task.FromResult(new List<Booking>());
        public Task<List<Booking>> GetByHotelAsync(Guid hotelId) => Task.FromResult(new List<Booking>());
        public Task RecordPaymentAndUpdateStatusAsync(Payment payment, string bookingStatus) => Task.CompletedTask;
        public Task RecordPaymentCancelAndReleaseInventoryAsync(Payment payment, string bookingStatus) => Task.CompletedTask;
        public Task UpdateStatusAsync(Guid bookingId, string status) => Task.CompletedTask;
        public Task UpdateStatusAndReleaseInventoryAsync(Guid bookingId, string status) => Task.CompletedTask;
    }

    private sealed class StubBookingQuoteService : IBookingQuoteService
    {
        public Task<BookingQuoteResponse> QuoteAsync(BookingQuoteRequest request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("This test exercises the availability fallback path.");
    }

    private sealed class StubRoomRepository : IRoomRepository
    {
        private readonly RoomType? _roomType;

        public StubRoomRepository(RoomType? roomType) => _roomType = roomType;

        public Task<RoomType?> GetRoomTypeByIdAsync(Guid roomTypeId) => Task.FromResult(_roomType);
        public Task<List<RoomType>> GetRoomTypesByHotelAsync(Guid hotelId) => Task.FromResult(new List<RoomType>());
        public Task<Guid> CreateRoomTypeAsync(RoomType roomType) => Task.FromResult(Guid.NewGuid());
        public Task<Room?> GetRoomByIdAsync(Guid roomId) => Task.FromResult<Room?>(null);
        public Task<Guid> CreateRoomAsync(Room room) => Task.FromResult(Guid.NewGuid());
        public Task GenerateAvailabilityAsync(Guid roomId, int days = 365) => Task.CompletedTask;
        public Task BlockDatesAsync(Guid roomId, IEnumerable<DateOnly> dates) => Task.CompletedTask;
        public Task UnblockDatesAsync(Guid roomId, IEnumerable<DateOnly> dates) => Task.CompletedTask;
    }

    private sealed class StubHotelRepository : IHotelRepository
    {
        public Task<Hotel?> GetByIdAsync(Guid hotelId) => Task.FromResult<Hotel?>(null);
        public Task<List<Hotel>> GetByOwnerAsync(Guid ownerId) => Task.FromResult(new List<Hotel>());
        public Task<Guid> CreateAsync(Hotel hotel) => Task.FromResult(Guid.NewGuid());
        public Task UpdateAsync(Hotel hotel) => Task.CompletedTask;
        public Task DeleteAsync(Guid hotelId) => Task.CompletedTask;
        public Task<bool> DeactivateAsync(Guid hotelId) => Task.FromResult(true);
        public Task<int?> GetPropertyTypeIdByCodeAsync(string propertyTypeCode) => Task.FromResult<int?>(null);
        public Task<int?> GetTimeZoneIdByCodeAsync(string timeZoneCode) => Task.FromResult<int?>(null);
        public Task<List<HotelSearchResult>> SearchAsync(HotelSearchRequest request) => Task.FromResult(new List<HotelSearchResult>());
    }
}
