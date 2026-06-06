using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IGuestCustomerRepository
{
    Task<IReadOnlyList<Hotel>> ListHotelsAsync(GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GuestCustomerLookupRow>> ListRatePlansAsync(Guid? hotelId, GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> HotelExistsAsync(Guid hotelId, GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> RatePlanExistsAsync(Guid hotelId, Guid ratePlanId, GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default);

    Task<GuestCustomerRepositoryPagedResult<GuestCustomerSimpleMasterRow>> ListSimpleMastersAsync(GuestCustomerSimpleMasterListQuery query, CancellationToken cancellationToken = default);
    Task<GuestCustomerSimpleMasterRow?> GetSimpleMasterAsync(string masterType, int id, CancellationToken cancellationToken = default);
    Task<bool> SimpleMasterCodeExistsAsync(string masterType, string code, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<int> CreateSimpleMasterAsync(GuestCustomerSimpleMasterRow row, CancellationToken cancellationToken = default);
    Task<bool> UpdateSimpleMasterAsync(GuestCustomerSimpleMasterRow row, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteSimpleMasterAsync(string masterType, int id, CancellationToken cancellationToken = default);

    Task<GuestCustomerRepositoryPagedResult<CorporateCustomerRepositoryRow>> ListCorporateCustomersAsync(GuestCustomerCorporateCustomerListQuery query, CancellationToken cancellationToken = default);
    Task<CorporateCustomerRepositoryRow?> GetCorporateCustomerAsync(Guid id, GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> CorporateCustomerCodeExistsAsync(Guid hotelId, string code, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task CreateCorporateCustomerAsync(CorporateCustomer corporateCustomer, CancellationToken cancellationToken = default);
    Task<bool> UpdateCorporateCustomerAsync(CorporateCustomer corporateCustomer, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteCorporateCustomerAsync(Guid id, DateTime modifiedOnUtc, GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default);
}

public sealed record GuestCustomerAccessScope(
    Guid? CurrentUserId,
    bool CanViewAll,
    IReadOnlyCollection<Guid>? HotelAccessIds);

public sealed record GuestCustomerSimpleMasterListQuery(
    string MasterType,
    string? Search,
    string? Status,
    int Page,
    int Size);

public sealed record GuestCustomerCorporateCustomerListQuery(
    Guid? HotelId,
    Guid? ContractRatePlanId,
    string? CompanyName,
    string? CorporateCode,
    string? Search,
    string? Status,
    int Page,
    int Size,
    GuestCustomerAccessScope AccessScope);

public sealed record GuestCustomerRepositoryPagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount);

public sealed class GuestCustomerLookupRow
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

public sealed class GuestCustomerSimpleMasterRow
{
    public string MasterType { get; set; } = string.Empty;
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Country { get; set; }
    public bool IsMandatory { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
}

public sealed class CorporateCustomerRepositoryRow
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string CorporateCode { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string? ContactPersonName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? BillingAddress { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    public decimal? CreditLimit { get; set; }
    public int? PaymentTermsDays { get; set; }
    public Guid? ContractRatePlanId { get; set; }
    public string? ContractRatePlanName { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public string? Remarks { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
