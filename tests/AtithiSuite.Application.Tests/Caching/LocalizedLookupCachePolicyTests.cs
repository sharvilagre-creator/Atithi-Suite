using Xunit;

namespace AtithiSuite.Application.Tests.Caching;

public sealed class LocalizedLookupCachePolicyTests
{
    [Fact]
    public void Localized_lookup_cache_keys_include_language()
    {
        var roomSetup = ReadSource("src/AtithiSuite.Application/Services/RoomSetupService.cs");
        var sourceChannel = ReadSource("src/AtithiSuite.Application/Services/SourceChannelService.cs");
        var rateInventory = ReadSource("src/AtithiSuite.Application/Services/RateInventoryService.cs");

        Assert.Contains("CurrentLanguageKey()", roomSetup);
        Assert.Contains("CurrentLanguageCode()", sourceChannel);
        Assert.Contains("CurrentLanguageCode()", rateInventory);
        Assert.Contains("booking-sources:{CurrentLanguageCode()}", sourceChannel);
        Assert.Contains("meal-plans:{CurrentLanguageCode()}", rateInventory);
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
