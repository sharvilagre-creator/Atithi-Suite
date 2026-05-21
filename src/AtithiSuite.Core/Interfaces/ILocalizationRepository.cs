namespace AtithiSuite.Core.Interfaces;

public interface ILocalizationRepository
{
    Task<IReadOnlyList<LanguageRecord>> GetLanguagesAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<LanguagePreferenceRecord?> GetUserLanguagePreferenceAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<LanguagePreferenceRecord?> SaveUserLanguagePreferenceAsync(Guid userId, string languageCode, CancellationToken cancellationToken = default);
    Task<CustomerLanguagePreferenceRecord?> GetCustomerLanguagePreferenceAsync(Guid customerAccountId, CancellationToken cancellationToken = default);
    Task<CustomerLanguagePreferenceRecord?> SaveCustomerLanguagePreferenceAsync(Guid customerAccountId, string languageCode, CancellationToken cancellationToken = default);
    Task InsertMissingTranslationLogAsync(MissingTranslationLogCommand command, CancellationToken cancellationToken = default);
    Task<MissingTranslationLogListResult> GetMissingTranslationLogsAsync(MissingTranslationLogListCommand command, CancellationToken cancellationToken = default);
    Task<EntityTranslationRecord?> GetEntityTranslationAsync(EntityTranslationKey key, CancellationToken cancellationToken = default);
    Task<EntityTranslationRecord?> SaveEntityTranslationAsync(EntityTranslationSaveCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MenuTranslationRecord>> GetMenuTranslationsAsync(string languageCode, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MenuTranslationRecord>> SaveMenuTranslationAsync(MenuTranslationSaveCommand command, CancellationToken cancellationToken = default);
}

public sealed class LanguageRecord
{
    public string LanguageCode { get; set; } = string.Empty;
    public string LanguageName { get; set; } = string.Empty;
    public string NativeName { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; }
    public int DisplayOrder { get; set; }
}

public sealed class LanguagePreferenceRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
}

public sealed class CustomerLanguagePreferenceRecord
{
    public Guid Id { get; set; }
    public Guid CustomerAccountId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
}

public sealed class MissingTranslationLogCommand
{
    public string LanguageCode { get; set; } = "en-IN";
    public string ResourceType { get; set; } = string.Empty;
    public string ResourceKey { get; set; } = string.Empty;
    public string? ModuleName { get; set; }
}

public sealed class MissingTranslationLogListCommand
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public string? LanguageCode { get; set; }
    public string? ResourceType { get; set; }
    public string? ModuleName { get; set; }
    public string? Search { get; set; }
}

public sealed class MissingTranslationLogRecord
{
    public Guid Id { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string ResourceType { get; set; } = string.Empty;
    public string ResourceKey { get; set; } = string.Empty;
    public string? ModuleName { get; set; }
    public DateTime RequestedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class MissingTranslationLogListResult
{
    public IReadOnlyList<MissingTranslationLogRecord> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public class EntityTranslationKey
{
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = "en-IN";
}

public sealed class EntityTranslationRecord
{
    public Guid Id { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = string.Empty;
    public string TranslatedValue { get; set; } = string.Empty;
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
}

public sealed class EntityTranslationSaveCommand : EntityTranslationKey
{
    public string TranslatedValue { get; set; } = string.Empty;
}

public sealed class MenuTranslationRecord
{
    public Guid Id { get; set; }
    public Guid MenuId { get; set; }
    public string MenuKey { get; set; } = string.Empty;
    public string DefaultName { get; set; } = string.Empty;
    public string TranslatedName { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = string.Empty;
    public string MenuName { get; set; } = string.Empty;
    public bool TranslationFallbackUsed { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
}

public sealed class MenuTranslationSaveCommand
{
    public Guid MenuId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string MenuName { get; set; } = string.Empty;
}
