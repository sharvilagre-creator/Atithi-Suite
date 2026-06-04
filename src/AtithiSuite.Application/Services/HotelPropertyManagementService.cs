using AtithiSuite.Application.DTOs.Hotel;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace AtithiSuite.Application.Services;

public interface IHotelPropertyManagementService
{
    Task<HotelPropertyPagedResult<HotelPropertyListItemDto>> GetHotelsAsync(
        HotelPropertyListQuery query,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken = default);

    Task<CreateHotelWizardRequest?> GetHotelAsync(
        Guid hotelId,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken = default);

    Task<CreateHotelWizardResponse> CreateHotelAsync(
        CreateHotelWizardRequest request,
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    Task<CreateHotelWizardResponse?> UpdateHotelAsync(
        Guid hotelId,
        CreateHotelWizardRequest request,
        Guid currentUserId,
        HotelPropertyUpdateAccess access,
        CancellationToken cancellationToken = default);

    Task<bool> ActivateAsync(Guid hotelId, Guid currentUserId, bool canManageAll, CancellationToken cancellationToken = default);
    Task<bool> InactivateAsync(Guid hotelId, Guid currentUserId, bool canManageAll, CancellationToken cancellationToken = default);
    Task<bool> SetDefaultAsync(Guid hotelId, Guid currentUserId, bool canManageAll, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteAsync(Guid hotelId, Guid currentUserId, bool canManageAll, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HotelPropertyLookupDto>> GetPropertyTypesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HotelPropertyLookupDto>> GetCurrenciesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HotelPropertyLookupDto>> GetTimeZonesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HotelPropertyLookupDto>> GetPaymentMethodsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HotelPropertyLookupDto>> GetTaxProfilesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HotelPropertyLookupDto>> GetCancellationPoliciesAsync(CancellationToken cancellationToken = default);
}

public sealed record HotelPropertyUpdateAccess(
    bool CanManageAll,
    bool CanEditStandard,
    bool CanEditOperations,
    bool CanEditPolicy,
    bool CanEditBilling,
    bool CanManageSequences,
    bool CanEditMedia,
    bool CanManageStructure,
    bool CanManageLifecycle)
{
    public static HotelPropertyUpdateAccess Full { get; } = new(
        CanManageAll: true,
        CanEditStandard: true,
        CanEditOperations: true,
        CanEditPolicy: true,
        CanEditBilling: true,
        CanManageSequences: true,
        CanEditMedia: true,
        CanManageStructure: true,
        CanManageLifecycle: true);

    public bool CanEditAny =>
        CanManageAll ||
        CanEditStandard ||
        CanEditOperations ||
        CanEditPolicy ||
        CanEditBilling ||
        CanManageSequences ||
        CanEditMedia ||
        CanManageStructure ||
        CanManageLifecycle;
}

public sealed class HotelPropertyConflictException : Exception
{
    public HotelPropertyConflictException(string field, string message) : base(message)
    {
        Field = field;
    }

    public string Field { get; }
}

public sealed class HotelPropertyManagementService : IHotelPropertyManagementService
{
    private readonly IHotelPropertyManagementRepository _repo;

    public HotelPropertyManagementService(IHotelPropertyManagementRepository repo) => _repo = repo;

    public async Task<HotelPropertyPagedResult<HotelPropertyListItemDto>> GetHotelsAsync(
        HotelPropertyListQuery query,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(query.Page, 1);
        var size = Math.Clamp(query.Size, 1, 100);
        var hotels = _repo.Hotels.AsNoTracking()
            .Include(h => h.Addresses)
            .Include(h => h.Contacts)
            .Where(h => !h.IsDeleted);

        if (!canViewAll)
        {
            hotels = hotels.Where(AccessibleToUser(currentUserId));
        }

        if (query.OwnerId.HasValue && canViewAll)
        {
            hotels = hotels.Where(h => h.OwnerId == query.OwnerId.Value);
        }

        if (query.PropertyTypeId.HasValue)
        {
            hotels = hotels.Where(h => h.PropertyTypeId == query.PropertyTypeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            var city = query.City.Trim();
            hotels = hotels.Where(h => h.Addresses.Any(a => !a.IsDeleted && a.City == city));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim();
            hotels = hotels.Where(h => h.Status == status);
        }

        if (query.IsDefaultHotel.HasValue)
        {
            hotels = hotels.Where(h => h.IsDefaultHotel == query.IsDefaultHotel.Value);
        }

        if (query.StarRating.HasValue)
        {
            hotels = hotels.Where(h => h.StarRating == query.StarRating.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            hotels = hotels.Where(h => h.HotelCode.Contains(search) || h.Name.Contains(search));
        }

        var propertyTypes = await _repo.PropertyTypes.AsNoTracking()
            .ToDictionaryAsync(x => x.Id, x => x.PropertyTypeName, cancellationToken);
        var total = await hotels.CountAsync(cancellationToken);
        var rows = await hotels
            .OrderBy(h => h.DisplayOrder)
            .ThenBy(h => h.Name)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(cancellationToken);

        return new HotelPropertyPagedResult<HotelPropertyListItemDto>
        {
            Items = rows.Select(h => ToListItem(h, propertyTypes)).ToList(),
            TotalCount = total,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    public async Task<CreateHotelWizardResponse> CreateHotelAsync(
        CreateHotelWizardRequest request,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var hotelCode = NormalizeHotelCode(request.Hotel.HotelCode);
        if (await _repo.HotelCodeExistsAsync(hotelCode, cancellationToken: cancellationToken))
        {
            throw new HotelPropertyConflictException("hotelCode", $"Hotel code '{hotelCode}' already exists.");
        }

        var hotelId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var status = request.SaveMode == HotelSaveMode.Draft ? "Draft" : "Active";
        var timeZoneId = await _repo.TimeZones.AsNoTracking()
            .Where(x => x.TimeZoneCode == request.Hotel.TimeZoneCode)
            .Select(x => (int?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var hotel = new Hotel
        {
            HotelId = hotelId,
            OwnerId = currentUserId,
            HotelCode = hotelCode,
            Name = request.Hotel.HotelName.Trim(),
            LegalName = request.Hotel.LegalName,
            PropertyTypeId = request.Hotel.PropertyTypeId,
            Description = request.Hotel.Description,
            StarRating = request.Hotel.StarRating.HasValue ? (byte?)request.Hotel.StarRating.Value : null,
            EstablishedYear = request.Hotel.EstablishedYear,
            DefaultCurrencyCode = request.Hotel.DefaultCurrencyCode.Trim().ToUpperInvariant(),
            TimeZoneId = timeZoneId,
            DefaultLanguageCode = request.Hotel.DefaultLanguageCode,
            Status = status,
            IsActive = status == "Active",
            IsDefaultHotel = request.Hotel.IsDefaultHotel,
            DisplayOrder = request.Hotel.DisplayOrder,
            Remarks = request.Hotel.Remarks,
            CreatedAt = now,
            CreatedBy = currentUserId,
            Addresses = { BuildAddress(request.Address, hotelId, currentUserId, now) },
            OperationalSettings = BuildOperationalSettings(request.OperationalSettings, hotelId, currentUserId, now),
            BookingPolicySettings = BuildBookingPolicy(request.BookingPolicy, hotelId, currentUserId, now),
            BillingSettings = BuildBillingSettings(request.BillingSettings, hotelId, currentUserId, now),
            Contacts = BuildContacts(request.Contacts, hotelId, currentUserId, now),
            TaxRegistrations = BuildTaxRegistrations(request.TaxRegistrations, hotelId, currentUserId, now),
            NumberSequences = BuildNumberSequences(request.NumberSequences, hotelId, currentUserId, now),
            Buildings = BuildBuildings(request.Buildings, hotelId, currentUserId, now),
            HotelAmenities = request.AmenityIds.Distinct().Select((amenityId, index) => new HotelAmenity
            {
                Id = Guid.NewGuid(),
                HotelId = hotelId,
                AmenityId = amenityId,
                IsAvailable = true,
                IsFree = true,
                DisplayOrder = index + 1,
                Status = "Active",
                CreatedBy = currentUserId,
                CreatedOnUtc = now
            }).ToList()
        };

        await _repo.AddHotelAsync(hotel, cancellationToken);
        if (hotel.IsDefaultHotel)
        {
            await ClearOtherDefaultsAsync(hotel, currentUserId, canManageAll: false, cancellationToken);
        }
        await _repo.SaveChangesAsync(cancellationToken);

        return new CreateHotelWizardResponse
        {
            HotelId = hotelId,
            HotelCode = hotelCode,
            Status = status,
            RecommendedNextStep = BuildNextStep(request.SaveMode, hotelId)
        };
    }

    public async Task<CreateHotelWizardRequest?> GetHotelAsync(
        Guid hotelId,
        Guid currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken = default)
    {
        var hotelQuery = QueryHotelForm()
            .AsNoTracking()
            .Where(h => h.HotelId == hotelId);

        if (!canViewAll)
        {
            hotelQuery = hotelQuery.Where(AccessibleToUser(currentUserId));
        }

        var hotel = await hotelQuery.FirstOrDefaultAsync(cancellationToken);

        return hotel is null ? null : await ToWizardRequestAsync(hotel, cancellationToken);
    }

    public async Task<CreateHotelWizardResponse?> UpdateHotelAsync(
        Guid hotelId,
        CreateHotelWizardRequest request,
        Guid currentUserId,
        HotelPropertyUpdateAccess access,
        CancellationToken cancellationToken = default)
    {
        if (!access.CanEditAny)
        {
            return null;
        }

        var hotelQuery = QueryHotelForm()
            .Where(h => h.HotelId == hotelId);

        if (!access.CanManageAll)
        {
            hotelQuery = hotelQuery.Where(AccessibleToUser(currentUserId));
        }

        var hotel = await hotelQuery.FirstOrDefaultAsync(cancellationToken);
        if (hotel is null) return null;

        var now = DateTime.UtcNow;
        string hotelCode = hotel.HotelCode;
        int? timeZoneId = hotel.TimeZoneId;

        if (access.CanManageLifecycle)
        {
            hotelCode = NormalizeHotelCode(request.Hotel.HotelCode);
            if (await _repo.HotelCodeExistsAsync(hotelCode, hotelId, cancellationToken))
            {
                throw new HotelPropertyConflictException("hotelCode", $"Hotel code '{hotelCode}' already exists.");
            }

            timeZoneId = await _repo.TimeZones.AsNoTracking()
                .Where(x => x.TimeZoneCode == request.Hotel.TimeZoneCode)
                .Select(x => (int?)x.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (access.CanEditStandard)
        {
            UpsertStandardDetails(hotel, request, hotelCode, timeZoneId, access.CanManageLifecycle, currentUserId, now);
            UpsertAddress(hotel, request.Address, currentUserId, now);
            ReplaceContacts(hotel, request.Contacts, currentUserId, now);
        }

        if (access.CanEditOperations)
        {
            if (access.CanManageLifecycle)
            {
                UpsertOperationalSettings(hotel, request.OperationalSettings, currentUserId, now);
            }
            else
            {
                UpsertOperationalSettingsLimited(hotel, request.OperationalSettings, currentUserId, now);
            }
        }

        if (access.CanEditPolicy)
        {
            if (access.CanManageLifecycle)
            {
                UpsertBookingPolicy(hotel, request.BookingPolicy, currentUserId, now);
            }
            else
            {
                UpsertBookingPolicyLimited(hotel, request.BookingPolicy, currentUserId, now);
            }
        }

        if (access.CanEditBilling)
        {
            UpsertBillingSettings(hotel, request.BillingSettings, currentUserId, now);
            ReplaceTaxRegistrations(hotel, request.TaxRegistrations, currentUserId, now);
        }

        if (access.CanManageSequences)
        {
            UpsertNumberSequences(hotel, request.NumberSequences, currentUserId, now);
        }

        if (access.CanEditMedia)
        {
            ReplaceHotelAmenities(hotel, request.AmenityIds, currentUserId, now);
        }

        if (access.CanManageStructure)
        {
            if (access.CanManageLifecycle)
            {
                UpsertBuildings(hotel, request.Buildings, currentUserId, now);
            }
            else
            {
                UpsertBuildingsLimited(hotel, request.Buildings, currentUserId, now);
            }
        }

        if (access.CanManageLifecycle && hotel.IsDefaultHotel)
        {
            await ClearOtherDefaultsAsync(hotel, currentUserId, access.CanManageAll, cancellationToken);
        }

        await _repo.SaveChangesAsync(cancellationToken);

        return new CreateHotelWizardResponse
        {
            HotelId = hotel.HotelId,
            HotelCode = hotel.HotelCode,
            Status = hotel.Status,
            RecommendedNextStep = BuildNextStep(request.SaveMode, hotel.HotelId)
        };
    }

    public Task<bool> ActivateAsync(Guid hotelId, Guid currentUserId, bool canManageAll, CancellationToken cancellationToken = default) =>
        SetStatusAsync(hotelId, currentUserId, canManageAll, "Active", isActive: true, isDeleted: false, cancellationToken);

    public Task<bool> InactivateAsync(Guid hotelId, Guid currentUserId, bool canManageAll, CancellationToken cancellationToken = default) =>
        SetStatusAsync(hotelId, currentUserId, canManageAll, "Inactive", isActive: false, isDeleted: false, cancellationToken);

    public async Task<bool> SetDefaultAsync(Guid hotelId, Guid currentUserId, bool canManageAll, CancellationToken cancellationToken = default)
    {
        var hotel = await FindManageableHotelAsync(hotelId, currentUserId, canManageAll, cancellationToken);
        if (hotel is null) return false;
        await ClearOtherDefaultsAsync(hotel, currentUserId, canManageAll, cancellationToken);
        hotel.IsDefaultHotel = true;
        hotel.ModifiedBy = currentUserId;
        hotel.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SoftDeleteAsync(Guid hotelId, Guid currentUserId, bool canManageAll, CancellationToken cancellationToken = default)
    {
        var hotel = await FindManageableHotelAsync(hotelId, currentUserId, canManageAll, cancellationToken);
        if (hotel is null) return false;
        hotel.Status = "Inactive";
        hotel.IsActive = false;
        hotel.IsDeleted = true;
        hotel.DeletedBy = currentUserId;
        hotel.DeletedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<HotelPropertyLookupDto>> GetPropertyTypesAsync(CancellationToken cancellationToken = default) =>
        await _repo.PropertyTypes.AsNoTracking()
            .Where(x => x.Status == "Active")
            .OrderBy(x => x.PropertyTypeName)
            .Select(x => new HotelPropertyLookupDto { Id = x.Id.ToString(), Code = x.PropertyTypeCode, Name = x.PropertyTypeName, Status = x.Status })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<HotelPropertyLookupDto>> GetCurrenciesAsync(CancellationToken cancellationToken = default) =>
        await _repo.Currencies.AsNoTracking()
            .Where(x => x.Status == "Active")
            .OrderBy(x => x.CurrencyName)
            .Select(x => new HotelPropertyLookupDto { Id = x.CurrencyCode, Code = x.CurrencyCode, Name = x.CurrencyName, Status = x.Status })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<HotelPropertyLookupDto>> GetTimeZonesAsync(CancellationToken cancellationToken = default) =>
        await _repo.TimeZones.AsNoTracking()
            .Where(x => x.Status == "Active")
            .OrderBy(x => x.DisplayName)
            .Select(x => new HotelPropertyLookupDto { Id = x.Id.ToString(), Code = x.TimeZoneCode, Name = x.DisplayName, Status = x.Status })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<HotelPropertyLookupDto>> GetPaymentMethodsAsync(CancellationToken cancellationToken = default) =>
        await _repo.PaymentMethods.AsNoTracking()
            .Where(x => x.Status == "Active")
            .OrderBy(x => x.PaymentMethodName)
            .Select(x => new HotelPropertyLookupDto { Id = x.Id.ToString(), Code = x.PaymentMethodCode, Name = x.PaymentMethodName, Status = x.Status })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<HotelPropertyLookupDto>> GetTaxProfilesAsync(CancellationToken cancellationToken = default) =>
        await _repo.TaxProfiles.AsNoTracking()
            .Where(x => x.Status == "Active")
            .OrderBy(x => x.TaxProfileName)
            .Select(x => new HotelPropertyLookupDto { Id = x.Id.ToString(), Code = x.TaxProfileCode, Name = $"{x.TaxProfileName} ({x.TaxPercentage:0.##}%)", Status = x.Status })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<HotelPropertyLookupDto>> GetCancellationPoliciesAsync(CancellationToken cancellationToken = default) =>
        await _repo.CancellationPolicies.AsNoTracking()
            .Where(x => x.Status == "Active")
            .OrderBy(x => x.PolicyName)
            .Select(x => new HotelPropertyLookupDto { Id = x.Id.ToString(), Code = x.PolicyCode, Name = x.PolicyName, Status = x.Status })
            .ToListAsync(cancellationToken);

    private async Task<bool> SetStatusAsync(Guid hotelId, Guid currentUserId, bool canManageAll, string status, bool isActive, bool isDeleted, CancellationToken cancellationToken)
    {
        var hotel = await FindManageableHotelAsync(hotelId, currentUserId, canManageAll, cancellationToken);
        if (hotel is null) return false;
        hotel.Status = status;
        hotel.IsActive = isActive;
        hotel.IsDeleted = isDeleted;
        hotel.ModifiedBy = currentUserId;
        hotel.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<Hotel?> FindManageableHotelAsync(Guid hotelId, Guid currentUserId, bool canManageAll, CancellationToken cancellationToken)
    {
        var query = _repo.Hotels.Where(h => h.HotelId == hotelId);
        if (!canManageAll)
        {
            query = query.Where(AccessibleToUser(currentUserId));
        }

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    private async Task ClearOtherDefaultsAsync(Hotel hotel, Guid currentUserId, bool canManageAll, CancellationToken cancellationToken)
    {
        var query = _repo.Hotels.Where(h => h.HotelId != hotel.HotelId && h.IsDefaultHotel && !h.IsDeleted);
        if (!canManageAll)
        {
            query = query.Where(h => h.OwnerId == hotel.OwnerId);
        }

        var defaults = await query.ToListAsync(cancellationToken);
        foreach (var existing in defaults)
        {
            existing.IsDefaultHotel = false;
            existing.ModifiedBy = currentUserId;
            existing.ModifiedOnUtc = DateTime.UtcNow;
        }
    }

    private static HotelPropertyListItemDto ToListItem(Hotel h, IReadOnlyDictionary<int, string> propertyTypes)
    {
        var primaryAddress = h.PrimaryAddress;
        return new HotelPropertyListItemDto
        {
            HotelId = h.HotelId,
            HotelCode = h.HotelCode,
            HotelName = h.Name,
            PropertyType = h.PropertyTypeId.HasValue && propertyTypes.TryGetValue(h.PropertyTypeId.Value, out var type) ? type : null,
            StarRating = h.StarRating,
            City = primaryAddress?.City,
            PrimaryPhone = h.Contacts.FirstOrDefault(c => c.ContactType == "PrimaryPhone" && !c.IsDeleted)?.ContactValue,
            PrimaryEmail = h.Contacts.FirstOrDefault(c => c.ContactType == "PrimaryEmail" && !c.IsDeleted)?.ContactValue,
            DefaultCurrencyCode = h.DefaultCurrencyCode,
            Status = h.Status,
            IsDefaultHotel = h.IsDefaultHotel,
            CreatedOnUtc = h.CreatedAt
        };
    }

    private static string NormalizeHotelCode(string? hotelCode) =>
        string.IsNullOrWhiteSpace(hotelCode) ? $"HTL{DateTime.UtcNow:yyyyMMddHHmmss}" : hotelCode.Trim().ToUpperInvariant();

    private IQueryable<Hotel> QueryHotelForm() =>
        _repo.Hotels
            .Include(h => h.Addresses)
            .Include(h => h.Contacts)
            .Include(h => h.OperationalSettings)
            .Include(h => h.BookingPolicySettings)
            .Include(h => h.BillingSettings)
            .Include(h => h.TaxRegistrations)
            .Include(h => h.NumberSequences)
            .Include(h => h.HotelAmenities)
            .Include(h => h.Buildings)
            .Where(h => !h.IsDeleted);

    private static Expression<Func<Hotel, bool>> AccessibleToUser(Guid userId) =>
        hotel => hotel.OwnerId == userId ||
            hotel.StaffAssignments.Any(assignment =>
                assignment.UserId == userId &&
                assignment.CanAccessHotel &&
                assignment.Status == "Active");

    private async Task<CreateHotelWizardRequest> ToWizardRequestAsync(Hotel hotel, CancellationToken cancellationToken)
    {
        var timeZoneCode = hotel.TimeZoneId.HasValue
            ? await _repo.TimeZones.AsNoTracking()
                .Where(x => x.Id == hotel.TimeZoneId.Value)
                .Select(x => x.TimeZoneCode)
                .FirstOrDefaultAsync(cancellationToken)
            : null;
        var address = hotel.PrimaryAddress;
        var contacts = ExtractContacts(hotel.Contacts.Where(c => !c.IsDeleted));
        var operational = hotel.OperationalSettings;
        var policy = hotel.BookingPolicySettings;
        var billing = hotel.BillingSettings;

        return new CreateHotelWizardRequest
        {
            SaveMode = hotel.Status == "Active" ? HotelSaveMode.Activate : HotelSaveMode.Draft,
            Hotel = new HotelBasicDetailsRequest
            {
                HotelCode = hotel.HotelCode,
                HotelName = hotel.Name,
                LegalName = hotel.LegalName,
                PropertyTypeId = hotel.PropertyTypeId,
                StarRating = hotel.StarRating,
                EstablishedYear = hotel.EstablishedYear,
                Description = hotel.Description,
                DefaultCurrencyCode = hotel.DefaultCurrencyCode,
                TimeZoneCode = timeZoneCode ?? "Asia/Kolkata",
                DefaultLanguageCode = hotel.DefaultLanguageCode,
                IsDefaultHotel = hotel.IsDefaultHotel,
                DisplayOrder = hotel.DisplayOrder,
                Status = hotel.Status,
                Remarks = hotel.Remarks
            },
            Address = address is null ? new HotelAddressRequest() : new HotelAddressRequest
            {
                AddressType = address.AddressType,
                AddressLine1 = address.AddressLine1,
                AddressLine2 = address.AddressLine2,
                Landmark = address.Landmark,
                City = address.City,
                State = address.State,
                Country = address.Country ?? "India",
                PostalCode = address.PostalCode,
                Latitude = address.Latitude,
                Longitude = address.Longitude,
                MapUrl = address.MapUrl,
                IsPrimary = address.IsPrimary,
                Status = address.Status
            },
            Contacts = contacts,
            OperationalSettings = operational is null ? new HotelOperationalSettingsRequest() : new HotelOperationalSettingsRequest
            {
                DefaultCheckInTime = operational.DefaultCheckInTime,
                DefaultCheckoutTime = operational.DefaultCheckoutTime,
                EarlyCheckInAllowed = operational.EarlyCheckInAllowed,
                LateCheckoutAllowed = operational.LateCheckoutAllowed,
                MinimumBookingNights = operational.MinimumBookingNights,
                MaximumBookingNights = operational.MaximumBookingNights,
                AdvanceBookingDays = operational.AdvanceBookingDays,
                SameDayBookingAllowed = operational.SameDayBookingAllowed,
                AutoRoomAssignment = operational.AutoRoomAssignment,
                OverbookingAllowed = operational.OverbookingAllowed,
                HousekeepingRequiredBeforeCheckIn = operational.HousekeepingRequiredBeforeCheckIn,
                DefaultRoomStatusOnCheckout = operational.DefaultRoomStatusOnCheckout,
                Status = operational.Status
            },
            BookingPolicy = policy is null ? new HotelBookingPolicyRequest() : new HotelBookingPolicyRequest
            {
                IdProofRequired = policy.IdProofRequired,
                IdProofRequiredAt = policy.IdProofRequiredAt,
                MinimumGuestAge = policy.MinimumGuestAge,
                ChildrenAllowed = policy.ChildrenAllowed,
                ChildAgeLimit = policy.ChildAgeLimit,
                PetsAllowed = policy.PetsAllowed,
                SmokingAllowed = policy.SmokingAllowed,
                UnmarriedCouplesAllowed = policy.UnmarriedCouplesAllowed,
                LocalIdAllowed = policy.LocalIdAllowed,
                DefaultCancellationPolicyId = policy.DefaultCancellationPolicyId,
                DefaultNoShowPolicyId = policy.DefaultNoShowPolicyId,
                TermsAndConditions = policy.TermsAndConditions,
                PrivacyPolicyText = policy.PrivacyPolicyText,
                Status = policy.Status
            },
            BillingSettings = billing is null ? new HotelBillingSettingsRequest() : new HotelBillingSettingsRequest
            {
                DefaultPaymentMethodId = billing.DefaultPaymentMethodId,
                TaxApplicable = billing.TaxApplicable,
                DefaultTaxProfileId = billing.DefaultTaxProfileId,
                AdvancePaymentRequired = billing.AdvancePaymentRequired,
                DefaultAdvancePercentage = billing.DefaultAdvancePercentage,
                AllowPayAtHotel = billing.AllowPayAtHotel,
                AllowOnlinePayment = billing.AllowOnlinePayment,
                AllowPartialPayment = billing.AllowPartialPayment,
                InvoiceFooterText = billing.InvoiceFooterText,
                ReceiptFooterText = billing.ReceiptFooterText,
                Status = billing.Status
            },
            TaxRegistrations = hotel.TaxRegistrations
                .Where(x => !x.IsDeleted)
                .OrderByDescending(x => x.IsDefault)
                .ThenBy(x => x.TaxRegistrationType)
                .Select(x => new HotelTaxRegistrationRequest
                {
                    TaxRegistrationType = x.TaxRegistrationType,
                    TaxRegistrationNumber = x.TaxRegistrationNumber,
                    BusinessIdType = x.BusinessIdType,
                    BusinessIdNumber = x.BusinessIdNumber,
                    LegalBillingName = x.LegalBillingName,
                    PlaceOfSupply = x.PlaceOfSupply,
                    StateCode = x.StateCode,
                    EffectiveFrom = x.EffectiveFrom,
                    EffectiveTo = x.EffectiveTo,
                    IsDefault = x.IsDefault,
                    Status = x.Status
                })
                .ToList(),
            NumberSequences = hotel.NumberSequences
                .OrderBy(x => x.SequenceType)
                .Select(x => new HotelNumberSequenceRequest
                {
                    SequenceType = x.SequenceType,
                    Prefix = x.Prefix,
                    Suffix = x.Suffix,
                    StartingNumber = x.StartingNumber,
                    CurrentNumber = x.CurrentNumber,
                    NumberLength = x.NumberLength,
                    ResetFrequency = x.ResetFrequency,
                    LastResetDate = x.LastResetDate,
                    Status = x.Status
                })
                .ToList(),
            AmenityIds = hotel.HotelAmenities
                .Where(x => !x.IsDeleted && x.IsAvailable)
                .OrderBy(x => x.DisplayOrder)
                .Select(x => x.AmenityId)
                .ToList(),
            Buildings = hotel.Buildings
                .Where(x => !x.IsDeleted)
                .OrderBy(x => x.DisplayOrder)
                .ThenBy(x => x.BuildingName)
                .Select(x => new HotelBuildingRequest
                {
                    Id = x.Id,
                    BuildingCode = x.BuildingCode,
                    BuildingName = x.BuildingName,
                    Description = x.Description,
                    DisplayOrder = x.DisplayOrder,
                    Status = x.Status
                })
                .ToList()
        };
    }

    private static HotelSimplifiedContactsRequest ExtractContacts(IEnumerable<HotelContact> contacts)
    {
        var rows = contacts.ToList();
        return new HotelSimplifiedContactsRequest
        {
            PrimaryPhone = rows.FirstOrDefault(x => x.ContactType == "PrimaryPhone")?.ContactValue,
            PrimaryEmail = rows.FirstOrDefault(x => x.ContactType == "PrimaryEmail")?.ContactValue,
            ReservationEmail = rows.FirstOrDefault(x => x.ContactType == "ReservationEmail")?.ContactValue,
            WhatsAppNumber = rows.FirstOrDefault(x => x.ContactType == "WhatsApp")?.ContactValue,
            WebsiteUrl = rows.FirstOrDefault(x => x.ContactType == "Website")?.ContactValue,
            ContactPersonName = rows.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.ContactPersonName))?.ContactPersonName
        };
    }

    private static void UpsertStandardDetails(
        Hotel hotel,
        CreateHotelWizardRequest request,
        string hotelCode,
        int? timeZoneId,
        bool canManageLifecycle,
        Guid currentUserId,
        DateTime now)
    {
        hotel.Name = request.Hotel.HotelName.Trim();
        hotel.LegalName = request.Hotel.LegalName;
        hotel.PropertyTypeId = request.Hotel.PropertyTypeId;
        hotel.Description = request.Hotel.Description;
        hotel.StarRating = request.Hotel.StarRating.HasValue ? (byte?)request.Hotel.StarRating.Value : null;
        hotel.EstablishedYear = request.Hotel.EstablishedYear;
        hotel.DefaultLanguageCode = request.Hotel.DefaultLanguageCode;
        hotel.Remarks = request.Hotel.Remarks;

        if (canManageLifecycle)
        {
            var status = request.SaveMode == HotelSaveMode.Activate ? "Active" : request.Hotel.Status;
            hotel.HotelCode = hotelCode;
            hotel.DefaultCurrencyCode = request.Hotel.DefaultCurrencyCode.Trim().ToUpperInvariant();
            hotel.TimeZoneId = timeZoneId;
            hotel.Status = status;
            hotel.IsActive = status == "Active";
            hotel.IsDefaultHotel = request.Hotel.IsDefaultHotel;
            hotel.DisplayOrder = request.Hotel.DisplayOrder;
        }

        hotel.ModifiedBy = currentUserId;
        hotel.ModifiedOnUtc = now;
    }

    private static void UpsertAddress(Hotel hotel, HotelAddressRequest request, Guid currentUserId, DateTime now)
    {
        var address = hotel.PrimaryAddress;
        if (address is null)
        {
            hotel.Addresses.Add(BuildAddress(request, hotel.HotelId, currentUserId, now));
            return;
        }

        address.AddressType = request.AddressType;
        address.AddressLine1 = request.AddressLine1;
        address.AddressLine2 = request.AddressLine2;
        address.Landmark = request.Landmark;
        address.City = request.City;
        address.State = request.State;
        address.Country = request.Country;
        address.PostalCode = request.PostalCode;
        address.Latitude = request.Latitude;
        address.Longitude = request.Longitude;
        address.MapUrl = request.MapUrl;
        address.IsPrimary = true;
        address.Status = request.Status;
        address.ModifiedBy = currentUserId;
        address.ModifiedOnUtc = now;
    }

    private static void ReplaceContacts(Hotel hotel, HotelSimplifiedContactsRequest request, Guid currentUserId, DateTime now)
    {
        var desiredContacts = BuildContacts(request, hotel.HotelId, currentUserId, now);
        var desiredTypes = desiredContacts.Select(c => c.ContactType).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var contact in hotel.Contacts.Where(c => !c.IsDeleted && !desiredTypes.Contains(c.ContactType)))
        {
            contact.IsDeleted = true;
            contact.ModifiedBy = currentUserId;
            contact.ModifiedOnUtc = now;
        }

        foreach (var desired in desiredContacts)
        {
            var contact = hotel.Contacts.FirstOrDefault(c => !c.IsDeleted && c.ContactType == desired.ContactType);
            if (contact is null)
            {
                hotel.Contacts.Add(desired);
                continue;
            }

            if (contact.ContactValue == desired.ContactValue &&
                contact.ContactPersonName == desired.ContactPersonName &&
                contact.IsPrimary == desired.IsPrimary &&
                contact.DisplayOrder == desired.DisplayOrder &&
                contact.Status == desired.Status)
            {
                continue;
            }

            contact.ContactValue = desired.ContactValue;
            contact.ContactPersonName = desired.ContactPersonName;
            contact.IsPrimary = desired.IsPrimary;
            contact.DisplayOrder = desired.DisplayOrder;
            contact.Status = desired.Status;
            contact.ModifiedBy = currentUserId;
            contact.ModifiedOnUtc = now;
        }
    }

    private static void UpsertOperationalSettings(Hotel hotel, HotelOperationalSettingsRequest request, Guid currentUserId, DateTime now)
    {
        if (hotel.OperationalSettings is null)
        {
            hotel.OperationalSettings = BuildOperationalSettings(request, hotel.HotelId, currentUserId, now);
            return;
        }

        hotel.OperationalSettings.DefaultCheckInTime = request.DefaultCheckInTime;
        hotel.OperationalSettings.DefaultCheckoutTime = request.DefaultCheckoutTime;
        hotel.OperationalSettings.EarlyCheckInAllowed = request.EarlyCheckInAllowed;
        hotel.OperationalSettings.LateCheckoutAllowed = request.LateCheckoutAllowed;
        hotel.OperationalSettings.MinimumBookingNights = request.MinimumBookingNights;
        hotel.OperationalSettings.MaximumBookingNights = request.MaximumBookingNights;
        hotel.OperationalSettings.AdvanceBookingDays = request.AdvanceBookingDays;
        hotel.OperationalSettings.SameDayBookingAllowed = request.SameDayBookingAllowed;
        hotel.OperationalSettings.AutoRoomAssignment = request.AutoRoomAssignment;
        hotel.OperationalSettings.OverbookingAllowed = request.OverbookingAllowed;
        hotel.OperationalSettings.HousekeepingRequiredBeforeCheckIn = request.HousekeepingRequiredBeforeCheckIn;
        hotel.OperationalSettings.DefaultRoomStatusOnCheckout = request.DefaultRoomStatusOnCheckout;
        hotel.OperationalSettings.Status = request.Status;
        hotel.OperationalSettings.ModifiedBy = currentUserId;
        hotel.OperationalSettings.ModifiedOnUtc = now;
    }

    private static void UpsertOperationalSettingsLimited(Hotel hotel, HotelOperationalSettingsRequest request, Guid currentUserId, DateTime now)
    {
        if (hotel.OperationalSettings is null)
        {
            hotel.OperationalSettings = BuildOperationalSettings(request, hotel.HotelId, currentUserId, now);
            hotel.OperationalSettings.OverbookingAllowed = false;
            hotel.OperationalSettings.Status = "Active";
            return;
        }

        var overbookingAllowed = hotel.OperationalSettings.OverbookingAllowed;
        var status = hotel.OperationalSettings.Status;

        hotel.OperationalSettings.DefaultCheckInTime = request.DefaultCheckInTime;
        hotel.OperationalSettings.DefaultCheckoutTime = request.DefaultCheckoutTime;
        hotel.OperationalSettings.EarlyCheckInAllowed = request.EarlyCheckInAllowed;
        hotel.OperationalSettings.LateCheckoutAllowed = request.LateCheckoutAllowed;
        hotel.OperationalSettings.MinimumBookingNights = request.MinimumBookingNights;
        hotel.OperationalSettings.MaximumBookingNights = request.MaximumBookingNights;
        hotel.OperationalSettings.AdvanceBookingDays = request.AdvanceBookingDays;
        hotel.OperationalSettings.SameDayBookingAllowed = request.SameDayBookingAllowed;
        hotel.OperationalSettings.AutoRoomAssignment = request.AutoRoomAssignment;
        hotel.OperationalSettings.OverbookingAllowed = overbookingAllowed;
        hotel.OperationalSettings.HousekeepingRequiredBeforeCheckIn = request.HousekeepingRequiredBeforeCheckIn;
        hotel.OperationalSettings.DefaultRoomStatusOnCheckout = request.DefaultRoomStatusOnCheckout;
        hotel.OperationalSettings.Status = status;
        hotel.OperationalSettings.ModifiedBy = currentUserId;
        hotel.OperationalSettings.ModifiedOnUtc = now;
    }

    private static void UpsertBookingPolicy(Hotel hotel, HotelBookingPolicyRequest request, Guid currentUserId, DateTime now)
    {
        if (hotel.BookingPolicySettings is null)
        {
            hotel.BookingPolicySettings = BuildBookingPolicy(request, hotel.HotelId, currentUserId, now);
            return;
        }

        hotel.BookingPolicySettings.IdProofRequired = request.IdProofRequired;
        hotel.BookingPolicySettings.IdProofRequiredAt = request.IdProofRequired ? request.IdProofRequiredAt : string.Empty;
        hotel.BookingPolicySettings.MinimumGuestAge = request.MinimumGuestAge;
        hotel.BookingPolicySettings.ChildrenAllowed = request.ChildrenAllowed;
        hotel.BookingPolicySettings.ChildAgeLimit = request.ChildrenAllowed ? request.ChildAgeLimit : null;
        hotel.BookingPolicySettings.PetsAllowed = request.PetsAllowed;
        hotel.BookingPolicySettings.SmokingAllowed = request.SmokingAllowed;
        hotel.BookingPolicySettings.UnmarriedCouplesAllowed = request.UnmarriedCouplesAllowed;
        hotel.BookingPolicySettings.LocalIdAllowed = request.LocalIdAllowed;
        hotel.BookingPolicySettings.DefaultCancellationPolicyId = request.DefaultCancellationPolicyId;
        hotel.BookingPolicySettings.DefaultNoShowPolicyId = request.DefaultNoShowPolicyId;
        hotel.BookingPolicySettings.TermsAndConditions = request.TermsAndConditions;
        hotel.BookingPolicySettings.PrivacyPolicyText = request.PrivacyPolicyText;
        hotel.BookingPolicySettings.Status = request.Status;
        hotel.BookingPolicySettings.ModifiedBy = currentUserId;
        hotel.BookingPolicySettings.ModifiedOnUtc = now;
    }

    private static void UpsertBookingPolicyLimited(Hotel hotel, HotelBookingPolicyRequest request, Guid currentUserId, DateTime now)
    {
        if (hotel.BookingPolicySettings is null)
        {
            hotel.BookingPolicySettings = BuildBookingPolicy(request, hotel.HotelId, currentUserId, now);
            hotel.BookingPolicySettings.DefaultCancellationPolicyId = null;
            hotel.BookingPolicySettings.DefaultNoShowPolicyId = null;
            hotel.BookingPolicySettings.Status = "Active";
            return;
        }

        var defaultCancellationPolicyId = hotel.BookingPolicySettings.DefaultCancellationPolicyId;
        var defaultNoShowPolicyId = hotel.BookingPolicySettings.DefaultNoShowPolicyId;
        var status = hotel.BookingPolicySettings.Status;

        hotel.BookingPolicySettings.IdProofRequired = request.IdProofRequired;
        hotel.BookingPolicySettings.IdProofRequiredAt = request.IdProofRequired ? request.IdProofRequiredAt : string.Empty;
        hotel.BookingPolicySettings.MinimumGuestAge = request.MinimumGuestAge;
        hotel.BookingPolicySettings.ChildrenAllowed = request.ChildrenAllowed;
        hotel.BookingPolicySettings.ChildAgeLimit = request.ChildrenAllowed ? request.ChildAgeLimit : null;
        hotel.BookingPolicySettings.PetsAllowed = request.PetsAllowed;
        hotel.BookingPolicySettings.SmokingAllowed = request.SmokingAllowed;
        hotel.BookingPolicySettings.UnmarriedCouplesAllowed = request.UnmarriedCouplesAllowed;
        hotel.BookingPolicySettings.LocalIdAllowed = request.LocalIdAllowed;
        hotel.BookingPolicySettings.DefaultCancellationPolicyId = defaultCancellationPolicyId;
        hotel.BookingPolicySettings.DefaultNoShowPolicyId = defaultNoShowPolicyId;
        hotel.BookingPolicySettings.TermsAndConditions = request.TermsAndConditions;
        hotel.BookingPolicySettings.PrivacyPolicyText = request.PrivacyPolicyText;
        hotel.BookingPolicySettings.Status = status;
        hotel.BookingPolicySettings.ModifiedBy = currentUserId;
        hotel.BookingPolicySettings.ModifiedOnUtc = now;
    }

    private static void UpsertBillingSettings(Hotel hotel, HotelBillingSettingsRequest request, Guid currentUserId, DateTime now)
    {
        if (hotel.BillingSettings is null)
        {
            hotel.BillingSettings = BuildBillingSettings(request, hotel.HotelId, currentUserId, now);
            return;
        }

        hotel.BillingSettings.DefaultPaymentMethodId = request.DefaultPaymentMethodId;
        hotel.BillingSettings.TaxApplicable = request.TaxApplicable;
        hotel.BillingSettings.DefaultTaxProfileId = request.TaxApplicable ? request.DefaultTaxProfileId : null;
        hotel.BillingSettings.AdvancePaymentRequired = request.AdvancePaymentRequired;
        hotel.BillingSettings.DefaultAdvancePercentage = request.AdvancePaymentRequired ? request.DefaultAdvancePercentage : null;
        hotel.BillingSettings.AllowPayAtHotel = request.AllowPayAtHotel;
        hotel.BillingSettings.AllowOnlinePayment = request.AllowOnlinePayment;
        hotel.BillingSettings.AllowPartialPayment = request.AllowPartialPayment;
        hotel.BillingSettings.InvoiceFooterText = request.InvoiceFooterText;
        hotel.BillingSettings.ReceiptFooterText = request.ReceiptFooterText;
        hotel.BillingSettings.Status = request.Status;
        hotel.BillingSettings.ModifiedBy = currentUserId;
        hotel.BillingSettings.ModifiedOnUtc = now;
    }

    private static void ReplaceTaxRegistrations(Hotel hotel, IEnumerable<HotelTaxRegistrationRequest> rows, Guid currentUserId, DateTime now)
    {
        foreach (var tax in hotel.TaxRegistrations.Where(t => !t.IsDeleted))
        {
            tax.IsDeleted = true;
            tax.ModifiedBy = currentUserId;
            tax.ModifiedOnUtc = now;
        }

        foreach (var tax in BuildTaxRegistrations(rows, hotel.HotelId, currentUserId, now))
        {
            hotel.TaxRegistrations.Add(tax);
        }
    }

    private static void ReplaceHotelAmenities(Hotel hotel, IEnumerable<int> amenityIds, Guid currentUserId, DateTime now)
    {
        var desiredIds = amenityIds
            .Where(id => id > 0)
            .Distinct()
            .ToList();
        var desiredSet = desiredIds.ToHashSet();

        foreach (var amenity in hotel.HotelAmenities.Where(x => !x.IsDeleted && !desiredSet.Contains(x.AmenityId)))
        {
            amenity.IsDeleted = true;
            amenity.IsAvailable = false;
            amenity.Status = "Inactive";
            amenity.ModifiedBy = currentUserId;
            amenity.ModifiedOnUtc = now;
        }

        foreach (var (amenityId, index) in desiredIds.Select((amenityId, index) => (amenityId, index)))
        {
            var amenity = hotel.HotelAmenities.FirstOrDefault(x => x.AmenityId == amenityId);
            if (amenity is null)
            {
                hotel.HotelAmenities.Add(new HotelAmenity
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotel.HotelId,
                    AmenityId = amenityId,
                    IsAvailable = true,
                    IsFree = true,
                    DisplayOrder = index + 1,
                    Status = "Active",
                    CreatedBy = currentUserId,
                    CreatedOnUtc = now
                });
                continue;
            }

            amenity.IsAvailable = true;
            amenity.IsDeleted = false;
            amenity.DisplayOrder = index + 1;
            amenity.Status = "Active";
            amenity.ModifiedBy = currentUserId;
            amenity.ModifiedOnUtc = now;
        }
    }

    private static void UpsertNumberSequences(Hotel hotel, IEnumerable<HotelNumberSequenceRequest> rows, Guid currentUserId, DateTime now)
    {
        foreach (var row in rows)
        {
            var sequence = hotel.NumberSequences.FirstOrDefault(x => x.SequenceType == row.SequenceType);
            if (sequence is null)
            {
                hotel.NumberSequences.Add(BuildNumberSequences([row], hotel.HotelId, currentUserId, now).Single());
                continue;
            }

            sequence.Prefix = row.Prefix;
            sequence.Suffix = row.Suffix;
            sequence.StartingNumber = row.StartingNumber;
            sequence.CurrentNumber = row.CurrentNumber;
            sequence.NumberLength = row.NumberLength;
            sequence.ResetFrequency = row.ResetFrequency;
            sequence.LastResetDate = row.LastResetDate;
            sequence.FormatPreview = BuildSequencePreview(row, now);
            sequence.Status = row.Status;
            sequence.ModifiedBy = currentUserId;
            sequence.ModifiedOnUtc = now;
        }
    }

    private static void UpsertBuildings(Hotel hotel, IEnumerable<HotelBuildingRequest> rows, Guid currentUserId, DateTime now)
    {
        var incoming = rows.ToList();
        var incomingIds = incoming.Where(x => x.Id > 0).Select(x => x.Id).ToHashSet();

        foreach (var building in hotel.Buildings.Where(x => !x.IsDeleted && !incomingIds.Contains(x.Id)))
        {
            building.IsDeleted = true;
            building.Status = "Inactive";
            building.DeletedBy = currentUserId;
            building.DeletedOnUtc = now;
        }

        foreach (var row in incoming)
        {
            var code = NormalizeMasterCode(row.BuildingCode);
            var building = row.Id > 0
                ? hotel.Buildings.FirstOrDefault(x => x.Id == row.Id)
                : hotel.Buildings.FirstOrDefault(x => !x.IsDeleted && x.BuildingCode == code);

            if (building is null)
            {
                hotel.Buildings.Add(BuildBuilding(row, hotel.HotelId, currentUserId, now));
                continue;
            }

            building.BuildingCode = code;
            building.BuildingName = row.BuildingName.Trim();
            building.Description = TrimToNull(row.Description);
            building.DisplayOrder = NormalizeDisplayOrder(row.DisplayOrder);
            building.Status = NormalizeSettingsStatus(row.Status);
            building.IsDeleted = false;
            building.DeletedBy = null;
            building.DeletedOnUtc = null;
            building.ModifiedBy = currentUserId;
            building.ModifiedOnUtc = now;
        }
    }

    private static void UpsertBuildingsLimited(Hotel hotel, IEnumerable<HotelBuildingRequest> rows, Guid currentUserId, DateTime now)
    {
        foreach (var row in rows)
        {
            var code = NormalizeMasterCode(row.BuildingCode);
            var building = row.Id > 0
                ? hotel.Buildings.FirstOrDefault(x => x.Id == row.Id && !x.IsDeleted)
                : hotel.Buildings.FirstOrDefault(x => !x.IsDeleted && x.BuildingCode == code);

            if (building is null)
            {
                var newBuilding = BuildBuilding(row, hotel.HotelId, currentUserId, now);
                newBuilding.Status = "Active";
                hotel.Buildings.Add(newBuilding);
                continue;
            }

            building.BuildingName = row.BuildingName.Trim();
            building.Description = TrimToNull(row.Description);
            building.DisplayOrder = NormalizeDisplayOrder(row.DisplayOrder);
            building.ModifiedBy = currentUserId;
            building.ModifiedOnUtc = now;
        }
    }

    private static HotelAddress BuildAddress(HotelAddressRequest request, Guid hotelId, Guid currentUserId, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        HotelId = hotelId,
        AddressType = request.AddressType,
        AddressLine1 = request.AddressLine1,
        AddressLine2 = request.AddressLine2,
        Landmark = request.Landmark,
        City = request.City,
        State = request.State,
        Country = request.Country,
        PostalCode = request.PostalCode,
        IsPrimary = true,
        Latitude = request.Latitude,
        Longitude = request.Longitude,
        MapUrl = request.MapUrl,
        Status = request.Status,
        CreatedBy = currentUserId,
        CreatedOnUtc = now
    };

    private static List<HotelContact> BuildContacts(HotelSimplifiedContactsRequest request, Guid hotelId, Guid currentUserId, DateTime now)
    {
        var rows = new List<(string Type, string? Value, bool Primary)>
        {
            ("PrimaryPhone", request.PrimaryPhone, true),
            ("PrimaryEmail", request.PrimaryEmail, true),
            ("ReservationEmail", request.ReservationEmail, false),
            ("WhatsApp", request.WhatsAppNumber, false),
            ("Website", request.WebsiteUrl, false)
        };

        return rows.Where(x => !string.IsNullOrWhiteSpace(x.Value)).Select((x, index) => new HotelContact
        {
            Id = Guid.NewGuid(),
            HotelId = hotelId,
            ContactType = x.Type,
            ContactValue = x.Value!,
            ContactPersonName = request.ContactPersonName,
            IsPrimary = x.Primary,
            DisplayOrder = index + 1,
            Status = "Active",
            CreatedBy = currentUserId,
            CreatedOnUtc = now
        }).ToList();
    }

    private static HotelOperationalSettings BuildOperationalSettings(HotelOperationalSettingsRequest request, Guid hotelId, Guid currentUserId, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        HotelId = hotelId,
        DefaultCheckInTime = request.DefaultCheckInTime,
        DefaultCheckoutTime = request.DefaultCheckoutTime,
        EarlyCheckInAllowed = request.EarlyCheckInAllowed,
        LateCheckoutAllowed = request.LateCheckoutAllowed,
        MinimumBookingNights = request.MinimumBookingNights,
        MaximumBookingNights = request.MaximumBookingNights,
        AdvanceBookingDays = request.AdvanceBookingDays,
        SameDayBookingAllowed = request.SameDayBookingAllowed,
        AutoRoomAssignment = request.AutoRoomAssignment,
        OverbookingAllowed = request.OverbookingAllowed,
        HousekeepingRequiredBeforeCheckIn = request.HousekeepingRequiredBeforeCheckIn,
        DefaultRoomStatusOnCheckout = request.DefaultRoomStatusOnCheckout,
        Status = request.Status,
        CreatedBy = currentUserId,
        CreatedOnUtc = now
    };

    private static HotelBookingPolicySettings BuildBookingPolicy(HotelBookingPolicyRequest request, Guid hotelId, Guid currentUserId, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        HotelId = hotelId,
        IdProofRequired = request.IdProofRequired,
        IdProofRequiredAt = request.IdProofRequired ? request.IdProofRequiredAt : string.Empty,
        MinimumGuestAge = request.MinimumGuestAge,
        ChildrenAllowed = request.ChildrenAllowed,
        ChildAgeLimit = request.ChildrenAllowed ? request.ChildAgeLimit : null,
        PetsAllowed = request.PetsAllowed,
        SmokingAllowed = request.SmokingAllowed,
        UnmarriedCouplesAllowed = request.UnmarriedCouplesAllowed,
        LocalIdAllowed = request.LocalIdAllowed,
        DefaultCancellationPolicyId = request.DefaultCancellationPolicyId,
        DefaultNoShowPolicyId = request.DefaultNoShowPolicyId,
        TermsAndConditions = request.TermsAndConditions,
        PrivacyPolicyText = request.PrivacyPolicyText,
        Status = request.Status,
        CreatedBy = currentUserId,
        CreatedOnUtc = now
    };

    private static HotelBillingSettings BuildBillingSettings(HotelBillingSettingsRequest request, Guid hotelId, Guid currentUserId, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        HotelId = hotelId,
        DefaultPaymentMethodId = request.DefaultPaymentMethodId,
        TaxApplicable = request.TaxApplicable,
        DefaultTaxProfileId = request.TaxApplicable ? request.DefaultTaxProfileId : null,
        AdvancePaymentRequired = request.AdvancePaymentRequired,
        DefaultAdvancePercentage = request.AdvancePaymentRequired ? request.DefaultAdvancePercentage : null,
        AllowPayAtHotel = request.AllowPayAtHotel,
        AllowOnlinePayment = request.AllowOnlinePayment,
        AllowPartialPayment = request.AllowPartialPayment,
        InvoiceFooterText = request.InvoiceFooterText,
        ReceiptFooterText = request.ReceiptFooterText,
        Status = request.Status,
        CreatedBy = currentUserId,
        CreatedOnUtc = now
    };

    private static List<HotelTaxRegistration> BuildTaxRegistrations(IEnumerable<HotelTaxRegistrationRequest> rows, Guid hotelId, Guid currentUserId, DateTime now) =>
        rows.Where(r => !string.IsNullOrWhiteSpace(r.TaxRegistrationNumber)).Select(r => new HotelTaxRegistration
        {
            Id = Guid.NewGuid(),
            HotelId = hotelId,
            TaxRegistrationType = string.IsNullOrWhiteSpace(r.TaxRegistrationType) ? "GST" : r.TaxRegistrationType,
            TaxRegistrationNumber = r.TaxRegistrationNumber!,
            BusinessIdType = r.BusinessIdType,
            BusinessIdNumber = r.BusinessIdNumber,
            LegalBillingName = r.LegalBillingName,
            PlaceOfSupply = r.PlaceOfSupply,
            StateCode = r.StateCode,
            EffectiveFrom = r.EffectiveFrom,
            EffectiveTo = r.EffectiveTo,
            IsDefault = r.IsDefault,
            Status = r.Status,
            CreatedBy = currentUserId,
            CreatedOnUtc = now
        }).ToList();

    private static List<HotelNumberSequence> BuildNumberSequences(IEnumerable<HotelNumberSequenceRequest> rows, Guid hotelId, Guid currentUserId, DateTime now) =>
        rows.Select(r => new HotelNumberSequence
        {
            Id = Guid.NewGuid(),
            HotelId = hotelId,
            SequenceType = r.SequenceType,
            Prefix = r.Prefix,
            Suffix = r.Suffix,
            StartingNumber = r.StartingNumber,
            CurrentNumber = r.CurrentNumber,
            NumberLength = r.NumberLength,
            ResetFrequency = r.ResetFrequency,
            LastResetDate = r.LastResetDate,
            FormatPreview = BuildSequencePreview(r, now),
            Status = r.Status,
            CreatedBy = currentUserId,
            CreatedOnUtc = now
        }).ToList();

    private static List<Building> BuildBuildings(IEnumerable<HotelBuildingRequest> rows, Guid hotelId, Guid currentUserId, DateTime now) =>
        rows.Select(row => BuildBuilding(row, hotelId, currentUserId, now)).ToList();

    private static Building BuildBuilding(HotelBuildingRequest row, Guid hotelId, Guid currentUserId, DateTime now) => new()
    {
        HotelId = hotelId,
        BuildingCode = NormalizeMasterCode(row.BuildingCode),
        BuildingName = row.BuildingName.Trim(),
        Description = TrimToNull(row.Description),
        DisplayOrder = NormalizeDisplayOrder(row.DisplayOrder),
        Status = NormalizeSettingsStatus(row.Status),
        CreatedBy = currentUserId,
        CreatedOnUtc = now
    };

    private static string NormalizeMasterCode(string value) => value.Trim().ToUpperInvariant();

    private static string NormalizeSettingsStatus(string? value) =>
        string.Equals(value?.Trim(), "Inactive", StringComparison.OrdinalIgnoreCase) ? "Inactive" : "Active";

    private static int NormalizeDisplayOrder(int value) => Math.Max(0, value);

    private static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string BuildSequencePreview(HotelNumberSequenceRequest request, DateTime now)
    {
        var next = request.CurrentNumber + 1;
        var padded = next.ToString().PadLeft(request.NumberLength, '0');
        return request.ResetFrequency == "Yearly"
            ? $"{request.Prefix}-{now:yyyy}-{padded}{request.Suffix}"
            : $"{request.Prefix}-{padded}{request.Suffix}";
    }

    private static HotelRecommendedNextStepDto BuildNextStep(HotelSaveMode saveMode, Guid hotelId) => saveMode switch
    {
        HotelSaveMode.AddRooms => new HotelRecommendedNextStepDto { Label = "Room Master", Route = $"/admin/property/rooms/rooms?hotelId={hotelId}" },
        _ => new HotelRecommendedNextStepDto { Label = "Room Type Master", Route = $"/admin/property/rooms/room-types?hotelId={hotelId}" }
    };
}
