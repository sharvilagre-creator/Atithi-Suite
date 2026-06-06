using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;
using Polly;

namespace AtithiSuite.Infrastructure.Repositories;

public class BookingRepository : IBookingRepository
{
    private readonly IDbConnectionFactory _db;
    private readonly IAsyncPolicy _retry;

    public BookingRepository(IDbConnectionFactory db, IAsyncPolicy retry)
    {
        _db = db;
        _retry = retry;
    }

    public Task<Booking?> GetByIdAsync(Guid bookingId) =>
        _retry.ExecuteAsync(async () =>
        {
            using var connection = _db.CreateConnection();
            using var grid = await connection.QueryMultipleAsync(new CommandDefinition(
                "dbo.sp_Booking_Bookings_Get",
                new { BookingId = bookingId },
                commandType: CommandType.StoredProcedure));

            return (await ReadBookingGraphAsync(grid)).SingleOrDefault();
        });

    public Task<List<Booking>> GetByCustomerAsync(Guid customerId) =>
        _retry.ExecuteAsync(async () =>
        {
            using var connection = _db.CreateConnection();
            using var grid = await connection.QueryMultipleAsync(new CommandDefinition(
                "dbo.sp_Booking_Bookings_ListByCustomer",
                new { CustomerId = customerId },
                commandType: CommandType.StoredProcedure));

            return await ReadBookingGraphAsync(grid);
        });

    public Task<List<Booking>> GetByHotelAsync(Guid hotelId) =>
        _retry.ExecuteAsync(async () =>
        {
            using var connection = _db.CreateConnection();
            using var grid = await connection.QueryMultipleAsync(new CommandDefinition(
                "dbo.sp_Booking_Bookings_ListByHotel",
                new { HotelId = hotelId },
                commandType: CommandType.StoredProcedure));

            return await ReadBookingGraphAsync(grid);
        });

    public async Task<Guid> CreateAsync(Booking booking, Guid roomTypeId)
    {
        using var connection = _db.CreateConnection();
        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "dbo.sp_CreateBooking",
                new
                {
                    BookingId = booking.BookingId,
                    HotelId = booking.HotelId,
                    RoomTypeId = roomTypeId,
                    UserId = booking.UserId,
                    CheckIn = booking.CheckInDate,
                    CheckOut = booking.CheckOutDate,
                    BaseAmount = booking.BaseAmount,
                    GstAmount = booking.GstAmount,
                    TotalAmount = booking.TotalAmount
                },
                commandType: CommandType.StoredProcedure));
        }
        catch (SqlException ex) when (ex.Number is >= 51000 and <= 51099)
        {
            return Guid.Empty;
        }

        return booking.BookingId;
    }

    public Task UpdateStatusAsync(Guid bookingId, string status) =>
        _retry.ExecuteAsync(async () =>
        {
            using var connection = _db.CreateConnection();
            await connection.ExecuteAsync(new CommandDefinition(
                "dbo.sp_Booking_Bookings_UpdateStatus",
                new { BookingId = bookingId, Status = status },
                commandType: CommandType.StoredProcedure));
        });

    public Task UpdateStatusAndReleaseInventoryAsync(Guid bookingId, string status) =>
        _retry.ExecuteAsync(async () =>
        {
            using var connection = _db.CreateConnection();
            await connection.ExecuteAsync(new CommandDefinition(
                "dbo.sp_Booking_Bookings_UpdateStatusReleaseInventory",
                new { BookingId = bookingId, Status = status },
                commandType: CommandType.StoredProcedure));
        });

    public Task RecordPaymentAndUpdateStatusAsync(Payment payment, string bookingStatus) =>
        _retry.ExecuteAsync(async () =>
        {
            using var connection = _db.CreateConnection();
            await connection.ExecuteAsync(new CommandDefinition(
                "dbo.sp_Payments_BookingPayments_RecordAndUpdateStatus",
                ToPaymentWorkflowParameters(payment, bookingStatus),
                commandType: CommandType.StoredProcedure));
        });

    public Task RecordPaymentCancelAndReleaseInventoryAsync(Payment payment, string bookingStatus) =>
        _retry.ExecuteAsync(async () =>
        {
            using var connection = _db.CreateConnection();
            await connection.ExecuteAsync(new CommandDefinition(
                "dbo.sp_Payments_BookingPayments_RecordCancelAndReleaseInventory",
                ToPaymentWorkflowParameters(payment, bookingStatus),
                commandType: CommandType.StoredProcedure));
        });

    public Task<int> ExpirePendingBookingsAsync(DateTime olderThanUtc) =>
        _retry.ExecuteAsync(async () =>
        {
            using var connection = _db.CreateConnection();
            return await connection.QuerySingleAsync<int>(new CommandDefinition(
                "dbo.sp_Booking_Bookings_ExpirePending",
                new { OlderThanUtc = olderThanUtc },
                commandType: CommandType.StoredProcedure));
        });

    private static object ToPaymentWorkflowParameters(Payment payment, string bookingStatus) => new
    {
        payment.PaymentId,
        payment.BookingId,
        payment.Provider,
        payment.TransactionId,
        payment.Amount,
        payment.Status,
        payment.PaidAt,
        BookingStatus = bookingStatus
    };

    private static async Task<List<Booking>> ReadBookingGraphAsync(SqlMapper.GridReader grid)
    {
        var bookings = (await grid.ReadAsync<Booking>()).ToList();
        var hotels = (await grid.ReadAsync<Hotel>()).ToDictionary(hotel => hotel.HotelId);
        var addresses = (await grid.ReadAsync<HotelAddress>()).GroupBy(address => address.HotelId).ToDictionary(group => group.Key, group => (ICollection<HotelAddress>)group.ToList());
        var users = (await grid.ReadAsync<User>()).ToDictionary(user => user.UserId);
        var bookingRooms = (await grid.ReadAsync<BookingRoom>()).GroupBy(room => room.BookingId).ToDictionary(group => group.Key, group => (ICollection<BookingRoom>)group.ToList());
        var rooms = (await grid.ReadAsync<Room>()).ToDictionary(room => room.RoomId);
        var roomTypes = (await grid.ReadAsync<RoomType>()).ToDictionary(roomType => roomType.RoomTypeId);
        var payments = (await grid.ReadAsync<Payment>()).ToDictionary(payment => payment.BookingId);
        var reviews = (await grid.ReadAsync<Review>()).ToDictionary(review => review.BookingId);

        foreach (var hotel in hotels.Values)
        {
            hotel.Addresses = addresses.TryGetValue(hotel.HotelId, out var hotelAddresses)
                ? hotelAddresses
                : new List<HotelAddress>();
        }

        foreach (var room in rooms.Values)
        {
            if (roomTypes.TryGetValue(room.RoomTypeId, out var roomType))
            {
                room.RoomType = roomType;
            }
        }

        foreach (var booking in bookings)
        {
            if (hotels.TryGetValue(booking.HotelId, out var hotel))
            {
                booking.Hotel = hotel;
            }

            if (users.TryGetValue(booking.UserId, out var user))
            {
                booking.User = user;
            }

            if (bookingRooms.TryGetValue(booking.BookingId, out var roomsForBooking))
            {
                foreach (var bookingRoom in roomsForBooking)
                {
                    bookingRoom.Booking = booking;
                    if (rooms.TryGetValue(bookingRoom.RoomId, out var room))
                    {
                        bookingRoom.Room = room;
                    }
                }

                booking.BookingRooms = roomsForBooking;
            }

            if (payments.TryGetValue(booking.BookingId, out var payment))
            {
                payment.Booking = booking;
                booking.Payment = payment;
            }

            if (reviews.TryGetValue(booking.BookingId, out var review))
            {
                review.Booking = booking;
                booking.Review = review;
            }
        }

        return bookings;
    }
}
