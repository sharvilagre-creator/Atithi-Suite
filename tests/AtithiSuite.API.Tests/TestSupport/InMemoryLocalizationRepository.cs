using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemoryLocalizationRepository : ILocalizationRepository
{
    private readonly Dictionary<Guid, string> _userPreferences = [];
    private readonly Dictionary<Guid, string> _customerPreferences = [];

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
        Task.FromResult(_customerPreferences.TryGetValue(customerAccountId, out var languageCode)
            ? new CustomerLanguagePreferenceRecord { CustomerAccountId = customerAccountId, LanguageCode = languageCode }
            : null);

    public Task<CustomerLanguagePreferenceRecord?> SaveCustomerLanguagePreferenceAsync(Guid customerAccountId, string languageCode, CancellationToken cancellationToken = default)
    {
        _customerPreferences[customerAccountId] = languageCode;
        return GetCustomerLanguagePreferenceAsync(customerAccountId, cancellationToken);
    }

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
        Task.FromResult<IReadOnlyList<MenuTranslationRecord>>(
        [
            new()
            {
                MenuId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                MenuKey = "dashboard",
                DefaultName = "Dashboard",
                TranslatedName = languageCode.Equals("mr-IN", StringComparison.OrdinalIgnoreCase) ? "डॅशबोर्ड" : "Dashboard",
                MenuName = languageCode.Equals("mr-IN", StringComparison.OrdinalIgnoreCase) ? "डॅशबोर्ड" : "Dashboard",
                LanguageCode = languageCode,
                TranslationFallbackUsed = false
            }
        ]);

    public Task<IReadOnlyList<MenuTranslationRecord>> SaveMenuTranslationAsync(MenuTranslationSaveCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MenuTranslationRecord>>(
        [
            new()
            {
                MenuId = command.MenuId,
                MenuKey = "custom",
                DefaultName = "Custom",
                TranslatedName = command.MenuName,
                MenuName = command.MenuName,
                LanguageCode = command.LanguageCode,
                TranslationFallbackUsed = false
            }
        ]);
}
