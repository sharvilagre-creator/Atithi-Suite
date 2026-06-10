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

    [Fact]
    public void PushDeviceDtos_ExposeHashOnlyAndNeverRawDeviceTokenInResponses()
    {
        var registrationProperties = typeof(PushDeviceRegistrationRequest).GetProperties().Select(property => property.Name).ToArray();
        var unregisterProperties = typeof(PushDeviceUnregisterRequest).GetProperties().Select(property => property.Name).ToArray();
        var responseProperties = typeof(PushDeviceDto).GetProperties().Select(property => property.Name).ToArray();
        var listResponseProperties = typeof(PushDeviceListResponse).GetProperties().Select(property => property.Name).ToArray();

        Assert.Contains("DeviceToken", registrationProperties);
        Assert.Contains("DeviceToken", unregisterProperties);
        Assert.Contains("DeviceTokenHash", responseProperties);
        Assert.DoesNotContain("DeviceToken", responseProperties);
        Assert.Contains("Items", listResponseProperties);
    }

    [Fact]
    public void ServiceMappingAndControllers_DoNotReturnRawPushTokens()
    {
        var root = FindRepoRoot();
        var service = File.ReadAllText(Path.Combine(root, "src", "AtithiSuite.Application", "Services", "NotificationService.cs"));
        var pushController = File.ReadAllText(Path.Combine(root, "src", "AtithiSuite.API", "Controllers", "PushDevicesController.cs"));

        Assert.Contains("DeviceTokenHash = row.DeviceTokenHash", service, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DeviceToken = row.DeviceToken", service, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DeviceToken = device.DeviceToken", pushController, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ProducesResponseType(typeof(PushDeviceDto)", pushController, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ProducesResponseType(typeof(PushDeviceListResponse)", pushController, StringComparison.OrdinalIgnoreCase);
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Could not find repository root.");
    }
}
