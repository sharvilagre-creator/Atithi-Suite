namespace AtithiSuite.Application.DTOs.Auth;

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? DeviceId { get; set; }
    public string? DeviceName { get; set; }
    public Dictionary<string, string?> Metadata { get; set; } = new();
}

public sealed class StaffMfaVerifyRequest
{
    public Guid MfaChallengeId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? DeviceId { get; set; }
    public string? DeviceName { get; set; }
    public Dictionary<string, string?> Metadata { get; set; } = new();
}
