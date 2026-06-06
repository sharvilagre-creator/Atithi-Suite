using System.Data;
using System.Text.Json;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class HotelPropertyManagementRepository : IHotelPropertyManagementRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IDbConnectionFactory _db;

    public HotelPropertyManagementRepository(IDbConnectionFactory db) => _db = db;

    public async Task<PropertySetupRepositoryPagedResult<Hotel>> ListHotelsAsync(PropertySetupHotelListQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_PropertySetup_Hotels_List",
            AccessParameters(query.AccessScope, new
            {
                query.Search,
                query.OwnerId,
                query.PropertyTypeId,
                query.City,
                query.Status,
                query.IsDefaultHotel,
                query.StarRating,
                query.Sort,
                query.Page,
                query.Size
            }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var hotels = (await multi.ReadAsync<Hotel>()).ToList();
        var addresses = (await multi.ReadAsync<HotelAddress>()).ToList();
        var contacts = (await multi.ReadAsync<HotelContact>()).ToList();
        var total = await multi.ReadSingleAsync<int>();
        AttachChildren(hotels, addresses, contacts);
        return new PropertySetupRepositoryPagedResult<Hotel>(hotels, total);
    }

    public async Task<Hotel?> GetHotelGraphAsync(Guid hotelId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_PropertySetup_Hotels_Get",
            AccessParameters(accessScope, new { HotelId = hotelId }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var hotel = await multi.ReadSingleOrDefaultAsync<Hotel>();
        if (hotel is null)
        {
            return null;
        }

        hotel.Addresses = (await multi.ReadAsync<HotelAddress>()).ToList();
        hotel.Contacts = (await multi.ReadAsync<HotelContact>()).ToList();
        hotel.OperationalSettings = await multi.ReadSingleOrDefaultAsync<HotelOperationalSettings>();
        if (hotel.OperationalSettings is not null) hotel.OperationalSettings.Hotel = hotel;
        hotel.BookingPolicySettings = await multi.ReadSingleOrDefaultAsync<HotelBookingPolicySettings>();
        if (hotel.BookingPolicySettings is not null) hotel.BookingPolicySettings.Hotel = hotel;
        hotel.BillingSettings = await multi.ReadSingleOrDefaultAsync<HotelBillingSettings>();
        if (hotel.BillingSettings is not null) hotel.BillingSettings.Hotel = hotel;
        hotel.TaxRegistrations = (await multi.ReadAsync<HotelTaxRegistration>()).ToList();
        hotel.NumberSequences = (await multi.ReadAsync<HotelNumberSequence>()).ToList();
        hotel.HotelAmenities = (await multi.ReadAsync<HotelAmenity>()).ToList();
        hotel.Buildings = (await multi.ReadAsync<Building>()).ToList();

        foreach (var address in hotel.Addresses) address.Hotel = hotel;
        foreach (var contact in hotel.Contacts) contact.Hotel = hotel;
        foreach (var tax in hotel.TaxRegistrations) tax.Hotel = hotel;
        foreach (var sequence in hotel.NumberSequences) sequence.Hotel = hotel;
        foreach (var amenity in hotel.HotelAmenities) amenity.Hotel = hotel;
        foreach (var building in hotel.Buildings) building.Hotel = hotel;

        return hotel;
    }

    public Task<Hotel?> GetManageableHotelAsync(Guid hotelId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) =>
        GetHotelGraphAsync(hotelId, accessScope, cancellationToken);

    public async Task SaveHotelGraphAsync(Hotel hotel, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_PropertySetup_Hotels_SaveGraph",
            new
            {
                hotel.HotelId,
                hotel.OwnerId,
                hotel.HotelCode,
                hotel.Name,
                hotel.LegalName,
                hotel.PropertyTypeId,
                hotel.Description,
                hotel.StarRating,
                hotel.EstablishedYear,
                hotel.DefaultCurrencyCode,
                hotel.TimeZoneId,
                hotel.DefaultLanguageCode,
                hotel.Status,
                hotel.IsDefaultHotel,
                hotel.DisplayOrder,
                hotel.Remarks,
                hotel.IsActive,
                hotel.CreatedAt,
                hotel.CreatedBy,
                hotel.ModifiedBy,
                hotel.ModifiedOnUtc,
                hotel.IsDeleted,
                hotel.DeletedBy,
                hotel.DeletedOnUtc,
                AddressesJson = SerializeAddresses(hotel.Addresses),
                ContactsJson = SerializeContacts(hotel.Contacts),
                OperationalSettingsJson = SerializeOperationalSettings(hotel.OperationalSettings),
                BookingPolicySettingsJson = SerializeBookingPolicySettings(hotel.BookingPolicySettings),
                BillingSettingsJson = SerializeBillingSettings(hotel.BillingSettings),
                TaxRegistrationsJson = SerializeTaxRegistrations(hotel.TaxRegistrations),
                NumberSequencesJson = SerializeNumberSequences(hotel.NumberSequences),
                HotelAmenitiesJson = SerializeHotelAmenities(hotel.HotelAmenities),
                BuildingsJson = SerializeBuildings(hotel.Buildings)
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public Task<bool> HotelCodeExistsAsync(string hotelCode, Guid? excludingHotelId = null, CancellationToken cancellationToken = default) =>
        QueryBoolAsync("dbo.sp_PropertySetup_Hotels_CodeExists", new { HotelCode = hotelCode.Trim().ToUpperInvariant(), ExcludingHotelId = excludingHotelId }, cancellationToken);

    public Task<int?> GetTimeZoneIdByCodeAsync(string timeZoneCode, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<int?>("dbo.sp_PropertySetup_TimeZones_GetIdByCode", new { TimeZoneCode = timeZoneCode }, cancellationToken);

    public Task<string?> GetTimeZoneCodeByIdAsync(int? timeZoneId, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<string?>("dbo.sp_PropertySetup_TimeZones_GetCodeById", new { TimeZoneId = timeZoneId }, cancellationToken);

    public Task<IReadOnlyList<PropertyType>> ListPropertyTypesAsync(CancellationToken cancellationToken = default) =>
        QueryListAsync<PropertyType>("dbo.sp_PropertySetup_PropertyTypes_List", null, cancellationToken);

    public Task<IReadOnlyList<Currency>> ListCurrenciesAsync(CancellationToken cancellationToken = default) =>
        QueryListAsync<Currency>("dbo.sp_PropertySetup_Currencies_List", null, cancellationToken);

    public Task<IReadOnlyList<HotelTimeZone>> ListTimeZonesAsync(CancellationToken cancellationToken = default) =>
        QueryListAsync<HotelTimeZone>("dbo.sp_PropertySetup_TimeZones_List", null, cancellationToken);

    public Task<IReadOnlyList<PaymentMethod>> ListPaymentMethodsAsync(CancellationToken cancellationToken = default) =>
        QueryListAsync<PaymentMethod>("dbo.sp_PropertySetup_PaymentMethods_List", null, cancellationToken);

    public Task<IReadOnlyList<TaxProfile>> ListTaxProfilesAsync(CancellationToken cancellationToken = default) =>
        QueryListAsync<TaxProfile>("dbo.sp_PropertySetup_TaxProfiles_List", null, cancellationToken);

    public Task<IReadOnlyList<CancellationPolicy>> ListCancellationPoliciesAsync(CancellationToken cancellationToken = default) =>
        QueryListAsync<CancellationPolicy>("dbo.sp_PropertySetup_CancellationPolicies_List", null, cancellationToken);

    public async Task<IReadOnlyDictionary<int, string>> GetCancellationPolicyNamesAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default)
    {
        var rows = await QueryListAsync<PolicyNameRow>("dbo.sp_PropertySetup_CancellationPolicies_Names", new { IdsCsv = ToCsv(ids) }, cancellationToken);
        return rows.ToDictionary(row => row.Id, row => row.PolicyName);
    }

    public async Task<bool> ActiveCancellationPoliciesExistAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0) return true;
        var count = await QuerySingleAsync<int>("dbo.sp_PropertySetup_CancellationPolicies_ActiveCount", new { IdsCsv = ToCsv(ids) }, cancellationToken);
        return count == ids.Distinct().Count();
    }

    public Task<bool> ClearOtherDefaultHotelsAsync(Guid hotelId, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QueryAffectedAsync("dbo.sp_PropertySetup_Hotels_ClearOtherDefaults", AccessParameters(accessScope, new { HotelId = hotelId, CurrentUserId = currentUserId }), cancellationToken);

    public Task<bool> SetHotelDefaultAsync(Guid hotelId, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QueryAffectedAsync("dbo.sp_PropertySetup_Hotels_SetDefault", AccessParameters(accessScope, new { HotelId = hotelId, CurrentUserId = currentUserId, ModifiedOnUtc = DateTime.UtcNow }), cancellationToken);

    public Task<bool> SetHotelStatusAsync(Guid hotelId, string status, bool isActive, bool isDeleted, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QueryAffectedAsync("dbo.sp_PropertySetup_Hotels_SetStatus", AccessParameters(accessScope, new { HotelId = hotelId, Status = status, IsActive = isActive, IsDeleted = isDeleted, CurrentUserId = currentUserId, ModifiedOnUtc = DateTime.UtcNow }), cancellationToken);

    public async Task<PropertySetupRepositoryPagedResult<HotelOperationalSettings>> ListOperationalSettingsAsync(PropertySetupSettingsListQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_PropertySetup_OperationalSettings_List",
            AccessParameters(query.AccessScope, new { query.HotelId, query.Search, query.Status, query.Sort, query.Page, query.Size }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        var rows = (await multi.ReadAsync<OperationalSettingsRow>()).Select(ToEntity).ToList();
        var total = await multi.ReadSingleAsync<int>();
        return new PropertySetupRepositoryPagedResult<HotelOperationalSettings>(rows, total);
    }

    public Task<HotelOperationalSettings?> GetOperationalSettingsAsync(Guid id, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QuerySettingAsync<OperationalSettingsRow, HotelOperationalSettings>("dbo.sp_PropertySetup_OperationalSettings_Get", AccessParameters(accessScope, new { Id = id }), ToEntity, cancellationToken);

    public Task<bool> OperationalSettingsExistsForHotelAsync(Guid hotelId, Guid? excludingId = null, CancellationToken cancellationToken = default) =>
        QueryBoolAsync("dbo.sp_PropertySetup_OperationalSettings_ExistsForHotel", new { HotelId = hotelId, ExcludingId = excludingId }, cancellationToken);

    public Task CreateOperationalSettingsAsync(HotelOperationalSettings settings, CancellationToken cancellationToken = default) =>
        ExecuteAsync("dbo.sp_PropertySetup_OperationalSettings_Create", OperationalSettingsParameters(settings), cancellationToken);

    public Task<bool> UpdateOperationalSettingsAsync(HotelOperationalSettings settings, CancellationToken cancellationToken = default) =>
        QueryAffectedAsync("dbo.sp_PropertySetup_OperationalSettings_Update", OperationalSettingsParameters(settings), cancellationToken);

    public Task<bool> SetOperationalSettingsStatusAsync(Guid id, string status, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QueryAffectedAsync("dbo.sp_PropertySetup_OperationalSettings_SetStatus", AccessParameters(accessScope, new { Id = id, Status = status, CurrentUserId = currentUserId, ModifiedOnUtc = DateTime.UtcNow }), cancellationToken);

    public async Task<PropertySetupRepositoryPagedResult<HotelBookingPolicySettings>> ListBookingPolicySettingsAsync(PropertySetupSettingsListQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_PropertySetup_BookingPolicySettings_List",
            AccessParameters(query.AccessScope, new { query.HotelId, query.Search, query.Status, query.Sort, query.Page, query.Size }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        var rows = (await multi.ReadAsync<BookingPolicySettingsRow>()).Select(ToEntity).ToList();
        var total = await multi.ReadSingleAsync<int>();
        return new PropertySetupRepositoryPagedResult<HotelBookingPolicySettings>(rows, total);
    }

    public Task<HotelBookingPolicySettings?> GetBookingPolicySettingsAsync(Guid id, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QuerySettingAsync<BookingPolicySettingsRow, HotelBookingPolicySettings>("dbo.sp_PropertySetup_BookingPolicySettings_Get", AccessParameters(accessScope, new { Id = id }), ToEntity, cancellationToken);

    public Task<bool> BookingPolicySettingsExistsForHotelAsync(Guid hotelId, Guid? excludingId = null, CancellationToken cancellationToken = default) =>
        QueryBoolAsync("dbo.sp_PropertySetup_BookingPolicySettings_ExistsForHotel", new { HotelId = hotelId, ExcludingId = excludingId }, cancellationToken);

    public Task CreateBookingPolicySettingsAsync(HotelBookingPolicySettings settings, CancellationToken cancellationToken = default) =>
        ExecuteAsync("dbo.sp_PropertySetup_BookingPolicySettings_Create", BookingPolicySettingsParameters(settings), cancellationToken);

    public Task<bool> UpdateBookingPolicySettingsAsync(HotelBookingPolicySettings settings, CancellationToken cancellationToken = default) =>
        QueryAffectedAsync("dbo.sp_PropertySetup_BookingPolicySettings_Update", BookingPolicySettingsParameters(settings), cancellationToken);

    public Task<bool> SetBookingPolicySettingsStatusAsync(Guid id, string status, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QueryAffectedAsync("dbo.sp_PropertySetup_BookingPolicySettings_SetStatus", AccessParameters(accessScope, new { Id = id, Status = status, CurrentUserId = currentUserId, ModifiedOnUtc = DateTime.UtcNow }), cancellationToken);

    private async Task<TOut?> QuerySettingAsync<TRow, TOut>(string procedure, object parameters, Func<TRow, TOut> map, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        var row = await connection.QuerySingleOrDefaultAsync<TRow>(new CommandDefinition(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return row is null ? default : map(row);
    }

    private async Task<IReadOnlyList<T>> QueryListAsync<T>(string procedure, object? parameters, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<T>(new CommandDefinition(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    private async Task<T?> QuerySingleOrDefaultAsync<T>(string procedure, object parameters, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<T>(new CommandDefinition(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    private async Task<T> QuerySingleAsync<T>(string procedure, object parameters, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<T>(new CommandDefinition(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    private async Task<bool> QueryBoolAsync(string procedure, object parameters, CancellationToken cancellationToken) =>
        await QuerySingleAsync<bool>(procedure, parameters, cancellationToken);

    private async Task<bool> QueryAffectedAsync(string procedure, object parameters, CancellationToken cancellationToken) =>
        await QuerySingleAsync<int>(procedure, parameters, cancellationToken) > 0;

    private async Task ExecuteAsync(string procedure, object parameters, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    private static DynamicParameters AccessParameters(PropertySetupAccessScope accessScope, object? values = null)
    {
        var parameters = new DynamicParameters(values);
        parameters.Add("CurrentUserId", accessScope.CurrentUserId);
        parameters.Add("CanViewAll", accessScope.CanViewAll);
        return parameters;
    }

    private static string SerializeAddresses(IEnumerable<HotelAddress> rows) =>
        JsonSerializer.Serialize(rows.Select(row => new
        {
            row.Id,
            row.AddressType,
            row.AddressLine1,
            row.AddressLine2,
            row.Landmark,
            row.City,
            row.State,
            row.Country,
            row.PostalCode,
            row.Latitude,
            row.Longitude,
            row.MapUrl,
            row.IsPrimary,
            row.Status,
            row.CreatedBy,
            row.CreatedOnUtc,
            row.ModifiedBy,
            row.ModifiedOnUtc,
            row.IsDeleted
        }), JsonOptions);

    private static string SerializeContacts(IEnumerable<HotelContact> rows) =>
        JsonSerializer.Serialize(rows.Select(row => new
        {
            row.Id,
            row.ContactType,
            row.ContactValue,
            row.ContactPersonName,
            row.Department,
            row.IsPrimary,
            row.IsVerified,
            row.DisplayOrder,
            row.Status,
            row.CreatedBy,
            row.CreatedOnUtc,
            row.ModifiedBy,
            row.ModifiedOnUtc,
            row.IsDeleted
        }), JsonOptions);

    private static string SerializeTaxRegistrations(IEnumerable<HotelTaxRegistration> rows) =>
        JsonSerializer.Serialize(rows.Select(row => new
        {
            row.Id,
            row.TaxRegistrationType,
            row.TaxRegistrationNumber,
            row.BusinessIdType,
            row.BusinessIdNumber,
            row.LegalBillingName,
            row.PlaceOfSupply,
            row.StateCode,
            row.EffectiveFrom,
            row.EffectiveTo,
            row.IsDefault,
            row.Status,
            row.CreatedBy,
            row.CreatedOnUtc,
            row.ModifiedBy,
            row.ModifiedOnUtc,
            row.IsDeleted
        }), JsonOptions);

    private static string SerializeNumberSequences(IEnumerable<HotelNumberSequence> rows) =>
        JsonSerializer.Serialize(rows.Select(row => new
        {
            row.Id,
            row.SequenceType,
            row.Prefix,
            row.Suffix,
            row.StartingNumber,
            row.CurrentNumber,
            row.NumberLength,
            row.ResetFrequency,
            row.LastResetDate,
            row.FormatPreview,
            row.Status,
            row.CreatedBy,
            row.CreatedOnUtc,
            row.ModifiedBy,
            row.ModifiedOnUtc
        }), JsonOptions);

    private static string SerializeHotelAmenities(IEnumerable<HotelAmenity> rows) =>
        JsonSerializer.Serialize(rows.Select(row => new
        {
            row.Id,
            row.AmenityId,
            row.IsAvailable,
            row.IsFree,
            row.ChargeAmount,
            row.Description,
            row.DisplayOrder,
            row.Status,
            row.CreatedBy,
            row.CreatedOnUtc,
            row.ModifiedBy,
            row.ModifiedOnUtc,
            row.IsDeleted
        }), JsonOptions);

    private static string SerializeBuildings(IEnumerable<Building> rows) =>
        JsonSerializer.Serialize(rows.Select(row => new
        {
            row.Id,
            row.HotelId,
            row.BuildingCode,
            row.BuildingName,
            row.Description,
            row.DisplayOrder,
            row.Status,
            row.CreatedBy,
            row.CreatedOnUtc,
            row.ModifiedBy,
            row.ModifiedOnUtc,
            row.IsDeleted,
            row.DeletedBy,
            row.DeletedOnUtc
        }), JsonOptions);

    private static string? SerializeOperationalSettings(HotelOperationalSettings? row) =>
        row is null ? null : JsonSerializer.Serialize(new
        {
            row.Id,
            row.HotelId,
            row.DefaultCheckInTime,
            row.DefaultCheckoutTime,
            row.EarlyCheckInAllowed,
            row.LateCheckoutAllowed,
            row.MinimumBookingNights,
            row.MaximumBookingNights,
            row.AdvanceBookingDays,
            row.SameDayBookingAllowed,
            row.AutoRoomAssignment,
            row.OverbookingAllowed,
            row.HousekeepingRequiredBeforeCheckIn,
            row.DefaultRoomStatusOnCheckout,
            row.Status,
            row.CreatedBy,
            row.CreatedOnUtc,
            row.ModifiedBy,
            row.ModifiedOnUtc
        }, JsonOptions);

    private static string? SerializeBookingPolicySettings(HotelBookingPolicySettings? row) =>
        row is null ? null : JsonSerializer.Serialize(new
        {
            row.Id,
            row.HotelId,
            row.IdProofRequired,
            row.IdProofRequiredAt,
            row.MinimumGuestAge,
            row.ChildrenAllowed,
            row.ChildAgeLimit,
            row.PetsAllowed,
            row.SmokingAllowed,
            row.UnmarriedCouplesAllowed,
            row.LocalIdAllowed,
            row.DefaultCancellationPolicyId,
            row.DefaultNoShowPolicyId,
            row.TermsAndConditions,
            row.PrivacyPolicyText,
            row.Status,
            row.CreatedBy,
            row.CreatedOnUtc,
            row.ModifiedBy,
            row.ModifiedOnUtc
        }, JsonOptions);

    private static string? SerializeBillingSettings(HotelBillingSettings? row) =>
        row is null ? null : JsonSerializer.Serialize(new
        {
            row.Id,
            row.HotelId,
            row.DefaultPaymentMethodId,
            row.TaxApplicable,
            row.DefaultTaxProfileId,
            row.AdvancePaymentRequired,
            row.DefaultAdvancePercentage,
            row.AllowPayAtHotel,
            row.AllowOnlinePayment,
            row.AllowPartialPayment,
            row.InvoiceFooterText,
            row.ReceiptFooterText,
            row.Status,
            row.CreatedBy,
            row.CreatedOnUtc,
            row.ModifiedBy,
            row.ModifiedOnUtc
        }, JsonOptions);

    private static string? ToCsv(IEnumerable<int>? values)
    {
        var ids = values?.Where(value => value > 0).Distinct().ToArray();
        return ids is { Length: > 0 } ? string.Join(",", ids) : null;
    }

    private static void AttachChildren(IReadOnlyList<Hotel> hotels, IReadOnlyList<HotelAddress> addresses, IReadOnlyList<HotelContact> contacts)
    {
        var byId = hotels.ToDictionary(hotel => hotel.HotelId);
        foreach (var address in addresses)
        {
            if (byId.TryGetValue(address.HotelId, out var hotel))
            {
                hotel.Addresses.Add(address);
                address.Hotel = hotel;
            }
        }

        foreach (var contact in contacts)
        {
            if (byId.TryGetValue(contact.HotelId, out var hotel))
            {
                hotel.Contacts.Add(contact);
                contact.Hotel = hotel;
            }
        }
    }

    private static object OperationalSettingsParameters(HotelOperationalSettings row) => new
    {
        row.Id,
        row.HotelId,
        row.DefaultCheckInTime,
        row.DefaultCheckoutTime,
        row.EarlyCheckInAllowed,
        row.LateCheckoutAllowed,
        row.MinimumBookingNights,
        row.MaximumBookingNights,
        row.AdvanceBookingDays,
        row.SameDayBookingAllowed,
        row.AutoRoomAssignment,
        row.OverbookingAllowed,
        row.HousekeepingRequiredBeforeCheckIn,
        row.DefaultRoomStatusOnCheckout,
        row.Status,
        row.CreatedBy,
        row.CreatedOnUtc,
        row.ModifiedBy,
        row.ModifiedOnUtc
    };

    private static object BookingPolicySettingsParameters(HotelBookingPolicySettings row) => new
    {
        row.Id,
        row.HotelId,
        row.IdProofRequired,
        row.IdProofRequiredAt,
        row.MinimumGuestAge,
        row.ChildrenAllowed,
        row.ChildAgeLimit,
        row.PetsAllowed,
        row.SmokingAllowed,
        row.UnmarriedCouplesAllowed,
        row.LocalIdAllowed,
        row.DefaultCancellationPolicyId,
        row.DefaultNoShowPolicyId,
        row.TermsAndConditions,
        row.PrivacyPolicyText,
        row.Status,
        row.CreatedBy,
        row.CreatedOnUtc,
        row.ModifiedBy,
        row.ModifiedOnUtc
    };

    private static HotelOperationalSettings ToEntity(OperationalSettingsRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        DefaultCheckInTime = row.DefaultCheckInTime,
        DefaultCheckoutTime = row.DefaultCheckoutTime,
        EarlyCheckInAllowed = row.EarlyCheckInAllowed,
        LateCheckoutAllowed = row.LateCheckoutAllowed,
        MinimumBookingNights = row.MinimumBookingNights,
        MaximumBookingNights = row.MaximumBookingNights,
        AdvanceBookingDays = row.AdvanceBookingDays,
        SameDayBookingAllowed = row.SameDayBookingAllowed,
        AutoRoomAssignment = row.AutoRoomAssignment,
        OverbookingAllowed = row.OverbookingAllowed,
        HousekeepingRequiredBeforeCheckIn = row.HousekeepingRequiredBeforeCheckIn,
        DefaultRoomStatusOnCheckout = row.DefaultRoomStatusOnCheckout,
        Status = row.Status,
        CreatedBy = row.CreatedBy,
        CreatedOnUtc = row.CreatedOnUtc,
        ModifiedBy = row.ModifiedBy,
        ModifiedOnUtc = row.ModifiedOnUtc,
        RowVersion = row.RowVersion,
        Hotel = new Hotel
        {
            HotelId = row.HotelId,
            HotelCode = row.HotelCode,
            Name = row.HotelName,
            Status = row.HotelStatus,
            IsDeleted = false
        }
    };

    private static HotelBookingPolicySettings ToEntity(BookingPolicySettingsRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        IdProofRequired = row.IdProofRequired,
        IdProofRequiredAt = row.IdProofRequiredAt,
        MinimumGuestAge = row.MinimumGuestAge,
        ChildrenAllowed = row.ChildrenAllowed,
        ChildAgeLimit = row.ChildAgeLimit,
        PetsAllowed = row.PetsAllowed,
        SmokingAllowed = row.SmokingAllowed,
        UnmarriedCouplesAllowed = row.UnmarriedCouplesAllowed,
        LocalIdAllowed = row.LocalIdAllowed,
        DefaultCancellationPolicyId = row.DefaultCancellationPolicyId,
        DefaultNoShowPolicyId = row.DefaultNoShowPolicyId,
        TermsAndConditions = row.TermsAndConditions,
        PrivacyPolicyText = row.PrivacyPolicyText,
        Status = row.Status,
        CreatedBy = row.CreatedBy,
        CreatedOnUtc = row.CreatedOnUtc,
        ModifiedBy = row.ModifiedBy,
        ModifiedOnUtc = row.ModifiedOnUtc,
        Hotel = new Hotel
        {
            HotelId = row.HotelId,
            HotelCode = row.HotelCode,
            Name = row.HotelName,
            Status = row.HotelStatus,
            IsDeleted = false
        }
    };

    private sealed class PolicyNameRow
    {
        public int Id { get; set; }
        public string PolicyName { get; set; } = string.Empty;
    }

    private sealed class OperationalSettingsRow
    {
        public Guid Id { get; set; }
        public Guid HotelId { get; set; }
        public string HotelCode { get; set; } = string.Empty;
        public string HotelName { get; set; } = string.Empty;
        public string HotelStatus { get; set; } = string.Empty;
        public TimeOnly DefaultCheckInTime { get; set; }
        public TimeOnly DefaultCheckoutTime { get; set; }
        public bool EarlyCheckInAllowed { get; set; }
        public bool LateCheckoutAllowed { get; set; }
        public int MinimumBookingNights { get; set; }
        public int? MaximumBookingNights { get; set; }
        public int? AdvanceBookingDays { get; set; }
        public bool SameDayBookingAllowed { get; set; }
        public bool AutoRoomAssignment { get; set; }
        public bool OverbookingAllowed { get; set; }
        public bool HousekeepingRequiredBeforeCheckIn { get; set; }
        public string DefaultRoomStatusOnCheckout { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public Guid? CreatedBy { get; set; }
        public DateTime CreatedOnUtc { get; set; }
        public Guid? ModifiedBy { get; set; }
        public DateTime? ModifiedOnUtc { get; set; }
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }

    private sealed class BookingPolicySettingsRow
    {
        public Guid Id { get; set; }
        public Guid HotelId { get; set; }
        public string HotelCode { get; set; } = string.Empty;
        public string HotelName { get; set; } = string.Empty;
        public string HotelStatus { get; set; } = string.Empty;
        public bool IdProofRequired { get; set; }
        public string IdProofRequiredAt { get; set; } = string.Empty;
        public int MinimumGuestAge { get; set; }
        public bool ChildrenAllowed { get; set; }
        public int? ChildAgeLimit { get; set; }
        public bool PetsAllowed { get; set; }
        public bool SmokingAllowed { get; set; }
        public bool UnmarriedCouplesAllowed { get; set; }
        public bool LocalIdAllowed { get; set; }
        public int? DefaultCancellationPolicyId { get; set; }
        public int? DefaultNoShowPolicyId { get; set; }
        public string? TermsAndConditions { get; set; }
        public string? PrivacyPolicyText { get; set; }
        public string Status { get; set; } = string.Empty;
        public Guid? CreatedBy { get; set; }
        public DateTime CreatedOnUtc { get; set; }
        public Guid? ModifiedBy { get; set; }
        public DateTime? ModifiedOnUtc { get; set; }
    }
}
