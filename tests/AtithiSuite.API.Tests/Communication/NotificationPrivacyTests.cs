using AtithiSuite.Application.DTOs.Communication;
using Xunit;

namespace AtithiSuite.API.Tests.Communication;

public sealed class NotificationPrivacyTests
{
    [Fact]
    public void ProviderSettingsDtos_ExposeReferences_NotPlainSecretFields()
    {
        var requestProperties = typeof(NotificationProviderSettingsRequest).GetProperties().Select(property => property.Name).ToArray();
        var responseProperties = typeof(NotificationProviderLookupDto).GetProperties().Select(property => property.Name).ToArray();

        Assert.Contains("ApiKeyReference", requestProperties);
        Assert.Contains("SecretReference", requestProperties);
        Assert.Contains("ApiKeyReference", responseProperties);
        Assert.Contains("SecretReference", responseProperties);
        Assert.DoesNotContain(requestProperties, property => property.Equals("Password", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(requestProperties, property => property.Equals("SecretValue", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(responseProperties, property => property.Equals("Password", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(responseProperties, property => property.Equals("SecretValue", StringComparison.OrdinalIgnoreCase));
    }
}
