using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class LanguageResolutionTests
{
    [Theory]
    [InlineData(null, "en-IN")]
    [InlineData("", "en-IN")]
    [InlineData("en", "en-IN")]
    [InlineData("en-IN", "en-IN")]
    [InlineData("mr", "mr-IN")]
    [InlineData("mr-IN", "mr-IN")]
    public async Task ResolveLanguage_normalizes_supported_language_codes(string? requested, string expected)
    {
        var service = new LocalizationService(new InMemoryLocalizationRepository());

        var resolved = await service.ResolveLanguageAsync(requested);

        Assert.Equal(expected, resolved.LanguageCode);
        Assert.False(resolved.FallbackUsed);
    }

    [Fact]
    public async Task ResolveLanguage_falls_back_to_english_for_unsupported_language()
    {
        var service = new LocalizationService(new InMemoryLocalizationRepository());

        var resolved = await service.ResolveLanguageAsync("fr-FR");

        Assert.Equal("en-IN", resolved.LanguageCode);
        Assert.True(resolved.FallbackUsed);
    }

    [Fact]
    public async Task SaveUserLanguagePreference_persists_normalized_supported_language()
    {
        var repository = new InMemoryLocalizationRepository();
        var service = new LocalizationService(repository);
        var userId = Guid.NewGuid();

        var saved = await service.SaveUserLanguagePreferenceAsync(userId, "mr");
        var fetched = await service.GetUserLanguagePreferenceAsync(userId);

        Assert.Equal("mr-IN", saved.LanguageCode);
        Assert.Equal("mr-IN", fetched.LanguageCode);
        Assert.False(saved.FallbackUsed);
    }

    private sealed class InMemoryLocalizationRepository : ILocalizationRepository
    {
        private readonly Dictionary<Guid, string> _userPreferences = [];

        public Task<IReadOnlyList<LanguageRecord>> GetLanguagesAsync(bool includeInactive = false, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<LanguageRecord>>(
            [
                new() { LanguageCode = "en-IN", LanguageName = "English India", NativeName = "English", IsDefault = true, IsActive = true, DisplayOrder = 1 },
                new() { LanguageCode = "mr-IN", LanguageName = "Marathi India", NativeName = "मराठी", IsDefault = false, IsActive = true, DisplayOrder = 2 }
            ]);

        public Task<LanguagePreferenceRecord?> GetUserLanguagePreferenceAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_userPreferences.TryGetValue(userId, out var languageCode)
                ? new LanguagePreferenceRecord { UserId = userId, LanguageCode = languageCode }
                : null);

        public Task<LanguagePreferenceRecord?> SaveUserLanguagePreferenceAsync(Guid userId, string languageCode, CancellationToken cancellationToken = default)
        {
            _userPreferences[userId] = languageCode;
            return GetUserLanguagePreferenceAsync(userId, cancellationToken);
        }

        public Task<CustomerLanguagePreferenceRecord?> GetCustomerLanguagePreferenceAsync(Guid customerAccountId, CancellationToken cancellationToken = default) =>
            Task.FromResult<CustomerLanguagePreferenceRecord?>(null);

        public Task<CustomerLanguagePreferenceRecord?> SaveCustomerLanguagePreferenceAsync(Guid customerAccountId, string languageCode, CancellationToken cancellationToken = default) =>
            Task.FromResult<CustomerLanguagePreferenceRecord?>(new CustomerLanguagePreferenceRecord { CustomerAccountId = customerAccountId, LanguageCode = languageCode });

        public Task InsertMissingTranslationLogAsync(MissingTranslationLogCommand command, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<MissingTranslationLogListResult> GetMissingTranslationLogsAsync(MissingTranslationLogListCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(new MissingTranslationLogListResult());

        public Task<EntityTranslationRecord?> GetEntityTranslationAsync(EntityTranslationKey key, CancellationToken cancellationToken = default) =>
            Task.FromResult<EntityTranslationRecord?>(null);

        public Task<EntityTranslationRecord?> SaveEntityTranslationAsync(EntityTranslationSaveCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<EntityTranslationRecord?>(new EntityTranslationRecord
            {
                EntityType = command.EntityType,
                EntityId = command.EntityId,
                FieldName = command.FieldName,
                LanguageCode = command.LanguageCode,
                TranslatedValue = command.TranslatedValue
            });

        public Task<IReadOnlyList<MenuTranslationRecord>> GetMenuTranslationsAsync(string languageCode, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MenuTranslationRecord>>([]);

        public Task<IReadOnlyList<MenuTranslationRecord>> SaveMenuTranslationAsync(MenuTranslationSaveCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MenuTranslationRecord>>([]);
    }
}
