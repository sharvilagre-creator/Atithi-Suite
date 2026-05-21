namespace AtithiSuite.Application.DTOs.Communication;

public sealed class NotificationTemplateDto
{
    public Guid Id { get; set; }
    public Guid? HotelId { get; set; }
    public string? HotelName { get; set; }
    public string TemplateCode { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public string TemplateType { get; set; } = "BookingConfirmation";
    public string Channel { get; set; } = "Email";
    public string? Subject { get; set; }
    public string? SubjectTemplate
    {
        get => Subject;
        set => Subject = value;
    }
    public string Body { get; set; } = string.Empty;
    public string BodyTemplate
    {
        get => Body;
        set => Body = value ?? string.Empty;
    }
    public string[] AvailableVariables { get; set; } = [];
    public string? LanguageCode { get; set; }
    public bool IsHtml { get; set; }
    public bool IsDefault { get; set; }
    public string Status { get; set; } = "Active";
    public string? RowVersion { get; set; }
}

public sealed class UpsertNotificationTemplateRequest
{
    public Guid? HotelId { get; set; }
    public string? TemplateCode { get; set; }
    public string? TemplateName { get; set; }
    public string? TemplateType { get; set; }
    public string? Channel { get; set; }
    public string? Subject { get; set; }
    public string? SubjectTemplate
    {
        get => Subject;
        set => Subject = value;
    }
    public string? Body { get; set; }
    public string? BodyTemplate
    {
        get => Body;
        set => Body = value;
    }
    public string[]? AvailableVariables { get; set; }
    public string? LanguageCode { get; set; }
    public bool IsHtml { get; set; }
    public bool IsDefault { get; set; }
    public string? Status { get; set; }
    public string? RowVersion { get; set; }
}

public sealed class NotificationTemplateListQuery
{
    public int Page { get; set; } = 1;
    public int? PageSize { get; set; }
    public int Size { get; set; } = 20;
    public string? Search { get; set; }
    public string? TemplateType { get; set; }
    public string? Channel { get; set; }
    public string? Status { get; set; }
    public Guid? HotelId { get; set; }
    public string? Sort { get; set; }
}

public sealed class CommunicationPagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int Size { get; set; }
    public int PageSize { get; set; }
}

public sealed class CommunicationLookupsDto
{
    public IReadOnlyList<string> TemplateTypes { get; set; } = [];
    public IReadOnlyList<string> Channels { get; set; } = [];
    public IReadOnlyList<string> Statuses { get; set; } = [];
    public IReadOnlyList<string> ExampleVariables { get; set; } = [];
    public IReadOnlyList<CommunicationLookupDto> Hotels { get; set; } = [];
}

public sealed class CommunicationLookupDto
{
    public string Id { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public sealed class CommunicationErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string[]> Errors { get; set; } = [];
}
