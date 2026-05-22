namespace AtithiSuite.API.Tests.ProductionReadiness;

internal static class ProductionReadinessTestPaths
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

    public static string Source(params string[] parts) => Path.Combine([RepoRoot(), .. parts]);
}

