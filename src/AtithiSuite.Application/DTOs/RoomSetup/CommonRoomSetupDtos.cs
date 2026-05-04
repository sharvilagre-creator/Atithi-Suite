namespace AtithiSuite.Application.DTOs.RoomSetup;

public sealed class RoomSetupListQuery
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 8;
    public string? Sort { get; set; }
    public string? Search { get; set; }
    public string? Status { get; set; }
}

public sealed class RoomSetupPagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int Size { get; set; }
    public int PageSize { get; set; }
}

public sealed class RoomSetupErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string[]> Errors { get; set; } = new();
}
