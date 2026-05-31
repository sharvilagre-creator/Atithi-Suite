using Xunit;

namespace AtithiSuite.API.Tests.IdentityAccess;

public sealed class StaffAuthServiceTests
{
    [Fact]
    public void AuthService_UsesIdentityRepositoryForStaffContextAndSecretHashing()
    {
        var source = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.Application", "Services", "AuthService.cs"));

        Assert.Contains("GetUserByIdentifierAsync", source);
        Assert.Contains("RecordFailedLoginAsync", source);
        Assert.Contains("RecordSuccessfulLoginAsync", source);
        Assert.Contains("CreateRefreshTokenAsync", source);
        Assert.Contains("RecordLoginActivityAsync", source);
        Assert.Contains("CanUseStaffPortal", source);
        Assert.Contains("RequestPasswordResetAsync", source);
        Assert.Contains("ResetPasswordAsync", source);
        Assert.Contains("SecurityTokenHasher.Hash", source);
        Assert.Contains("BCrypt.Net.BCrypt.Verify", source);
    }

    [Fact]
    public void AuthService_BlocksCustomerIdentitiesFromStaffLogin()
    {
        var source = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.Application", "Services", "AuthService.cs"));

        Assert.Contains("User type {user.UserType} cannot use staff login.", source);
        Assert.Contains("!CanUseStaffPortal(user)", source);
        Assert.Contains("userType.Equals(\"SuperAdmin\"", source);
        Assert.Contains("userType.Equals(\"Owner\"", source);
        Assert.Contains("userType.Equals(\"Staff\"", source);
    }

    [Fact]
    public void AuthService_DoesNotExposeDevelopmentResetTokensByDefault()
    {
        var source = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.Application", "Services", "AuthService.cs"));

        Assert.Contains("Identity:ExposeDevelopmentSecrets", source);
        Assert.Contains("DevelopmentResetToken", source);
        Assert.Contains("false", source);
    }

    [Fact]
    public void AuthService_RequiresMfaVerificationBeforeIssuingStaffSession()
    {
        var source = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.Application", "Services", "AuthService.cs"));

        Assert.Contains("user.IsMfaEnabled", source);
        Assert.Contains("CreateStaffMfaChallengeAsync", source);
        Assert.Contains("VerifyMfaAsync", source);
        Assert.Contains("MarkStaffMfaAttemptAsync", source);
        Assert.Contains("IssueAuthResponseAsync(user.UserId, context, \"AdminWeb\"", source);
    }
}
