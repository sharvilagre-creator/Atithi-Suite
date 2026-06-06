using AtithiSuite.API.Auth;
using AtithiSuite.Infrastructure.Distribution;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class ExpediaSecurityTests
{
    [Theory]
    [InlineData(ProductionPermissions.ExpediaConnectionManage)]
    [InlineData(ProductionPermissions.ExpediaProductView)]
    [InlineData(ProductionPermissions.ExpediaReservationPull)]
    [InlineData(ProductionPermissions.ExpediaConfirmationManage)]
    [InlineData(ProductionPermissions.ExpediaHealthView)]
    [InlineData(ProductionPermissions.ExpediaRawPayloadView)]
    public void ExpediaPermissions_AreDeclared(string permission)
    {
        Assert.StartsWith("ota.expedia.", permission, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ExpediaSyncPayloadMasking_RemovesSecretsTokensCardNumbersAndCvv()
    {
        var payload = """{"password":"p@ss","apiKey":"key-123","webhookSecret":"hook-secret","token":"tok-123","cardNumber":"4111 1111 1111 1234","cvv":"123"}""";

        var masked = ExpediaErrorMapper.Mask(payload)!;

        Assert.DoesNotContain("p@ss", masked, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("key-123", masked, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hook-secret", masked, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("tok-123", masked, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("4111", masked, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("1234", masked, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("123", masked, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("***", masked, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ExpediaVirtualCardMapper_StoresOnlyMaskedCardAndTokenReference()
    {
        var metadata = new ExpediaPaymentMapper().Normalize(
            "Expedia Collect",
            grossAmount: 1200,
            netAmount: 1000,
            commissionAmount: null,
            taxOnCommissionAmount: 36,
            virtualCardStatus: "Available",
            cardNumber: "4111 1111 1111 1234",
            tokenReference: "vault://expedia/vcc/token");

        Assert.Equal("************1234", metadata.MaskedCardNumber);
        Assert.DoesNotContain("4111111111111234", metadata.MaskedCardNumber, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("vault://expedia/vcc/token", metadata.VirtualCardTokenReference);
    }

    [Fact]
    public void ExpediaRawPayloads_ArePermissionGatedAndMaskedAtServiceBoundaries()
    {
        var importsController = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.API", "Controllers", "OtaReservationImportsController.cs"));
        var importService = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Application", "Services", "OtaReservationImportService.cs"));
        var modificationService = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Application", "Services", "OtaModificationReviewService.cs"));
        var errorMapper = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Infrastructure", "Distribution", "ExpediaErrorMapper.cs"));

        Assert.Contains("CanViewRawPayload", importsController);
        Assert.Contains(nameof(ProductionPermissions.OtaRawPayloadView), importsController);
        Assert.Contains("MaskPaymentPayload", importService);
        Assert.Contains("cardNumber", importService);
        Assert.Contains("paymentToken", importService);
        Assert.Contains("MaskRawPayload", modificationService);
        Assert.Contains("public static string? Mask", errorMapper, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ExpediaIntegrationLogging_DoesNotLogCredentialOrWebhookSecretReferences()
    {
        var source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Infrastructure", "Distribution", "ExpediaIntegrationService.cs"));

        var logLines = source
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
            .Where(line => line.Contains("LogInformation", StringComparison.OrdinalIgnoreCase) || line.Contains("LogWarning", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.DoesNotContain(logLines, line => line.Contains("CredentialReference", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(logLines, line => line.Contains("WebhookSecretReference", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(logLines, line => line.Contains("ApiKey", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(logLines, line => line.Contains("Token", StringComparison.OrdinalIgnoreCase));
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Repository root could not be resolved.");
    }
}
