namespace AtithiSuite.Core.Entities;

public class Review
{
    public Guid ReviewId { get; set; }
    public Guid BookingId { get; set; }
    public Guid HotelId { get; set; }
    public Guid UserId { get; set; }
    public byte Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }

    public Booking Booking { get; set; } = null!;
    public Hotel Hotel { get; set; } = null!;
    public User User { get; set; } = null!;
}
