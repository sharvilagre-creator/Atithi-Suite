using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaAriSyncWorkerTests
{
    private static readonly string Source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Infrastructure", "BackgroundJobs", "OtaAriSyncWorker.cs"));

    [Theory]
    [InlineData("ClaimDueSyncQueueAsync")]
    [InlineData("RecordSyncLogAsync")]
    [InlineData("CompleteSyncQueueItemAsync")]
    [InlineData("FailSyncQueueItemAsync")]
    [InlineData("RecordErrorAsync")]
    [InlineData("SplitByMonth")]
    [InlineData("PartialSuccess")]
    [InlineData("OTA_ARI_VALIDATION_FAILED")]
    [InlineData("ClaimOtaSyncQueueCommand")]
    public void Worker_ContainsBoundedClaimLoggingAndRetryPaths(string memberName)
    {
        Assert.Contains(memberName, Source, StringComparison.OrdinalIgnoreCase);
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Repository root could not be resolved.");
    }
}
