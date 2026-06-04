using AtithiSuite.Application.DTOs.Hotel;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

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

    public HotelOperationalSettingsService(IHotelPropertyManagementRepository repo, IAuditLogService? auditLogService = null)
    {
        _repo = repo;
        _auditLogService = auditLogService;
    }

    public async Task<HotelPropertyPagedResult<HotelOperationalSettingsDto>> GetSettingsAsync(
        HotelOperationalSettingsListQuery query,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(query.Page, 1);
        var size = Math.Clamp(query.Size, 1, 100);
        var settings = ScopedSettings(currentUserId, canViewAll).AsNoTracking();

        if (query.HotelId.HasValue)
        {
            settings = settings.Where(x => x.HotelId == query.HotelId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim();
            settings = settings.Where(x => x.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            settings = settings.Where(x => x.Hotel.HotelCode.Contains(search) || x.Hotel.Name.Contains(search));
        }

        var total = await settings.CountAsync(cancellationToken);
        var settingsPage = await ApplySort(settings, query.Sort)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(cancellationToken);

        return new HotelPropertyPagedResult<HotelOperationalSettingsDto>
        {
            Items = settingsPage.Select(ToDto).ToList(),
            TotalCount = total,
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
        var setting = await ScopedSettings(currentUserId, canViewAll)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return setting is null ? null : ToDto(setting);
    }

    public async Task<HotelOperationalSettingsDto?> CreateSettingAsync(
        UpsertHotelOperationalSettingsRequest request,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken = default)
    {
        var hotel = await FindManageableHotelAsync(request.HotelId, currentUserId, canManageAll, cancellationToken);
        if (hotel is null) return null;

        var alreadyExists = await _repo.HotelOperationalSettings
            .AnyAsync(x => x.HotelId == request.HotelId, cancellationToken);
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

        await _repo.AddOperationalSettingsAsync(setting, cancellationToken);
        await _repo.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "HotelOperationalSettings", AuditLogWriter.Create, currentUserId, setting.HotelId, setting.Id, newValue: ToDto(setting), cancellationToken: cancellationToken);

        return ToDto(setting);
    }

    public async Task<HotelOperationalSettingsDto?> UpdateSettingAsync(
        Guid id,
        UpsertHotelOperationalSettingsRequest request,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken = default)
    {
        var setting = await ScopedSettings(currentUserId, canManageAll)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (setting is null) return null;

        var targetHotel = await FindManageableHotelAsync(request.HotelId, currentUserId, canManageAll, cancellationToken);
        if (targetHotel is null) return null;
        var before = ToDto(setting);

        if (request.HotelId != setting.HotelId)
        {
            var alreadyExists = await _repo.HotelOperationalSettings
                .AnyAsync(x => x.HotelId == request.HotelId && x.Id != id, cancellationToken);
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

        await _repo.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "HotelOperationalSettings", AuditLogWriter.Update, currentUserId, setting.HotelId, setting.Id, before, ToDto(setting), cancellationToken);
        return ToDto(setting);
    }

    public async Task<bool> DeleteSettingAsync(
        Guid id,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken = default)
    {
        var setting = await ScopedSettings(currentUserId, canManageAll)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (setting is null) return false;
        var before = ToDto(setting);

        setting.Status = "Inactive";
        setting.ModifiedBy = currentUserId;
        setting.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "HotelOperationalSettings", AuditLogWriter.StatusChange, currentUserId, setting.HotelId, setting.Id, before, ToDto(setting), cancellationToken);
        return true;
    }

    private IQueryable<HotelOperationalSettings> ScopedSettings(Guid currentUserId, bool canViewAll)
    {
        var query = _repo.HotelOperationalSettings
            .Include(x => x.Hotel)
            .Where(x => !x.Hotel.IsDeleted);

        if (!canViewAll)
        {
            query = query.Where(x => x.Hotel.OwnerId == currentUserId ||
                x.Hotel.StaffAssignments.Any(assignment =>
                    assignment.UserId == currentUserId &&
                    assignment.CanAccessHotel &&
                    assignment.Status == "Active"));
        }

        return query;
    }

    private async Task<Hotel?> FindManageableHotelAsync(
        Guid hotelId,
        Guid currentUserId,
        bool canManageAll,
        CancellationToken cancellationToken)
    {
        var hotels = _repo.Hotels.Where(h => h.HotelId == hotelId && !h.IsDeleted);
        if (!canManageAll)
        {
            hotels = hotels.Where(AccessibleToUser(currentUserId));
        }

        return await hotels.FirstOrDefaultAsync(cancellationToken);
    }

    private static Expression<Func<Hotel, bool>> AccessibleToUser(Guid userId) =>
        hotel => hotel.OwnerId == userId ||
            hotel.StaffAssignments.Any(assignment =>
                assignment.UserId == userId &&
                assignment.CanAccessHotel &&
                assignment.Status == "Active");

    private static IQueryable<HotelOperationalSettings> ApplySort(IQueryable<HotelOperationalSettings> query, string? sort)
    {
        var parts = (sort ?? "hotelName:asc").Split(':', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var key = parts.ElementAtOrDefault(0)?.ToLowerInvariant() ?? "hotelname";
        var descending = string.Equals(parts.ElementAtOrDefault(1), "desc", StringComparison.OrdinalIgnoreCase);

        return key switch
        {
            "defaultcheckintime" or "checkintime" => descending
                ? query.OrderByDescending(x => x.DefaultCheckInTime).ThenBy(x => x.Hotel.Name)
                : query.OrderBy(x => x.DefaultCheckInTime).ThenBy(x => x.Hotel.Name),
            "defaultcheckouttime" or "checkouttime" => descending
                ? query.OrderByDescending(x => x.DefaultCheckoutTime).ThenBy(x => x.Hotel.Name)
                : query.OrderBy(x => x.DefaultCheckoutTime).ThenBy(x => x.Hotel.Name),
            "minimumbookingnights" or "minimumnights" => descending
                ? query.OrderByDescending(x => x.MinimumBookingNights).ThenBy(x => x.Hotel.Name)
                : query.OrderBy(x => x.MinimumBookingNights).ThenBy(x => x.Hotel.Name),
            "maximumbookingnights" or "maximumnights" => descending
                ? query.OrderByDescending(x => x.MaximumBookingNights).ThenBy(x => x.Hotel.Name)
                : query.OrderBy(x => x.MaximumBookingNights).ThenBy(x => x.Hotel.Name),
            "status" => descending
                ? query.OrderByDescending(x => x.Status).ThenBy(x => x.Hotel.Name)
                : query.OrderBy(x => x.Status).ThenBy(x => x.Hotel.Name),
            _ => descending
                ? query.OrderByDescending(x => x.Hotel.Name).ThenBy(x => x.Hotel.HotelCode)
                : query.OrderBy(x => x.Hotel.Name).ThenBy(x => x.Hotel.HotelCode)
        };
    }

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
