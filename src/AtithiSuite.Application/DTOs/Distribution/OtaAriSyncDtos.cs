namespace AtithiSuite.Application.DTOs.Distribution;

public class OtaAriSettingsRequest
{
    public bool AutoSyncAvailability { get; set; } = true;
    public bool AutoSyncRates { get; set; } = true;
    public bool AutoSyncRestrictions { get; set; } = true;
    public int SyncDelaySeconds { get; set; } = 30;
    public int SyncHorizonDays { get; set; } = 365;
    public string? FullRefreshSchedule { get; set; }
    public int RetryMaxAttempts { get; set; } = 3;
    public string RateSyncMode { get; set; } = "SellRate";
    public string RestrictionSyncMode { get; set; } = "ProviderSupportedOnly";
    public bool SkipSourceOtaAfterOtaBookingImport { get; set; }
    public bool EmergencyDisableAriSync { get; set; }
    public string? RowVersion { get; set; }
}

public sealed class OtaAriSettingsResponse : OtaAriSettingsRequest
{
    public Guid ConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? LastSuccessfulSyncOnUtc { get; set; }
}

public sealed class OtaAriFullRefreshRequest
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<string> SyncTypes { get; set; } = Array.Empty<string>();
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string? Reason { get; set; }
}

public sealed class OtaAriRetryRequest
{
    public string? Reason { get; set; }
}

public sealed class OtaAriValidationErrorDto
{
    public Guid ValidationErrorId { get; set; }
    public Guid ConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string ErrorCode { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public string ResolutionStatus { get; set; } = "Open";
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class OtaAriValidationResolutionRequest
{
    public string ResolutionStatus { get; set; } = "Resolved";
    public string? Remarks { get; set; }
}

public sealed class OtaAriMatrixQueryDto
{
    public Guid HotelId { get; set; }
    public Guid ConnectionId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public bool MismatchOnly { get; set; }
}

public sealed class OtaAriMatrixRowDto
{
    public DateOnly Date { get; set; }
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public Guid? RatePlanId { get; set; }
    public string? RatePlanName { get; set; }
    public int? PmsRoomsToSell { get; set; }
    public int? LastPushedRoomsToSell { get; set; }
    public decimal? PmsRateAmount { get; set; }
    public decimal? LastPushedRateAmount { get; set; }
    public bool? StopSell { get; set; }
    public bool? LastPushedStopSell { get; set; }
    public string? LastSyncStatus { get; set; }
    public DateTime? LastSyncTimeUtc { get; set; }
    public bool HasMismatch { get; set; }
}

public sealed class OtaAriReconciliationRequest
{
    public Guid HotelId { get; set; }
    public Guid ConnectionId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public bool MismatchOnly { get; set; }
    public bool AutoQueueFixes { get; set; }
}

public sealed class OtaAriSyncStateDto
{
    public Guid OtaAriSyncStateId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public DateOnly InventoryDate { get; set; }
    public int? LastPushedRoomsToSell { get; set; }
    public decimal? LastPushedRateAmount { get; set; }
    public bool? LastPushedStopSell { get; set; }
    public string? LastPayloadHash { get; set; }
    public DateTime? LastSuccessfulSyncOnUtc { get; set; }
    public DateTime? LastFailedSyncOnUtc { get; set; }
    public string? LastError { get; set; }
}
