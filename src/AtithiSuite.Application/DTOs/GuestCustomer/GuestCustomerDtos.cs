namespace AtithiSuite.Application.DTOs.GuestCustomer;

public sealed class GuestCustomerListQuery
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public string? Search { get; set; }
    public string? Status { get; set; }
    public Guid? HotelId { get; set; }
    public string? CompanyName { get; set; }
    public string? CorporateCode { get; set; }
    public Guid? ContractRatePlanId { get; set; }
}

public sealed class GuestCustomerPagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int Size { get; set; }
    public int PageSize { get; set; }
}

public sealed class GuestCustomerErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string[]> Errors { get; set; } = new();
}

public sealed class GuestCustomerLookupDto
{
    public string Id { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public string? ParentId { get; set; }
}

public sealed class CustomerTypeDto
{
    public int Id { get; set; }
    public string CustomerTypeCode { get; set; } = string.Empty;
    public string CustomerTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertCustomerTypeRequest
{
    public string? CustomerTypeCode { get; set; }
    public string? CustomerTypeName { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string? Status { get; set; }
}

public sealed class GuestTypeDto
{
    public int Id { get; set; }
    public string GuestTypeCode { get; set; } = string.Empty;
    public string GuestTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertGuestTypeRequest
{
    public string? GuestTypeCode { get; set; }
    public string? GuestTypeName { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string? Status { get; set; }
}

public sealed class GuestCategoryDto
{
    public int Id { get; set; }
    public string GuestCategoryCode { get; set; } = string.Empty;
    public string GuestCategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertGuestCategoryRequest
{
    public string? GuestCategoryCode { get; set; }
    public string? GuestCategoryName { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string? Status { get; set; }
}

public sealed class DocumentTypeDto
{
    public int Id { get; set; }
    public string DocumentTypeCode { get; set; } = string.Empty;
    public string DocumentTypeName { get; set; } = string.Empty;
    public string? Country { get; set; }
    public bool IsMandatory { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertDocumentTypeRequest
{
    public string? DocumentTypeCode { get; set; }
    public string? DocumentTypeName { get; set; }
    public string? Country { get; set; }
    public bool IsMandatory { get; set; }
    public int DisplayOrder { get; set; }
    public string? Status { get; set; }
}

public sealed class CorporateCustomerDto
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string CorporateCode { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string? ContactPersonName { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string? BillingAddress { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    public decimal? CreditLimit { get; set; }
    public int? PaymentTermsDays { get; set; }
    public Guid? ContractRatePlanId { get; set; }
    public string? ContractRatePlanName { get; set; }
    public string Status { get; set; } = "Active";
    public string? Remarks { get; set; }
}

public sealed class UpsertCorporateCustomerRequest
{
    public Guid HotelId { get; set; }
    public string? CorporateCode { get; set; }
    public string? CompanyName { get; set; }
    public string? ContactPersonName { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string? BillingAddress { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    public decimal? CreditLimit { get; set; }
    public int? PaymentTermsDays { get; set; }
    public Guid? ContractRatePlanId { get; set; }
    public string? Status { get; set; }
    public string? Remarks { get; set; }
}
