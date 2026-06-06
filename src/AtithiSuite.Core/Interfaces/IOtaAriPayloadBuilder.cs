namespace AtithiSuite.Core.Interfaces;

public interface IOtaAriPayloadBuilder
{
    string ProviderCode { get; }
    OtaProviderPayload Build(OtaAriUpdateRequest request);
    OtaProviderSyncParseResult ParseResponse(string? responsePayload, int? httpStatusCode = null);
}

public sealed class OtaProviderPayload
{
    public string RequestPayload { get; set; } = string.Empty;
    public string PayloadHash { get; set; } = string.Empty;
}

public sealed class OtaProviderSyncParseResult
{
    public bool Success { get; set; }
    public string SyncStatus { get; set; } = "Failed";
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class OtaAriUpdateRequest
{
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = "INR";
    public string SyncType { get; set; } = "Availability";
    public string ProviderMode { get; set; } = "YCS";
    public int AriBatchSizeLimitBytes { get; set; } = 1_000_000;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public List<OtaAriRoomUpdate> Rooms { get; set; } = [];
}

public sealed class OtaAriRoomUpdate
{
    public Guid RoomTypeId { get; set; }
    public string ExternalRoomTypeCode { get; set; } = string.Empty;
    public string? ExternalProductCode { get; set; }
    public string? ExternalProductName { get; set; }
    public List<OtaAriDateUpdate> Dates { get; set; } = [];
}

public sealed class OtaAriDateUpdate
{
    public DateOnly Date { get; set; }
    public int? RoomsToSell { get; set; }
    public bool? RoomClosed { get; set; }
    public List<OtaAriRateUpdate> Rates { get; set; } = [];
}

public sealed class OtaAriRateUpdate
{
    public Guid RatePlanId { get; set; }
    public string ExternalRatePlanCode { get; set; } = string.Empty;
    public string? ExternalProductCode { get; set; }
    public string? ExternalProductName { get; set; }
    public string? ExternalPackageCode { get; set; }
    public string? ExternalPackageName { get; set; }
    public string? ExternalMealPlanCode { get; set; }
    public string? ExternalInclusionCode { get; set; }
    public bool IsLinkedRate { get; set; }
    public string? LinkedRateRuleJson { get; set; }
    public string RateTransmissionType { get; set; } = "SellRate";
    public decimal? Price { get; set; }
    public bool? StopSell { get; set; }
    public int? MinimumStay { get; set; }
    public int? MaximumStay { get; set; }
    public bool? ClosedToArrival { get; set; }
    public bool? ClosedToDeparture { get; set; }
}
