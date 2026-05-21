namespace AtithiSuite.Core.Interfaces;

public interface ICustomerBookingRepository
{
    Task<CustomerIdentityScopeRecord> GetCustomerScopeAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<CustomerPagedResultRecord<PublicHotelRecord>> SearchPublicHotelsAsync(PublicHotelSearchCriteria criteria, CancellationToken cancellationToken = default);
    Task<PublicHotelRecord?> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<PublicRoomTypeRecord?> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default);
    Task<int?> GetPublicBookingSourceIdAsync(CancellationToken cancellationToken = default);
    Task<int?> GetDefaultCustomerTypeIdAsync(CancellationToken cancellationToken = default);
    Task<int?> GetDefaultGuestTypeIdAsync(CancellationToken cancellationToken = default);
    Task<bool> IsPayAtHotelAllowedAsync(Guid hotelId, Guid ratePlanId, CancellationToken cancellationToken = default);
    Task<CustomerOwnedBookingRecord?> GetOwnedBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
    Task<CustomerOwnedBookingRecord?> GetOwnedBookingByNumberAsync(string bookingNumber, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
    Task<CustomerPagedResultRecord<CustomerOwnedBookingRecord>> ListOwnedBookingsAsync(CustomerBookingListCriteria criteria, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CustomerOwnedBookingRoomRecord>> GetOwnedBookingRoomsAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CustomerOwnedPaymentRecord>> GetOwnedBookingPaymentsAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<CustomerOwnedPaymentRecord?> GetOwnedPaymentAsync(Guid paymentId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
    Task<CustomerPaymentSessionRecord> CreatePaymentSessionAsync(CustomerPaymentSessionCommand command, CancellationToken cancellationToken = default);
    Task<CustomerProfileRecord?> GetProfileAsync(CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
    Task<CustomerProfileRecord> UpsertProfileAsync(CustomerProfileUpdateCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
}

public sealed class PublicHotelSearchCriteria
{
    public string? Destination { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckoutDate { get; set; }
    public int Adults { get; set; } = 2;
    public int Children { get; set; }
    public int Rooms { get; set; } = 1;
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public IReadOnlyList<string> Amenities { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> PropertyTypes { get; set; } = Array.Empty<string>();
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class CustomerBookingListCriteria
{
    public string? Status { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class CustomerPagedResultRecord<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class CustomerIdentityScopeRecord
{
    public Guid UserId { get; set; }
    public IReadOnlyList<Guid> CustomerIds { get; set; } = Array.Empty<Guid>();
    public IReadOnlyList<Guid> GuestIds { get; set; } = Array.Empty<Guid>();
    public string? Email { get; set; }
    public string? MobileNumber { get; set; }

    public bool HasLinkedIdentity =>
        CustomerIds.Count > 0 ||
        GuestIds.Count > 0 ||
        !string.IsNullOrWhiteSpace(Email) ||
        !string.IsNullOrWhiteSpace(MobileNumber);
}

public sealed class PublicHotelRecord
{
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? PostalCode { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public byte? StarRating { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public decimal LowestPricePerNight { get; set; }
    public string CheckInTime { get; set; } = "14:00";
    public string CheckOutTime { get; set; } = "11:00";
    public bool PayAtHotelAvailable { get; set; }
    public bool OnlinePaymentAvailable { get; set; }
    public IReadOnlyList<string> ImageUrls { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Amenities { get; set; } = Array.Empty<string>();
    public IReadOnlyList<PublicRoomTypeRecord> RoomTypes { get; set; } = Array.Empty<PublicRoomTypeRecord>();
    public IReadOnlyList<string> Policies { get; set; } = Array.Empty<string>();
}

public sealed class PublicRoomTypeRecord
{
    public Guid RoomTypeId { get; set; }
    public Guid HotelId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int BaseOccupancy { get; set; }
    public int MaxOccupancy { get; set; }
    public int MaxAdults { get; set; }
    public int MaxChildren { get; set; }
    public decimal BaseRate { get; set; }
    public int AvailableRooms { get; set; }
    public IReadOnlyList<string> ImageUrls { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Amenities { get; set; } = Array.Empty<string>();
    public IReadOnlyList<PublicRatePlanRecord> RatePlans { get; set; } = Array.Empty<PublicRatePlanRecord>();
}

public sealed class PublicRatePlanRecord
{
    public Guid RatePlanId { get; set; }
    public string RatePlanName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsRefundable { get; set; }
    public bool PayAtHotelAllowed { get; set; }
    public bool OnlinePaymentRequired { get; set; }
    public int? MinimumStayNights { get; set; }
    public int? MaximumStayNights { get; set; }
    public int? CancellationPolicyId { get; set; }
    public string? CancellationPolicyName { get; set; }
    public string? CancellationPolicySummary { get; set; }
    public bool CancellationRefundAllowed { get; set; } = true;
}

public sealed class CustomerOwnedBookingRecord
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public Guid? CustomerId { get; set; }
    public Guid? PrimaryGuestId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Nights { get; set; }
    public int Rooms { get; set; }
    public int Guests { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = "INR";
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public decimal RefundDueAmount { get; set; }
    public string? GuestName { get; set; }
    public string? GuestEmail { get; set; }
    public string? GuestMobileNumber { get; set; }
    public string? SpecialRequests { get; set; }
    public string? HeroImageUrl { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class CustomerOwnedBookingRoomRecord
{
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public Guid? RatePlanId { get; set; }
    public string? RatePlanName { get; set; }
    public int Rooms { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public decimal LineTotalAmount { get; set; }
}

public sealed class CustomerOwnedPaymentRecord
{
    public Guid PaymentId { get; set; }
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string? ReceiptNumber { get; set; }
    public string PaymentType { get; set; } = string.Empty;
    public string PaymentMode { get; set; } = string.Empty;
    public decimal PaymentAmount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime? PaidOnUtc { get; set; }
    public string? TransactionReference { get; set; }
}

public sealed class CustomerPaymentSessionCommand
{
    public Guid BookingId { get; set; }
    public Guid ActorUserId { get; set; }
    public decimal AmountDue { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string ProviderName { get; set; } = "OfflineGateway";
    public string? ReturnUrl { get; set; }
    public string? CancelUrl { get; set; }
}

public sealed class CustomerPaymentSessionRecord
{
    public string PaymentSessionId { get; set; } = string.Empty;
    public Guid BookingId { get; set; }
    public decimal AmountDue { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string ProviderName { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public DateTime ExpiresOnUtc { get; set; }
}

public sealed class CustomerProfileRecord
{
    public Guid? CustomerId { get; set; }
    public Guid UserId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? MobileNumber { get; set; }
    public string PreferredCurrency { get; set; } = "INR";
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? PostalCode { get; set; }
}

public sealed class CustomerProfileUpdateCommand
{
    public Guid UserId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? MobileNumber { get; set; }
    public string PreferredCurrency { get; set; } = "INR";
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? PostalCode { get; set; }
}
