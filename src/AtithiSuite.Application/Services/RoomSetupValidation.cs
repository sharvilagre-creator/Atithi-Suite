namespace AtithiSuite.Application.Services;

public static class RoomSetupValidation
{
    public static string NormalizeCode(string value) => value.Trim().ToUpperInvariant();

    public static string NormalizeStatus(string? value) =>
        value?.Trim().Equals("Inactive", StringComparison.OrdinalIgnoreCase) == true
            ? "Inactive"
            : "Active";

    public static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
