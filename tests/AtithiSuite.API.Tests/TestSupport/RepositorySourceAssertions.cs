using System.Text.RegularExpressions;
using Xunit;

namespace AtithiSuite.API.Tests.TestSupport;

public static class RepositorySourceAssertions
{
    public static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Unable to locate repository root.");
    }

    public static string SourcePath(params string[] parts) => Path.Combine([RepoRoot(), .. parts]);

    public static string ReadSource(params string[] parts) => File.ReadAllText(SourcePath(parts));

    public static IReadOnlyList<string> FindFiles(params string[] parts)
    {
        var root = SourcePath(parts);
        return Directory.Exists(root)
            ? Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
                .Select(RelativePath)
                .Where(path => !IsGeneratedPath(path))
                .Where(path => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
                               path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) ||
                               path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToArray()
            : [];
    }

    public static IReadOnlyList<string> FilesContaining(string rootFolder, string pattern)
    {
        var regex = new Regex(pattern, RegexOptions.Compiled);

        return FindFiles(rootFolder)
            .Where(path => regex.IsMatch(File.ReadAllText(SourcePath(path.Split('/')))))
            .ToArray();
    }

    public static void AssertNoMatchesOutsideAllowlist(string rootFolder, string pattern, IReadOnlySet<string> allowlist)
    {
        var offenders = FilesContaining(rootFolder, pattern)
            .Where(path => !allowlist.Contains(path))
            .ToArray();

        Assert.True(
            offenders.Length == 0,
            "Unexpected EF persistence references outside allowlist:" + Environment.NewLine + string.Join(Environment.NewLine, offenders));
    }

    public static void AssertContainsAll(string source, params string[] expected)
    {
        foreach (var item in expected)
        {
            Assert.Contains(item, source, StringComparison.OrdinalIgnoreCase);
        }
    }

    public static void AssertNotContainsAny(string source, params string[] forbidden)
    {
        foreach (var item in forbidden)
        {
            Assert.DoesNotContain(item, source, StringComparison.OrdinalIgnoreCase);
        }
    }

    public static string RelativePath(string path) =>
        Path.GetRelativePath(RepoRoot(), path).Replace('\\', '/');

    private static bool IsGeneratedPath(string path) =>
        path.Contains("/bin/", StringComparison.OrdinalIgnoreCase) ||
        path.Contains("/obj/", StringComparison.OrdinalIgnoreCase) ||
        path.Contains("/artifacts/", StringComparison.OrdinalIgnoreCase) ||
        path.Contains("/.artifacts/", StringComparison.OrdinalIgnoreCase);
}
