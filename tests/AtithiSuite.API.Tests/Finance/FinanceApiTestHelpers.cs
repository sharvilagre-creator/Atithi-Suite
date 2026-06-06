using System.Reflection;
using AtithiSuite.API.Auth;
using Microsoft.AspNetCore.Mvc.Routing;

namespace AtithiSuite.API.Tests.Finance;

internal static class FinanceApiTestHelpers
{
    internal static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root could not be resolved.");
    }

    internal static string Source(params string[] segments) => File.ReadAllText(Path.Combine([RepoRoot(), ..segments]));

    internal static IReadOnlyList<string> Templates(Type controller) =>
        controller.GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .SelectMany(method => method.GetCustomAttributes<HttpMethodAttribute>())
            .Select(attribute => attribute.Template ?? string.Empty)
            .Where(template => !string.IsNullOrWhiteSpace(template))
            .ToList();

    internal static IReadOnlyList<string> Permissions(Type controller) =>
        controller.GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .SelectMany(method => method.GetCustomAttributes<RequirePermissionAttribute>())
            .Select(attribute => attribute.Policy?.Replace(PermissionPolicyProvider.PolicyPrefix, string.Empty, StringComparison.OrdinalIgnoreCase) ?? string.Empty)
            .Where(permission => !string.IsNullOrWhiteSpace(permission))
            .ToList();
}
