namespace AtithiSuite.Infrastructure.Distribution;

public sealed class AgodaOptions
{
    public string DefaultProviderMode { get; set; } = "YCS";
    public string DefaultApiVersion { get; set; } = "YCS5";
    public string SandboxBaseUrl { get; set; } = "https://sandbox-ycs.agoda.local";
    public string ProductionBaseUrl { get; set; } = "https://ycs.agoda.local";
    public int TokenLifetimeMinutes { get; set; } = 55;
    public int TokenRefreshSkewMinutes { get; set; } = 5;
    public int DefaultBookingPollMinutes { get; set; } = 5;
    public int AriBatchSizeLimitBytes { get; set; } = 1_000_000;
    public int MaxRequestsPerHour { get; set; } = 500;
    public int MaxRequestsPerDay { get; set; } = 5_000;
    public string TokenEncryptionKey { get; set; } = "atithi-suite-agoda-token-cache-v1";
    public bool AllowMockProviderResponses { get; set; }
}
