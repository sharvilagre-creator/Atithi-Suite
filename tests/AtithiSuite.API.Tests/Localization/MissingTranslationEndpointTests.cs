using System.Net;
using System.Net.Http.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Localization;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class MissingTranslationEndpointTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public MissingTranslationEndpointTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Missing_translation_endpoint_returns_filtered_logs_for_admins()
    {
        var resourceKey = $"checkout.invoice.title.{Guid.NewGuid():N}";
        using (var scope = _factory.Services.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ILocalizationRepository>();
            await repository.InsertMissingTranslationLogAsync(new MissingTranslationLogCommand
            {
                LanguageCode = "mr-IN",
                ResourceType = "DocumentLabel",
                ResourceKey = resourceKey,
                ModuleName = "Checkout"
            });
        }

        using var client = ProductionReadinessAuth.Admin(_factory).WithPermissions("admin.manage");
        var response = await client.GetAsync($"/api/v1/localization/missing-translations?languageCode=mr-IN&search={resourceKey}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<LocalizationPagedResult<MissingTranslationLogDto>>();
        Assert.NotNull(result);
        Assert.Contains(result!.Items, item => item.ResourceKey == resourceKey && item.LanguageCode == "mr-IN");
    }

    [Fact]
    public async Task Cache_invalidation_endpoint_clears_language_scoped_cache_entries()
    {
        const string scopeName = "MenuTranslations";
        var key = $"dashboard.{Guid.NewGuid():N}";
        using (var scope = _factory.Services.CreateScope())
        {
            var cache = scope.ServiceProvider.GetRequiredService<ILocalizationCacheService>();
            cache.Set(scopeName, "mr-IN", key, "old");
        }

        using var client = ProductionReadinessAuth.Admin(_factory).WithPermissions("admin.manage");
        var response = await client.PostAsJsonAsync("/api/v1/localization/cache/invalidate", new TranslationCacheInvalidationRequest
        {
            Scope = scopeName,
            LanguageCode = "mr-IN"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<TranslationCacheInvalidationResponse>();
        Assert.NotNull(result);
        Assert.Equal(scopeName, result!.Scope);
        Assert.True(result.RemovedCount >= 1);
    }
}
