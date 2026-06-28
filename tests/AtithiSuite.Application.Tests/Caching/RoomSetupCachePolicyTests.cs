using Xunit;

namespace AtithiSuite.Application.Tests.Caching;

public sealed class RoomSetupCachePolicyTests
{
    [Fact]
    public void Room_setup_lookup_reads_use_domain_cache_and_writes_invalidate()
    {
        var source = ReadSource("src/AtithiSuite.Application/Services/RoomSetupService.cs");

        Assert.Contains("CacheDomain.RoomSetup", source);
        Assert.Contains("CachedRoomSetupAsync($\"bed-types:", source);
        Assert.Contains("CachedRoomSetupAsync($\"room-view-types:", source);
        Assert.Contains("CachedRoomSetupAsync($\"buildings:", source);
        Assert.Contains("CachedRoomSetupAsync($\"floors:", source);
        Assert.Contains("CachedRoomSetupAsync($\"room-types:", source);
        Assert.Contains("InvalidateRoomSetupAsync(\"bed-type-created\"", source);
        Assert.Contains("InvalidateRoomSetupAsync(\"room-type-updated\"", source);
    }

    private static string ReadSource(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return File.ReadAllText(Path.Combine(directory!.FullName, relativePath));
    }
}
