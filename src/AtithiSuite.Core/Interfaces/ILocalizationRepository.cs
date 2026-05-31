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
    Task<RoomTypeTranslationRecord?> GetRoomTypeTranslationAsync(Guid roomTypeId, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult<RoomTypeTranslationRecord?>(null);
    Task<RoomTypeTranslationRecord?> SaveRoomTypeTranslationAsync(RoomTypeTranslationSaveCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<RoomTypeTranslationRecord?>(null);
    Task<AmenityTranslationRecord?> GetAmenityTranslationAsync(int amenityId, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult<AmenityTranslationRecord?>(null);
    Task<AmenityTranslationRecord?> SaveAmenityTranslationAsync(AmenityTranslationSaveCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<AmenityTranslationRecord?>(null);
    Task<MealPlanTranslationRecord?> GetMealPlanTranslationAsync(int mealPlanId, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult<MealPlanTranslationRecord?>(null);
    Task<MealPlanTranslationRecord?> SaveMealPlanTranslationAsync(MealPlanTranslationSaveCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<MealPlanTranslationRecord?>(null);
    Task<RatePlanTranslationRecord?> GetRatePlanTranslationAsync(Guid ratePlanId, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult<RatePlanTranslationRecord?>(null);
    Task<RatePlanTranslationRecord?> SaveRatePlanTranslationAsync(RatePlanTranslationSaveCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<RatePlanTranslationRecord?>(null);
    Task<CancellationPolicyTranslationRecord?> GetCancellationPolicyTranslationAsync(int policyId, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult<CancellationPolicyTranslationRecord?>(null);
    Task<CancellationPolicyTranslationRecord?> SaveCancellationPolicyTranslationAsync(CancellationPolicyTranslationSaveCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<CancellationPolicyTranslationRecord?>(null);
    Task<ChargeTypeTranslationRecord?> GetChargeTypeTranslationAsync(int chargeTypeId, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult<ChargeTypeTranslationRecord?>(null);
    Task<ChargeTypeTranslationRecord?> SaveChargeTypeTranslationAsync(ChargeTypeTranslationSaveCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<ChargeTypeTranslationRecord?>(null);
    Task<HotelContentTranslationRecord?> GetHotelContentTranslationAsync(Guid hotelId, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult<HotelContentTranslationRecord?>(null);
    Task<HotelContentTranslationRecord?> SaveHotelContentTranslationAsync(HotelContentTranslationSaveCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<HotelContentTranslationRecord?>(null);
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

public sealed class RoomTypeTranslationRecord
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

public sealed class RoomTypeTranslationSaveCommand
{
    public Guid RoomTypeId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string RoomTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? SeoTitle { get; set; }
    public string? SeoDescription { get; set; }
    public Guid? ActorUserId { get; set; }
}

public sealed class AmenityTranslationRecord
{
    public Guid Id { get; set; }
    public int AmenityId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string AmenityName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool TranslationFallbackUsed { get; set; }
}

public sealed class AmenityTranslationSaveCommand
{
    public int AmenityId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string AmenityName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public sealed class MealPlanTranslationRecord
{
    public Guid Id { get; set; }
    public int MealPlanId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string MealPlanName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool TranslationFallbackUsed { get; set; }
}

public sealed class MealPlanTranslationSaveCommand
{
    public int MealPlanId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string MealPlanName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public sealed class RatePlanTranslationRecord
{
    public Guid Id { get; set; }
    public Guid RatePlanId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string RatePlanName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? TermsText { get; set; }
    public bool TranslationFallbackUsed { get; set; }
}

public sealed class RatePlanTranslationSaveCommand
{
    public Guid RatePlanId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string RatePlanName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? TermsText { get; set; }
}

public sealed class CancellationPolicyTranslationRecord
{
    public Guid Id { get; set; }
    public int PolicyId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string PolicyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? TermsText { get; set; }
    public bool TranslationFallbackUsed { get; set; }
}

public sealed class CancellationPolicyTranslationSaveCommand
{
    public int PolicyId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string PolicyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? TermsText { get; set; }
}

public sealed class ChargeTypeTranslationRecord
{
    public Guid Id { get; set; }
    public int ChargeTypeId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string ChargeTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool TranslationFallbackUsed { get; set; }
}

public sealed class ChargeTypeTranslationSaveCommand
{
    public int ChargeTypeId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string ChargeTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public sealed class HotelContentTranslationRecord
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

public sealed class HotelContentTranslationSaveCommand
{
    public Guid HotelId { get; set; }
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
