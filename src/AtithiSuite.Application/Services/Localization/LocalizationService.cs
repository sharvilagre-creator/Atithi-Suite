using AtithiSuite.Application.DTOs.Localization;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services.Localization;

public interface ILocalizationService
{
    Task<IReadOnlyList<SupportedLanguageDto>> GetSupportedLanguagesAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<LanguagePreferenceResponse> ResolveLanguageAsync(string? requestedLanguageCode, CancellationToken cancellationToken = default);
    Task<LanguagePreferenceResponse> GetUserLanguagePreferenceAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<LanguagePreferenceResponse> SaveUserLanguagePreferenceAsync(Guid userId, string languageCode, CancellationToken cancellationToken = default);
    Task<LanguagePreferenceResponse> GetCustomerLanguagePreferenceAsync(Guid customerAccountId, CancellationToken cancellationToken = default);
    Task<LanguagePreferenceResponse> SaveCustomerLanguagePreferenceAsync(Guid customerAccountId, string languageCode, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MenuTranslationDto>> GetMenuTranslationsAsync(string languageCode, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MenuTranslationDto>> SaveMenuTranslationAsync(Guid menuId, MenuTranslationUpsertRequest request, CancellationToken cancellationToken = default);
    Task<EntityTranslationDto?> GetEntityTranslationAsync(EntityTranslationUpsertRequest request, CancellationToken cancellationToken = default);
    Task<EntityTranslationDto?> SaveEntityTranslationAsync(EntityTranslationUpsertRequest request, CancellationToken cancellationToken = default);
    Task LogMissingTranslationAsync(string languageCode, string resourceType, string resourceKey, string? moduleName = null, CancellationToken cancellationToken = default);
    Task<LocalizationPagedResult<MissingTranslationLogDto>> GetMissingTranslationLogsAsync(MissingTranslationLogQuery query, CancellationToken cancellationToken = default);
}

public sealed class LocalizationService : ILocalizationService
{
    public const string DefaultLanguageCode = "en-IN";
    public const string MarathiLanguageCode = "mr-IN";

    private readonly ILocalizationRepository _repository;

    public LocalizationService(ILocalizationRepository repository) => _repository = repository;

    public async Task<IReadOnlyList<SupportedLanguageDto>> GetSupportedLanguagesAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var records = await _repository.GetLanguagesAsync(includeInactive, cancellationToken);
        return records.Select(MapLanguage).ToList();
    }

    public async Task<LanguagePreferenceResponse> ResolveLanguageAsync(string? requestedLanguageCode, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeLanguageCode(requestedLanguageCode);
        var languages = await _repository.GetLanguagesAsync(cancellationToken: cancellationToken);
        var supported = languages.Any(language => language.LanguageCode.Equals(normalized, StringComparison.OrdinalIgnoreCase));

        return new LanguagePreferenceResponse
        {
            LanguageCode = supported ? normalized : DefaultLanguageCode,
            FallbackUsed = !supported
        };
    }

    public async Task<LanguagePreferenceResponse> GetUserLanguagePreferenceAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var preference = await _repository.GetUserLanguagePreferenceAsync(userId, cancellationToken);
        return new LanguagePreferenceResponse
        {
            LanguageCode = preference?.LanguageCode ?? DefaultLanguageCode,
            FallbackUsed = preference is null
        };
    }

    public async Task<LanguagePreferenceResponse> SaveUserLanguagePreferenceAsync(Guid userId, string languageCode, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(languageCode, cancellationToken);
        var preference = await _repository.SaveUserLanguagePreferenceAsync(userId, resolved.LanguageCode, cancellationToken);

        return new LanguagePreferenceResponse
        {
            LanguageCode = preference?.LanguageCode ?? resolved.LanguageCode,
            FallbackUsed = resolved.FallbackUsed
        };
    }

    public async Task<LanguagePreferenceResponse> GetCustomerLanguagePreferenceAsync(Guid customerAccountId, CancellationToken cancellationToken = default)
    {
        var preference = await _repository.GetCustomerLanguagePreferenceAsync(customerAccountId, cancellationToken);
        return new LanguagePreferenceResponse
        {
            LanguageCode = preference?.LanguageCode ?? DefaultLanguageCode,
            FallbackUsed = preference is null
        };
    }

    public async Task<LanguagePreferenceResponse> SaveCustomerLanguagePreferenceAsync(Guid customerAccountId, string languageCode, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(languageCode, cancellationToken);
        var preference = await _repository.SaveCustomerLanguagePreferenceAsync(customerAccountId, resolved.LanguageCode, cancellationToken);

        return new LanguagePreferenceResponse
        {
            LanguageCode = preference?.LanguageCode ?? resolved.LanguageCode,
            FallbackUsed = resolved.FallbackUsed
        };
    }

    public async Task<IReadOnlyList<MenuTranslationDto>> GetMenuTranslationsAsync(string languageCode, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(languageCode, cancellationToken);
        var records = await _repository.GetMenuTranslationsAsync(resolved.LanguageCode, cancellationToken);
        return records.Select(MapMenu).ToList();
    }

    public async Task<IReadOnlyList<MenuTranslationDto>> SaveMenuTranslationAsync(Guid menuId, MenuTranslationUpsertRequest request, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(request.LanguageCode, cancellationToken);
        var records = await _repository.SaveMenuTranslationAsync(new MenuTranslationSaveCommand
        {
            MenuId = menuId,
            LanguageCode = resolved.LanguageCode,
            MenuName = request.MenuName.Trim()
        }, cancellationToken);

        return records.Select(MapMenu).ToList();
    }

    public async Task<EntityTranslationDto?> GetEntityTranslationAsync(EntityTranslationUpsertRequest request, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(request.LanguageCode, cancellationToken);
        var record = await _repository.GetEntityTranslationAsync(new EntityTranslationKey
        {
            EntityType = request.EntityType,
            EntityId = request.EntityId,
            FieldName = request.FieldName,
            LanguageCode = resolved.LanguageCode
        }, cancellationToken);

        return record is null ? null : MapEntity(record);
    }

    public async Task<EntityTranslationDto?> SaveEntityTranslationAsync(EntityTranslationUpsertRequest request, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(request.LanguageCode, cancellationToken);
        var record = await _repository.SaveEntityTranslationAsync(new EntityTranslationSaveCommand
        {
            EntityType = request.EntityType,
            EntityId = request.EntityId,
            FieldName = request.FieldName,
            LanguageCode = resolved.LanguageCode,
            TranslatedValue = request.TranslatedValue
        }, cancellationToken);

        return record is null ? null : MapEntity(record);
    }

    public async Task LogMissingTranslationAsync(string languageCode, string resourceType, string resourceKey, string? moduleName = null, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(languageCode, cancellationToken);
        await _repository.InsertMissingTranslationLogAsync(new MissingTranslationLogCommand
        {
            LanguageCode = resolved.LanguageCode,
            ResourceType = resourceType,
            ResourceKey = resourceKey,
            ModuleName = moduleName
        }, cancellationToken);
    }

    public async Task<LocalizationPagedResult<MissingTranslationLogDto>> GetMissingTranslationLogsAsync(MissingTranslationLogQuery query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.GetMissingTranslationLogsAsync(new MissingTranslationLogListCommand
        {
            Page = query.Page,
            PageSize = query.PageSize,
            LanguageCode = NormalizeOptional(query.LanguageCode),
            ResourceType = NormalizeOptional(query.ResourceType),
            ModuleName = NormalizeOptional(query.ModuleName),
            Search = NormalizeOptional(query.Search)
        }, cancellationToken);

        return new LocalizationPagedResult<MissingTranslationLogDto>
        {
            Items = result.Items.Select(MapMissingTranslation).ToList(),
            TotalCount = result.TotalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }

    public static string NormalizeLanguageCode(string? languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return DefaultLanguageCode;
        }

        return languageCode.Trim().ToLowerInvariant() switch
        {
            "en" or "en-in" => DefaultLanguageCode,
            "mr" or "mr-in" => MarathiLanguageCode,
            _ => languageCode.Trim()
        };
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static SupportedLanguageDto MapLanguage(LanguageRecord record) => new()
    {
        LanguageCode = record.LanguageCode,
        LanguageName = record.LanguageName,
        NativeName = record.NativeName,
        IsDefault = record.IsDefault,
        IsActive = record.IsActive,
        DisplayOrder = record.DisplayOrder
    };

    private static MenuTranslationDto MapMenu(MenuTranslationRecord record) => new()
    {
        Id = record.Id,
        MenuId = record.MenuId,
        MenuKey = record.MenuKey,
        DefaultName = record.DefaultName,
        TranslatedName = string.IsNullOrWhiteSpace(record.TranslatedName) ? record.MenuName : record.TranslatedName,
        LanguageCode = record.LanguageCode,
        MenuName = string.IsNullOrWhiteSpace(record.MenuName) ? record.TranslatedName : record.MenuName,
        TranslationFallbackUsed = record.TranslationFallbackUsed
    };

    private static EntityTranslationDto MapEntity(EntityTranslationRecord record) => new()
    {
        Id = record.Id,
        EntityType = record.EntityType,
        EntityId = record.EntityId,
        FieldName = record.FieldName,
        LanguageCode = record.LanguageCode,
        TranslatedValue = record.TranslatedValue
    };

    private static MissingTranslationLogDto MapMissingTranslation(MissingTranslationLogRecord record) => new()
    {
        Id = record.Id,
        LanguageCode = record.LanguageCode,
        ResourceType = record.ResourceType,
        ResourceKey = record.ResourceKey,
        ModuleName = record.ModuleName,
        RequestedOnUtc = record.RequestedOnUtc
    };
}
