using AtithiSuite.Application.Caching;
using AtithiSuite.Application.DTOs.Hotel;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IHotelOperationalSettingsService
{
    Task<HotelPropertyPagedResult<HotelOperationalSettingsDto>> GetSettingsAsync(
        HotelOperationalSettingsListQuery query,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken = default);

    Task<HotelOperationalSettingsDto?> GetSettingAsync(
        Guid id,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken = default);

    Task<HotelOperationalSettingsDto?> CreateSettingAsync(
        UpsertHotelOperationalSettingsRequest request,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken = default);

    Task<HotelOperationalSettingsDto?> UpdateSettingAsync(
        Guid id,
        UpsertHotelOperationalSettingsRequest request,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteSettingAsync(
        Guid id,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken = default);
}

public sealed class HotelOperationalSettingsService : IHotelOperationalSettingsService
{
    private readonly IHotelPropertyManagementRepository _repo;
    private readonly IAuditLogService? _auditLogService;
    private readonly IAppCache? _cache;
    private readonly ICacheInvalidator? _cacheInvalidator;

    public HotelOperationalSettingsService(
        IHotelPropertyManagementRepository repo,
        IAuditLogService? auditLogService = null,
        IAppCache? cache = null,
        ICacheInvalidator? cacheInvalidator = null)
    {
        _repo = repo;
        _auditLogService = auditLogService;
        _cache = cache;
        _cacheInvalidator = cacheInvalidator;
    }

    public async Task<HotelPropertyPagedResult<HotelOperationalSettingsDto>> GetSettingsAsync(
        HotelOperationalSettingsListQuery query,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken = default)
    {
        if (_cache is not null)
        {
            return await _cache.GetOrCreateAsync(
                CacheDomain.HotelSettings,
                CacheKeyScope.Global,
                $"operational:list:{SettingsAccessKey(currentUserId, canViewAll)}:{query.HotelId:N}:{TrimToNull(query.Search)}:{TrimToNull(query.Status)}:{query.Sort}:{query.Page}:{query.Size}",
                token => GetSettingsCoreAsync(query, currentUserId, canViewAll, token),
                cancellationToken: cancellationToken);
        }

        return await GetSettingsCoreAsync(query, currentUserId, canViewAll, cancellationToken);
    }

    private async Task<HotelPropertyPagedResult<HotelOperationalSettingsDto>> GetSettingsCoreAsync(
        HotelOperationalSettingsListQuery query,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(query.Page, 1);
        var size = Math.Clamp(query.Size, 1, 100);
        var result = await _repo.ListOperationalSettingsAsync(new PropertySetupSettingsListQuery(
            query.HotelId,
            TrimToNull(query.Search),
            TrimToNull(query.Status),
            query.Sort,
            page,
            size,
            AccessScope(currentUserId, canViewAll)), cancellationToken);

        return new HotelPropertyPagedResult<HotelOperationalSettingsDto>
        {
            Items = result.Items.Select(ToDto).ToList(),
            TotalCount = result.TotalCount,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    public async Task<HotelOperationalSettingsDto?> GetSettingAsync(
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
                $"operational:item:{SettingsAccessKey(currentUserId, canViewAll)}:{id:N}",
                token => GetSettingCoreAsync(id, currentUserId, canViewAll, token),
                cancellationToken: cancellationToken);
        }

        return await GetSettingCoreAsync(id, currentUserId, canViewAll, cancellationToken);
    }

    private async Task<HotelOperationalSettingsDto?> GetSettingCoreAsync(
        Guid id,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken)
    {
        var setting = await _repo.GetOperationalSettingsAsync(id, AccessScope(currentUserId, canViewAll), cancellationToken);

        return setting is null ? null : ToDto(setting);
    }

    public async Task<HotelOperationalSettingsDto?> CreateSettingAsync(
        UpsertHotelOperationalSettingsRequest request,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken = default)
    {
        var hotel = await _repo.GetManageableHotelAsync(request.HotelId, AccessScope(currentUserId, canManageAll), cancellationToken);
        if (hotel is null) return null;

        var alreadyExists = await _repo.OperationalSettingsExistsForHotelAsync(request.HotelId, cancellationToken: cancellationToken);
        if (alreadyExists)
        {
            throw new HotelPropertyConflictException("hotelId", "The selected hotel already has operational settings.");
        }

        var now = DateTime.UtcNow;
        var setting = new HotelOperationalSettings
        {
            Id = Guid.NewGuid(),
            HotelId = request.HotelId,
            DefaultCheckInTime = ParseTime(request.DefaultCheckInTime),
            DefaultCheckoutTime = ParseTime(request.DefaultCheckoutTime),
            EarlyCheckInAllowed = request.EarlyCheckInAllowed,
            LateCheckoutAllowed = request.LateCheckoutAllowed,
            MinimumBookingNights = request.MinimumBookingNights,
            MaximumBookingNights = request.MaximumBookingNights,
            AdvanceBookingDays = request.AdvanceBookingDays,
            SameDayBookingAllowed = request.SameDayBookingAllowed,
            AutoRoomAssignment = request.AutoRoomAssignment,
            OverbookingAllowed = request.OverbookingAllowed,
            HousekeepingRequiredBeforeCheckIn = request.HousekeepingRequiredBeforeCheckIn,
            DefaultRoomStatusOnCheckout = request.DefaultRoomStatusOnCheckout.Trim(),
            Status = NormalizeStatus(request.Status),
            CreatedBy = currentUserId,
            CreatedOnUtc = now,
            Hotel = hotel
        };

        await _repo.CreateOperationalSettingsAsync(setting, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "HotelOperationalSettings", AuditLogWriter.Create, currentUserId, setting.HotelId, setting.Id, newValue: ToDto(setting), cancellationToken: cancellationToken);
        await InvalidateSettingsAsync("hotel-operational-settings-created", cancellationToken);

        return ToDto(setting);
    }

    public async Task<HotelOperationalSettingsDto?> UpdateSettingAsync(
        Guid id,
        UpsertHotelOperationalSettingsRequest request,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken = default)
    {
        var setting = await _repo.GetOperationalSettingsAsync(id, AccessScope(currentUserId, canManageAll), cancellationToken);
        if (setting is null) return null;

        var targetHotel = await _repo.GetManageableHotelAsync(request.HotelId, AccessScope(currentUserId, canManageAll), cancellationToken);
        if (targetHotel is null) return null;
        var before = ToDto(setting);

        if (request.HotelId != setting.HotelId)
        {
            var alreadyExists = await _repo.OperationalSettingsExistsForHotelAsync(request.HotelId, id, cancellationToken);
            if (alreadyExists)
            {
                throw new HotelPropertyConflictException("hotelId", "The selected hotel already has operational settings.");
            }
        }

        setting.HotelId = request.HotelId;
        setting.Hotel = targetHotel;
        setting.DefaultCheckInTime = ParseTime(request.DefaultCheckInTime);
        setting.DefaultCheckoutTime = ParseTime(request.DefaultCheckoutTime);
        setting.EarlyCheckInAllowed = request.EarlyCheckInAllowed;
        setting.LateCheckoutAllowed = request.LateCheckoutAllowed;
        setting.MinimumBookingNights = request.MinimumBookingNights;
        setting.MaximumBookingNights = request.MaximumBookingNights;
        setting.AdvanceBookingDays = request.AdvanceBookingDays;
        setting.SameDayBookingAllowed = request.SameDayBookingAllowed;
        setting.AutoRoomAssignment = request.AutoRoomAssignment;
        setting.OverbookingAllowed = request.OverbookingAllowed;
        setting.HousekeepingRequiredBeforeCheckIn = request.HousekeepingRequiredBeforeCheckIn;
        setting.DefaultRoomStatusOnCheckout = request.DefaultRoomStatusOnCheckout.Trim();
        setting.Status = NormalizeStatus(request.Status);
        setting.ModifiedBy = currentUserId;
        setting.ModifiedOnUtc = DateTime.UtcNow;

        await _repo.UpdateOperationalSettingsAsync(setting, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "HotelOperationalSettings", AuditLogWriter.Update, currentUserId, setting.HotelId, setting.Id, before, ToDto(setting), cancellationToken);
        await InvalidateSettingsAsync("hotel-operational-settings-updated", cancellationToken);
        return ToDto(setting);
    }

    public async Task<bool> DeleteSettingAsync(
        Guid id,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken = default)
    {
        var setting = await _repo.GetOperationalSettingsAsync(id, AccessScope(currentUserId, canManageAll), cancellationToken);
        if (setting is null) return false;
        var before = ToDto(setting);

        setting.Status = "Inactive";
        setting.ModifiedBy = currentUserId;
        setting.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SetOperationalSettingsStatusAsync(id, "Inactive", currentUserId, AccessScope(currentUserId, canManageAll), cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "HotelOperationalSettings", AuditLogWriter.StatusChange, currentUserId, setting.HotelId, setting.Id, before, ToDto(setting), cancellationToken);
        await InvalidateSettingsAsync("hotel-operational-settings-deleted", cancellationToken);
        return true;
    }

    private static PropertySetupAccessScope AccessScope(Guid currentUserId, bool canViewAll) => new(currentUserId, canViewAll);
    private static string SettingsAccessKey(Guid currentUserId, bool canViewAll) => canViewAll ? "all" : currentUserId.ToString("N");
    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private Task InvalidateSettingsAsync(string reason, CancellationToken cancellationToken) =>
        _cacheInvalidator?.InvalidateAsync(CacheDomain.HotelSettings, CacheKeyScope.Global, reason, cancellationToken)
        ?? Task.CompletedTask;

    private static HotelOperationalSettingsDto ToDto(HotelOperationalSettings setting) => new()
    {
        Id = setting.Id,
        HotelId = setting.HotelId,
        HotelCode = setting.Hotel.HotelCode,
        HotelName = setting.Hotel.Name,
        DefaultCheckInTime = FormatTime(setting.DefaultCheckInTime),
        DefaultCheckoutTime = FormatTime(setting.DefaultCheckoutTime),
        EarlyCheckInAllowed = setting.EarlyCheckInAllowed,
        LateCheckoutAllowed = setting.LateCheckoutAllowed,
        MinimumBookingNights = setting.MinimumBookingNights,
        MaximumBookingNights = setting.MaximumBookingNights,
        AdvanceBookingDays = setting.AdvanceBookingDays,
        SameDayBookingAllowed = setting.SameDayBookingAllowed,
        AutoRoomAssignment = setting.AutoRoomAssignment,
        OverbookingAllowed = setting.OverbookingAllowed,
        HousekeepingRequiredBeforeCheckIn = setting.HousekeepingRequiredBeforeCheckIn,
        DefaultRoomStatusOnCheckout = setting.DefaultRoomStatusOnCheckout,
        Status = setting.Status,
        CreatedOnUtc = setting.CreatedOnUtc,
        ModifiedOnUtc = setting.ModifiedOnUtc
    };

    private static TimeOnly ParseTime(string value) => TimeOnly.Parse(value);
    private static string FormatTime(TimeOnly value) => value.ToString("HH:mm");
    private static string NormalizeStatus(string value) => string.Equals(value, "Inactive", StringComparison.OrdinalIgnoreCase) ? "Inactive" : "Active";
}
