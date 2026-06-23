using Xunit;

namespace AtithiSuite.API.Tests.Persistence;

public sealed class UserSettingsSqlScriptTests
{
    [Fact]
    public void User_settings_script_is_additive_and_idempotent()
    {
        var sql = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "IdentityAccess", "user-settings-module.sql"));

        Assert.Contains("IF OBJECT_ID('dbo.UserDisplayPreferences', 'U') IS NULL", sql, StringComparison.Ordinal);
        Assert.Contains("IF OBJECT_ID('dbo.PendingContactVerifications', 'U') IS NULL", sql, StringComparison.Ordinal);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_UserSettings_Profile_Get", sql, StringComparison.Ordinal);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_UserSettings_ContactVerification_Verify", sql, StringComparison.Ordinal);
        Assert.Contains("RowsPerPage INT NOT NULL", sql, StringComparison.Ordinal);
        Assert.Contains("CK_UserDisplayPreferences_RowsPerPage", sql, StringComparison.Ordinal);
        Assert.Contains("DefaultHotelIdsJson NVARCHAR(MAX) NULL", sql, StringComparison.Ordinal);
        Assert.Contains("CK_UserDisplayPreferences_DefaultHotelIdsJson", sql, StringComparison.Ordinal);
        Assert.Contains("CREATE UNIQUE INDEX IX_PendingContactVerifications_Active", sql, StringComparison.Ordinal);
        Assert.DoesNotContain("DROP TABLE dbo.Users", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Contact_verification_script_hashes_and_audits_safe_state_transitions()
    {
        var sql = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "IdentityAccess", "user-settings-module.sql"));

        Assert.Contains("VerificationHash", sql, StringComparison.Ordinal);
        Assert.Contains("STRING_AGG(r.RoleName, N',') WITHIN GROUP (ORDER BY r.RoleName, r.RoleCode)", sql, StringComparison.Ordinal);
        Assert.Contains("STRING_AGG(r.RoleCode, N',') WITHIN GROUP (ORDER BY r.RoleName, r.RoleCode)", sql, StringComparison.Ordinal);
        Assert.Contains("AttemptCount = AttemptCount + 1", sql, StringComparison.Ordinal);
        Assert.Contains("THROW 51024, 'Pending contact verification is no longer active.'", sql, StringComparison.Ordinal);
        Assert.Contains("UserSettings.EmailVerified", sql, StringComparison.Ordinal);
        Assert.Contains("UserSettings.MobileVerified", sql, StringComparison.Ordinal);
        Assert.DoesNotContain("VerificationCode", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static string Source(params string[] parts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, ".specify", "feature.json")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return Path.Combine(new[] { directory!.FullName }.Concat(parts).ToArray());
    }
}
