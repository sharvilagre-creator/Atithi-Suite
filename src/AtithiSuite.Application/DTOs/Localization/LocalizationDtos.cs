namespace AtithiSuite.Application.DTOs.Localization;

public sealed class SupportedLanguageDto
{
    public string LanguageCode { get; set; } = string.Empty;
    public string LanguageName { get; set; } = string.Empty;
    public string NativeName { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; }
    public int DisplayOrder { get; set; }
}

public sealed class UpdateLanguagePreferenceRequest
{
    public string LanguageCode { get; set; } = "en-IN";
}

public sealed class LanguagePreferenceResponse
{
    public string LanguageCode { get; set; } = "en-IN";
    public bool FallbackUsed { get; set; }
}

public sealed class ApiMessageResponse<T>
{
    public bool Success { get; set; }
    public string MessageCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public IReadOnlyList<ApiErrorItemDto> Errors { get; set; } = [];
}

public sealed class ApiErrorItemDto
{
    public string Code { get; set; } = string.Empty;
    public string? Field { get; set; }
    public string Message { get; set; } = string.Empty;
}

public sealed class MenuTranslationDto
{
    public Guid Id { get; set; }
    public Guid MenuId { get; set; }
    public string MenuKey { get; set; } = string.Empty;
    public string DefaultName { get; set; } = string.Empty;
    public string TranslatedName { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = string.Empty;
    public string MenuName { get; set; } = string.Empty;
    public bool TranslationFallbackUsed { get; set; }
}

public sealed class MenuTranslationUpsertRequest
{
    public string LanguageCode { get; set; } = "en-IN";
    public string MenuName { get; set; } = string.Empty;
}

public sealed class EntityTranslationDto
{
    public Guid Id { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = string.Empty;
    public string TranslatedValue { get; set; } = string.Empty;
}

public sealed class EntityTranslationUpsertRequest
{
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = "en-IN";
    public string TranslatedValue { get; set; } = string.Empty;
}

public sealed class MissingTranslationLogDto
{
    public Guid Id { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string ResourceType { get; set; } = string.Empty;
    public string ResourceKey { get; set; } = string.Empty;
    public string? ModuleName { get; set; }
    public DateTime RequestedOnUtc { get; set; }
}

public sealed class MissingTranslationLogQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public string? LanguageCode { get; set; }
    public string? ResourceType { get; set; }
    public string? ModuleName { get; set; }
    public string? Search { get; set; }
}

public sealed class LocalizationPagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
