namespace AtithiSuite.Core.Interfaces;

public interface IMaintenanceRepository
{
    Task<MaintenanceRequestListResult> GetRequestsAsync(MaintenanceRequestListCommand command, CancellationToken cancellationToken = default);
    Task<MaintenanceRequestAccessRecord?> GetRequestAccessAsync(Guid requestId, CancellationToken cancellationToken = default);
    Task<MaintenanceRequestResult?> CreateRequestAsync(CreateMaintenanceRequestCommand command, CancellationToken cancellationToken = default);
    Task<MaintenanceRequestResult?> AssignRequestAsync(AssignMaintenanceRequestCommand command, CancellationToken cancellationToken = default);
    Task<MaintenanceRequestResult?> StartRequestAsync(MaintenanceRequestActionCommand command, CancellationToken cancellationToken = default);
    Task<MaintenanceRequestResult?> CompleteRequestAsync(MaintenanceRequestActionCommand command, CancellationToken cancellationToken = default);
    Task<MaintenanceRequestResult?> ReopenRequestAsync(MaintenanceRequestActionCommand command, CancellationToken cancellationToken = default);
    Task<MaintenanceRequestResult?> CancelRequestAsync(MaintenanceRequestActionCommand command, CancellationToken cancellationToken = default);
}

public sealed class MaintenanceRequestAccessRecord
{
    public Guid RequestId { get; set; }
    public Guid HotelId { get; set; }
    public Guid? AssignedTo { get; set; }
}

public sealed class MaintenanceRequestListCommand
{
    public Guid HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string? RoomNumber { get; set; }
    public string? IssueType { get; set; }
    public string? Priority { get; set; }
    public string? RequestStatus { get; set; }
    public Guid? AssignedTo { get; set; }
    public DateOnly? ReportedFrom { get; set; }
    public DateOnly? ReportedTo { get; set; }
    public DateTime? ExpectedCompletionBeforeUtc { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class MaintenanceRequestListResult
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<MaintenanceRequestResult> Items { get; set; } = Array.Empty<MaintenanceRequestResult>();
    public int TotalCount { get; set; }
}

public sealed class CreateMaintenanceRequestCommand
{
    public Guid HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public Guid RoomId { get; set; }
    public string IssueType { get; set; } = string.Empty;
    public string Priority { get; set; } = "Normal";
    public string Description { get; set; } = string.Empty;
    public Guid? AssignedTo { get; set; }
    public DateTime? ExpectedCompletionOnUtc { get; set; }
    public bool CreateRoomBlock { get; set; }
    public string? BlockType { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? Remarks { get; set; }
    public Guid ActorUserId { get; set; }
}

public sealed class AssignMaintenanceRequestCommand
{
    public Guid RequestId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public Guid AssignedTo { get; set; }
    public byte[]? RequestRowVersion { get; set; }
    public Guid ActorUserId { get; set; }
    public string? Remarks { get; set; }
}

public sealed class MaintenanceRequestActionCommand
{
    public Guid RequestId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public byte[]? RequestRowVersion { get; set; }
    public Guid ActorUserId { get; set; }
    public string? Remarks { get; set; }
    public string? ResolutionRemarks { get; set; }
}

public class MaintenanceRequestResult
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public Guid RoomId { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string IssueType { get; set; } = string.Empty;
    public string Priority { get; set; } = "Normal";
    public string Description { get; set; } = string.Empty;
    public Guid? ReportedBy { get; set; }
    public DateTime ReportedOnUtc { get; set; }
    public Guid? AssignedTo { get; set; }
    public string? AssignedStaffName { get; set; }
    public DateTime? StartedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }
    public DateTime? ExpectedCompletionOnUtc { get; set; }
    public string? ResolutionRemarks { get; set; }
    public string RequestStatus { get; set; } = "Open";
    public byte[] RowVersion { get; set; } = [];
    public RoomActionFlagsResult Actions { get; set; } = new();
}
