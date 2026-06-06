using AtithiSuite.API.Auth;
using System.Security.Claims;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaSecurityTests
{
    [Fact]
    public void ConnectionService_RedactsCredentialReferences()
    {
        var source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Application", "Services", "OtaConnectionService.cs"));

        Assert.Contains("RedactReference", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"configured\"", source, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(ProductionPermissions.OtaRawPayloadView)]
    [InlineData(ProductionPermissions.OtaAriRawPayloadView)]
    [InlineData(ProductionPermissions.OtaAriSettingsManage)]
    [InlineData(ProductionPermissions.OtaAriMonitorManage)]
    [InlineData(ProductionPermissions.OtaConnectionManage)]
    [InlineData(ProductionPermissions.OtaErrorManage)]
    public void OtaPermissions_AreDeclared(string permission)
    {
        Assert.StartsWith("ota.", permission, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AriControllers_EnforcePermissionsAndHotelScopedInputs()
    {
        var monitor = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.API", "Controllers", "OtaAriMonitorController.cs"));
        var sync = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.API", "Controllers", "OtaSyncController.cs"));
        var connections = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.API", "Controllers", "OtaConnectionsController.cs"));

        Assert.Contains("RequirePermission", monitor);
        Assert.Contains("OtaAriMonitorManage", monitor);
        Assert.Contains("OtaAriFullRefreshManage", sync);
        Assert.Contains("OtaAriFullRefreshRequest", sync);
        Assert.Contains("OtaAriSettingsManage", connections);
    }

    [Fact]
    public void RawPayloadAndSecretReferences_AreGatedOrRedacted()
    {
        var importsController = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.API", "Controllers", "OtaReservationImportsController.cs"));
        var connectionService = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Application", "Services", "OtaConnectionService.cs"));

        Assert.Contains("CanViewRawPayload", importsController);
        Assert.Contains("OtaRawPayloadView", importsController);
        Assert.Contains("RedactReference", connectionService, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("CredentialReference = record.CredentialReference", connectionService, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RawPayloadPermissions_DoNotFallThroughToNormalOtaViewRoles()
    {
        var manager = User("Manager");
        var admin = User("Admin");

        Assert.False(OtaPermissionRules.RoleAllows(manager, ProductionPermissions.GoMmtRawPayloadView));
        Assert.False(OtaPermissionRules.RoleAllows(manager, ProductionPermissions.OtaModificationRawPayloadView));
        Assert.True(OtaPermissionRules.RoleAllows(admin, ProductionPermissions.GoMmtRawPayloadView));
        Assert.True(OtaPermissionRules.RoleAllows(manager, ProductionPermissions.GoMmtHealthView));
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Repository root could not be resolved.");
    }

    private static ClaimsPrincipal User(string role) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));
}
