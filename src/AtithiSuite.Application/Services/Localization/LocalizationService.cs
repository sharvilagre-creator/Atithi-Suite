using AtithiSuite.Application.Caching;
using AtithiSuite.Application.DTOs.Localization;
using AtithiSuite.Application.Services;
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
    Task<EntityTranslationDto?> GetEntityTranslationAsync(EntityTranslationQuery request, CancellationToken cancellationToken = default);
    Task<EntityTranslationDto?> SaveEntityTranslationAsync(EntityTranslationUpsertRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EntityTranslationDto>> SaveEntityTranslationsAsync(EntityTranslationBatchUpsertRequest request, CancellationToken cancellationToken = default);
    Task<RoomTypeTranslationDto?> GetRoomTypeTranslationAsync(Guid roomTypeId, string languageCode, CancellationToken cancellationToken = default);
    Task<RoomTypeTranslationDto?> SaveRoomTypeTranslationAsync(Guid roomTypeId, RoomTypeTranslationUpsertRequest request, Guid? actorUserId = null, CancellationToken cancellationToken = default);
    Task<AmenityTranslationDto?> GetAmenityTranslationAsync(int amenityId, string languageCode, CancellationToken cancellationToken = default);
    Task<AmenityTranslationDto?> SaveAmenityTranslationAsync(int amenityId, AmenityTranslationUpsertRequest request, CancellationToken cancellationToken = default);
    Task<MealPlanTranslationDto?> GetMealPlanTranslationAsync(int mealPlanId, string languageCode, CancellationToken cancellationToken = default);
    Task<MealPlanTranslationDto?> SaveMealPlanTranslationAsync(int mealPlanId, MealPlanTranslationUpsertRequest request, CancellationToken cancellationToken = default);
    Task<RatePlanTranslationDto?> GetRatePlanTranslationAsync(Guid ratePlanId, string languageCode, CancellationToken cancellationToken = default);
    Task<RatePlanTranslationDto?> SaveRatePlanTranslationAsync(Guid ratePlanId, RatePlanTranslationUpsertRequest request, CancellationToken cancellationToken = default);
    Task<CancellationPolicyTranslationDto?> GetCancellationPolicyTranslationAsync(int policyId, string languageCode, CancellationToken cancellationToken = default);
    Task<CancellationPolicyTranslationDto?> SaveCancellationPolicyTranslationAsync(int policyId, CancellationPolicyTranslationUpsertRequest request, CancellationToken cancellationToken = default);
    Task<ChargeTypeTranslationDto?> GetChargeTypeTranslationAsync(int chargeTypeId, string languageCode, CancellationToken cancellationToken = default);
    Task<ChargeTypeTranslationDto?> SaveChargeTypeTranslationAsync(int chargeTypeId, ChargeTypeTranslationUpsertRequest request, CancellationToken cancellationToken = default);
    Task<HotelContentTranslationDto?> GetHotelContentTranslationAsync(Guid hotelId, string languageCode, CancellationToken cancellationToken = default);
    Task<HotelContentTranslationDto?> SaveHotelContentTranslationAsync(Guid hotelId, HotelContentTranslationUpsertRequest request, CancellationToken cancellationToken = default);
    Task LogMissingTranslationAsync(string languageCode, string resourceType, string resourceKey, string? moduleName = null, CancellationToken cancellationToken = default);
    Task<LocalizationPagedResult<MissingTranslationLogDto>> GetMissingTranslationLogsAsync(MissingTranslationLogQuery query, CancellationToken cancellationToken = default);
    Task<TranslationCacheInvalidationResponse> InvalidateTranslationCacheAsync(TranslationCacheInvalidationRequest request, Guid? actorUserId = null, CancellationToken cancellationToken = default);
}

public sealed class LocalizationService : ILocalizationService
{
    public const string DefaultLanguageCode = "en-IN";
    public const string MarathiLanguageCode = "mr-IN";

    private readonly ILocalizationRepository _repository;
    private readonly ILocalizationCacheService _cache;
    private readonly IMissingTranslationService _missingTranslations;
    private readonly IAuditLogService? _auditLogService;
    private readonly ICacheInvalidator? _cacheInvalidator;

    public LocalizationService(
        ILocalizationRepository repository,
        ILocalizationCacheService? cache = null,
        IMissingTranslationService? missingTranslations = null,
        IAuditLogService? auditLogService = null,
        ICacheInvalidator? cacheInvalidator = null)
    {
        _repository = repository;
        _cache = cache ?? new LocalizationCacheService();
        _missingTranslations = missingTranslations ?? new MissingTranslationService(repository);
        _auditLogService = auditLogService;
        _cacheInvalidator = cacheInvalidator;
    }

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
        foreach (var record in records.Where(record => record.TranslationFallbackUsed))
        {
            await TrackMissingTranslationAsync(resolved.LanguageCode, "Menu", record.MenuKey, "Navigation", cancellationToken);
        }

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

        _cache.InvalidateScope("MenuTranslations", resolved.LanguageCode);
        await WriteLocalizationAuditAsync(
            AuditLogWriter.Update,
            "MenuTranslation",
            menuId,
            resolved.LanguageCode,
            new { menuId, resolved.LanguageCode, MenuName = request.MenuName.Trim() },
            cancellationToken: cancellationToken);

        return records.Select(MapMenu).ToList();
    }

    public async Task<EntityTranslationDto?> GetEntityTranslationAsync(EntityTranslationQuery request, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(request.LanguageCode, cancellationToken);
        var record = await _repository.GetEntityTranslationAsync(new EntityTranslationKey
        {
            EntityType = request.EntityType,
            EntityId = request.EntityId,
            FieldName = request.FieldName,
            LanguageCode = resolved.LanguageCode
        }, cancellationToken);

        if (record is null)
        {
            await TrackMissingTranslationAsync(
                resolved.LanguageCode,
                "EntityTranslation",
                ILocalizationCacheService.BuildKey(request.EntityType, request.EntityId, request.FieldName),
                request.EntityType,
                cancellationToken);
            return null;
        }

        return MapEntity(record);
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

        _cache.Invalidate("EntityTranslations", resolved.LanguageCode, ILocalizationCacheService.BuildKey(request.EntityType, request.EntityId, request.FieldName));
        await _cacheInvalidator.SafeInvalidateLocalizationAsync(
            "EntityTranslations",
            resolved.LanguageCode,
            "entity-translation-upsert",
            cancellationToken);
        await WriteLocalizationAuditAsync(
            AuditLogWriter.Update,
            "EntityTranslation",
            ILocalizationCacheService.BuildKey(request.EntityType, request.EntityId, request.FieldName),
            resolved.LanguageCode,
            new
            {
                request.EntityType,
                request.EntityId,
                request.FieldName,
                resolved.LanguageCode,
                request.TranslatedValue
            },
            cancellationToken: cancellationToken);

        return record is null ? null : MapEntity(record);
    }

    public async Task<IReadOnlyList<EntityTranslationDto>> SaveEntityTranslationsAsync(EntityTranslationBatchUpsertRequest request, CancellationToken cancellationToken = default)
    {
        var results = new List<EntityTranslationDto>();
        foreach (var translation in request.Translations)
        {
            var saved = await SaveEntityTranslationAsync(translation, cancellationToken);
            if (saved is not null)
            {
                results.Add(saved);
            }
        }

        return results;
    }

    public async Task<RoomTypeTranslationDto?> GetRoomTypeTranslationAsync(Guid roomTypeId, string languageCode, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(languageCode, cancellationToken);
        var record = await _repository.GetRoomTypeTranslationAsync(roomTypeId, resolved.LanguageCode, cancellationToken);
        await TrackMissingMasterAsync(resolved.LanguageCode, "RoomType", roomTypeId.ToString(), record?.TranslationFallbackUsed ?? true, cancellationToken);
        return record is null ? null : MapRoomType(record);
    }

    public async Task<RoomTypeTranslationDto?> SaveRoomTypeTranslationAsync(Guid roomTypeId, RoomTypeTranslationUpsertRequest request, Guid? actorUserId = null, CancellationToken cancellationToken = default)
    {
        SeoMetadataPolicy.ThrowIfInvalid(request.SeoTitle, request.SeoDescription);
        var resolved = await ResolveLanguageAsync(request.LanguageCode, cancellationToken);
        var record = await _repository.SaveRoomTypeTranslationAsync(new RoomTypeTranslationSaveCommand
        {
            RoomTypeId = roomTypeId,
            LanguageCode = resolved.LanguageCode,
            RoomTypeName = Trim(request.RoomTypeName),
            Description = TrimOptional(request.Description),
            SeoTitle = TrimOptional(request.SeoTitle),
            SeoDescription = TrimOptional(request.SeoDescription),
            ActorUserId = actorUserId
        }, cancellationToken);

        InvalidateMaster("RoomTypes", roomTypeId.ToString(), resolved.LanguageCode);
        await WriteLocalizationAuditAsync(
            AuditLogWriter.Update,
            "RoomTypeTranslation",
            roomTypeId,
            resolved.LanguageCode,
            new { roomTypeId, resolved.LanguageCode, request.RoomTypeName, request.Description, request.SeoTitle, request.SeoDescription },
            actorUserId,
            cancellationToken);

        return record is null ? null : MapRoomType(record);
    }

    public async Task<AmenityTranslationDto?> GetAmenityTranslationAsync(int amenityId, string languageCode, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(languageCode, cancellationToken);
        var record = await _repository.GetAmenityTranslationAsync(amenityId, resolved.LanguageCode, cancellationToken);
        await TrackMissingMasterAsync(resolved.LanguageCode, "Amenity", amenityId.ToString(), record?.TranslationFallbackUsed ?? true, cancellationToken);
        return record is null ? null : MapAmenity(record);
    }

    public async Task<AmenityTranslationDto?> SaveAmenityTranslationAsync(int amenityId, AmenityTranslationUpsertRequest request, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(request.LanguageCode, cancellationToken);
        var record = await _repository.SaveAmenityTranslationAsync(new AmenityTranslationSaveCommand
        {
            AmenityId = amenityId,
            LanguageCode = resolved.LanguageCode,
            AmenityName = Trim(request.AmenityName),
            Description = TrimOptional(request.Description)
        }, cancellationToken);

        InvalidateMaster("Amenities", amenityId.ToString(), resolved.LanguageCode);
        await WriteLocalizationAuditAsync(
            AuditLogWriter.Update,
            "AmenityTranslation",
            amenityId,
            resolved.LanguageCode,
            new { amenityId, resolved.LanguageCode, request.AmenityName, request.Description },
            cancellationToken: cancellationToken);

        return record is null ? null : MapAmenity(record);
    }

    public async Task<MealPlanTranslationDto?> GetMealPlanTranslationAsync(int mealPlanId, string languageCode, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(languageCode, cancellationToken);
        var record = await _repository.GetMealPlanTranslationAsync(mealPlanId, resolved.LanguageCode, cancellationToken);
        await TrackMissingMasterAsync(resolved.LanguageCode, "MealPlan", mealPlanId.ToString(), record?.TranslationFallbackUsed ?? true, cancellationToken);
        return record is null ? null : MapMealPlan(record);
    }

    public async Task<MealPlanTranslationDto?> SaveMealPlanTranslationAsync(int mealPlanId, MealPlanTranslationUpsertRequest request, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(request.LanguageCode, cancellationToken);
        var record = await _repository.SaveMealPlanTranslationAsync(new MealPlanTranslationSaveCommand
        {
            MealPlanId = mealPlanId,
            LanguageCode = resolved.LanguageCode,
            MealPlanName = Trim(request.MealPlanName),
            Description = TrimOptional(request.Description)
        }, cancellationToken);

        InvalidateMaster("MealPlans", mealPlanId.ToString(), resolved.LanguageCode);
        await WriteLocalizationAuditAsync(
            AuditLogWriter.Update,
            "MealPlanTranslation",
            mealPlanId,
            resolved.LanguageCode,
            new { mealPlanId, resolved.LanguageCode, request.MealPlanName, request.Description },
            cancellationToken: cancellationToken);

        return record is null ? null : MapMealPlan(record);
    }

    public async Task<RatePlanTranslationDto?> GetRatePlanTranslationAsync(Guid ratePlanId, string languageCode, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(languageCode, cancellationToken);
        var record = await _repository.GetRatePlanTranslationAsync(ratePlanId, resolved.LanguageCode, cancellationToken);
        await TrackMissingMasterAsync(resolved.LanguageCode, "RatePlan", ratePlanId.ToString(), record?.TranslationFallbackUsed ?? true, cancellationToken);
        return record is null ? null : MapRatePlan(record);
    }

    public async Task<RatePlanTranslationDto?> SaveRatePlanTranslationAsync(Guid ratePlanId, RatePlanTranslationUpsertRequest request, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(request.LanguageCode, cancellationToken);
        var record = await _repository.SaveRatePlanTranslationAsync(new RatePlanTranslationSaveCommand
        {
            RatePlanId = ratePlanId,
            LanguageCode = resolved.LanguageCode,
            RatePlanName = Trim(request.RatePlanName),
            Description = TrimOptional(request.Description),
            TermsText = TrimOptional(request.TermsText)
        }, cancellationToken);

        InvalidateMaster("RatePlans", ratePlanId.ToString(), resolved.LanguageCode);
        await WriteLocalizationAuditAsync(
            AuditLogWriter.Update,
            "RatePlanTranslation",
            ratePlanId,
            resolved.LanguageCode,
            new { ratePlanId, resolved.LanguageCode, request.RatePlanName, request.Description, request.TermsText },
            cancellationToken: cancellationToken);

        return record is null ? null : MapRatePlan(record);
    }

    public async Task<CancellationPolicyTranslationDto?> GetCancellationPolicyTranslationAsync(int policyId, string languageCode, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(languageCode, cancellationToken);
        var record = await _repository.GetCancellationPolicyTranslationAsync(policyId, resolved.LanguageCode, cancellationToken);
        await TrackMissingMasterAsync(resolved.LanguageCode, "CancellationPolicy", policyId.ToString(), record?.TranslationFallbackUsed ?? true, cancellationToken);
        return record is null ? null : MapCancellationPolicy(record);
    }

    public async Task<CancellationPolicyTranslationDto?> SaveCancellationPolicyTranslationAsync(int policyId, CancellationPolicyTranslationUpsertRequest request, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(request.LanguageCode, cancellationToken);
        var record = await _repository.SaveCancellationPolicyTranslationAsync(new CancellationPolicyTranslationSaveCommand
        {
            PolicyId = policyId,
            LanguageCode = resolved.LanguageCode,
            PolicyName = Trim(request.PolicyName),
            Description = TrimOptional(request.Description),
            TermsText = TrimOptional(request.TermsText)
        }, cancellationToken);

        InvalidateMaster("CancellationPolicies", policyId.ToString(), resolved.LanguageCode);
        await WriteLocalizationAuditAsync(
            AuditLogWriter.Update,
            "CancellationPolicyTranslation",
            policyId,
            resolved.LanguageCode,
            new { policyId, resolved.LanguageCode, request.PolicyName, request.Description, request.TermsText },
            cancellationToken: cancellationToken);

        return record is null ? null : MapCancellationPolicy(record);
    }

    public async Task<ChargeTypeTranslationDto?> GetChargeTypeTranslationAsync(int chargeTypeId, string languageCode, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(languageCode, cancellationToken);
        var record = await _repository.GetChargeTypeTranslationAsync(chargeTypeId, resolved.LanguageCode, cancellationToken);
        await TrackMissingMasterAsync(resolved.LanguageCode, "ChargeType", chargeTypeId.ToString(), record?.TranslationFallbackUsed ?? true, cancellationToken);
        return record is null ? null : MapChargeType(record);
    }

    public async Task<ChargeTypeTranslationDto?> SaveChargeTypeTranslationAsync(int chargeTypeId, ChargeTypeTranslationUpsertRequest request, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(request.LanguageCode, cancellationToken);
        var record = await _repository.SaveChargeTypeTranslationAsync(new ChargeTypeTranslationSaveCommand
        {
            ChargeTypeId = chargeTypeId,
            LanguageCode = resolved.LanguageCode,
            ChargeTypeName = Trim(request.ChargeTypeName),
            Description = TrimOptional(request.Description)
        }, cancellationToken);

        InvalidateMaster("ChargeTypes", chargeTypeId.ToString(), resolved.LanguageCode);
        await WriteLocalizationAuditAsync(
            AuditLogWriter.Update,
            "ChargeTypeTranslation",
            chargeTypeId,
            resolved.LanguageCode,
            new { chargeTypeId, resolved.LanguageCode, request.ChargeTypeName, request.Description },
            cancellationToken: cancellationToken);

        return record is null ? null : MapChargeType(record);
    }

    public async Task<HotelContentTranslationDto?> GetHotelContentTranslationAsync(Guid hotelId, string languageCode, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(languageCode, cancellationToken);
        var record = await _repository.GetHotelContentTranslationAsync(hotelId, resolved.LanguageCode, cancellationToken);
        await TrackMissingMasterAsync(resolved.LanguageCode, "HotelContent", hotelId.ToString(), record?.TranslationFallbackUsed ?? true, cancellationToken);
        return record is null ? null : MapHotelContent(record);
    }

    public async Task<HotelContentTranslationDto?> SaveHotelContentTranslationAsync(Guid hotelId, HotelContentTranslationUpsertRequest request, CancellationToken cancellationToken = default)
    {
        SeoMetadataPolicy.ThrowIfInvalid(request.SeoTitle, request.SeoDescription);
        var resolved = await ResolveLanguageAsync(request.LanguageCode, cancellationToken);
        var record = await _repository.SaveHotelContentTranslationAsync(new HotelContentTranslationSaveCommand
        {
            HotelId = hotelId,
            LanguageCode = resolved.LanguageCode,
            DisplayName = TrimOptional(request.DisplayName),
            ShortDescription = TrimOptional(request.ShortDescription),
            LongDescription = TrimOptional(request.LongDescription),
            TermsAndConditions = TrimOptional(request.TermsAndConditions),
            PrivacyPolicyText = TrimOptional(request.PrivacyPolicyText),
            HouseRulesText = TrimOptional(request.HouseRulesText),
            SeoTitle = TrimOptional(request.SeoTitle),
            SeoDescription = TrimOptional(request.SeoDescription)
        }, cancellationToken);

        InvalidateMaster("Hotels", hotelId.ToString(), resolved.LanguageCode);
        _cache.InvalidateScope("HotelContent", resolved.LanguageCode);
        await WriteLocalizationAuditAsync(
            AuditLogWriter.Update,
            "HotelContentTranslation",
            hotelId,
            resolved.LanguageCode,
            new
            {
                hotelId,
                resolved.LanguageCode,
                request.DisplayName,
                request.ShortDescription,
                request.LongDescription,
                request.TermsAndConditions,
                request.PrivacyPolicyText,
                request.HouseRulesText,
                request.SeoTitle,
                request.SeoDescription
            },
            cancellationToken: cancellationToken);

        return record is null ? null : MapHotelContent(record);
    }

    public async Task LogMissingTranslationAsync(string languageCode, string resourceType, string resourceKey, string? moduleName = null, CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveLanguageAsync(languageCode, cancellationToken);
        await _missingTranslations.LogMissingAsync(new MissingTranslationLogCommand
        {
            LanguageCode = resolved.LanguageCode,
            ResourceType = resourceType,
            ResourceKey = resourceKey,
            ModuleName = moduleName
        }, cancellationToken);
    }

    public async Task<LocalizationPagedResult<MissingTranslationLogDto>> GetMissingTranslationLogsAsync(MissingTranslationLogQuery query, CancellationToken cancellationToken = default)
    {
        var result = await _missingTranslations.GetLogsAsync(new MissingTranslationLogListCommand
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

    public async Task<TranslationCacheInvalidationResponse> InvalidateTranslationCacheAsync(
        TranslationCacheInvalidationRequest request,
        Guid? actorUserId = null,
        CancellationToken cancellationToken = default)
    {
        var scope = string.IsNullOrWhiteSpace(request.Scope) ? "All" : request.Scope.Trim();
        var languageCode = NormalizeOptional(request.LanguageCode) is { } requestedLanguage
            ? NormalizeLanguageCode(requestedLanguage)
            : null;
        var key = ResolveCacheKey(request);
        var removedCount = scope.Equals("All", StringComparison.OrdinalIgnoreCase)
            ? _cache.Clear()
            : string.IsNullOrWhiteSpace(key)
                ? _cache.InvalidateScope(scope, languageCode)
                : languageCode is null
                    ? _cache.InvalidateScope(scope)
                    : _cache.Invalidate(scope, languageCode, key);
        await _cacheInvalidator.SafeInvalidateLocalizationAsync(
            scope.Equals("All", StringComparison.OrdinalIgnoreCase) ? null : scope,
            languageCode,
            "manual-localization-cache-invalidation",
            cancellationToken);
        var response = new TranslationCacheInvalidationResponse
        {
            Scope = scope,
            LanguageCode = languageCode,
            Key = key,
            RemovedCount = removedCount,
            InvalidatedOnUtc = DateTime.UtcNow
        };

        await WriteLocalizationAuditAsync(
            "CacheInvalidation",
            "LocalizationCache",
            key ?? scope,
            languageCode ?? "all",
            new { response.Scope, response.LanguageCode, response.Key, response.RemovedCount },
            actorUserId,
            cancellationToken);

        return response;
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

    private static RoomTypeTranslationDto MapRoomType(RoomTypeTranslationRecord record) => new()
    {
        Id = record.Id,
        RoomTypeId = record.RoomTypeId,
        LanguageCode = record.LanguageCode,
        RoomTypeName = record.RoomTypeName,
        Description = record.Description,
        SeoTitle = record.SeoTitle,
        SeoDescription = record.SeoDescription,
        TranslationFallbackUsed = record.TranslationFallbackUsed
    };

    private static AmenityTranslationDto MapAmenity(AmenityTranslationRecord record) => new()
    {
        Id = record.Id,
        AmenityId = record.AmenityId,
        LanguageCode = record.LanguageCode,
        AmenityName = record.AmenityName,
        Description = record.Description,
        TranslationFallbackUsed = record.TranslationFallbackUsed
    };

    private static MealPlanTranslationDto MapMealPlan(MealPlanTranslationRecord record) => new()
    {
        Id = record.Id,
        MealPlanId = record.MealPlanId,
        LanguageCode = record.LanguageCode,
        MealPlanName = record.MealPlanName,
        Description = record.Description,
        TranslationFallbackUsed = record.TranslationFallbackUsed
    };

    private static RatePlanTranslationDto MapRatePlan(RatePlanTranslationRecord record) => new()
    {
        Id = record.Id,
        RatePlanId = record.RatePlanId,
        LanguageCode = record.LanguageCode,
        RatePlanName = record.RatePlanName,
        Description = record.Description,
        TermsText = record.TermsText,
        TranslationFallbackUsed = record.TranslationFallbackUsed
    };

    private static CancellationPolicyTranslationDto MapCancellationPolicy(CancellationPolicyTranslationRecord record) => new()
    {
        Id = record.Id,
        PolicyId = record.PolicyId,
        LanguageCode = record.LanguageCode,
        PolicyName = record.PolicyName,
        Description = record.Description,
        TermsText = record.TermsText,
        TranslationFallbackUsed = record.TranslationFallbackUsed
    };

    private static ChargeTypeTranslationDto MapChargeType(ChargeTypeTranslationRecord record) => new()
    {
        Id = record.Id,
        ChargeTypeId = record.ChargeTypeId,
        LanguageCode = record.LanguageCode,
        ChargeTypeName = record.ChargeTypeName,
        Description = record.Description,
        TranslationFallbackUsed = record.TranslationFallbackUsed
    };

    private static HotelContentTranslationDto MapHotelContent(HotelContentTranslationRecord record) => new()
    {
        Id = record.Id,
        HotelId = record.HotelId,
        LanguageCode = record.LanguageCode,
        DisplayName = record.DisplayName,
        ShortDescription = record.ShortDescription,
        LongDescription = record.LongDescription,
        TermsAndConditions = record.TermsAndConditions,
        PrivacyPolicyText = record.PrivacyPolicyText,
        HouseRulesText = record.HouseRulesText,
        SeoTitle = record.SeoTitle,
        SeoDescription = record.SeoDescription,
        TranslationFallbackUsed = record.TranslationFallbackUsed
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

    private void InvalidateMaster(string entityType, string entityId, string languageCode)
    {
        _ = entityType;
        _ = entityId;
        _cache.InvalidateScope("EntityTranslations", languageCode);
        _cache.InvalidateScope("MasterTranslations", languageCode);
    }

    private Task TrackMissingMasterAsync(string languageCode, string resourceType, string resourceKey, bool missing, CancellationToken cancellationToken) =>
        missing
            ? TrackMissingTranslationAsync(languageCode, resourceType, resourceKey, "MasterData", cancellationToken)
            : Task.CompletedTask;

    private Task TrackMissingTranslationAsync(
        string languageCode,
        string resourceType,
        string resourceKey,
        string? moduleName,
        CancellationToken cancellationToken)
    {
        if (IsDefaultLanguage(languageCode))
        {
            return Task.CompletedTask;
        }

        return _missingTranslations.LogMissingAsync(new MissingTranslationLogCommand
        {
            LanguageCode = languageCode,
            ResourceType = resourceType,
            ResourceKey = resourceKey,
            ModuleName = moduleName
        }, cancellationToken);
    }

    private Task WriteLocalizationAuditAsync(
        string actionType,
        string entityName,
        object? entityId,
        string languageCode,
        object? newValue,
        Guid? actorUserId = null,
        CancellationToken cancellationToken = default) =>
        AuditLogWriter.WriteAsync(
            _auditLogService,
            entityName,
            actionType,
            actorUserId,
            entityId: entityId,
            newValue: new { languageCode, value = newValue },
            cancellationToken: cancellationToken);

    private static string? ResolveCacheKey(TranslationCacheInvalidationRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.Key))
        {
            return request.Key.Trim();
        }

        return !string.IsNullOrWhiteSpace(request.EntityType) &&
               !string.IsNullOrWhiteSpace(request.EntityId) &&
               !string.IsNullOrWhiteSpace(request.FieldName)
            ? ILocalizationCacheService.BuildKey(request.EntityType, request.EntityId, request.FieldName)
            : null;
    }

    private static bool IsDefaultLanguage(string languageCode) =>
        NormalizeLanguageCode(languageCode).Equals(DefaultLanguageCode, StringComparison.OrdinalIgnoreCase);

    private static string Trim(string? value) =>
        value?.Trim() ?? string.Empty;

    private static string? TrimOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

internal static class LocalizationCacheInvalidatorExtensions
{
    public static Task SafeInvalidateLocalizationAsync(
        this ICacheInvalidator? invalidator,
        string? scope,
        string? languageCode,
        string reason,
        CancellationToken cancellationToken)
    {
        if (invalidator is null)
        {
            return Task.CompletedTask;
        }

        return invalidator.InvalidateAsync(
            CacheDomain.Localization,
            string.IsNullOrWhiteSpace(scope) && string.IsNullOrWhiteSpace(languageCode)
                ? CacheKeyScope.Global
                : new CacheKeyScope(
                    LanguageCode: string.IsNullOrWhiteSpace(languageCode)
                        ? null
                        : LocalizationService.NormalizeLanguageCode(languageCode),
                    AccessScope: string.IsNullOrWhiteSpace(scope) ? null : scope.Trim()),
            reason,
            cancellationToken);
    }
}
