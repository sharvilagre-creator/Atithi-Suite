namespace AtithiSuite.Application.DTOs.Distribution;

public sealed class OtaPagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class OtaApiResponse<T>
{
    public bool Success { get; set; } = true;
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
}

public sealed class OtaErrorDto
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Field { get; set; }
}

public sealed class OtaLookupOptionDto
{
    public string Id { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

public class OtaListQueryDto
{
    public Guid? HotelId { get; set; }
    public Guid? ConnectionId { get; set; }
    public int? OtaChannelId { get; set; }
    public string? ChannelCode { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class OtaNeedsReviewResolutionRequest
{
    public string ResolutionAction { get; set; } = "MarkResolved";
    public Guid? BookingId { get; set; }
    public string? Note { get; set; }
}

public sealed class OtaErrorResolutionRequest
{
    public string ResolutionAction { get; set; } = "MarkResolved";
    public string? Note { get; set; }
}

public static class OtaStatuses
{
    public static readonly string[] Connection = ["Draft", "Testing", "Active", "Paused", "Disabled", "Failed"];
    public static readonly string[] Queue = ["Pending", "Processing", "Success", "Failed", "Cancelled", "Skipped"];
    public static readonly string[] Import = ["Received", "Processing", "Processed", "Duplicate", "NeedsReview", "Failed", "Ignored"];
    public static readonly string[] Review = ["Open", "InProgress", "Resolved", "Ignored"];
}
