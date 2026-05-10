namespace AtithiSuite.Core.Entities;

public class CustomerType
{
    public int Id { get; set; }
    public string CustomerTypeCode { get; set; } = string.Empty;
    public string CustomerTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
}

public class GuestType
{
    public int Id { get; set; }
    public string GuestTypeCode { get; set; } = string.Empty;
    public string GuestTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
}

public class GuestCategory
{
    public int Id { get; set; }
    public string GuestCategoryCode { get; set; } = string.Empty;
    public string GuestCategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
}

public class DocumentType
{
    public int Id { get; set; }
    public string DocumentTypeCode { get; set; } = string.Empty;
    public string DocumentTypeName { get; set; } = string.Empty;
    public string? Country { get; set; }
    public bool IsMandatory { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
}

public class CorporateCustomer
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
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
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public string? Remarks { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Hotel Hotel { get; set; } = null!;
    public RatePlan? ContractRatePlan { get; set; }
}
