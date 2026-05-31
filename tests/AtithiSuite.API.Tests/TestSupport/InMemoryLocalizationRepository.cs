using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemoryLocalizationRepository : ILocalizationRepository
{
    private readonly Dictionary<Guid, string> _userPreferences = [];
    private readonly Dictionary<Guid, string> _customerPreferences = [];
    private readonly Dictionary<(string EntityType, string EntityId, string FieldName, string LanguageCode), EntityTranslationRecord> _entityTranslations = [];
    private readonly Dictionary<(Guid Id, string LanguageCode), RoomTypeTranslationRecord> _roomTypeTranslations = [];
    private readonly Dictionary<(int Id, string LanguageCode), AmenityTranslationRecord> _amenityTranslations = [];
    private readonly Dictionary<(int Id, string LanguageCode), MealPlanTranslationRecord> _mealPlanTranslations = [];
    private readonly Dictionary<(Guid Id, string LanguageCode), RatePlanTranslationRecord> _ratePlanTranslations = [];
    private readonly Dictionary<(int Id, string LanguageCode), CancellationPolicyTranslationRecord> _policyTranslations = [];
    private readonly Dictionary<(int Id, string LanguageCode), ChargeTypeTranslationRecord> _chargeTypeTranslations = [];
    private readonly Dictionary<(Guid Id, string LanguageCode), HotelContentTranslationRecord> _hotelContentTranslations = [];
    private readonly List<MissingTranslationLogRecord> _missingTranslationLogs = [];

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

    public Task InsertMissingTranslationLogAsync(MissingTranslationLogCommand command, CancellationToken cancellationToken = default)
    {
        if (_missingTranslationLogs.Any(log =>
            log.LanguageCode.Equals(command.LanguageCode, StringComparison.OrdinalIgnoreCase) &&
            log.ResourceType.Equals(command.ResourceType, StringComparison.OrdinalIgnoreCase) &&
            log.ResourceKey.Equals(command.ResourceKey, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(log.ModuleName, command.ModuleName, StringComparison.OrdinalIgnoreCase) &&
            log.RequestedOnUtc >= DateTime.UtcNow.AddHours(-1)))
        {
            return Task.CompletedTask;
        }

        _missingTranslationLogs.Add(new MissingTranslationLogRecord
        {
            Id = Guid.NewGuid(),
            LanguageCode = command.LanguageCode,
            ResourceType = command.ResourceType,
            ResourceKey = command.ResourceKey,
            ModuleName = command.ModuleName,
            RequestedOnUtc = DateTime.UtcNow
        });

        return Task.CompletedTask;
    }

    public Task<MissingTranslationLogListResult> GetMissingTranslationLogsAsync(MissingTranslationLogListCommand command, CancellationToken cancellationToken = default)
    {
        var page = command.Page < 1 ? 1 : command.Page;
        var pageSize = command.PageSize is < 1 or > 200 ? 50 : command.PageSize;
        var query = _missingTranslationLogs.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(command.LanguageCode))
        {
            query = query.Where(log => log.LanguageCode.Equals(command.LanguageCode, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(command.ResourceType))
        {
            query = query.Where(log => log.ResourceType.Equals(command.ResourceType, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(command.ModuleName))
        {
            query = query.Where(log => string.Equals(log.ModuleName, command.ModuleName, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            query = query.Where(log =>
                log.ResourceType.Contains(command.Search, StringComparison.OrdinalIgnoreCase) ||
                log.ResourceKey.Contains(command.Search, StringComparison.OrdinalIgnoreCase) ||
                (log.ModuleName?.Contains(command.Search, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var filtered = query.OrderByDescending(log => log.RequestedOnUtc).ToList();
        var items = filtered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(log =>
            {
                log.TotalCount = filtered.Count;
                return log;
            })
            .ToList();

        return Task.FromResult(new MissingTranslationLogListResult
        {
            Items = items,
            TotalCount = filtered.Count
        });
    }

    public Task<EntityTranslationRecord?> GetEntityTranslationAsync(EntityTranslationKey key, CancellationToken cancellationToken = default) =>
        Task.FromResult(_entityTranslations.TryGetValue((key.EntityType, key.EntityId, key.FieldName, key.LanguageCode), out var record)
            ? record
            : null);

    public Task<EntityTranslationRecord?> SaveEntityTranslationAsync(EntityTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        var record = new EntityTranslationRecord
        {
            EntityType = command.EntityType,
            EntityId = command.EntityId,
            FieldName = command.FieldName,
            LanguageCode = command.LanguageCode,
            TranslatedValue = command.TranslatedValue
        };
        _entityTranslations[(command.EntityType, command.EntityId, command.FieldName, command.LanguageCode)] = record;
        return Task.FromResult<EntityTranslationRecord?>(record);
    }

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

    public Task<RoomTypeTranslationRecord?> GetRoomTypeTranslationAsync(Guid roomTypeId, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_roomTypeTranslations.TryGetValue((roomTypeId, languageCode), out var record) ? record : null);

    public Task<RoomTypeTranslationRecord?> SaveRoomTypeTranslationAsync(RoomTypeTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        var record = new RoomTypeTranslationRecord
        {
            Id = Guid.NewGuid(),
            RoomTypeId = command.RoomTypeId,
            LanguageCode = command.LanguageCode,
            RoomTypeName = command.RoomTypeName,
            Description = command.Description,
            SeoTitle = command.SeoTitle,
            SeoDescription = command.SeoDescription
        };
        _roomTypeTranslations[(command.RoomTypeId, command.LanguageCode)] = record;
        return Task.FromResult<RoomTypeTranslationRecord?>(record);
    }

    public Task<AmenityTranslationRecord?> GetAmenityTranslationAsync(int amenityId, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_amenityTranslations.TryGetValue((amenityId, languageCode), out var record) ? record : null);

    public Task<AmenityTranslationRecord?> SaveAmenityTranslationAsync(AmenityTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        var record = new AmenityTranslationRecord { Id = Guid.NewGuid(), AmenityId = command.AmenityId, LanguageCode = command.LanguageCode, AmenityName = command.AmenityName, Description = command.Description };
        _amenityTranslations[(command.AmenityId, command.LanguageCode)] = record;
        return Task.FromResult<AmenityTranslationRecord?>(record);
    }

    public Task<MealPlanTranslationRecord?> GetMealPlanTranslationAsync(int mealPlanId, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_mealPlanTranslations.TryGetValue((mealPlanId, languageCode), out var record) ? record : null);

    public Task<MealPlanTranslationRecord?> SaveMealPlanTranslationAsync(MealPlanTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        var record = new MealPlanTranslationRecord { Id = Guid.NewGuid(), MealPlanId = command.MealPlanId, LanguageCode = command.LanguageCode, MealPlanName = command.MealPlanName, Description = command.Description };
        _mealPlanTranslations[(command.MealPlanId, command.LanguageCode)] = record;
        return Task.FromResult<MealPlanTranslationRecord?>(record);
    }

    public Task<RatePlanTranslationRecord?> GetRatePlanTranslationAsync(Guid ratePlanId, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_ratePlanTranslations.TryGetValue((ratePlanId, languageCode), out var record) ? record : null);

    public Task<RatePlanTranslationRecord?> SaveRatePlanTranslationAsync(RatePlanTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        var record = new RatePlanTranslationRecord { Id = Guid.NewGuid(), RatePlanId = command.RatePlanId, LanguageCode = command.LanguageCode, RatePlanName = command.RatePlanName, Description = command.Description, TermsText = command.TermsText };
        _ratePlanTranslations[(command.RatePlanId, command.LanguageCode)] = record;
        return Task.FromResult<RatePlanTranslationRecord?>(record);
    }

    public Task<CancellationPolicyTranslationRecord?> GetCancellationPolicyTranslationAsync(int policyId, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_policyTranslations.TryGetValue((policyId, languageCode), out var record) ? record : null);

    public Task<CancellationPolicyTranslationRecord?> SaveCancellationPolicyTranslationAsync(CancellationPolicyTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        var record = new CancellationPolicyTranslationRecord { Id = Guid.NewGuid(), PolicyId = command.PolicyId, LanguageCode = command.LanguageCode, PolicyName = command.PolicyName, Description = command.Description, TermsText = command.TermsText };
        _policyTranslations[(command.PolicyId, command.LanguageCode)] = record;
        return Task.FromResult<CancellationPolicyTranslationRecord?>(record);
    }

    public Task<ChargeTypeTranslationRecord?> GetChargeTypeTranslationAsync(int chargeTypeId, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_chargeTypeTranslations.TryGetValue((chargeTypeId, languageCode), out var record) ? record : null);

    public Task<ChargeTypeTranslationRecord?> SaveChargeTypeTranslationAsync(ChargeTypeTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        var record = new ChargeTypeTranslationRecord { Id = Guid.NewGuid(), ChargeTypeId = command.ChargeTypeId, LanguageCode = command.LanguageCode, ChargeTypeName = command.ChargeTypeName, Description = command.Description };
        _chargeTypeTranslations[(command.ChargeTypeId, command.LanguageCode)] = record;
        return Task.FromResult<ChargeTypeTranslationRecord?>(record);
    }

    public Task<HotelContentTranslationRecord?> GetHotelContentTranslationAsync(Guid hotelId, string languageCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_hotelContentTranslations.TryGetValue((hotelId, languageCode), out var record) ? record : null);

    public Task<HotelContentTranslationRecord?> SaveHotelContentTranslationAsync(HotelContentTranslationSaveCommand command, CancellationToken cancellationToken = default)
    {
        var record = new HotelContentTranslationRecord
        {
            Id = Guid.NewGuid(),
            HotelId = command.HotelId,
            LanguageCode = command.LanguageCode,
            DisplayName = command.DisplayName,
            ShortDescription = command.ShortDescription,
            LongDescription = command.LongDescription,
            TermsAndConditions = command.TermsAndConditions,
            PrivacyPolicyText = command.PrivacyPolicyText,
            HouseRulesText = command.HouseRulesText,
            SeoTitle = command.SeoTitle,
            SeoDescription = command.SeoDescription
        };
        _hotelContentTranslations[(command.HotelId, command.LanguageCode)] = record;
        return Task.FromResult<HotelContentTranslationRecord?>(record);
    }
}
