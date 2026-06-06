namespace AtithiSuite.Infrastructure.Distribution;

public sealed class GoMmtOptions
{
    public string? BaseUrl { get; set; }
    public string AuthHeaderName { get; set; } = "Authorization";
    public string AuthScheme { get; set; } = "Bearer";
    public bool ApiTrafficApproved { get; set; }
    public bool ProductFetchApproved { get; set; }
    public bool BookingPullApproved { get; set; }
    public bool PaymentStatusApproved { get; set; }
    public bool GstInvoiceUploadApproved { get; set; }
    public int TimeoutSeconds { get; set; } = 30;
    public int AriBatchSizeLimitBytes { get; set; } = 1_000_000;
    public string AriAvailabilityPath { get; set; } = "/ari/availability";
    public string AriRatePath { get; set; } = "/ari/rates";
    public string AriRestrictionPath { get; set; } = "/ari/restrictions";
    public int BookingPollingIntervalMinutes { get; set; } = 5;
    public int SettlementSyncIntervalMinutes { get; set; } = 60;
    public int InvoiceUploadRetryIntervalMinutes { get; set; } = 30;
    public bool SecretReferenceMode { get; set; } = true;
}
