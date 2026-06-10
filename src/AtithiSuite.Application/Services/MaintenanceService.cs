using AtithiSuite.Application.DTOs.Housekeeping;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IMaintenanceService
{
    Task<MaintenanceRequestListResponse> GetRequestsAsync(Guid hotelId, MaintenanceRequestListQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<MaintenanceRequestDto>> CreateRequestAsync(CreateMaintenanceRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<MaintenanceRequestDto>> AssignRequestAsync(Guid requestId, AssignMaintenanceRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<MaintenanceRequestDto>> StartRequestAsync(Guid requestId, MaintenanceActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<MaintenanceRequestDto>> CompleteRequestAsync(Guid requestId, MaintenanceActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<MaintenanceRequestDto>> ReopenRequestAsync(Guid requestId, MaintenanceActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<MaintenanceRequestDto>> CancelRequestAsync(Guid requestId, MaintenanceActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class MaintenanceService : IMaintenanceService
{
    private static readonly HashSet<string> Priorities = new(StringComparer.OrdinalIgnoreCase)
    {
        "Low", "Normal", "High", "Urgent"
    };

    private static readonly HashSet<string> RequestStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Open", "Assigned", "InProgress", "Completed", "Cancelled", "Reopened"
    };

    private readonly IMaintenanceRepository _repository;
    private readonly IIdentityAccessRepository _identityRepository;
    private readonly ILogger<MaintenanceService> _logger;
    private readonly IReportLabelLocalizationService _labels;
    private readonly INotificationEventPublisher? _notificationPublisher;

    public MaintenanceService(
        IMaintenanceRepository repository,
        IIdentityAccessRepository identityRepository,
        ILogger<MaintenanceService> logger,
        IReportLabelLocalizationService? labels = null,
        INotificationEventPublisher? notificationPublisher = null)
    {
        _repository = repository;
        _identityRepository = identityRepository;
        _logger = logger;
        _labels = labels ?? new ReportLabelLocalizationService();
        _notificationPublisher = notificationPublisher;
    }

    public async Task<MaintenanceRequestListResponse> GetRequestsAsync(Guid hotelId, MaintenanceRequestListQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        HousekeepingService.ValidateOptional("priority", query.Priority, Priorities, errors);
        HousekeepingService.ValidateOptional("requestStatus", query.RequestStatus, RequestStatuses, errors);
        HousekeepingService.ThrowIfInvalid("Maintenance request query is invalid.", errors);

        await EnsureHotelAccessAsync(actorId, hotelId, cancellationToken);

        var pageNumber = HousekeepingService.Page(query.PageNumber);
        var pageSize = HousekeepingService.PageSize(query.PageSize);
        var result = await _repository.GetRequestsAsync(new MaintenanceRequestListCommand
        {
            HotelId = hotelId,
            LanguageCode = HousekeepingService.CurrentLanguageCode(),
            RoomNumber = HousekeepingService.NormalizeOptional(query.RoomNumber),
            IssueType = HousekeepingService.NormalizeOptional(query.IssueType),
            Priority = HousekeepingService.NormalizeOptional(query.Priority),
            RequestStatus = HousekeepingService.NormalizeOptional(query.RequestStatus),
            AssignedTo = query.AssignedTo,
            ReportedFrom = query.ReportedFrom,
            ReportedTo = query.ReportedTo,
            PageNumber = pageNumber,
            PageSize = pageSize
        }, cancellationToken);

        return new MaintenanceRequestListResponse
        {
            HotelId = result.HotelId,
            Items = result.Items.Select(MapRequest).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<HousekeepingApiResponse<MaintenanceRequestDto>> CreateRequestAsync(CreateMaintenanceRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.HotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        if (request.RoomId == Guid.Empty) errors["roomId"] = ["Room is required."];
        if (string.IsNullOrWhiteSpace(request.IssueType)) errors["issueType"] = ["Issue type is required."];
        if (string.IsNullOrWhiteSpace(request.Description)) errors["description"] = ["Description is required."];
        HousekeepingService.ValidateRequired("priority", request.Priority, Priorities, errors);
        if (request.CreateRoomBlock)
        {
            if (string.IsNullOrWhiteSpace(request.BlockType)) errors["blockType"] = ["Block type is required when blocking the room."];
            if (!request.FromDate.HasValue) errors["fromDate"] = ["From date is required when blocking the room."];
            if (!request.ToDate.HasValue) errors["toDate"] = ["To date is required when blocking the room."];
            if (request.FromDate.HasValue && request.ToDate.HasValue && request.ToDate.Value <= request.FromDate.Value)
            {
                errors["toDate"] = ["To date must be after from date."];
            }
        }

        HousekeepingService.ThrowIfInvalid("Maintenance request is invalid.", errors);

        await EnsureHotelAccessAsync(actorId, request.HotelId, cancellationToken);

        var result = await _repository.CreateRequestAsync(new CreateMaintenanceRequestCommand
        {
            HotelId = request.HotelId,
            LanguageCode = HousekeepingService.CurrentLanguageCode(),
            RoomId = request.RoomId,
            IssueType = HousekeepingService.Normalize(request.IssueType),
            Priority = HousekeepingService.Normalize(request.Priority, "Normal"),
            Description = HousekeepingService.Normalize(request.Description),
            AssignedTo = request.AssignedTo,
            ExpectedCompletionOnUtc = request.ExpectedCompletionOnUtc,
            CreateRoomBlock = request.CreateRoomBlock,
            BlockType = HousekeepingService.NormalizeOptional(request.BlockType),
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            Remarks = HousekeepingService.NormalizeOptional(request.Remarks),
            ActorUserId = actorId
        }, cancellationToken);

        await PublishRequestNotificationAsync(result, actorId, "MAINTENANCE_REQUEST_CREATED", cancellationToken);
        return CreatedOrNotFound(result, _labels.Message("maintenance.created", "Maintenance request created."));
    }

    public async Task<HousekeepingApiResponse<MaintenanceRequestDto>> AssignRequestAsync(Guid requestId, AssignMaintenanceRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = ValidateRequestId(requestId);
        if (request.AssignedTo == Guid.Empty) errors["assignedTo"] = ["Assigned technician is required."];
        var rowVersion = HousekeepingService.DecodeRowVersion(request.RequestRowVersion, "requestRowVersion", errors, required: false);
        HousekeepingService.ThrowIfInvalid("Maintenance assignment request is invalid.", errors);

        await EnsureRequestAccessAsync(requestId, actorId, cancellationToken);

        var result = await _repository.AssignRequestAsync(new AssignMaintenanceRequestCommand
        {
            RequestId = requestId,
            LanguageCode = HousekeepingService.CurrentLanguageCode(),
            AssignedTo = request.AssignedTo,
            RequestRowVersion = rowVersion,
            ActorUserId = actorId,
            Remarks = HousekeepingService.NormalizeOptional(request.Remarks)
        }, cancellationToken);

        await PublishRequestNotificationAsync(result, actorId, "MAINTENANCE_REQUEST_CREATED", cancellationToken);
        return CreatedOrNotFound(result, _labels.Message("maintenance.assigned", "Maintenance request assigned."));
    }

    public Task<HousekeepingApiResponse<MaintenanceRequestDto>> StartRequestAsync(Guid requestId, MaintenanceActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunActionAsync(requestId, request, actorId, _labels.Message("maintenance.started", "Maintenance work started."), _repository.StartRequestAsync, cancellationToken);

    public Task<HousekeepingApiResponse<MaintenanceRequestDto>> CompleteRequestAsync(Guid requestId, MaintenanceActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunActionAsync(requestId, request, actorId, _labels.Message("maintenance.completed", "Maintenance work completed."), _repository.CompleteRequestAsync, cancellationToken);

    public Task<HousekeepingApiResponse<MaintenanceRequestDto>> ReopenRequestAsync(Guid requestId, MaintenanceActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunActionAsync(requestId, request, actorId, _labels.Message("maintenance.reopened", "Maintenance request reopened."), _repository.ReopenRequestAsync, cancellationToken);

    public Task<HousekeepingApiResponse<MaintenanceRequestDto>> CancelRequestAsync(Guid requestId, MaintenanceActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunActionAsync(requestId, request, actorId, _labels.Message("maintenance.cancelled", "Maintenance request cancelled."), _repository.CancelRequestAsync, cancellationToken);

    private async Task<HousekeepingApiResponse<MaintenanceRequestDto>> RunActionAsync(
        Guid requestId,
        MaintenanceActionRequest request,
        Guid actorId,
        string message,
        Func<MaintenanceRequestActionCommand, CancellationToken, Task<MaintenanceRequestResult?>> action,
        CancellationToken cancellationToken)
    {
        var errors = ValidateRequestId(requestId);
        var rowVersion = HousekeepingService.DecodeRowVersion(request.RequestRowVersion, "requestRowVersion", errors, required: false);
        HousekeepingService.ThrowIfInvalid("Maintenance action request is invalid.", errors);

        await EnsureRequestAccessAsync(requestId, actorId, cancellationToken);

        var result = await action(new MaintenanceRequestActionCommand
        {
            RequestId = requestId,
            LanguageCode = HousekeepingService.CurrentLanguageCode(),
            RequestRowVersion = rowVersion,
            ActorUserId = actorId,
            Remarks = HousekeepingService.NormalizeOptional(request.Remarks),
            ResolutionRemarks = HousekeepingService.NormalizeOptional(request.ResolutionRemarks)
        }, cancellationToken);

        return CreatedOrNotFound(result, message);
    }

    private async Task EnsureRequestAccessAsync(Guid requestId, Guid actorId, CancellationToken cancellationToken)
    {
        var access = await _repository.GetRequestAccessAsync(requestId, cancellationToken)
            ?? throw new HousekeepingNotFoundException("Maintenance request was not found.");
        await EnsureHotelAccessAsync(actorId, access.HotelId, cancellationToken);
    }

    private async Task EnsureHotelAccessAsync(Guid actorId, Guid hotelId, CancellationToken cancellationToken)
    {
        if (actorId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("A signed-in user is required.");
        }

        var context = await _identityRepository.GetContextAsync(actorId, cancellationToken)
            ?? throw new UnauthorizedAccessException("A signed-in user is required.");
        if (context.Roles.Any(role => role.RoleCode.Equals("SUPER_ADMIN", StringComparison.OrdinalIgnoreCase))) return;
        if (await _identityRepository.HasHotelAccessAsync(actorId, hotelId, cancellationToken)) return;

        throw new UnauthorizedAccessException("You do not have access to this hotel.");
    }

    private async Task PublishRequestNotificationAsync(MaintenanceRequestResult? result, Guid actorId, string eventCode, CancellationToken cancellationToken)
    {
        if (_notificationPublisher is null || result?.AssignedTo is null)
        {
            return;
        }

        var urgent = result.Priority.Equals("Urgent", StringComparison.OrdinalIgnoreCase);
        await _notificationPublisher.PublishAsync(new NotificationEventPayload
        {
            EventCode = urgent ? "URGENT_MAINTENANCE" : eventCode,
            HotelId = result.HotelId,
            Channel = "InApp",
            RecipientType = "User",
            RecipientUserId = result.AssignedTo.Value,
            RecipientName = result.AssignedStaffName,
            Subject = urgent ? "Urgent maintenance" : "Maintenance request created",
            Body = $"Maintenance request {result.RequestNumber} needs attention.",
            RelatedEntityType = "MaintenanceRequest",
            RelatedEntityId = result.Id,
            Priority = result.Priority,
            Severity = urgent ? "Critical" : "Warning",
            DeepLink = $"/admin/maintenance/requests/{result.Id:D}",
            ActorId = actorId == Guid.Empty ? null : actorId,
            IdempotencyKey = $"{eventCode}:{result.Id:N}:{result.AssignedTo.Value:N}".ToLowerInvariant(),
            Variables = new Dictionary<string, string?>
            {
                ["RequestNumber"] = result.RequestNumber,
                ["LocationName"] = result.RoomNumber
            }
        }, cancellationToken);
    }

    private HousekeepingApiResponse<MaintenanceRequestDto> CreatedOrNotFound(MaintenanceRequestResult? result, string message)
    {
        if (result is null)
        {
            throw new HousekeepingNotFoundException("Maintenance request was not found.");
        }

        _logger.LogInformation("Maintenance request {RequestId} changed to {Status}", result.Id, result.RequestStatus);
        return new HousekeepingApiResponse<MaintenanceRequestDto> { Message = message, Data = MapRequest(result) };
    }

    private static Dictionary<string, string[]> ValidateRequestId(Guid requestId) =>
        requestId == Guid.Empty ? HousekeepingService.Error("requestId", "Maintenance request is required.") : new Dictionary<string, string[]>();

    private static MaintenanceRequestDto MapRequest(MaintenanceRequestResult request) => new()
    {
        Id = request.Id,
        HotelId = request.HotelId,
        RoomId = request.RoomId,
        RequestNumber = request.RequestNumber,
        RoomNumber = request.RoomNumber,
        RoomTypeName = request.RoomTypeName,
        IssueType = request.IssueType,
        Priority = request.Priority,
        Description = request.Description,
        ReportedBy = request.ReportedBy,
        ReportedOnUtc = request.ReportedOnUtc,
        AssignedTo = request.AssignedTo,
        AssignedStaffName = request.AssignedStaffName,
        StartedOnUtc = request.StartedOnUtc,
        CompletedOnUtc = request.CompletedOnUtc,
        ExpectedCompletionOnUtc = request.ExpectedCompletionOnUtc,
        ResolutionRemarks = request.ResolutionRemarks,
        RequestStatus = request.RequestStatus,
        RowVersion = HousekeepingService.EncodeRowVersion(request.RowVersion),
        Actions = HousekeepingService.MapActions(request.Actions)
    };
}
