namespace AtithiSuite.Core.Interfaces;

public interface ICustomerPaymentHoldExpiryRepository
{
    Task<int> ExpireCustomerPaymentHoldsAsync(DateTime utcNow, Guid actorUserId, CancellationToken cancellationToken = default);
}

public interface ICustomerBookingRepository
{
    Task<CustomerIdentityScopeRecord> GetCustomerScopeAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<CustomerAccountRecord> GetOrCreateCustomerAccountAsync(string? mobileNumber, string? email, CancellationToken cancellationToken = default) =>
        Task.FromResult(new CustomerAccountRecord
        {
            CustomerAccountId = Guid.NewGuid(),
            MobileNumber = mobileNumber,
            Email = email,
            IsMobileVerified = !string.IsNullOrWhiteSpace(mobileNumber),
            IsEmailVerified = !string.IsNullOrWhiteSpace(email),
            Status = "Active",
            CreatedOnUtc = DateTime.UtcNow
        });
    Task<CustomerOtpCreateRecord> CreateCustomerOtpAsync(CustomerOtpCreateCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult(new CustomerOtpCreateRecord { OtpRequestId = Guid.NewGuid(), ExpiresOnUtc = command.ExpiresOnUtc });
    Task<CustomerOtpRecord?> GetCustomerOtpAsync(Guid otpRequestId, CancellationToken cancellationToken = default) =>
        Task.FromResult<CustomerOtpRecord?>(null);
    Task MarkCustomerOtpAttemptAsync(Guid otpRequestId, bool isVerified, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
    Task<CustomerSessionRecord> CreateCustomerSessionAsync(CustomerSessionCreateCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult(new CustomerSessionRecord
        {
            SessionId = Guid.NewGuid(),
            CustomerAccountId = command.CustomerAccountId,
            RefreshTokenHash = command.RefreshTokenHash,
            DeviceId = command.DeviceId,
            UserAgent = command.UserAgent,
            IpAddressHash = command.IpAddressHash,
            ExpiresOnUtc = command.ExpiresOnUtc,
            CreatedOnUtc = DateTime.UtcNow
        });
    Task<CustomerSessionRecord?> GetCustomerSessionAsync(string refreshTokenHash, CancellationToken cancellationToken = default) =>
        Task.FromResult<CustomerSessionRecord?>(null);
    Task<CustomerSessionRecord?> RevokeCustomerSessionAsync(CustomerSessionRevokeCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<CustomerSessionRecord?>(null);
    Task<CustomerApiIdempotencyKeyRecord?> TryCreateApiIdempotencyKeyAsync(CustomerApiIdempotencyKeyCreateCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<CustomerApiIdempotencyKeyRecord?>(new CustomerApiIdempotencyKeyRecord
        {
            Id = Guid.NewGuid(),
            IdempotencyKey = command.IdempotencyKey,
            Endpoint = command.Endpoint,
            CustomerAccountId = command.CustomerAccountId,
            RequestHash = command.RequestHash,
            ExpiresOnUtc = command.ExpiresOnUtc,
            CreatedOnUtc = DateTime.UtcNow
        });
    Task<CustomerApiIdempotencyKeyRecord?> GetApiIdempotencyKeyAsync(string endpoint, string idempotencyKey, CancellationToken cancellationToken = default) =>
        Task.FromResult<CustomerApiIdempotencyKeyRecord?>(null);
    Task<CustomerApiIdempotencyKeyRecord?> CompleteApiIdempotencyKeyAsync(CustomerApiIdempotencyKeyCompleteCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<CustomerApiIdempotencyKeyRecord?>(null);
    Task<CustomerPagedResultRecord<PublicHotelRecord>> SearchPublicHotelsAsync(PublicHotelSearchCriteria criteria, CancellationToken cancellationToken = default);
    Task<PublicHotelRecord?> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<PublicHotelRecord?> GetPublicHotelAsync(Guid hotelId, string languageCode, CancellationToken cancellationToken = default) =>
        GetPublicHotelAsync(hotelId, cancellationToken);
    Task<IReadOnlyList<PublicRoomTypeRecord>> GetPublicHotelRoomsAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PublicRoomTypeRecord>>(Array.Empty<PublicRoomTypeRecord>());
    Task<IReadOnlyList<PublicRoomTypeRecord>> GetPublicHotelRoomsAsync(Guid hotelId, string languageCode, CancellationToken cancellationToken = default) =>
        GetPublicHotelRoomsAsync(hotelId, cancellationToken);
    Task<PublicRoomTypeRecord?> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default);
    Task<PublicRoomTypeRecord?> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, string languageCode, CancellationToken cancellationToken = default) =>
        GetPublicRoomTypeAsync(hotelId, roomTypeId, cancellationToken);
    Task<IReadOnlyList<string>> GetPublicHotelAmenitiesAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
    Task<IReadOnlyList<string>> GetPublicHotelAmenitiesAsync(Guid hotelId, string languageCode, CancellationToken cancellationToken = default) =>
        GetPublicHotelAmenitiesAsync(hotelId, cancellationToken);
    Task<IReadOnlyList<string>> GetPublicHotelPoliciesAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
    Task<IReadOnlyList<string>> GetPublicHotelPoliciesAsync(Guid hotelId, string languageCode, CancellationToken cancellationToken = default) =>
        GetPublicHotelPoliciesAsync(hotelId, cancellationToken);
    Task<IReadOnlyList<string>> GetPublicHotelGalleryAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
    Task<IReadOnlyList<PublicReviewRecord>> GetApprovedPublicReviewsAsync(Guid hotelId, int pageSize = 10, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PublicReviewRecord>>(Array.Empty<PublicReviewRecord>());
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
    Task<string> UpdatePreferredLanguageAsync(CustomerLanguageUpdateCommandRecord command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
        Task.FromResult(command.PreferredLanguageCode);
    Task<CustomerNotificationPreferencesRecord?> GetNotificationPreferencesAsync(CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
        Task.FromResult<CustomerNotificationPreferencesRecord?>(null);
    Task<CustomerNotificationPreferencesRecord> UpsertNotificationPreferencesAsync(CustomerNotificationPreferencesCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
        Task.FromResult<CustomerNotificationPreferencesRecord>(command);
    Task<CustomerReviewRecord?> GetReviewForBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
        Task.FromResult<CustomerReviewRecord?>(null);
    Task<CustomerReviewRecord> SubmitReviewAsync(CustomerReviewCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
        Task.FromResult(new CustomerReviewRecord
        {
            ReviewId = Guid.NewGuid(),
            BookingId = command.BookingId,
            Rating = command.Rating,
            Title = command.Title,
            Comment = command.Comment,
            Status = "PendingModeration",
            SubmittedOnUtc = DateTime.UtcNow
        });
    Task<MobileDeviceRegistrationRecord> UpsertMobileDeviceAsync(MobileDeviceRegistrationCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
        Task.FromResult(new MobileDeviceRegistrationRecord { DeviceRegistrationId = Guid.NewGuid(), DeviceToken = command.DeviceToken, Platform = command.Platform, LastSeenOnUtc = DateTime.UtcNow });
    Task<bool> UnregisterMobileDeviceAsync(MobileDeviceUnregisterCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
        Task.FromResult(true);
    Task<CustomerPagedResultRecord<CustomerNotificationRecord>> ListNotificationsAsync(CustomerNotificationCriteria criteria, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
        Task.FromResult(new CustomerPagedResultRecord<CustomerNotificationRecord> { Items = Array.Empty<CustomerNotificationRecord>(), Page = criteria.Page, PageSize = criteria.PageSize });
    Task<CustomerNotificationRecord?> MarkNotificationReadAsync(Guid notificationId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
        Task.FromResult<CustomerNotificationRecord?>(null);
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
    public string LanguageCode { get; set; } = "en-IN";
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
    public Guid? CustomerAccountId { get; set; }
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

public sealed class CustomerSessionCreateCommand
{
    public Guid CustomerAccountId { get; set; }
    public string RefreshTokenHash { get; set; } = string.Empty;
    public string? DeviceId { get; set; }
    public string? UserAgent { get; set; }
    public string? IpAddressHash { get; set; }
    public DateTime ExpiresOnUtc { get; set; }
}

public sealed class CustomerSessionRevokeCommand
{
    public Guid? SessionId { get; set; }
    public string? RefreshTokenHash { get; set; }
    public DateTime RevokedOnUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CustomerSessionRecord
{
    public Guid SessionId { get; set; }
    public Guid CustomerAccountId { get; set; }
    public string RefreshTokenHash { get; set; } = string.Empty;
    public string? DeviceId { get; set; }
    public string? UserAgent { get; set; }
    public string? IpAddressHash { get; set; }
    public DateTime ExpiresOnUtc { get; set; }
    public DateTime? RevokedOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public bool IsActive => RevokedOnUtc is null && ExpiresOnUtc > DateTime.UtcNow;
}

public sealed class CustomerApiIdempotencyKeyCreateCommand
{
    public string IdempotencyKey { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public Guid? CustomerAccountId { get; set; }
    public string RequestHash { get; set; } = string.Empty;
    public DateTime ExpiresOnUtc { get; set; }
}

public sealed class CustomerApiIdempotencyKeyCompleteCommand
{
    public string IdempotencyKey { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public int ResponseStatusCode { get; set; }
    public string? ResponseBody { get; set; }
}

public sealed class CustomerApiIdempotencyKeyRecord
{
    public Guid Id { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public Guid? CustomerAccountId { get; set; }
    public string RequestHash { get; set; } = string.Empty;
    public int? ResponseStatusCode { get; set; }
    public string? ResponseBody { get; set; }
    public DateTime ExpiresOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class PublicHotelRecord
{
    public Guid HotelId { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string HotelName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public bool TranslationFallbackUsed { get; set; }
    public string? SeoTitle { get; set; }
    public string? SeoDescription { get; set; }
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
    public string Slug { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public bool TranslationFallbackUsed { get; set; }
    public string? SeoTitle { get; set; }
    public string? SeoDescription { get; set; }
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

public class PublicReviewRecord
{
    public Guid ReviewId { get; set; }
    public Guid BookingId { get; set; }
    public Guid HotelId { get; set; }
    public string? ReviewerName { get; set; }
    public int Rating { get; set; }
    public string? Title { get; set; }
    public string? Comment { get; set; }
    public string Status { get; set; } = "Approved";
    public DateTime SubmittedOnUtc { get; set; }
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
    public string PaymentPurpose { get; set; } = "BookingPayment";
    public string? ReturnUrl { get; set; }
    public string? CancelUrl { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTime? HoldExpiresOnUtc { get; set; }
}

public sealed class CustomerPaymentSessionRecord
{
    public string PaymentSessionId { get; set; } = string.Empty;
    public Guid BookingId { get; set; }
    public decimal AmountDue { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string ProviderName { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public string? ProviderPaymentId { get; set; }
    public string? ProviderOrderId { get; set; }
    public string? MaskedProviderReference { get; set; }
    public DateTime ExpiresOnUtc { get; set; }
    public bool Replayed { get; set; }
}

public sealed class CustomerPaymentSessionSuccessCommand
{
    public string PaymentSessionId { get; set; } = string.Empty;
    public string? ProviderPaymentId { get; set; }
    public string? ProviderOrderId { get; set; }
    public string? MaskedProviderReference { get; set; }
    public decimal? AmountPaid { get; set; }
    public DateTime PaidOnUtc { get; set; } = DateTime.UtcNow;
    public Guid ActorUserId { get; set; }
}

public sealed class CustomerPaymentSessionFailureCommand
{
    public string PaymentSessionId { get; set; } = string.Empty;
    public string? ProviderPaymentId { get; set; }
    public string? ProviderOrderId { get; set; }
    public string? FailureReason { get; set; }
    public Guid ActorUserId { get; set; }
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
    public string PreferredLanguageCode { get; set; } = "en-IN";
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

public sealed class CustomerLanguageUpdateCommandRecord
{
    public Guid UserId { get; set; }
    public string PreferredLanguageCode { get; set; } = "en-IN";
}

public class CustomerNotificationPreferencesRecord
{
    public bool AllowEmail { get; set; } = true;
    public bool AllowSms { get; set; } = true;
    public bool AllowWhatsApp { get; set; } = true;
    public bool AllowPush { get; set; } = true;
    public bool BookingUpdates { get; set; } = true;
    public bool PaymentUpdates { get; set; } = true;
    public bool MarketingMessages { get; set; }
    public string PreferredLanguageCode { get; set; } = "en-IN";
}

public sealed class CustomerNotificationPreferencesCommand : CustomerNotificationPreferencesRecord
{
    public Guid UserId { get; set; }
}

public sealed class CustomerReviewCommand
{
    public Guid BookingId { get; set; }
    public Guid ActorUserId { get; set; }
    public int Rating { get; set; }
    public string? Title { get; set; }
    public string? Comment { get; set; }
}

public sealed class CustomerReviewRecord : PublicReviewRecord
{
}

public sealed class MobileDeviceRegistrationCommand
{
    public Guid UserId { get; set; }
    public string? DeviceId { get; set; }
    public string DeviceToken { get; set; } = string.Empty;
    public string Platform { get; set; } = string.Empty;
    public string? PushProvider { get; set; }
    public string? DeviceName { get; set; }
    public string? AppVersion { get; set; }
    public string? OsVersion { get; set; }
}

public sealed class MobileDeviceUnregisterCommand
{
    public Guid UserId { get; set; }
    public string? DeviceId { get; set; }
    public string? DeviceToken { get; set; }
}

public sealed class MobileDeviceRegistrationRecord
{
    public Guid DeviceRegistrationId { get; set; }
    public string DeviceToken { get; set; } = string.Empty;
    public string Platform { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime LastSeenOnUtc { get; set; }
}

public sealed class CustomerNotificationCriteria
{
    public bool UnreadOnly { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class CustomerNotificationRecord
{
    public Guid NotificationId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Channel { get; set; } = "InApp";
    public bool IsRead { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ReadOnUtc { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
}
