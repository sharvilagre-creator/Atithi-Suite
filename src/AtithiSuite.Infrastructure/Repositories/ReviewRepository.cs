using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly IDbConnectionFactory _db;

    public ReviewRepository(IDbConnectionFactory db) => _db = db;

    public async Task<bool> ExistsForBookingAsync(Guid bookingId)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_Reviews_Reviews_ExistsForBooking",
            new { BookingId = bookingId },
            commandType: CommandType.StoredProcedure));
    }

    public async Task CreateAsync(Review review)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_Reviews_Reviews_Create",
            new
            {
                review.ReviewId,
                review.BookingId,
                review.HotelId,
                review.UserId,
                review.Rating,
                review.Comment,
                review.CreatedAt
            },
            commandType: CommandType.StoredProcedure));
    }

    public async Task<IList<Review>> GetByHotelAsync(Guid hotelId)
    {
        using var connection = _db.CreateConnection();
        using var grid = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_Reviews_Reviews_ListByHotel",
            new { HotelId = hotelId },
            commandType: CommandType.StoredProcedure));

        var reviews = (await grid.ReadAsync<Review>()).ToList();
        var users = (await grid.ReadAsync<User>()).ToDictionary(user => user.UserId);

        foreach (var review in reviews)
        {
            if (users.TryGetValue(review.UserId, out var user))
            {
                review.User = user;
            }
        }

        return reviews;
    }
}
