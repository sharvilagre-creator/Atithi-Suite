using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services.Localization;

public interface IMasterDataTranslationService
{
    Task<string> TranslateOrDefaultAsync(
        string entityType,
        string entityId,
        string fieldName,
        string? fallback,
        string? languageCode = null,
        CancellationToken cancellationToken = default);
}

public sealed class MasterDataTranslationService : IMasterDataTranslationService
{
    private readonly ILocalizationRepository _repository;
    private readonly ILocalizationCacheService _cache;

    public MasterDataTranslationService(ILocalizationRepository repository, ILocalizationCacheService cache)
    {
        _repository = repository;
        _cache = cache;
    }

    public async Task<string> TranslateOrDefaultAsync(
        string entityType,
        string entityId,
        string fieldName,
        string? fallback,
        string? languageCode = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedLanguage = LocalizationService.NormalizeLanguageCode(languageCode);
        if (normalizedLanguage == LocalizationService.DefaultLanguageCode ||
            string.IsNullOrWhiteSpace(entityType) ||
            string.IsNullOrWhiteSpace(entityId) ||
            string.IsNullOrWhiteSpace(fieldName))
        {
            return fallback ?? string.Empty;
        }

        var cacheKey = ILocalizationCacheService.BuildKey(entityType, entityId, fieldName);
        if (!_cache.TryGet("EntityTranslations", normalizedLanguage, cacheKey, out var translatedValue))
        {
            var record = await _repository.GetEntityTranslationAsync(new EntityTranslationKey
            {
                EntityType = entityType,
                EntityId = entityId,
                FieldName = fieldName,
                LanguageCode = normalizedLanguage
            }, cancellationToken);

            translatedValue = record?.TranslatedValue;
            _cache.Set("EntityTranslations", normalizedLanguage, cacheKey, translatedValue);
        }

        return string.IsNullOrWhiteSpace(translatedValue)
            ? fallback ?? string.Empty
            : translatedValue;
    }
}
