using AtithiSuite.Application.DTOs.Hotel;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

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

    public HotelBookingPolicySettingsService(IHotelPropertyManagementRepository repo) => _repo = repo;

    public async Task<HotelPropertyPagedResult<HotelBookingPolicySettingsDto>> GetSettingsAsync(
        HotelBookingPolicySettingsListQuery query,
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
        var rows = await ApplySort(settings, query.Sort)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(cancellationToken);
        var policyNames = await LoadPolicyNamesAsync(rows, cancellationToken);

        return new HotelPropertyPagedResult<HotelBookingPolicySettingsDto>
        {
            Items = rows.Select(row => ToDto(row, policyNames)).ToList(),
            TotalCount = total,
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
        var setting = await ScopedSettings(currentUserId, canViewAll)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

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
        var hotel = await FindManageableHotelAsync(request.HotelId, currentUserId, canManageAll, cancellationToken);
        if (hotel is null) return null;

        await EnsurePoliciesExistAsync(request, cancellationToken);

        var alreadyExists = await _repo.HotelBookingPolicySettings
            .AnyAsync(x => x.HotelId == request.HotelId, cancellationToken);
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

        await _repo.AddBookingPolicySettingsAsync(setting, cancellationToken);
        await _repo.SaveChangesAsync(cancellationToken);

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
        var setting = await ScopedSettings(currentUserId, canManageAll)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (setting is null) return null;

        var targetHotel = await FindManageableHotelAsync(request.HotelId, currentUserId, canManageAll, cancellationToken);
        if (targetHotel is null) return null;

        await EnsurePoliciesExistAsync(request, cancellationToken);

        if (request.HotelId != setting.HotelId)
        {
            var alreadyExists = await _repo.HotelBookingPolicySettings
                .AnyAsync(x => x.HotelId == request.HotelId && x.Id != id, cancellationToken);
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

        await _repo.SaveChangesAsync(cancellationToken);
        var policyNames = await LoadPolicyNamesAsync([setting], cancellationToken);
        return ToDto(setting, policyNames);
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

        setting.Status = "Inactive";
        setting.ModifiedBy = currentUserId;
        setting.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    private IQueryable<HotelBookingPolicySettings> ScopedSettings(Guid currentUserId, bool canViewAll)
    {
        var query = _repo.HotelBookingPolicySettings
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

    private async Task EnsurePoliciesExistAsync(
        UpsertHotelBookingPolicySettingsRequest request,
        CancellationToken cancellationToken)
    {
        var requestedIds = new[] { request.DefaultCancellationPolicyId, request.DefaultNoShowPolicyId }
            .OfType<int>()
            .Distinct()
            .ToArray();
        if (requestedIds.Length == 0) return;

        var existingIds = await _repo.CancellationPolicies
            .Where(x => requestedIds.Contains(x.Id) && x.Status == "Active")
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
        var missing = requestedIds.Except(existingIds).ToArray();
        if (missing.Length > 0)
        {
            throw new HotelPropertyConflictException("policyId", "Selected cancellation or no-show policy is not active.");
        }
    }

    private async Task<Dictionary<int, string>> LoadPolicyNamesAsync(
        IEnumerable<HotelBookingPolicySettings> settings,
        CancellationToken cancellationToken)
    {
        var ids = settings
            .SelectMany(x => new[] { x.DefaultCancellationPolicyId, x.DefaultNoShowPolicyId })
            .OfType<int>()
            .Distinct()
            .ToArray();
        if (ids.Length == 0) return new Dictionary<int, string>();

        return await _repo.CancellationPolicies
            .Where(x => ids.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.PolicyName, cancellationToken);
    }

    private static IQueryable<HotelBookingPolicySettings> ApplySort(IQueryable<HotelBookingPolicySettings> query, string? sort)
    {
        var parts = (sort ?? "hotelName:asc").Split(':', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var key = parts.ElementAtOrDefault(0)?.ToLowerInvariant() ?? "hotelname";
        var descending = string.Equals(parts.ElementAtOrDefault(1), "desc", StringComparison.OrdinalIgnoreCase);

        return key switch
        {
            "idproofrequired" => descending
                ? query.OrderByDescending(x => x.IdProofRequired).ThenBy(x => x.Hotel.Name)
                : query.OrderBy(x => x.IdProofRequired).ThenBy(x => x.Hotel.Name),
            "idproofrequiredat" => descending
                ? query.OrderByDescending(x => x.IdProofRequiredAt).ThenBy(x => x.Hotel.Name)
                : query.OrderBy(x => x.IdProofRequiredAt).ThenBy(x => x.Hotel.Name),
            "minimumguestage" => descending
                ? query.OrderByDescending(x => x.MinimumGuestAge).ThenBy(x => x.Hotel.Name)
                : query.OrderBy(x => x.MinimumGuestAge).ThenBy(x => x.Hotel.Name),
            "childrenallowed" => descending
                ? query.OrderByDescending(x => x.ChildrenAllowed).ThenBy(x => x.Hotel.Name)
                : query.OrderBy(x => x.ChildrenAllowed).ThenBy(x => x.Hotel.Name),
            "petsallowed" => descending
                ? query.OrderByDescending(x => x.PetsAllowed).ThenBy(x => x.Hotel.Name)
                : query.OrderBy(x => x.PetsAllowed).ThenBy(x => x.Hotel.Name),
            "smokingallowed" => descending
                ? query.OrderByDescending(x => x.SmokingAllowed).ThenBy(x => x.Hotel.Name)
                : query.OrderBy(x => x.SmokingAllowed).ThenBy(x => x.Hotel.Name),
            "status" => descending
                ? query.OrderByDescending(x => x.Status).ThenBy(x => x.Hotel.Name)
                : query.OrderBy(x => x.Status).ThenBy(x => x.Hotel.Name),
            _ => descending
                ? query.OrderByDescending(x => x.Hotel.Name).ThenBy(x => x.Hotel.HotelCode)
                : query.OrderBy(x => x.Hotel.Name).ThenBy(x => x.Hotel.HotelCode)
        };
    }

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
