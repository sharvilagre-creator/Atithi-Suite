using System.Text.Json;
using System.Text.Json.Serialization;

namespace AtithiSuite.Application.DTOs.Customer;

public sealed class CustomerPagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class CustomerApiErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public string MessageCode { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? TraceId { get; set; }
    public Dictionary<string, string[]> Errors { get; set; } = new();
}

public sealed class CustomerApiResponse<T>
{
    public bool Success { get; set; } = true;
    public string Message { get; set; } = string.Empty;
    public string MessageCode { get; set; } = string.Empty;
    public T? Data { get; set; }
    public string? TraceId { get; set; }
}

public sealed class CustomerApiErrorEnvelope
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string MessageCode { get; set; } = string.Empty;
    public IReadOnlyList<CustomerApiErrorDetailDto> Errors { get; set; } = Array.Empty<CustomerApiErrorDetailDto>();
    public string? TraceId { get; set; }
}

public sealed class CustomerApiErrorDetailDto
{
    public string Code { get; set; } = string.Empty;
    public string? Field { get; set; }
    public string Message { get; set; } = string.Empty;
}

public sealed class PublicHotelSearchQuery
{
    public string? Destination { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckoutDate { get; set; }
    public int Adults { get; set; } = 2;
    public int Children { get; set; }
    public int Rooms { get; set; } = 1;
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public List<string> Amenities { get; set; } = new();
    public List<string> PropertyTypes { get; set; } = new();
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class PublicHotelSummaryDto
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
    public byte? StarRating { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public decimal LowestPricePerNight { get; set; }
    public IReadOnlyList<string> ImageUrls { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Amenities { get; set; } = Array.Empty<string>();
    public bool PayAtHotelAvailable { get; set; }
    public bool OnlinePaymentAvailable { get; set; }
}

public sealed class PublicHotelDetailDto : PublicHotelSummaryDto
{
    public PublicAddressDto? Address { get; set; }
    public string CheckInTime { get; set; } = "14:00";
    public string CheckOutTime { get; set; } = "11:00";
    public IReadOnlyList<PublicRoomTypeDto> RoomTypes { get; set; } = Array.Empty<PublicRoomTypeDto>();
    public IReadOnlyList<string> Policies { get; set; } = Array.Empty<string>();
}

public sealed class PublicAddressDto
{
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? PostalCode { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
}

public sealed class PublicRoomTypeDto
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
    public IReadOnlyList<PublicRatePlanDto> RatePlans { get; set; } = Array.Empty<PublicRatePlanDto>();
}

public sealed class PublicRatePlanDto
{
    public Guid RatePlanId { get; set; }
    public string RatePlanName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsRefundable { get; set; }
    public bool PayAtHotelAllowed { get; set; }
    public bool OnlinePaymentRequired { get; set; }
    public int? MinimumStayNights { get; set; }
    public int? MaximumStayNights { get; set; }
    public CustomerPolicySummaryDto? CancellationPolicy { get; set; }
}

public sealed class CustomerAvailabilitySearchRequest
{
    public Guid HotelId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int Rooms { get; set; } = 1;
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public string? PromoCode { get; set; }
}

public sealed class CustomerAvailabilitySearchResponse
{
    public Guid HotelId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Nights { get; set; }
    public int RoomsRequested { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public CustomerPromoSummaryDto? Promo { get; set; }
    public IReadOnlyList<CustomerAvailabilityOptionDto> Options { get; set; } = Array.Empty<CustomerAvailabilityOptionDto>();
    public string Message { get; set; } = string.Empty;
}

public sealed class CustomerBookingQuoteRequest
{
    public Guid HotelId { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int Rooms { get; set; } = 1;
    public int ExtraBeds { get; set; }
    public string? PromoCode { get; set; }
    public string? AvailabilityOptionId { get; set; }
    public List<CustomerBookingRoomLineInputDto> RoomLines { get; set; } = new();
}

public sealed class CustomerBookingRoomLineInputDto
{
    public int LineNumber { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public int Rooms { get; set; } = 1;
    public int NumberOfRooms { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int ExtraBeds { get; set; }
    public string? AvailabilityOptionId { get; set; }
    public string? QuoteToken { get; set; }
}

public sealed class CustomerAvailabilityOptionDto
{
    public string OptionId { get; set; } = string.Empty;
    public string QuoteId { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public Guid RatePlanId { get; set; }
    public string RatePlanName { get; set; } = string.Empty;
    public int AvailableRooms { get; set; }
    public int Nights { get; set; }
    public int Rooms { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int ExtraBeds { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public decimal RoomCharges { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotalAmount { get; set; }
    public decimal AdvanceRequiredAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public CustomerPolicySummaryDto? CancellationPolicy { get; set; }
    public CustomerPolicySummaryDto? NoShowPolicy { get; set; }
    public CustomerPromoSummaryDto? Promo { get; set; }
    public IReadOnlyList<CustomerAvailabilityRoomLineDto> RoomLines { get; set; } = Array.Empty<CustomerAvailabilityRoomLineDto>();
}

public sealed class CustomerAvailabilityRoomLineDto
{
    public int LineNumber { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public int Rooms { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int ExtraBeds { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public decimal RoomCharges { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal LineTotalAmount { get; set; }
    public CustomerPolicySummaryDto? CancellationPolicy { get; set; }
    public CustomerPolicySummaryDto? NoShowPolicy { get; set; }
}

public sealed class CustomerPolicySummaryDto
{
    public int? PolicyId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public bool RefundAllowed { get; set; }
    public int FreeCancellationBeforeHours { get; set; }
    public string ChargeType { get; set; } = "None";
    public decimal ChargeValue { get; set; }
}

public sealed class CustomerPromoSummaryDto
{
    public string Code { get; set; } = string.Empty;
    public bool Applied { get; set; }
    public string? DiscountType { get; set; }
    public decimal? DiscountValue { get; set; }
    public decimal DiscountAmount { get; set; }
    public string Message { get; set; } = string.Empty;
}

public sealed class CustomerBookingCreateRequest
{
    public Guid HotelId { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public string? AvailabilityOptionId { get; set; }
    public string? QuoteToken { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int Infants { get; set; }
    public int Rooms { get; set; } = 1;
    public int ExtraBeds { get; set; }
    public string? PromoCode { get; set; }
    public string PaymentOption { get; set; } = "PayAtHotel";
    public string? GatewayProviderCode { get; set; }
    public string? IdempotencyKey { get; set; }
    public bool TermsAccepted { get; set; }
    public CustomerGuestInputDto Guest { get; set; } = new();
    public List<CustomerAdditionalGuestInputDto> AdditionalGuests { get; set; } = new();
    public List<CustomerBookingRoomLineInputDto> RoomLines { get; set; } = new();
    public string? SpecialRequests { get; set; }
    public bool SendEmail { get; set; } = true;
    public bool SendSms { get; set; }
    public bool SendWhatsApp { get; set; }
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}

public sealed class CustomerGuestInputDto
{
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string MobileNumber { get; set; } = string.Empty;
    public string? IdProofType { get; set; }
    public string? IdProofNumber { get; set; }
}

public sealed class CustomerAdditionalGuestInputDto
{
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public string? Nationality { get; set; }
}

public sealed class CustomerBookingListQuery
{
    public string? Status { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class CustomerBookingSummaryDto
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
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
    public string? HeroImageUrl { get; set; }
    public IReadOnlyList<CustomerBookingActionStateDto> Actions { get; set; } = Array.Empty<CustomerBookingActionStateDto>();
}

public class CustomerBookingDetailDto : CustomerBookingSummaryDto
{
    public string? GuestName { get; set; }
    public string? GuestEmail { get; set; }
    public string? GuestMobileNumber { get; set; }
    public string? SpecialRequests { get; set; }
    public string RowVersion { get; set; } = string.Empty;
    public IReadOnlyList<CustomerBookingRoomDto> RoomLines { get; set; } = Array.Empty<CustomerBookingRoomDto>();
    public IReadOnlyList<CustomerPaymentHistoryDto> Payments { get; set; } = Array.Empty<CustomerPaymentHistoryDto>();
    public IReadOnlyList<CustomerDocumentDto> Documents { get; set; } = Array.Empty<CustomerDocumentDto>();
}

public sealed class CustomerBookingRoomDto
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

public sealed class CustomerBookingActionStateDto
{
    public string Action { get; set; } = string.Empty;
    public bool Allowed { get; set; }
    public string? Reason { get; set; }
}

public sealed class CustomerBookingResponse : CustomerBookingDetailDto
{
    public string Message { get; set; } = string.Empty;
    public CustomerPaymentSessionDto? PaymentSession { get; set; }
}

public sealed class CustomerDocumentDto
{
    public Guid? DocumentId { get; set; }
    public Guid? BookingId { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Status { get; set; } = "Available";
    public string? DownloadUrl { get; set; }
    public DateTime? UploadedOnUtc { get; set; }
}

public sealed class CustomerCancellationQuoteRequest
{
    public string? CancellationReason { get; set; }
}

public sealed class CustomerCancellationQuoteDto
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal CancellationCharge { get; set; }
    public decimal RefundDueAmount { get; set; }
    public decimal BalanceToCollect { get; set; }
    public bool CancellationAllowed { get; set; }
    public string? DenialReason { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class CustomerCancelBookingRequest
{
    public string RowVersion { get; set; } = string.Empty;
    public string? CancellationReason { get; set; }
    public string? CancellationRemarks { get; set; }
    public string? IdempotencyKey { get; set; }
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}

public sealed class CustomerPaymentInitiateRequest
{
    public string PaymentPurpose { get; set; } = "BookingAdvance";
    public string? GatewayProviderCode { get; set; }
    public string? ReturnUrl { get; set; }
    public string? CancelUrl { get; set; }
    public string? IdempotencyKey { get; set; }
}

public sealed class CustomerPaymentSessionDto
{
    public string PaymentSessionId { get; set; } = string.Empty;
    public Guid BookingId { get; set; }
    public string? BookingNumber { get; set; }
    public string? Provider { get; set; }
    public string? GatewayOrderId { get; set; }
    public decimal AmountDue { get; set; }
    public long AmountInSubUnits { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string ProviderName { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public DateTime ExpiresOnUtc { get; set; }
    public CustomerPaymentCheckoutOptionsDto? CheckoutOptions { get; set; }
}

public sealed class CustomerPaymentCheckoutOptionsDto
{
    public string Key { get; set; } = string.Empty;
    public string OrderId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public CustomerPaymentCheckoutPrefillDto Prefill { get; set; } = new();
}

public sealed class CustomerPaymentCheckoutPrefillDto
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Contact { get; set; }
}

public sealed class CustomerPaymentConfirmRequest
{
    public string PaymentSessionId { get; set; } = string.Empty;
    public string? ProviderPaymentId { get; set; }
    public string? ProviderOrderId { get; set; }
    public string? ProviderSignature { get; set; }
}

public sealed class CustomerPaymentHistoryDto
{
    public Guid PaymentId { get; set; }
    public string? ReceiptNumber { get; set; }
    public string PaymentType { get; set; } = string.Empty;
    public string PaymentMode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime? PaidOnUtc { get; set; }
    public string? MaskedTransactionReference { get; set; }
}

public sealed class CustomerReceiptDto
{
    public Guid PaymentId { get; set; }
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string? ReceiptNumber { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime? PaidOnUtc { get; set; }
    public string? DownloadUrl { get; set; }
}

public sealed class CustomerInvoiceDto
{
    public Guid InvoiceId { get; set; }
    public Guid BookingId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDateUtc { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public string InvoiceStatus { get; set; } = string.Empty;
    public string? DownloadUrl { get; set; }
}

public sealed class CustomerProfileDto
{
    public Guid? CustomerId { get; set; }
    public Guid UserId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? MobileNumber { get; set; }
    public string PreferredCurrency { get; set; } = "INR";
    public string PreferredLanguageCode { get; set; } = "en-IN";
    public PublicAddressDto? Address { get; set; }
}

public sealed class CustomerProfileUpdateRequest
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? MobileNumber { get; set; }
    public string PreferredCurrency { get; set; } = "INR";
    public PublicAddressDto? Address { get; set; }
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}

public sealed class CustomerIdProofUploadResponse
{
    public Guid DocumentId { get; set; }
    public Guid BookingId { get; set; }
    public string DocumentType { get; set; } = "IdProof";
    public string DisplayName { get; set; } = string.Empty;
    public string Status { get; set; } = "PendingVerification";
    public DateTime UploadedOnUtc { get; set; }
}

public sealed class PublicSiteConfigDto
{
    public string DefaultLanguage { get; set; } = "en-IN";
    public string DefaultCurrency { get; set; } = "INR";
    public IReadOnlyList<PublicLanguageDto> SupportedLanguages { get; set; } = Array.Empty<PublicLanguageDto>();
    public PublicThemeDto? Theme { get; set; }
    public PublicFeatureFlagsDto Features { get; set; } = new();
}

public sealed class PublicLanguageDto
{
    public string LanguageCode { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}

public sealed class PublicFeatureFlagsDto
{
    public bool OnlinePayment { get; set; } = true;
    public bool PayAtHotel { get; set; } = true;
    public bool DocumentUpload { get; set; } = true;
    public bool Reviews { get; set; } = true;
    public bool MarathiLanguage { get; set; } = true;
}

public sealed class PublicThemeDto
{
    public string PrimaryColor { get; set; } = "#0f766e";
    public string SecondaryColor { get; set; } = "#f59e0b";
    public string? LogoUrl { get; set; }
    public string? FaviconUrl { get; set; }
    public string? BannerImageUrl { get; set; }
    public string ButtonRadius { get; set; } = "6px";
    public string FontFamily { get; set; } = "Inter";
}

public sealed class PublicReviewSummaryDto
{
    public decimal AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public IReadOnlyList<PublicReviewDto> RecentReviews { get; set; } = Array.Empty<PublicReviewDto>();
}

public sealed class PublicReviewDto
{
    public Guid ReviewId { get; set; }
    public Guid HotelId { get; set; }
    public string ReviewerName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Title { get; set; }
    public string? Comment { get; set; }
    public DateTime SubmittedOnUtc { get; set; }
}

public sealed class CustomerCurrentUserDto
{
    public Guid UserId { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? GuestId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? MobileNumber { get; set; }
    public bool IsMobileVerified { get; set; }
    public bool IsEmailVerified { get; set; }
    public string PreferredLanguageCode { get; set; } = "en-IN";
}

public sealed class CustomerNotificationPreferencesDto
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

public sealed class CustomerLanguageUpdateRequest
{
    public string PreferredLanguageCode { get; set; } = "en-IN";
}

public sealed class CustomerReviewSubmitRequest
{
    public int Rating { get; set; }
    public string? Title { get; set; }
    public string? Comment { get; set; }
    public string? IdempotencyKey { get; set; }
}

public sealed class CustomerReviewDto
{
    public Guid ReviewId { get; set; }
    public Guid BookingId { get; set; }
    public Guid HotelId { get; set; }
    public int Rating { get; set; }
    public string? Title { get; set; }
    public string? Comment { get; set; }
    public string Status { get; set; } = "PendingModeration";
    public DateTime SubmittedOnUtc { get; set; }
}

public sealed class CustomerNotificationDto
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

public sealed class MobileAppConfigDto
{
    public string MinimumAppVersion { get; set; } = "1.0.0";
    public IReadOnlyList<string> SupportedLanguages { get; set; } = ["en-IN", "mr-IN"];
    public string DefaultLanguage { get; set; } = "en-IN";
    public string DefaultCurrency { get; set; } = "INR";
    public MobileFeatureFlagsDto Features { get; set; } = new();
    public bool MaintenanceMode { get; set; }
}

public sealed class MobileFeatureFlagsDto
{
    public bool OnlinePayment { get; set; } = true;
    public bool PayAtHotel { get; set; } = true;
    public bool DocumentUpload { get; set; } = true;
    public bool PushNotifications { get; set; } = true;
    public bool MarathiLanguage { get; set; } = true;
    public bool Reviews { get; set; } = true;
}

public sealed class MobileDeviceRegistrationRequest
{
    public string? DeviceId { get; set; }
    public string DeviceToken { get; set; } = string.Empty;
    public string Platform { get; set; } = string.Empty;
    public string? PushProvider { get; set; }
    public string? DeviceName { get; set; }
    public string? AppVersion { get; set; }
    public string? OsVersion { get; set; }
}

public sealed class MobileDeviceUnregisterRequest
{
    public string? DeviceId { get; set; }
    public string? DeviceToken { get; set; }
}

public sealed class MobileDeviceRegistrationResponse
{
    public Guid DeviceRegistrationId { get; set; }
    public string DeviceToken { get; set; } = string.Empty;
    public string Platform { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime LastSeenOnUtc { get; set; }
}

public sealed class MobileNotificationsQuery
{
    public bool UnreadOnly { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class MobileNotificationReadResponse
{
    public Guid NotificationId { get; set; }
    public bool IsRead { get; set; } = true;
    public DateTime ReadOnUtc { get; set; }
}
