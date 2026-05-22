using System.Text.Json;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IProductionReadinessService
{
    Task<Guid> RecordApiErrorAsync(ApiErrorLogRecord record, CancellationToken cancellationToken = default);
    Task<PagedResponse<ApiErrorLogDto>> ListApiErrorLogsAsync(ApiErrorLogListQuery query, CancellationToken cancellationToken = default);
    Task<ApiErrorLogDto?> GetApiErrorLogAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResponse<FailedNotificationDto>> ListFailedNotificationsAsync(FailedNotificationQuery query, CancellationToken cancellationToken = default);
    Task<SupportOperationResponse> RetryFailedNotificationAsync(Guid notificationId, Guid actorId, SupportOperationRequest request, CancellationToken cancellationToken = default);
    Task<PagedResponse<FailedPaymentDto>> ListFailedPaymentsAsync(FailedPaymentQuery query, CancellationToken cancellationToken = default);
    Task<SupportOperationResponse> RetryFailedPaymentAsync(Guid paymentId, Guid actorId, SupportOperationRequest request, CancellationToken cancellationToken = default);
    Task<SupportOperationResponse> RecordSupportOperationAsync(string operationType, Guid actorId, SupportOperationRequest request, CancellationToken cancellationToken = default);
    Task<PagedResponse<SupportOperationLogDto>> ListSupportOperationsAsync(SupportOperationListQueryDto query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReadinessChecklistRunDto>> ListReadinessChecklistRunsAsync(ReadinessChecklistRunQueryDto query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReadinessChecklistItemDto>> ListReadinessChecklistItemsAsync(Guid runId, CancellationToken cancellationToken = default);
    Task<ReadinessChecklistRunDto> CreateReadinessChecklistRunAsync(ReadinessChecklistCreateRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<ReadinessChecklistItemDto> UpdateReadinessChecklistItemAsync(Guid runId, Guid itemId, ReadinessChecklistItemUpdateRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<ReadinessChecklistRunDto> ApproveReadinessChecklistRunAsync(Guid runId, ReadinessChecklistApprovalRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class ProductionReadinessService : IProductionReadinessService
{
    private static readonly HashSet<string> AllowedSupportOperations = new(StringComparer.OrdinalIgnoreCase)
    {
        "retry-job",
        "resend-notification",
        "retry-failed-notification",
        "retry-failed-payment",
        "recalculate-inventory",
        "recalculate-folio",
        "unlock-user",
        "reset-user-password",
        "reopen-failed-booking"
    };

    private readonly IProductionReadinessRepository _repository;
    private readonly INotificationRepository? _notificationRepository;
    private readonly IBookingPaymentRepository? _bookingPaymentRepository;

    public ProductionReadinessService(
        IProductionReadinessRepository repository,
        INotificationRepository? notificationRepository = null,
        IBookingPaymentRepository? bookingPaymentRepository = null)
    {
        _repository = repository;
        _notificationRepository = notificationRepository;
        _bookingPaymentRepository = bookingPaymentRepository;
    }

    public Task<Guid> RecordApiErrorAsync(ApiErrorLogRecord record, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(record.TraceId))
        {
            throw new ProductionReadinessValidationException("Trace id is required.", Error("traceId", "Trace id is required."));
        }

        if (string.IsNullOrWhiteSpace(record.RequestPath))
        {
            throw new ProductionReadinessValidationException("Request path is required.", Error("requestPath", "Request path is required."));
        }

        return _repository.InsertApiErrorLogAsync(record, cancellationToken);
    }

    public async Task<PagedResponse<ApiErrorLogDto>> ListApiErrorLogsAsync(ApiErrorLogListQuery query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListApiErrorLogsAsync(new ApiErrorLogQuery
        {
            HotelId = query.HotelId,
            StatusCode = query.StatusCode,
            ErrorCode = Normalize(query.ErrorCode),
            TraceId = Normalize(query.TraceId),
            FromUtc = query.FromUtc,
            ToUtc = query.ToUtc,
            Path = Normalize(query.Path),
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new PagedResponse<ApiErrorLogDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<ApiErrorLogDto?> GetApiErrorLogAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            throw new ProductionReadinessValidationException("Error log id is required.", Error("id", "Error log id is required."));
        }

        var record = await _repository.GetApiErrorLogAsync(id, cancellationToken);
        return record is null ? null : Map(record);
    }

    public async Task<PagedResponse<FailedNotificationDto>> ListFailedNotificationsAsync(FailedNotificationQuery query, CancellationToken cancellationToken = default)
    {
        if (_notificationRepository is null)
        {
            return Empty<FailedNotificationDto>(query);
        }

        var page = NormalizePage(query.Page);
        var pageSize = NormalizePageSize(query.PageSize);
        var result = await _notificationRepository.GetQueueAsync(new NotificationQueueListCommand
        {
            HotelId = query.HotelId,
            Channel = Normalize(query.Channel),
            Recipient = Normalize(query.Recipient),
            QueueStatus = "Failed",
            Page = page,
            PageSize = pageSize
        }, cancellationToken);

        return new PagedResponse<FailedNotificationDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<SupportOperationResponse> RetryFailedNotificationAsync(Guid notificationId, Guid actorId, SupportOperationRequest request, CancellationToken cancellationToken = default)
    {
        EnsureActor(actorId);
        if (notificationId == Guid.Empty)
        {
            throw new ProductionReadinessValidationException("Notification id is required.", Error("notificationId", "Notification id is required."));
        }

        if (_notificationRepository is null)
        {
            return await RecordSupportOperationAsync("retry-failed-notification", actorId, request, cancellationToken);
        }

        var record = await _notificationRepository.RetryAsync(notificationId, actorId, Normalize(request.Reason), cancellationToken)
            ?? throw new ProductionReadinessNotFoundException("Failed notification was not found.");

        return await RecordCompletedSupportOperationAsync("retry-failed-notification", actorId, new SupportOperationRequest
        {
            HotelId = record.HotelId,
            EntityName = "NotificationQueue",
            EntityId = notificationId.ToString(),
            Reason = request.Reason,
            IdempotencyKey = request.IdempotencyKey
        }, "Notification queued for retry.", cancellationToken);
    }

    public async Task<PagedResponse<FailedPaymentDto>> ListFailedPaymentsAsync(FailedPaymentQuery query, CancellationToken cancellationToken = default)
    {
        if (_bookingPaymentRepository is null)
        {
            return Empty<FailedPaymentDto>(query);
        }

        if (!query.HotelId.HasValue || query.HotelId.Value == Guid.Empty)
        {
            throw new ProductionReadinessValidationException("Hotel id is required.", Error("hotelId", "Hotel id is required."));
        }
          
        var page = NormalizePage(query.Page);
        var pageSize = NormalizePageSize(query.PageSize);
        var result = await _bookingPaymentRepository.GetPaymentHistoryAsync(new PaymentHistoryCommand
        {
            HotelId = query.HotelId.Value,
            PaymentStatus = "Failed",
            DateFrom = query.DateFrom,
            DateTo = query.DateTo,
            Page = page,
            PageSize = pageSize
        }, cancellationToken);

        return new PagedResponse<FailedPaymentDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public Task<SupportOperationResponse> RetryFailedPaymentAsync(Guid paymentId, Guid actorId, SupportOperationRequest request, CancellationToken cancellationToken = default)
    {
        EnsureActor(actorId);
        if (paymentId == Guid.Empty)
        {
            throw new ProductionReadinessValidationException("Payment id is required.", Error("paymentId", "Payment id is required."));
        }

        return RecordCompletedSupportOperationAsync("retry-failed-payment", actorId, new SupportOperationRequest
        {
            HotelId = request.HotelId,
            EntityName = "BookingPayments",
            EntityId = paymentId.ToString(),
            Reason = request.Reason,
            IdempotencyKey = request.IdempotencyKey
        }, "Failed payment retry was recorded for operator review.", cancellationToken);
    }

    public async Task<SupportOperationResponse> RecordSupportOperationAsync(string operationType, Guid actorId, SupportOperationRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(operationType))
        {
            throw new ProductionReadinessValidationException("Operation type is required.", Error("operationType", "Operation type is required."));
        }

        EnsureActor(actorId);

        var normalizedOperation = operationType.Trim();
        if (!AllowedSupportOperations.Contains(normalizedOperation))
        {
            throw new ProductionReadinessValidationException("Support operation is not supported.", Error("operationType", "Support operation is not supported."));
        }

        var id = await _repository.InsertSupportOperationAsync(new SupportOperationLogRecord
        {
            OperationType = normalizedOperation,
            HotelId = request.HotelId,
            EntityName = Normalize(request.EntityName),
            EntityId = Normalize(request.EntityId),
            RequestedByUserId = actorId,
            Reason = Normalize(request.Reason),
            Status = "Requested"
        }, cancellationToken);

        return new SupportOperationResponse
        {
            OperationLogId = id,
            OperationType = normalizedOperation,
            Status = "Requested",
            Message = "Support operation was recorded."
        };
    }

    public async Task<PagedResponse<SupportOperationLogDto>> ListSupportOperationsAsync(SupportOperationListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListSupportOperationsAsync(new SupportOperationQuery
        {
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new PagedResponse<SupportOperationLogDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<IReadOnlyList<ReadinessChecklistRunDto>> ListReadinessChecklistRunsAsync(ReadinessChecklistRunQueryDto query, CancellationToken cancellationToken = default)
    {
        var records = await _repository.ListReadinessChecklistRunsAsync(new ReadinessChecklistRunQuery
        {
            EnvironmentName = Normalize(query.EnvironmentName),
            ChecklistType = Normalize(query.ChecklistType),
            Status = Normalize(query.Status)
        }, cancellationToken);
        return records.Select(Map).ToList();
    }

    public async Task<IReadOnlyList<ReadinessChecklistItemDto>> ListReadinessChecklistItemsAsync(Guid runId, CancellationToken cancellationToken = default)
    {
        if (runId == Guid.Empty)
        {
            throw new ProductionReadinessValidationException("Readiness checklist run id is required.", Error("runId", "Run id is required."));
        }

        var records = await _repository.ListReadinessChecklistItemsAsync(runId, cancellationToken);
        return records.Select(Map).ToList();
    }

    public async Task<ReadinessChecklistRunDto> CreateReadinessChecklistRunAsync(ReadinessChecklistCreateRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        EnsureActor(actorId);
        var environmentName = Normalize(request.EnvironmentName);
        var checklistType = Normalize(request.ChecklistType);
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(environmentName)) errors["environmentName"] = ["Environment is required."];
        if (string.IsNullOrWhiteSpace(checklistType)) errors["checklistType"] = ["Checklist type is required."];
        if (errors.Count > 0) throw new ProductionReadinessValidationException("Readiness checklist request is invalid.", errors);

        var record = await _repository.CreateReadinessChecklistRunAsync(new ReadinessChecklistCreateCommand
        {
            EnvironmentName = environmentName!,
            ChecklistType = checklistType!,
            StartedByUserId = actorId
        }, cancellationToken) ?? throw new ProductionReadinessNotFoundException("Readiness checklist run could not be created.");

        return Map(record);
    }

    public async Task<ReadinessChecklistItemDto> UpdateReadinessChecklistItemAsync(Guid runId, Guid itemId, ReadinessChecklistItemUpdateRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        EnsureActor(actorId);
        if (runId == Guid.Empty) throw new ProductionReadinessValidationException("Readiness checklist run id is required.", Error("runId", "Run id is required."));
        if (itemId == Guid.Empty) throw new ProductionReadinessValidationException("Readiness checklist item id is required.", Error("itemId", "Item id is required."));

        var status = Normalize(request.Status);
        if (string.IsNullOrWhiteSpace(status) || !ReadinessItemStatuses.Contains(status))
        {
            throw new ProductionReadinessValidationException("Checklist item status is not supported.", Error("status", "Status must be Pending, Passed, Failed, or Waived."));
        }

        if ((status.Equals("Passed", StringComparison.OrdinalIgnoreCase) || status.Equals("Waived", StringComparison.OrdinalIgnoreCase)) &&
            string.IsNullOrWhiteSpace(request.EvidenceUrl) &&
            string.IsNullOrWhiteSpace(request.Notes))
        {
            throw new ProductionReadinessValidationException("Checklist evidence or notes are required.", Error("evidence", "Evidence URL or notes are required."));
        }

        var record = await _repository.UpdateReadinessChecklistItemAsync(new ReadinessChecklistItemUpdateCommand
        {
            RunId = runId,
            ItemId = itemId,
            Status = status!,
            EvidenceUrl = Normalize(request.EvidenceUrl),
            Notes = Normalize(request.Notes),
            UpdatedByUserId = actorId
        }, cancellationToken) ?? throw new ProductionReadinessNotFoundException("Readiness checklist item was not found.");

        return Map(record);
    }

    public async Task<ReadinessChecklistRunDto> ApproveReadinessChecklistRunAsync(Guid runId, ReadinessChecklistApprovalRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        EnsureActor(actorId);
        if (runId == Guid.Empty)
        {
            throw new ProductionReadinessValidationException("Readiness checklist run id is required.", Error("runId", "Run id is required."));
        }

        var items = await _repository.ListReadinessChecklistItemsAsync(runId, cancellationToken);
        if (items.Count == 0 || items.Any(item => !ApprovedItemStatuses.Contains(item.Status)))
        {
            throw new ProductionReadinessValidationException("All readiness checklist items must be passed or waived before approval.", Error("status", "All items must be Passed or Waived."));
        }

        var record = await _repository.ApproveReadinessChecklistRunAsync(new ReadinessChecklistApprovalCommand
        {
            RunId = runId,
            ApprovedByUserId = actorId,
            Notes = Normalize(request.Notes)
        }, cancellationToken) ?? throw new ProductionReadinessNotFoundException("Readiness checklist run was not found.");

        return Map(record);
    }

    private static ApiErrorLogDto Map(ApiErrorLogRecord record) => new()
    {
        Id = record.Id,
        TraceId = record.TraceId,
        UserId = record.UserId,
        CustomerAccountId = record.CustomerAccountId,
        HotelId = record.HotelId,
        RequestPath = record.RequestPath,
        HttpMethod = record.HttpMethod,
        StatusCode = record.StatusCode,
        ElapsedMs = record.ElapsedMs,
        ErrorCode = record.ErrorCode,
        ErrorMessage = record.ErrorMessage,
        ExceptionType = record.ExceptionType,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static FailedNotificationDto Map(NotificationQueueRecord record) => new()
    {
        Id = record.Id,
        HotelId = record.HotelId,
        EventCode = record.EventCode,
        Channel = record.Channel,
        RecipientAddress = record.RecipientAddress,
        QueueStatus = record.QueueStatus,
        AttemptCount = record.AttemptCount,
        MaxAttempts = record.MaxAttempts,
        LastError = record.LastError,
        ScheduledOnUtc = record.ScheduledOnUtc,
        LastAttemptOnUtc = record.LastAttemptOnUtc
    };

    private static FailedPaymentDto Map(HotelPaymentHistoryRecord record) => new()
    {
        PaymentId = record.PaymentId,
        ReceiptNumber = record.ReceiptNumber,
        BookingNumber = record.BookingNumber,
        GuestName = record.GuestName,
        PaymentType = record.PaymentType,
        PaymentDirection = record.PaymentDirection,
        PaymentAmount = record.PaymentAmount,
        CurrencyCode = record.CurrencyCode,
        PaymentStatus = record.PaymentStatus,
        PaidOnUtc = record.PaidOnUtc,
        TransactionReference = record.TransactionReference
    };

    private static SupportOperationLogDto Map(SupportOperationLogRecord record) => new()
    {
        Id = record.Id,
        OperationType = record.OperationType,
        HotelId = record.HotelId,
        EntityName = record.EntityName,
        EntityId = record.EntityId,
        RequestedByUserId = record.RequestedByUserId,
        Reason = record.Reason,
        Status = record.Status,
        ResultJson = record.ResultJson,
        TraceId = record.TraceId,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static ReadinessChecklistRunDto Map(ReadinessChecklistRunRecord record) => new()
    {
        Id = record.Id,
        EnvironmentName = record.EnvironmentName,
        ChecklistType = record.ChecklistType,
        Status = record.Status,
        StartedByUserId = record.StartedByUserId,
        StartedOnUtc = record.StartedOnUtc,
        CompletedOnUtc = record.CompletedOnUtc,
        ApprovedByUserId = record.ApprovedByUserId,
        ApprovedOnUtc = record.ApprovedOnUtc
    };

    private static ReadinessChecklistItemDto Map(ReadinessChecklistItemRecord record) => new()
    {
        Id = record.Id,
        RunId = record.RunId,
        Code = record.Code,
        Title = record.Title,
        Category = record.Category,
        Status = record.Status,
        EvidenceUrl = record.EvidenceUrl,
        Notes = record.Notes,
        UpdatedOnUtc = record.UpdatedOnUtc
    };

    private async Task<SupportOperationResponse> RecordCompletedSupportOperationAsync(
        string operationType,
        Guid actorId,
        SupportOperationRequest request,
        string message,
        CancellationToken cancellationToken)
    {
        var id = await _repository.InsertSupportOperationAsync(new SupportOperationLogRecord
        {
            OperationType = operationType,
            HotelId = request.HotelId,
            EntityName = Normalize(request.EntityName),
            EntityId = Normalize(request.EntityId),
            RequestedByUserId = actorId,
            Reason = Normalize(request.Reason),
            Status = "Succeeded",
            ResultJson = JsonSerializer.Serialize(new { message })
        }, cancellationToken);

        return new SupportOperationResponse
        {
            OperationLogId = id,
            OperationType = operationType,
            Status = "Succeeded",
            Message = message
        };
    }

    private static void EnsureActor(Guid actorId)
    {
        if (actorId == Guid.Empty)
        {
            throw new ProductionReadinessValidationException("Actor is required.", Error("actorId", "Actor is required."));
        }
    }

    private static PagedResponse<T> Empty<T>(PagedQueryDto query) => new()
    {
        Items = [],
        TotalCount = 0,
        PageNumber = NormalizePage(query.Page),
        PageSize = NormalizePageSize(query.PageSize)
    };

    private static Dictionary<string, string[]> Error(string field, string message) => new() { [field] = [message] };
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;
    private static readonly HashSet<string> ReadinessItemStatuses = new(StringComparer.OrdinalIgnoreCase) { "Pending", "Passed", "Failed", "Waived" };
    private static readonly HashSet<string> ApprovedItemStatuses = new(StringComparer.OrdinalIgnoreCase) { "Passed", "Waived" };
}

public sealed class ProductionReadinessValidationException : Exception
{
    public ProductionReadinessValidationException(string message, IDictionary<string, string[]> errors) : base(message) => Errors = errors;
    public IDictionary<string, string[]> Errors { get; }
}
