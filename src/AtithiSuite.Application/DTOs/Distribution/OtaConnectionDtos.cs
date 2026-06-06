namespace AtithiSuite.Application.DTOs.Distribution;

public sealed class OtaChannelDto
{
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string ChannelName { get; set; } = string.Empty;
    public string ProviderType { get; set; } = "OTA";
    public bool SupportsAriSync { get; set; }
    public bool SupportsReservationImport { get; set; }
    public bool SupportsWebhook { get; set; }
    public bool SupportsContentSync { get; set; }
    public string CertificationStatus { get; set; } = "Planned";
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class OtaConnectionDto
{
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string ChannelName { get; set; } = string.Empty;
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string Environment { get; set; } = "Sandbox";
    public string ConnectionName { get; set; } = string.Empty;
    public string? CredentialReference { get; set; }
    public string? WebhookSecretReference { get; set; }
    public string? CertificateReference { get; set; }
    public string? ProviderMode { get; set; }
    public string? ApiBaseUrl { get; set; }
    public string? OAuthClientIdReference { get; set; }
    public string? OAuthClientSecretReference { get; set; }
    public string? AccessTokenCacheKey { get; set; }
    public DateTime? AccessTokenExpiresOnUtc { get; set; }
    public string? AgodaApiVersion { get; set; }
    public string? WhitelistedIpNotes { get; set; }
    public int? MaxRequestsPerHour { get; set; }
    public int? MaxRequestsPerDay { get; set; }
    public int BookingPollingIntervalMinutes { get; set; } = 5;
    public int AriBatchSizeLimitBytes { get; set; } = 1_000_000;
    public bool AutoConfirmOtaBookings { get; set; }
    public bool AutoApplyOtaModifications { get; set; }
    public bool AutoCancelOnOtaCancellation { get; set; }
    public bool IsAriSyncEnabled { get; set; }
    public bool IsReservationImportEnabled { get; set; }
    public bool AutoApplyLowRiskModifications { get; set; } = true;
    public bool AutoApplyMediumRiskModifications { get; set; }
    public bool AutoApplyHighRiskModifications { get; set; }
    public decimal? ModificationPriceToleranceAmount { get; set; }
    public decimal? ModificationPriceTolerancePercentage { get; set; }
    public bool RequireApprovalForDateChange { get; set; } = true;
    public bool RequireApprovalForRoomTypeChange { get; set; } = true;
    public bool RequireApprovalForPriceChange { get; set; } = true;
    public bool RequireApprovalForCheckedInBooking { get; set; } = true;
    public int RetryMaxAttempts { get; set; } = 3;
    public string Status { get; set; } = "Draft";
    public DateTime? LastSuccessfulSyncOnUtc { get; set; }
    public DateTime? LastSuccessfulImportOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
}

public sealed class OtaConnectionSaveRequest
{
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string Environment { get; set; } = "Sandbox";
    public string ConnectionName { get; set; } = string.Empty;
    public string CredentialReference { get; set; } = string.Empty;
    public string? WebhookSecretReference { get; set; }
    public string? CertificateReference { get; set; }
    public bool AutoConfirmOtaBookings { get; set; }
    public bool AutoApplyOtaModifications { get; set; }
    public bool AutoCancelOnOtaCancellation { get; set; }
    public bool IsAriSyncEnabled { get; set; }
    public bool IsReservationImportEnabled { get; set; }
    public bool AutoApplyLowRiskModifications { get; set; } = true;
    public bool AutoApplyMediumRiskModifications { get; set; }
    public bool AutoApplyHighRiskModifications { get; set; }
    public decimal? ModificationPriceToleranceAmount { get; set; }
    public decimal? ModificationPriceTolerancePercentage { get; set; }
    public bool RequireApprovalForDateChange { get; set; } = true;
    public bool RequireApprovalForRoomTypeChange { get; set; } = true;
    public bool RequireApprovalForPriceChange { get; set; } = true;
    public bool RequireApprovalForCheckedInBooking { get; set; } = true;
    public int RetryMaxAttempts { get; set; } = 3;
    public string Status { get; set; } = "Draft";
    public string? RowVersion { get; set; }
}
