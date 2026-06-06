using System.Reflection;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaModificationSecurityTests
{
    [Theory]
    [InlineData(nameof(OtaModificationsController.List), ProductionPermissions.OtaModificationView)]
    [InlineData(nameof(OtaModificationsController.Detail), ProductionPermissions.OtaModificationCompare)]
    [InlineData(nameof(OtaModificationsController.Validate), ProductionPermissions.OtaModificationValidate)]
    [InlineData(nameof(OtaModificationsController.Approve), ProductionPermissions.OtaModificationApprove)]
    [InlineData(nameof(OtaModificationsController.Apply), ProductionPermissions.OtaModificationApply)]
    [InlineData(nameof(OtaModificationsController.Reject), ProductionPermissions.OtaModificationReject)]
    [InlineData(nameof(OtaModificationsController.Ignore), ProductionPermissions.OtaModificationReject)]
    [InlineData(nameof(OtaModificationsController.Retry), ProductionPermissions.OtaModificationRetry)]
    public void ModificationActions_RequireGranularPermissions(string actionName, string permission)
    {
        var action = typeof(OtaModificationsController).GetMethods().Single(method => method.Name == actionName);

        Assert.Contains(action.GetCustomAttributes<AuthorizeAttribute>(), attribute =>
            attribute.Policy == PermissionPolicyProvider.PolicyPrefix + permission);
    }

    [Fact]
    public void RawPayload_IsExplicitlyPermissionGated()
    {
        var source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.API", "Controllers", "OtaModificationsController.cs"));
        var service = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Application", "Services", "OtaModificationReviewService.cs"));

        Assert.Contains(nameof(ProductionPermissions.OtaModificationRawPayloadView), source);
        Assert.Contains("includeRawPayload && canViewRaw", source);
        Assert.Contains("MaskRawPayload", service);
        Assert.Contains("paymentToken", service);
    }

    [Fact]
    public void ModificationQueries_AreHotelScopedAndReportsUseViewPermission()
    {
        Assert.True(typeof(OtaListQueryDto).IsAssignableFrom(typeof(OtaModificationQueryDto)));
        Assert.True(typeof(OtaListQueryDto).IsAssignableFrom(typeof(OtaModificationReportQueryDto)));

        var report = typeof(OtaErrorCenterController).GetMethod(nameof(OtaErrorCenterController.ModificationReport))!;
        Assert.Contains(report.GetCustomAttributes<AuthorizeAttribute>(), attribute =>
            attribute.Policy == PermissionPolicyProvider.PolicyPrefix + ProductionPermissions.OtaModificationView);
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Repository root could not be resolved.");
    }
}
