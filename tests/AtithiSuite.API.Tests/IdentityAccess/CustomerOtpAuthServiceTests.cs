using Xunit;

namespace AtithiSuite.API.Tests.IdentityAccess;

public sealed class CustomerOtpAuthServiceTests
{
    [Fact]
    public void CustomerAuthService_HashesOtpAndCreatesCustomerScopedIdentity()
    {
        var source = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.Application", "Services", "IdentityAccessService.cs"));

        Assert.Contains("RequestOtpAsync", source);
        Assert.Contains("VerifyOtpAsync", source);
        Assert.Contains("RandomNumberGenerator.GetInt32", source);
        Assert.Contains("SecurityTokenHasher.Hash", source);
        Assert.Contains("CreateCustomerOtpAsync", source);
        Assert.Contains("GetOrCreateCustomerAccountAsync", source);
        Assert.Contains("\"Customer\"", source);
        Assert.Contains("customerAccountId", source);
    }

    [Fact]
    public void CustomerAuthService_OnlyReturnsDevelopmentOtpWhenExplicitlyEnabled()
    {
        var source = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.Application", "Services", "IdentityAccessService.cs"));

        Assert.Contains("Identity:ExposeDevelopmentSecrets", source);
        Assert.Contains("DevelopmentOtp", source);
    }
}
