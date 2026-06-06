using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemoryGuestCustomerRepository : IGuestCustomerRepository
{
    private readonly TestDataStore _store;

    public InMemoryGuestCustomerRepository(TestDataStore store) => _store = store;

    public Task<IReadOnlyList<Hotel>> ListHotelsAsync(GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Hotel>>(AccessibleHotels(accessScope).OrderBy(row => row.Name).ToList());

    public Task<IReadOnlyList<GuestCustomerLookupRow>> ListRatePlansAsync(Guid? hotelId, GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        IReadOnlyList<GuestCustomerLookupRow> rows = _store.RatePlans
            .Where(row => !row.IsDeleted && hotelIds.Contains(row.HotelId))
            .Where(row => !hotelId.HasValue || row.HotelId == hotelId.Value)
            .OrderBy(row => row.RatePlanName)
            .Select(row => new GuestCustomerLookupRow
            {
                Id = row.Id,
                HotelId = row.HotelId,
                Code = row.RatePlanCode,
                Name = row.RatePlanName,
                Status = row.Status
            })
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<bool> HotelExistsAsync(Guid hotelId, GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default) =>
        Task.FromResult(AccessibleHotels(accessScope).Any(row => row.HotelId == hotelId));

    public Task<bool> RatePlanExistsAsync(Guid hotelId, Guid ratePlanId, GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default) =>
        Task.FromResult(AccessibleHotels(accessScope).Any(row => row.HotelId == hotelId) &&
            _store.RatePlans.Any(row => row.HotelId == hotelId && row.Id == ratePlanId && !row.IsDeleted));

    public Task<GuestCustomerRepositoryPagedResult<GuestCustomerSimpleMasterRow>> ListSimpleMastersAsync(GuestCustomerSimpleMasterListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = SimpleMasters(query.MasterType)
            .Where(row => !row.IsDeleted)
            .Where(row => string.IsNullOrWhiteSpace(query.Status) || Same(row.Status, query.Status))
            .Where(row => MatchesSearch(query.Search, row.Code, row.Name, row.Description, row.Country))
            .OrderBy(row => row.DisplayOrder)
            .ThenBy(row => row.Name)
            .ToList();
        return Task.FromResult(Paged(rows, query.Page, query.Size));
    }

    public Task<GuestCustomerSimpleMasterRow?> GetSimpleMasterAsync(string masterType, int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(SimpleMasters(masterType).FirstOrDefault(row => row.Id == id && !row.IsDeleted));

    public Task<bool> SimpleMasterCodeExistsAsync(string masterType, string code, int? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(SimpleMasters(masterType).Any(row => !row.IsDeleted && Same(row.Code, code) && row.Id != excludeId));

    public Task<int> CreateSimpleMasterAsync(GuestCustomerSimpleMasterRow row, CancellationToken cancellationToken = default)
    {
        row.Id = NextInt(SimpleMasters(row.MasterType).Select(item => item.Id));
        AddSimpleMaster(row);
        return Task.FromResult(row.Id);
    }

    public Task<bool> UpdateSimpleMasterAsync(GuestCustomerSimpleMasterRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(SimpleMasters(row.MasterType).Any(item => item.Id == row.Id && !item.IsDeleted));

    public Task<bool> SoftDeleteSimpleMasterAsync(string masterType, int id, CancellationToken cancellationToken = default)
    {
        var row = SimpleMasters(masterType).FirstOrDefault(item => item.Id == id && !item.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.Status = "Inactive";
        return Task.FromResult(true);
    }

    public Task<GuestCustomerRepositoryPagedResult<CorporateCustomerRepositoryRow>> ListCorporateCustomersAsync(GuestCustomerCorporateCustomerListQuery query, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(query.AccessScope).Select(row => row.HotelId).ToHashSet();
        var rows = _store.CorporateCustomers
            .Where(row => hotelIds.Contains(row.HotelId) && !row.IsDeleted)
            .Where(row => !query.HotelId.HasValue || row.HotelId == query.HotelId.Value)
            .Where(row => !query.ContractRatePlanId.HasValue || row.ContractRatePlanId == query.ContractRatePlanId.Value)
            .Where(row => string.IsNullOrWhiteSpace(query.CompanyName) || row.CompanyName.Contains(query.CompanyName, StringComparison.OrdinalIgnoreCase))
            .Where(row => string.IsNullOrWhiteSpace(query.CorporateCode) || row.CorporateCode.Contains(query.CorporateCode, StringComparison.OrdinalIgnoreCase))
            .Where(row => string.IsNullOrWhiteSpace(query.Status) || Same(row.Status, query.Status))
            .Where(row => MatchesSearch(query.Search, row.CorporateCode, row.CompanyName, row.ContactPersonName, row.Email))
            .OrderBy(row => row.CompanyName)
            .Select(ToCorporateRow)
            .ToList();
        return Task.FromResult(Paged(rows, query.Page, query.Size));
    }

    public Task<CorporateCustomerRepositoryRow?> GetCorporateCustomerAsync(Guid id, GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        var row = _store.CorporateCustomers.FirstOrDefault(item => item.Id == id && hotelIds.Contains(item.HotelId) && !item.IsDeleted);
        return Task.FromResult(row is null ? null : ToCorporateRow(row));
    }

    public Task<bool> CorporateCustomerCodeExistsAsync(Guid hotelId, string code, Guid? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.CorporateCustomers.Any(row => row.HotelId == hotelId && !row.IsDeleted && Same(row.CorporateCode, code) && row.Id != excludeId));

    public Task CreateCorporateCustomerAsync(CorporateCustomer corporateCustomer, CancellationToken cancellationToken = default)
    {
        _store.CorporateCustomers.Add(corporateCustomer);
        return Task.CompletedTask;
    }

    public Task<bool> UpdateCorporateCustomerAsync(CorporateCustomer corporateCustomer, CancellationToken cancellationToken = default)
    {
        var row = _store.CorporateCustomers.FirstOrDefault(item => item.Id == corporateCustomer.Id && !item.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.HotelId = corporateCustomer.HotelId;
        row.CorporateCode = corporateCustomer.CorporateCode;
        row.CompanyName = corporateCustomer.CompanyName;
        row.Status = corporateCustomer.Status;
        row.ModifiedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    public Task<bool> SoftDeleteCorporateCustomerAsync(Guid id, DateTime modifiedOnUtc, GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        var row = _store.CorporateCustomers.FirstOrDefault(item => item.Id == id && hotelIds.Contains(item.HotelId) && !item.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.Status = "Inactive";
        row.ModifiedOnUtc = modifiedOnUtc;
        return Task.FromResult(true);
    }

    private IEnumerable<Hotel> AccessibleHotels(GuestCustomerAccessScope accessScope)
    {
        var hotels = _store.Hotels.Where(row => !row.IsDeleted);
        if (accessScope.CanViewAll) return hotels;
        var accessIds = accessScope.HotelAccessIds?.ToHashSet() ?? [];
        return hotels.Where(row =>
            accessIds.Contains(row.HotelId) ||
            (accessScope.CurrentUserId.HasValue && row.OwnerId == accessScope.CurrentUserId.Value) ||
            _store.HotelStaffAssignments.Any(assignment =>
                accessScope.CurrentUserId.HasValue &&
                assignment.UserId == accessScope.CurrentUserId.Value &&
                assignment.HotelId == row.HotelId &&
                assignment.CanAccessHotel &&
                Same(assignment.Status, "Active")));
    }

    private CorporateCustomerRepositoryRow ToCorporateRow(CorporateCustomer row)
    {
        var hotel = _store.Hotels.FirstOrDefault(item => item.HotelId == row.HotelId);
        var ratePlan = row.ContractRatePlanId.HasValue
            ? _store.RatePlans.FirstOrDefault(item => item.Id == row.ContractRatePlanId.Value)
            : null;
        return new CorporateCustomerRepositoryRow
        {
            Id = row.Id,
            HotelId = row.HotelId,
            HotelName = hotel?.Name ?? string.Empty,
            CorporateCode = row.CorporateCode,
            CompanyName = row.CompanyName,
            ContactPersonName = row.ContactPersonName,
            Email = row.Email,
            Phone = row.Phone,
            BillingAddress = row.BillingAddress,
            TaxRegistrationNumber = row.TaxRegistrationNumber,
            CreditLimit = row.CreditLimit,
            PaymentTermsDays = row.PaymentTermsDays,
            ContractRatePlanId = row.ContractRatePlanId,
            ContractRatePlanName = ratePlan?.RatePlanName,
            Status = row.Status,
            CreatedBy = row.CreatedBy,
            CreatedOnUtc = row.CreatedOnUtc,
            ModifiedBy = row.ModifiedBy,
            ModifiedOnUtc = row.ModifiedOnUtc,
            IsDeleted = row.IsDeleted,
            Remarks = row.Remarks,
            RowVersion = row.RowVersion
        };
    }

    private IEnumerable<GuestCustomerSimpleMasterRow> SimpleMasters(string masterType)
    {
        if (Same(masterType, "CustomerType"))
        {
            return _store.CustomerTypes.Select(row => new GuestCustomerSimpleMasterRow { MasterType = "CustomerType", Id = row.Id, Code = row.CustomerTypeCode, Name = row.CustomerTypeName, Description = row.Description, DisplayOrder = row.DisplayOrder, Status = row.Status, CreatedOnUtc = row.CreatedOnUtc, IsDeleted = row.IsDeleted });
        }

        if (Same(masterType, "GuestType"))
        {
            return _store.GuestTypes.Select(row => new GuestCustomerSimpleMasterRow { MasterType = "GuestType", Id = row.Id, Code = row.GuestTypeCode, Name = row.GuestTypeName, Description = row.Description, DisplayOrder = row.DisplayOrder, Status = row.Status, CreatedOnUtc = row.CreatedOnUtc, IsDeleted = row.IsDeleted });
        }

        if (Same(masterType, "GuestCategory"))
        {
            return _store.GuestCategories.Select(row => new GuestCustomerSimpleMasterRow { MasterType = "GuestCategory", Id = row.Id, Code = row.GuestCategoryCode, Name = row.GuestCategoryName, Description = row.Description, DisplayOrder = row.DisplayOrder, Status = row.Status, CreatedOnUtc = row.CreatedOnUtc, IsDeleted = row.IsDeleted });
        }

        return _store.DocumentTypes.Select(row => new GuestCustomerSimpleMasterRow { MasterType = "DocumentType", Id = row.Id, Code = row.DocumentTypeCode, Name = row.DocumentTypeName, Country = row.Country, IsMandatory = row.IsMandatory, DisplayOrder = row.DisplayOrder, Status = row.Status, CreatedOnUtc = row.CreatedOnUtc, IsDeleted = row.IsDeleted });
    }

    private void AddSimpleMaster(GuestCustomerSimpleMasterRow row)
    {
        if (Same(row.MasterType, "CustomerType"))
        {
            _store.CustomerTypes.Add(new CustomerType { Id = row.Id, CustomerTypeCode = row.Code, CustomerTypeName = row.Name, Description = row.Description, DisplayOrder = row.DisplayOrder, Status = row.Status, CreatedOnUtc = row.CreatedOnUtc });
            return;
        }

        if (Same(row.MasterType, "GuestType"))
        {
            _store.GuestTypes.Add(new GuestType { Id = row.Id, GuestTypeCode = row.Code, GuestTypeName = row.Name, Description = row.Description, DisplayOrder = row.DisplayOrder, Status = row.Status, CreatedOnUtc = row.CreatedOnUtc });
            return;
        }

        if (Same(row.MasterType, "GuestCategory"))
        {
            _store.GuestCategories.Add(new GuestCategory { Id = row.Id, GuestCategoryCode = row.Code, GuestCategoryName = row.Name, Description = row.Description, DisplayOrder = row.DisplayOrder, Status = row.Status, CreatedOnUtc = row.CreatedOnUtc });
            return;
        }

        _store.DocumentTypes.Add(new DocumentType { Id = row.Id, DocumentTypeCode = row.Code, DocumentTypeName = row.Name, Country = row.Country, IsMandatory = row.IsMandatory, DisplayOrder = row.DisplayOrder, Status = row.Status, CreatedOnUtc = row.CreatedOnUtc });
    }

    private static GuestCustomerRepositoryPagedResult<T> Paged<T>(IReadOnlyList<T> rows, int page, int size) =>
        new(rows.Skip((Math.Max(1, page) - 1) * Math.Clamp(size <= 0 ? 20 : size, 1, 100)).Take(Math.Clamp(size <= 0 ? 20 : size, 1, 100)).ToList(), rows.Count);

    private static int NextInt(IEnumerable<int> values) =>
        values.DefaultIfEmpty(0).Max() + 1;

    private static bool MatchesSearch(string? search, params string?[] values)
    {
        if (string.IsNullOrWhiteSpace(search)) return true;
        var term = search.Trim();
        return values.Any(value => value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true);
    }

    private static bool Same(string? left, string? right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
