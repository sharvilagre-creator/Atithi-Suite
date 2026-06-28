using Xunit;

namespace AtithiSuite.API.Tests.Housekeeping;

public sealed class RoomBlockCacheSafetyTests
{
    [Fact]
    public void Room_block_and_room_status_mutations_are_marked_non_cacheable()
    {
        var roomBlock = ReadSource("src/AtithiSuite.Application/Services/RoomBlockService.cs");
        var roomSetup = ReadSource("src/AtithiSuite.Application/Services/RoomSetupService.cs");

        Assert.Contains("CacheSafety.AuthoritativeSourceMessage(\"RoomBlock.CreateBlockAsync\")", roomBlock);
        Assert.Contains("CacheSafety.AuthoritativeSourceMessage(\"RoomBlock.RunActionAsync\")", roomBlock);
        Assert.Contains("CacheSafety.AuthoritativeSourceMessage(\"RoomSetup.UpdateRoomStatusAsync\")", roomSetup);
        Assert.Contains("CacheSafety.AuthoritativeSourceMessage(\"RoomSetup.UpdateRoomStatusesAsync\")", roomSetup);
        Assert.DoesNotContain("IAppCache", roomBlock);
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
