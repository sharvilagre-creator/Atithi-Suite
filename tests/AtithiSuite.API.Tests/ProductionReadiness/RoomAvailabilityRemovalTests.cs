using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class RoomAvailabilityRemovalTests
{
    private static readonly string[] LiveRoots =
    [
        "src",
        Path.Combine("frontend", "src", "app"),
        "tests"
    ];

    private static readonly string[] Extensions =
    [
        ".cs",
        ".sql",
        ".ts",
        ".html"
    ];

    private static readonly string[] Forbidden =
    [
        "RoomAvailability",
        "sp_RoomSetup_RoomAvailability_Generate",
        "sp_RoomSetup_RoomAvailability_SetBooked",
        "GenerateAvailabilityAsync",
        "BlockDatesRequest",
        "getRoomAvailability",
        "availability-calendar"
    ];

    private static readonly HashSet<string> Allowlist = new(StringComparer.OrdinalIgnoreCase)
    {
        "src/AtithiSuite.Infrastructure/Persistence/Sql/RoomSetup/remove-roomavailability-migration.sql",
        "tests/AtithiSuite.API.Tests/ProductionReadiness/RoomAvailabilityRemovalTests.cs",
        "tests/AtithiSuite.API.Tests/ProductionReadiness/ProductionReadinessSqlScriptTests.cs",
        "tests/AtithiSuite.API.Tests/RoomSetup/RoomAvailabilityMigrationTests.cs"
    };

    [Fact]
    public void Live_source_no_longer_references_legacy_roomavailability()
    {
        var offenders = EnumerateLiveFiles()
            .Where(path => !Allowlist.Contains(RepositorySourceAssertions.RelativePath(path)))
            .Select(path => new
            {
                Path = RepositorySourceAssertions.RelativePath(path),
                Text = File.ReadAllText(path)
            })
            .Where(file => Forbidden.Any(term => file.Text.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .Select(file => file.Path)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        Assert.True(
            offenders.Length == 0,
            "Legacy RoomAvailability references remain in live source:" + Environment.NewLine + string.Join(Environment.NewLine, offenders));
    }

    private static IEnumerable<string> EnumerateLiveFiles()
    {
        foreach (var root in LiveRoots)
        {
            var fullRoot = RepositorySourceAssertions.SourcePath(root.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (!Directory.Exists(fullRoot))
            {
                continue;
            }

            foreach (var file in Directory.EnumerateFiles(fullRoot, "*.*", SearchOption.AllDirectories))
            {
                var relativePath = RepositorySourceAssertions.RelativePath(file);
                if (relativePath.Contains("/bin/", StringComparison.OrdinalIgnoreCase) ||
                    relativePath.Contains("/obj/", StringComparison.OrdinalIgnoreCase) ||
                    relativePath.Contains("/node_modules/", StringComparison.OrdinalIgnoreCase) ||
                    relativePath.Contains("/dist/", StringComparison.OrdinalIgnoreCase) ||
                    relativePath.Contains("/.angular/", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (Extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
                {
                    yield return file;
                }
            }
        }
    }
}
