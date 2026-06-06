using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class MissingTranslationLogTests
{
    [Fact]
    public async Task Missing_translation_service_dedupes_repeated_keys_and_rate_limits_bursts()
    {
        var repository = new InMemoryLocalizationRepository();
        var clock = DateTime.UtcNow;
        var service = new MissingTranslationService(repository, TimeSpan.FromHours(1), 1, () => clock);
        var first = new MissingTranslationLogCommand
        {
            LanguageCode = "mr-IN",
            ResourceType = "Menu",
            ResourceKey = "dashboard",
            ModuleName = "Navigation"
        };
        var second = new MissingTranslationLogCommand
        {
            LanguageCode = "mr-IN",
            ResourceType = "Menu",
            ResourceKey = "checkout",
            ModuleName = "Navigation"
        };

        Assert.True(await service.LogMissingAsync(first));
        Assert.False(await service.LogMissingAsync(first));
        Assert.False(await service.LogMissingAsync(second));

        clock = clock.AddMinutes(1).AddSeconds(1);

        Assert.True(await service.LogMissingAsync(second));

        var logs = await repository.GetMissingTranslationLogsAsync(new MissingTranslationLogListCommand
        {
            LanguageCode = "mr-IN",
            ResourceType = "Menu"
        });
        Assert.Equal(2, logs.TotalCount);
        Assert.Contains(logs.Items, log => log.ResourceKey == "dashboard");
        Assert.Contains(logs.Items, log => log.ResourceKey == "checkout");
    }

    [Fact]
    public async Task Missing_translation_repository_filters_by_language_type_module_and_search()
    {
        var repository = new InMemoryLocalizationRepository();
        await repository.InsertMissingTranslationLogAsync(new MissingTranslationLogCommand
        {
            LanguageCode = "mr-IN",
            ResourceType = "DocumentLabel",
            ResourceKey = "checkout.invoice.title",
            ModuleName = "Checkout"
        });
        await repository.InsertMissingTranslationLogAsync(new MissingTranslationLogCommand
        {
            LanguageCode = "en-IN",
            ResourceType = "Menu",
            ResourceKey = "dashboard",
            ModuleName = "Navigation"
        });

        var result = await repository.GetMissingTranslationLogsAsync(new MissingTranslationLogListCommand
        {
            LanguageCode = "mr-IN",
            ResourceType = "DocumentLabel",
            ModuleName = "Checkout",
            Search = "invoice"
        });

        Assert.Single(result.Items);
        Assert.Equal("checkout.invoice.title", result.Items[0].ResourceKey);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public void Missing_translation_sql_query_supports_search_filter()
    {
        var sql = File.ReadAllText(LocalizationSqlPath());

        Assert.Contains("@Search NVARCHAR(200)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ResourceKey LIKE N'%'", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_Localization_MissingTranslationLog_Insert", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static string LocalizationSqlPath() =>
        Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Localization", "localization-tables.sql");

    private static string Source(params string[] parts) => Path.Combine([RepoRoot(), .. parts]);

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Unable to locate repository root.");
    }
}
