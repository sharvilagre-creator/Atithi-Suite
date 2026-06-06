namespace AtithiSuite.Infrastructure.Distribution;

public sealed class ExpediaOptions
{
    public string DefaultProviderMode { get; set; } = "EXPEDIA_CONNECT";
    public string DefaultReservationManagementMode { get; set; } = "BookingNotification";
    public string SandboxBaseUrl { get; set; } = "https://sandbox.expediaconnect.local";
    public string ProductionBaseUrl { get; set; } = "https://expediaconnect.local";
    public int DefaultReservationPollMinutes { get; set; } = 5;
    public int AriBatchSizeLimitBytes { get; set; } = 1_000_000;
    public int MaxRequestsPerHour { get; set; } = 500;
    public int MaxRequestsPerDay { get; set; } = 5_000;
    public int RequestTimeoutSeconds { get; set; } = 30;
    public bool RequireCredentialReferenceOnly { get; set; } = true;
}
