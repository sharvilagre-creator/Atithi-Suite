using AtithiSuite.Application.DTOs.Review;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IReviewService
{
    Task<(bool Success, string? Error)> CreateAsync(CreateReviewRequest request, Guid customerId);
    Task<HotelReviewsDto> GetByHotelAsync(Guid hotelId);
}

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviewRepo;
    private readonly IBookingRepository _bookingRepo;

    public ReviewService(IReviewRepository reviewRepo, IBookingRepository bookingRepo)
    {
        _reviewRepo  = reviewRepo;
        _bookingRepo = bookingRepo;
    }

    public async Task<(bool Success, string? Error)> CreateAsync(CreateReviewRequest req, Guid customerId)
    {
        var booking = await _bookingRepo.GetByIdAsync(req.BookingId);
        if (booking is null || booking.UserId != customerId)
            return (false, "Booking not found.");

        if (booking.BookingStatus != "Confirmed")
            return (false, "You can only review completed confirmed stays.");

        if (DateOnly.FromDateTime(DateTime.UtcNow) <= booking.CheckOutDate)
            return (false, "You can only review after your check-out date.");

        if (await _reviewRepo.ExistsForBookingAsync(req.BookingId))
            return (false, "You have already reviewed this booking.");

        if (req.Rating < 1 || req.Rating > 5)
            return (false, "Rating must be between 1 and 5.");

        await _reviewRepo.CreateAsync(new Review
        {
            ReviewId  = Guid.NewGuid(),
            BookingId = req.BookingId,
            HotelId   = booking.HotelId,
            UserId    = customerId,
            Rating    = (byte)req.Rating,
            Comment   = req.Comment?.Trim(),
            CreatedAt = DateTime.UtcNow
        });

        return (true, null);
    }

    public async Task<HotelReviewsDto> GetByHotelAsync(Guid hotelId)
    {
        var reviews = await _reviewRepo.GetByHotelAsync(hotelId);
        var avg = reviews.Any() ? reviews.Average(r => (double)r.Rating) : 0;

        return new HotelReviewsDto
        {
            AverageRating = Math.Round(avg, 1),
            TotalReviews  = reviews.Count,
            Reviews       = reviews.Select(r => new ReviewDto
            {
                ReviewId     = r.ReviewId,
                ReviewerName = $"{r.User?.FirstName}".Trim(),
                Rating       = r.Rating,
                Comment      = r.Comment,
                CreatedAt    = r.CreatedAt
            }).ToList()
        };
    }
}
