namespace AtithiSuite.Application.DTOs.Hotel;

public sealed class HotelOperationalSettingsListQuery
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public string? Search { get; set; }
    public Guid? HotelId { get; set; }
    public string? Status { get; set; }
    public string? Sort { get; set; }
}

public sealed class UpsertHotelOperationalSettingsRequest
{
    public Guid HotelId { get; set; }
    public string DefaultCheckInTime { get; set; } = "14:00";
    public string DefaultCheckoutTime { get; set; } = "11:00";
    public bool EarlyCheckInAllowed { get; set; }
    public bool LateCheckoutAllowed { get; set; }
    public int MinimumBookingNights { get; set; } = 1;
    public int? MaximumBookingNights { get; set; } = 30;
    public int? AdvanceBookingDays { get; set; } = 365;
    public bool SameDayBookingAllowed { get; set; } = true;
    public bool AutoRoomAssignment { get; set; } = true;
    public bool OverbookingAllowed { get; set; }
    public bool HousekeepingRequiredBeforeCheckIn { get; set; } = true;
    public string DefaultRoomStatusOnCheckout { get; set; } = "Dirty";
    public string Status { get; set; } = "Active";
}

public sealed class HotelOperationalSettingsDto
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string HotelCode { get; set; } = string.Empty;
    public string HotelName { get; set; } = string.Empty;
    public string DefaultCheckInTime { get; set; } = "14:00";
    public string DefaultCheckoutTime { get; set; } = "11:00";
    public bool EarlyCheckInAllowed { get; set; }
    public bool LateCheckoutAllowed { get; set; }
    public int MinimumBookingNights { get; set; } = 1;
    public int? MaximumBookingNights { get; set; }
    public int? AdvanceBookingDays { get; set; }
    public bool SameDayBookingAllowed { get; set; }
    public bool AutoRoomAssignment { get; set; }
    public bool OverbookingAllowed { get; set; }
    public bool HousekeepingRequiredBeforeCheckIn { get; set; }
    public string DefaultRoomStatusOnCheckout { get; set; } = "Dirty";
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
}
