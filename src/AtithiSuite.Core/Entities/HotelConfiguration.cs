namespace AtithiSuite.Core.Entities;

public class HotelContact
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string ContactType { get; set; } = string.Empty;
    public string ContactValue { get; set; } = string.Empty;
    public string? ContactPersonName { get; set; }
    public string? Department { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsVerified { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }

    public Hotel Hotel { get; set; } = null!;
}

public class HotelTaxRegistration
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string TaxRegistrationType { get; set; } = string.Empty;
    public string TaxRegistrationNumber { get; set; } = string.Empty;
    public string? BusinessIdType { get; set; }
    public string? BusinessIdNumber { get; set; }
    public string? LegalBillingName { get; set; }
    public string? PlaceOfSupply { get; set; }
    public string? StateCode { get; set; }
    public DateOnly? EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsDefault { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }

    public Hotel Hotel { get; set; } = null!;
}

public class HotelOperationalSettings
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public TimeOnly DefaultCheckInTime { get; set; }
    public TimeOnly DefaultCheckoutTime { get; set; }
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
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Hotel Hotel { get; set; } = null!;
}

public class HotelBookingPolicySettings
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public bool IdProofRequired { get; set; }
    public string IdProofRequiredAt { get; set; } = "CheckIn";
    public int MinimumGuestAge { get; set; } = 18;
    public bool ChildrenAllowed { get; set; } = true;
    public int? ChildAgeLimit { get; set; }
    public bool PetsAllowed { get; set; }
    public bool SmokingAllowed { get; set; }
    public bool UnmarriedCouplesAllowed { get; set; }
    public bool LocalIdAllowed { get; set; } = true;
    public int? DefaultCancellationPolicyId { get; set; }
    public int? DefaultNoShowPolicyId { get; set; }
    public string? TermsAndConditions { get; set; }
    public string? PrivacyPolicyText { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }

    public Hotel Hotel { get; set; } = null!;
}

public class HotelBillingSettings
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public int? DefaultPaymentMethodId { get; set; }
    public bool TaxApplicable { get; set; } = true;
    public int? DefaultTaxProfileId { get; set; }
    public bool AdvancePaymentRequired { get; set; }
    public decimal? DefaultAdvancePercentage { get; set; }
    public bool AllowPayAtHotel { get; set; } = true;
    public bool AllowOnlinePayment { get; set; } = true;
    public bool AllowPartialPayment { get; set; }
    public string? InvoiceFooterText { get; set; }
    public string? ReceiptFooterText { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }

    public Hotel Hotel { get; set; } = null!;
}

public class HotelNumberSequence
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string SequenceType { get; set; } = string.Empty;
    public string? Prefix { get; set; }
    public string? Suffix { get; set; }
    public long StartingNumber { get; set; }
    public long CurrentNumber { get; set; }
    public int NumberLength { get; set; }
    public string ResetFrequency { get; set; } = "Never";
    public DateOnly? LastResetDate { get; set; }
    public string? FormatPreview { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Hotel Hotel { get; set; } = null!;
}

public class HotelMediaAsset
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string AssetType { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public string? FileUrl { get; set; }
    public string? FileStoragePath { get; set; }
    public string? ContentType { get; set; }
    public long? FileSizeInBytes { get; set; }
    public string? AltText { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsPrimary { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }

    public Hotel Hotel { get; set; } = null!;
}

public class HotelNotificationSettings
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public bool SendBookingConfirmationEmail { get; set; } = true;
    public bool SendBookingConfirmationSms { get; set; }
    public bool SendBookingConfirmationWhatsApp { get; set; }
    public bool SendCheckInReminder { get; set; } = true;
    public bool SendCheckoutReminder { get; set; } = true;
    public bool SendCancellationNotification { get; set; } = true;
    public string? SenderEmailName { get; set; }
    public string? ReplyToEmail { get; set; }
    public string? SmsSenderId { get; set; }
    public string? WhatsAppBusinessNumber { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }

    public Hotel Hotel { get; set; } = null!;
}

public class HotelIntegrationSettings
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string IntegrationType { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string? ExternalHotelCode { get; set; }
    public string? ApiBaseUrl { get; set; }
    public string? ApiKeyReference { get; set; }
    public string? SecretReference { get; set; }
    public string? WebhookUrl { get; set; }
    public string Environment { get; set; } = "Sandbox";
    public bool IsEnabled { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }

    public Hotel Hotel { get; set; } = null!;
}

public class HotelDepartment
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }

    public Hotel Hotel { get; set; } = null!;
}

public class HotelStaffAssignment
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public Guid UserId { get; set; }
    public string? EmployeeId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? Designation { get; set; }
    public bool CanAccessHotel { get; set; } = true;
    public bool IsPrimaryHotel { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }

    public Hotel Hotel { get; set; } = null!;
    public User User { get; set; } = null!;
}

public class PropertyType
{
    public int Id { get; set; }
    public string PropertyTypeCode { get; set; } = string.Empty;
    public string PropertyTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "Active";
}

public class Currency
{
    public string CurrencyCode { get; set; } = string.Empty;
    public string CurrencyName { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public int DecimalPlaces { get; set; } = 2;
    public string Status { get; set; } = "Active";
}

public class HotelTimeZone
{
    public int Id { get; set; }
    public string TimeZoneCode { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string UtcOffset { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

public class PaymentMethod
{
    public int Id { get; set; }
    public string PaymentMethodCode { get; set; } = string.Empty;
    public string PaymentMethodName { get; set; } = string.Empty;
    public bool RequiresReferenceNumber { get; set; }
    public bool IsOnline { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
}

public class TaxProfile
{
    public int Id { get; set; }
    public string TaxProfileCode { get; set; } = string.Empty;
    public string TaxProfileName { get; set; } = string.Empty;
    public decimal TaxPercentage { get; set; }
    public string TaxType { get; set; } = string.Empty;
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string? ApplicableOn { get; set; } = "RoomAmount";
    public int? DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public class CancellationPolicy
{
    public int Id { get; set; }
    public string PolicyCode { get; set; } = string.Empty;
    public string PolicyName { get; set; } = string.Empty;
    public string? PolicyType { get; set; } = "Both";
    public string? Description { get; set; }
    public int FreeCancellationBeforeHours { get; set; }
    public string CancellationChargeType { get; set; } = "None";
    public decimal CancellationChargeValue { get; set; }
    public string NoShowChargeType { get; set; } = "None";
    public decimal NoShowChargeValue { get; set; }
    public bool RefundAllowed { get; set; } = true;
    public int? DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}
