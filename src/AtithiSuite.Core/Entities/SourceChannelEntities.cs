namespace AtithiSuite.Core.Entities;

public class BookingSource
{
    public int Id { get; set; }
    public string BookingSourceCode { get; set; } = string.Empty;
    public string BookingSourceName { get; set; } = string.Empty;
    public string SourceType { get; set; } = "Direct";
    public bool CommissionApplicable { get; set; }
    public string? DefaultCommissionType { get; set; }
    public decimal? DefaultCommissionValue { get; set; }
    public string? ExternalSourceCode { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
}

public class TravelAgent
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string AgentCode { get; set; } = string.Empty;
    public string AgentName { get; set; } = string.Empty;
    public string AgentType { get; set; } = "TravelAgent";
    public string? ContactPersonName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? BillingAddress { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    public string? CommissionType { get; set; }
    public decimal? CommissionValue { get; set; }
    public int? PaymentTermsDays { get; set; }
    public string? ExternalAgentCode { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public string? Remarks { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Hotel Hotel { get; set; } = null!;
}
