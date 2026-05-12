namespace AtithiSuite.Application.DTOs.Booking;

public class CreateBookingRequest
{
    public Guid HotelId { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckOutDate { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int Rooms { get; set; } = 1;
    public int ExtraBeds { get; set; }
    public string? PromoCode { get; set; }
    public string? AvailabilityOptionId { get; set; }
    public string? QuoteId { get; set; }
}

public class BookingDto
{
    public Guid BookingId { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string? City { get; set; }
    public Guid UserId { get; set; }
    public string GuestName { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckOutDate { get; set; }
    public int Nights { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal BaseAmount { get; set; }
    public decimal GstAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<BookingRoomDto> Rooms { get; set; } = new();
    public PaymentDto? Payment { get; set; }
}

public class BookingRoomDto
{
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public decimal PricePerNight { get; set; }
}

public class BookingSummaryDto
{
    public Guid BookingId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckOutDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
}

public class PaymentDto
{
    public Guid PaymentId { get; set; }
    public string? Provider { get; set; }
    public string? TransactionId { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? PaidAt { get; set; }
}

public class InitiatePaymentRequest
{
    public Guid BookingId { get; set; }
    public string Provider { get; set; } = "Razorpay"; // Razorpay | Stripe
}

public class ConfirmPaymentRequest
{
    public Guid BookingId { get; set; }
    public string TransactionId { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
}

public class OwnerDashboardDto
{
    public List<HotelStatsDto> Hotels { get; set; } = new();
}

public class HotelStatsDto
{
    public Guid HotelId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int TotalBookings { get; set; }
    public decimal TotalRevenue { get; set; }
    public double OccupancyLast30Days { get; set; }
}

public class AdminStatsDto
{
    public int TotalUsers { get; set; }
    public int TotalActiveHotels { get; set; }
    public int TotalBookings { get; set; }
    public decimal TotalRevenue { get; set; }
}
