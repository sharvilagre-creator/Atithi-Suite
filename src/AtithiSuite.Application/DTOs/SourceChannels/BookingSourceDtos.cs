namespace AtithiSuite.Application.DTOs.SourceChannels;

public sealed class BookingSourceDto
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
}

public sealed class UpsertBookingSourceRequest
{
    public string? BookingSourceCode { get; set; }
    public string? BookingSourceName { get; set; }
    public string? SourceType { get; set; }
    public bool CommissionApplicable { get; set; }
    public string? DefaultCommissionType { get; set; }
    public decimal? DefaultCommissionValue { get; set; }
    public string? ExternalSourceCode { get; set; }
    public int DisplayOrder { get; set; }
    public string? Status { get; set; }
}
