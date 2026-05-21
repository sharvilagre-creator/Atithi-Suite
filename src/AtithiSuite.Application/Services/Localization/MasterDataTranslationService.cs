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
    private readonly Dictionary<string, string?> _cache = new(StringComparer.OrdinalIgnoreCase);

    public MasterDataTranslationService(ILocalizationRepository repository) => _repository = repository;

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

        var cacheKey = $"{normalizedLanguage}|{entityType}|{entityId}|{fieldName}";
        if (!_cache.TryGetValue(cacheKey, out var translatedValue))
        {
            var record = await _repository.GetEntityTranslationAsync(new EntityTranslationKey
            {
                EntityType = entityType,
                EntityId = entityId,
                FieldName = fieldName,
                LanguageCode = normalizedLanguage
            }, cancellationToken);

            translatedValue = record?.TranslatedValue;
            _cache[cacheKey] = translatedValue;
        }

        return string.IsNullOrWhiteSpace(translatedValue)
            ? fallback ?? string.Empty
            : translatedValue;
    }
}
