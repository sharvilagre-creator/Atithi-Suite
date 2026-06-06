namespace AtithiSuite.Application.DTOs.Distribution;

public sealed class OtaRoomTypeMappingDto
{
    public Guid OtaRoomTypeMappingId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public string ExternalRoomTypeCode { get; set; } = string.Empty;
    public string? ExternalRoomTypeName { get; set; }
    public string? ExternalProductCode { get; set; }
    public string? ExternalProductName { get; set; }
    public Guid RoomTypeId { get; set; }
    public string? RoomTypeName { get; set; }
    public bool IsActive { get; set; }
    public DateTime? LastVerifiedOnUtc { get; set; }
}

public sealed class OtaRoomMappingBatchRequest
{
    public IReadOnlyList<OtaRoomMappingSaveItem> Mappings { get; set; } = Array.Empty<OtaRoomMappingSaveItem>();
}

public sealed class OtaRoomMappingSaveItem
{
    public string ExternalRoomTypeCode { get; set; } = string.Empty;
    public string? ExternalRoomTypeName { get; set; }
    public string? ExternalProductCode { get; set; }
    public string? ExternalProductName { get; set; }
    public Guid RoomTypeId { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class OtaRatePlanMappingDto
{
    public Guid OtaRatePlanMappingId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid? OtaRoomTypeMappingId { get; set; }
    public Guid HotelId { get; set; }
    public string? ExternalRoomTypeCode { get; set; }
    public string ExternalRatePlanCode { get; set; } = string.Empty;
    public string? ExternalRatePlanName { get; set; }
    public string? ExternalProductCode { get; set; }
    public string? ExternalProductName { get; set; }
    public string? ExternalPackageCode { get; set; }
    public string? ExternalPackageName { get; set; }
    public string? ExternalMealPlanCode { get; set; }
    public string? ExternalInclusionCode { get; set; }
    public bool IsLinkedRate { get; set; }
    public string? LinkedRateRuleJson { get; set; }
    public Guid RatePlanId { get; set; }
    public string? RatePlanName { get; set; }
    public string? OccupancyCode { get; set; }
    public string PricingMode { get; set; } = "SellRate";
    public bool IsActive { get; set; }
    public DateTime? LastVerifiedOnUtc { get; set; }
}

public sealed class OtaRateMappingBatchRequest
{
    public IReadOnlyList<OtaRateMappingSaveItem> Mappings { get; set; } = Array.Empty<OtaRateMappingSaveItem>();
}

public sealed class OtaRateMappingSaveItem
{
    public string? ExternalRoomTypeCode { get; set; }
    public string ExternalRatePlanCode { get; set; } = string.Empty;
    public string? ExternalRatePlanName { get; set; }
    public string? ExternalProductCode { get; set; }
    public string? ExternalProductName { get; set; }
    public string? ExternalPackageCode { get; set; }
    public string? ExternalPackageName { get; set; }
    public string? ExternalMealPlanCode { get; set; }
    public string? ExternalInclusionCode { get; set; }
    public bool IsLinkedRate { get; set; }
    public string? LinkedRateRuleJson { get; set; }
    public Guid RatePlanId { get; set; }
    public string? OccupancyCode { get; set; }
    public string PricingMode { get; set; } = "SellRate";
    public bool IsActive { get; set; } = true;
}
