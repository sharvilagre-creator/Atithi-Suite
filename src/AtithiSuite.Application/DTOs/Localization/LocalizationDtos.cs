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

public sealed class EntityTranslationQuery
{
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = "en-IN";
}

public sealed class EntityTranslationBatchUpsertRequest
{
    public IReadOnlyList<EntityTranslationUpsertRequest> Translations { get; set; } = [];
}

public sealed class RoomTypeTranslationDto
{
    public Guid Id { get; set; }
    public Guid RoomTypeId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? SeoTitle { get; set; }
    public string? SeoDescription { get; set; }
    public bool TranslationFallbackUsed { get; set; }
}

public sealed class RoomTypeTranslationUpsertRequest
{
    public string LanguageCode { get; set; } = "en-IN";
    public string RoomTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? SeoTitle { get; set; }
    public string? SeoDescription { get; set; }
}

public sealed class AmenityTranslationDto
{
    public Guid Id { get; set; }
    public int AmenityId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string AmenityName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool TranslationFallbackUsed { get; set; }
}

public sealed class AmenityTranslationUpsertRequest
{
    public string LanguageCode { get; set; } = "en-IN";
    public string AmenityName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public sealed class MealPlanTranslationDto
{
    public Guid Id { get; set; }
    public int MealPlanId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string MealPlanName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool TranslationFallbackUsed { get; set; }
}

public sealed class MealPlanTranslationUpsertRequest
{
    public string LanguageCode { get; set; } = "en-IN";
    public string MealPlanName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public sealed class RatePlanTranslationDto
{
    public Guid Id { get; set; }
    public Guid RatePlanId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string RatePlanName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? TermsText { get; set; }
    public bool TranslationFallbackUsed { get; set; }
}

public sealed class RatePlanTranslationUpsertRequest
{
    public string LanguageCode { get; set; } = "en-IN";
    public string RatePlanName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? TermsText { get; set; }
}

public sealed class CancellationPolicyTranslationDto
{
    public Guid Id { get; set; }
    public int PolicyId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string PolicyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? TermsText { get; set; }
    public bool TranslationFallbackUsed { get; set; }
}

public sealed class CancellationPolicyTranslationUpsertRequest
{
    public string LanguageCode { get; set; } = "en-IN";
    public string PolicyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? TermsText { get; set; }
}

public sealed class ChargeTypeTranslationDto
{
    public Guid Id { get; set; }
    public int ChargeTypeId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string ChargeTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool TranslationFallbackUsed { get; set; }
}

public sealed class ChargeTypeTranslationUpsertRequest
{
    public string LanguageCode { get; set; } = "en-IN";
    public string ChargeTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public sealed class HotelContentTranslationDto
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? ShortDescription { get; set; }
    public string? LongDescription { get; set; }
    public string? TermsAndConditions { get; set; }
    public string? PrivacyPolicyText { get; set; }
    public string? HouseRulesText { get; set; }
    public string? SeoTitle { get; set; }
    public string? SeoDescription { get; set; }
    public bool TranslationFallbackUsed { get; set; }
}

public sealed class HotelContentTranslationUpsertRequest
{
    public string LanguageCode { get; set; } = "en-IN";
    public string? DisplayName { get; set; }
    public string? ShortDescription { get; set; }
    public string? LongDescription { get; set; }
    public string? TermsAndConditions { get; set; }
    public string? PrivacyPolicyText { get; set; }
    public string? HouseRulesText { get; set; }
    public string? SeoTitle { get; set; }
    public string? SeoDescription { get; set; }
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

public sealed class TranslationCacheInvalidationRequest
{
    public string Scope { get; set; } = "All";
    public string? LanguageCode { get; set; }
    public string? Key { get; set; }
    public string? EntityType { get; set; }
    public string? EntityId { get; set; }
    public string? FieldName { get; set; }
}

public sealed class TranslationCacheInvalidationResponse
{
    public string Scope { get; set; } = string.Empty;
    public string? LanguageCode { get; set; }
    public string? Key { get; set; }
    public int RemovedCount { get; set; }
    public DateTime InvalidatedOnUtc { get; set; }
}

public sealed class LocalizationPagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
