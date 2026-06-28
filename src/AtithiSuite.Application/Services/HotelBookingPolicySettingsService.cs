using AtithiSuite.Application.Caching;
using AtithiSuite.Application.DTOs.Hotel;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IHotelBookingPolicySettingsService
{
    Task<HotelPropertyPagedResult<HotelBookingPolicySettingsDto>> GetSettingsAsync(
        HotelBookingPolicySettingsListQuery query,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken = default);

    Task<HotelBookingPolicySettingsDto?> GetSettingAsync(
        Guid id,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken = default);

    Task<HotelBookingPolicySettingsDto?> CreateSettingAsync(
        UpsertHotelBookingPolicySettingsRequest request,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken = default);

    Task<HotelBookingPolicySettingsDto?> UpdateSettingAsync(
        Guid id,
        UpsertHotelBookingPolicySettingsRequest request,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteSettingAsync(
        Guid id,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken = default);
}

public sealed class HotelBookingPolicySettingsService : IHotelBookingPolicySettingsService
{
    private readonly IHotelPropertyManagementRepository _repo;
    private readonly IAppCache? _cache;
    private readonly ICacheInvalidator? _cacheInvalidator;

    public HotelBookingPolicySettingsService(
        IHotelPropertyManagementRepository repo,
        IAppCache? cache = null,
        ICacheInvalidator? cacheInvalidator = null)
    {
        _repo = repo;
        _cache = cache;
        _cacheInvalidator = cacheInvalidator;
    }

    public async Task<HotelPropertyPagedResult<HotelBookingPolicySettingsDto>> GetSettingsAsync(
        HotelBookingPolicySettingsListQuery query,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken = default)
    {
        if (_cache is not null)
        {
            return await _cache.GetOrCreateAsync(
                CacheDomain.HotelSettings,
                CacheKeyScope.Global,
                $"booking-policy:list:{SettingsAccessKey(currentUserId, canViewAll)}:{query.HotelId:N}:{TrimToNull(query.Search)}:{TrimToNull(query.Status)}:{query.Sort}:{query.Page}:{query.Size}",
                token => GetSettingsCoreAsync(query, currentUserId, canViewAll, token),
                cancellationToken: cancellationToken);
        }

        return await GetSettingsCoreAsync(query, currentUserId, canViewAll, cancellationToken);
    }

    private async Task<HotelPropertyPagedResult<HotelBookingPolicySettingsDto>> GetSettingsCoreAsync(
        HotelBookingPolicySettingsListQuery query,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(query.Page, 1);
        var size = Math.Clamp(query.Size, 1, 100);
        var result = await _repo.ListBookingPolicySettingsAsync(new PropertySetupSettingsListQuery(
            query.HotelId,
            TrimToNull(query.Search),
            TrimToNull(query.Status),
            query.Sort,
            page,
            size,
            AccessScope(currentUserId, canViewAll)), cancellationToken);
        var policyNames = await LoadPolicyNamesAsync(result.Items, cancellationToken);

        return new HotelPropertyPagedResult<HotelBookingPolicySettingsDto>
        {
            Items = result.Items.Select(row => ToDto(row, policyNames)).ToList(),
            TotalCount = result.TotalCount,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    public async Task<HotelBookingPolicySettingsDto?> GetSettingAsync(
        Guid id,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken = default)
    {
        if (_cache is not null)
        {
            return await _cache.GetOrCreateAsync(
                CacheDomain.HotelSettings,
                CacheKeyScope.Global,
                $"booking-policy:item:{SettingsAccessKey(currentUserId, canViewAll)}:{id:N}",
                token => GetSettingCoreAsync(id, currentUserId, canViewAll, token),
                cancellationToken: cancellationToken);
        }

        return await GetSettingCoreAsync(id, currentUserId, canViewAll, cancellationToken);
    }

    private async Task<HotelBookingPolicySettingsDto?> GetSettingCoreAsync(
        Guid id,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken)
    {
        var setting = await _repo.GetBookingPolicySettingsAsync(id, AccessScope(currentUserId, canViewAll), cancellationToken);

        if (setting is null) return null;

        var policyNames = await LoadPolicyNamesAsync([setting], cancellationToken);
        return ToDto(setting, policyNames);
    }

    public async Task<HotelBookingPolicySettingsDto?> CreateSettingAsync(
        UpsertHotelBookingPolicySettingsRequest request,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken = default)
    {
        var hotel = await _repo.GetManageableHotelAsync(request.HotelId, AccessScope(currentUserId, canManageAll), cancellationToken);
        if (hotel is null) return null;

        await EnsurePoliciesExistAsync(request, cancellationToken);

        var alreadyExists = await _repo.BookingPolicySettingsExistsForHotelAsync(request.HotelId, cancellationToken: cancellationToken);
        if (alreadyExists)
        {
            throw new HotelPropertyConflictException("hotelId", "The selected hotel already has booking policy settings.");
        }

        var now = DateTime.UtcNow;
        var setting = new HotelBookingPolicySettings
        {
            Id = Guid.NewGuid(),
            HotelId = request.HotelId,
            Hotel = hotel,
            IdProofRequired = request.IdProofRequired,
            IdProofRequiredAt = NormalizeIdProofRequiredAt(request.IdProofRequiredAt),
            MinimumGuestAge = request.MinimumGuestAge,
            ChildrenAllowed = request.ChildrenAllowed,
            ChildAgeLimit = request.ChildrenAllowed ? request.ChildAgeLimit : null,
            PetsAllowed = request.PetsAllowed,
            SmokingAllowed = request.SmokingAllowed,
            UnmarriedCouplesAllowed = request.UnmarriedCouplesAllowed,
            LocalIdAllowed = request.LocalIdAllowed,
            DefaultCancellationPolicyId = request.DefaultCancellationPolicyId,
            DefaultNoShowPolicyId = request.DefaultNoShowPolicyId,
            TermsAndConditions = NormalizeOptionalText(request.TermsAndConditions),
            PrivacyPolicyText = NormalizeOptionalText(request.PrivacyPolicyText),
            Status = NormalizeStatus(request.Status),
            CreatedBy = currentUserId,
            CreatedOnUtc = now
        };

        await _repo.CreateBookingPolicySettingsAsync(setting, cancellationToken);
        await InvalidateSettingsAsync("hotel-booking-policy-settings-created", cancellationToken);

        var policyNames = await LoadPolicyNamesAsync([setting], cancellationToken);
        return ToDto(setting, policyNames);
    }

    public async Task<HotelBookingPolicySettingsDto?> UpdateSettingAsync(
        Guid id,
        UpsertHotelBookingPolicySettingsRequest request,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken = default)
    {
        var setting = await _repo.GetBookingPolicySettingsAsync(id, AccessScope(currentUserId, canManageAll), cancellationToken);
        if (setting is null) return null;

        var targetHotel = await _repo.GetManageableHotelAsync(request.HotelId, AccessScope(currentUserId, canManageAll), cancellationToken);
        if (targetHotel is null) return null;

        await EnsurePoliciesExistAsync(request, cancellationToken);

        if (request.HotelId != setting.HotelId)
        {
            var alreadyExists = await _repo.BookingPolicySettingsExistsForHotelAsync(request.HotelId, id, cancellationToken);
            if (alreadyExists)
            {
                throw new HotelPropertyConflictException("hotelId", "The selected hotel already has booking policy settings.");
            }
        }

        setting.HotelId = request.HotelId;
        setting.Hotel = targetHotel;
        setting.IdProofRequired = request.IdProofRequired;
        setting.IdProofRequiredAt = NormalizeIdProofRequiredAt(request.IdProofRequiredAt);
        setting.MinimumGuestAge = request.MinimumGuestAge;
        setting.ChildrenAllowed = request.ChildrenAllowed;
        setting.ChildAgeLimit = request.ChildrenAllowed ? request.ChildAgeLimit : null;
        setting.PetsAllowed = request.PetsAllowed;
        setting.SmokingAllowed = request.SmokingAllowed;
        setting.UnmarriedCouplesAllowed = request.UnmarriedCouplesAllowed;
        setting.LocalIdAllowed = request.LocalIdAllowed;
        setting.DefaultCancellationPolicyId = request.DefaultCancellationPolicyId;
        setting.DefaultNoShowPolicyId = request.DefaultNoShowPolicyId;
        setting.TermsAndConditions = NormalizeOptionalText(request.TermsAndConditions);
        setting.PrivacyPolicyText = NormalizeOptionalText(request.PrivacyPolicyText);
        setting.Status = NormalizeStatus(request.Status);
        setting.ModifiedBy = currentUserId;
        setting.ModifiedOnUtc = DateTime.UtcNow;

        await _repo.UpdateBookingPolicySettingsAsync(setting, cancellationToken);
        await InvalidateSettingsAsync("hotel-booking-policy-settings-updated", cancellationToken);
        var policyNames = await LoadPolicyNamesAsync([setting], cancellationToken);
        return ToDto(setting, policyNames);
    }

    public async Task<bool> DeleteSettingAsync(
        Guid id,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken = default)
    {
        var setting = await _repo.GetBookingPolicySettingsAsync(id, AccessScope(currentUserId, canManageAll), cancellationToken);
        if (setting is null) return false;

        setting.Status = "Inactive";
        setting.ModifiedBy = currentUserId;
        setting.ModifiedOnUtc = DateTime.UtcNow;
        var deleted = await _repo.SetBookingPolicySettingsStatusAsync(id, "Inactive", currentUserId, AccessScope(currentUserId, canManageAll), cancellationToken);
        if (deleted)
        {
            await InvalidateSettingsAsync("hotel-booking-policy-settings-deleted", cancellationToken);
        }

        return deleted;
    }

    private async Task EnsurePoliciesExistAsync(
        UpsertHotelBookingPolicySettingsRequest request,
        CancellationToken cancellationToken)
    {
        var requestedIds = new[] { request.DefaultCancellationPolicyId, request.DefaultNoShowPolicyId }
            .OfType<int>()
            .Distinct()
            .ToArray();
        if (requestedIds.Length == 0) return;

        if (!await _repo.ActiveCancellationPoliciesExistAsync(requestedIds, cancellationToken))
        {
            throw new HotelPropertyConflictException("policyId", "Selected cancellation or no-show policy is not active.");
        }
    }

    private async Task<IReadOnlyDictionary<int, string>> LoadPolicyNamesAsync(
        IEnumerable<HotelBookingPolicySettings> settings,
        CancellationToken cancellationToken)
    {
        var ids = settings
            .SelectMany(x => new[] { x.DefaultCancellationPolicyId, x.DefaultNoShowPolicyId })
            .OfType<int>()
            .Distinct()
            .ToArray();
        if (ids.Length == 0) return new Dictionary<int, string>();

        return await _repo.GetCancellationPolicyNamesAsync(ids, cancellationToken);
    }

    private static PropertySetupAccessScope AccessScope(Guid currentUserId, bool canViewAll) => new(currentUserId, canViewAll);
    private static string SettingsAccessKey(Guid currentUserId, bool canViewAll) => canViewAll ? "all" : currentUserId.ToString("N");
    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private Task InvalidateSettingsAsync(string reason, CancellationToken cancellationToken) =>
        _cacheInvalidator?.InvalidateAsync(CacheDomain.HotelSettings, CacheKeyScope.Global, reason, cancellationToken)
        ?? Task.CompletedTask;

    private static HotelBookingPolicySettingsDto ToDto(
        HotelBookingPolicySettings setting,
        IReadOnlyDictionary<int, string> policyNames) => new()
    {
        Id = setting.Id,
        HotelId = setting.HotelId,
        HotelCode = setting.Hotel.HotelCode,
        HotelName = setting.Hotel.Name,
        IdProofRequired = setting.IdProofRequired,
        IdProofRequiredAt = setting.IdProofRequiredAt,
        MinimumGuestAge = setting.MinimumGuestAge,
        ChildrenAllowed = setting.ChildrenAllowed,
        ChildAgeLimit = setting.ChildAgeLimit,
        PetsAllowed = setting.PetsAllowed,
        SmokingAllowed = setting.SmokingAllowed,
        UnmarriedCouplesAllowed = setting.UnmarriedCouplesAllowed,
        LocalIdAllowed = setting.LocalIdAllowed,
        DefaultCancellationPolicyId = setting.DefaultCancellationPolicyId,
        DefaultCancellationPolicyName = setting.DefaultCancellationPolicyId.HasValue && policyNames.TryGetValue(setting.DefaultCancellationPolicyId.Value, out var cancellationPolicy)
            ? cancellationPolicy
            : null,
        DefaultNoShowPolicyId = setting.DefaultNoShowPolicyId,
        DefaultNoShowPolicyName = setting.DefaultNoShowPolicyId.HasValue && policyNames.TryGetValue(setting.DefaultNoShowPolicyId.Value, out var noShowPolicy)
            ? noShowPolicy
            : null,
        TermsAndConditions = setting.TermsAndConditions,
        PrivacyPolicyText = setting.PrivacyPolicyText,
        Status = setting.Status,
        CreatedOnUtc = setting.CreatedOnUtc,
        ModifiedOnUtc = setting.ModifiedOnUtc
    };

    private static string NormalizeIdProofRequiredAt(string value)
    {
        if (string.Equals(value, "Booking", StringComparison.OrdinalIgnoreCase)) return "Booking";
        if (string.Equals(value, "Both", StringComparison.OrdinalIgnoreCase)) return "Both";
        return "CheckIn";
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NormalizeStatus(string value) =>
        string.Equals(value, "Inactive", StringComparison.OrdinalIgnoreCase) ? "Inactive" : "Active";
}
