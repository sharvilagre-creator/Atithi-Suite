namespace AtithiSuite.Application.DTOs.SourceChannels;

public sealed class TravelAgentDto
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string AgentCode { get; set; } = string.Empty;
    public string AgentName { get; set; } = string.Empty;
    public string AgentType { get; set; } = "TravelAgent";
    public string? ContactPersonName { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string? CommissionType { get; set; }
    public decimal? CommissionValue { get; set; }
    public int? PaymentTermsDays { get; set; }
    public string? ExternalAgentCode { get; set; }
    public string Status { get; set; } = "Active";
    public string? Remarks { get; set; }
}

public sealed class UpsertTravelAgentRequest
{
    public string? AgentCode { get; set; }
    public string? AgentName { get; set; }
    public string? AgentType { get; set; }
    public string? ContactPersonName { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string? CommissionType { get; set; }
    public decimal? CommissionValue { get; set; }
    public int? PaymentTermsDays { get; set; }
    public string? ExternalAgentCode { get; set; }
    public string? Status { get; set; }
    public string? Remarks { get; set; }
}
