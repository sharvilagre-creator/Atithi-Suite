namespace AtithiSuite.Core.Entities;

public class Booking
{
    public Guid BookingId { get; set; }
    public Guid HotelId { get; set; }
    public Guid UserId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckOutDate { get; set; }
    public string BookingStatus { get; set; } = "Draft";
    public decimal BaseAmount { get; set; }
    public decimal GstAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime CreatedAt { get; set; }

    public Hotel Hotel { get; set; } = null!;
    public User User { get; set; } = null!;
    public ICollection<BookingRoom> BookingRooms { get; set; } = new List<BookingRoom>();
    public Payment? Payment { get; set; }
    public Review? Review { get; set; }
}
