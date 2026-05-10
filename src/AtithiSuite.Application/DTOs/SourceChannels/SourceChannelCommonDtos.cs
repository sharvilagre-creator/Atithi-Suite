namespace AtithiSuite.Application.DTOs.SourceChannels;

public sealed class SourceChannelListQuery
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public int? PageSize { get; set; }
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? SourceType { get; set; }
    public string? AgentType { get; set; }
    public string? Sort { get; set; }
}

public sealed class SourceChannelPagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int Size { get; set; }
    public int PageSize { get; set; }
}

public sealed class SourceChannelLookupDto
{
    public string Id { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

public sealed class SourceChannelLookupsDto
{
    public IReadOnlyList<string> SourceTypes { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> AgentTypes { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> CommissionTypes { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Statuses { get; set; } = Array.Empty<string>();
    public IReadOnlyList<SourceChannelLookupDto> Hotels { get; set; } = Array.Empty<SourceChannelLookupDto>();
}

public sealed class SourceChannelErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string[]> Errors { get; set; } = new();
}
