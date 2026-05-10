namespace AtithiSuite.Core.Entities;

public class NotificationTemplate
{
    public Guid Id { get; set; }
    public Guid? HotelId { get; set; }
    public string TemplateCode { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public string TemplateType { get; set; } = "BookingConfirmation";
    public string Channel { get; set; } = "Email";
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    public string? VariablesJson { get; set; }
    public string? LanguageCode { get; set; }
    public bool IsDefault { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Hotel? Hotel { get; set; }
}
