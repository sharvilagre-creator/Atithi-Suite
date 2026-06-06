using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaConnectionHealthService
{
    Task<OtaPagedResult<OtaConnectionHealthSnapshotDto>> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaConnectionHealthSnapshotDto?> GetLatestAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaMonitoringDashboardDto> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default);
    Task<OtaConnectionHealthSnapshotDto?> CaptureAsync(Guid connectionId, CancellationToken cancellationToken = default);
}

public sealed class OtaConnectionHealthService : IOtaConnectionHealthService
{
    private readonly IOtaRepository _repository;

    public OtaConnectionHealthService(IOtaRepository repository) => _repository = repository;

    public async Task<OtaPagedResult<OtaConnectionHealthSnapshotDto>> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListConnectionHealthSnapshotsAsync(new OtaConnectionHealthQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.ConnectionId,
            OtaChannelId = query.OtaChannelId,
            ChannelCode = Normalize(query.ChannelCode),
            HealthStatus = Normalize(query.Status),
            Search = Normalize(query.Search),
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaConnectionHealthSnapshotDto> { Items = result.Items.Select(Map).ToList(), TotalCount = result.TotalCount, Page = result.PageNumber, PageSize = result.PageSize };
    }

    public async Task<OtaConnectionHealthSnapshotDto?> GetLatestAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var snapshot = await _repository.GetLatestConnectionHealthSnapshotAsync(connectionId, cancellationToken);
        if (snapshot is not null)
        {
            return Map(snapshot);
        }

        return await CaptureAsync(connectionId, cancellationToken);
    }

    public async Task<OtaMonitoringDashboardDto> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default)
    {
        var record = await _repository.GetMonitoringDashboardAsync(hotelId, cancellationToken);
        return new OtaMonitoringDashboardDto
        {
            TotalConnections = record.TotalConnections,
            HealthyConnections = record.HealthyConnections,
            DegradedConnections = record.DegradedConnections,
            DownConnections = record.DownConnections,
            OpenAlerts = record.OpenAlerts,
            CriticalAlerts = record.CriticalAlerts,
            FailedSyncCount = record.FailedSyncCount,
            PendingSyncCount = record.PendingSyncCount,
            LastCapturedOnUtc = record.LastCapturedOnUtc
        };
    }

    public async Task<OtaConnectionHealthSnapshotDto?> CaptureAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return null;
        }

        var mapping = await _repository.GetMappingCompletenessAsync(connectionId, cancellationToken);
        var failed = await _repository.ListSyncQueueAsync(new OtaSyncQueueQuery { OtaConnectionId = connectionId, QueueStatus = "Failed", PageNumber = 1, PageSize = 10 }, cancellationToken);
        var pending = await _repository.ListSyncQueueAsync(new OtaSyncQueueQuery { OtaConnectionId = connectionId, QueueStatus = "Pending", PageNumber = 1, PageSize = 10 }, cancellationToken);
        var needsReview = await _repository.ListNeedsReviewAsync(new OtaNeedsReviewQuery { OtaConnectionId = connectionId, ReviewStatus = "Open", PageNumber = 1, PageSize = 10 }, cancellationToken);
        var errors = await _repository.ListErrorsAsync(new OtaErrorQuery { OtaConnectionId = connectionId, IsResolved = false, PageNumber = 1, PageSize = 10 }, cancellationToken);
        var reconciliation = await _repository.ListReconciliationRunsAsync(new OtaReconciliationQuery { OtaConnectionId = connectionId, RunStatus = "Mismatch", PageNumber = 1, PageSize = 10 }, cancellationToken);
        var paymentIssues = connection.ChannelCode.Equals("GO_MMT", StringComparison.OrdinalIgnoreCase)
            ? await _repository.ListGoMmtSettlementsAsync(new GoMmtSettlementQuery { OtaConnectionId = connectionId, SettlementStatus = "Failed", PageNumber = 1, PageSize = 10 }, cancellationToken)
            : new PagedResult<GoMmtSettlementRecord>();
        var invoiceIssues = connection.ChannelCode.Equals("GO_MMT", StringComparison.OrdinalIgnoreCase)
            ? await _repository.ListGoMmtInvoiceUploadsAsync(new GoMmtInvoiceUploadQuery { OtaConnectionId = connectionId, UploadStatus = "Failed", PageNumber = 1, PageSize = 10 }, cancellationToken)
            : new PagedResult<GoMmtInvoiceUploadRecord>();

        var credentialStatus = CredentialStatus(connection);
        var health = connection.Status switch
        {
            "Disabled" => "Disabled",
            "Paused" or "Suspended" => "Suspended",
            _ when credentialStatus is "Missing" or "Expired" || !mapping.IsComplete => "NotConfigured",
            _ when failed.TotalCount > 0 || errors.TotalCount > 0 => "Error",
            _ when pending.TotalCount > 0 || needsReview.TotalCount > 0 || reconciliation.TotalCount > 0 || paymentIssues.TotalCount > 0 || invoiceIssues.TotalCount > 0 => "Warning",
            _ => "Healthy"
        };

        if (credentialStatus is "Missing" or "Expired")
        {
            await EnsureOpenAlertAsync(connection, "Credential", credentialStatus == "Expired" ? "Critical" : "Warning", "OTA credentials need attention", $"Credential status is {credentialStatus}.", "OtaHotelConnection", connectionId, cancellationToken);
        }

        if (!mapping.IsComplete)
        {
            await EnsureOpenAlertAsync(connection, "Mapping", "Warning", "OTA mappings are incomplete", "Active room and rate mappings are required.", "OtaMapping", connectionId, cancellationToken);
        }

        if (failed.TotalCount > 0)
        {
            await EnsureOpenAlertAsync(connection, "Sync", "Critical", "OTA sync failures detected", $"{failed.TotalCount} failed OTA sync item(s) require action.", "OtaSyncQueue", failed.Items.FirstOrDefault()?.OtaSyncQueueId, cancellationToken);
        }

        if (needsReview.TotalCount > 0)
        {
            await EnsureOpenAlertAsync(connection, "Import", "Warning", "OTA imports need review", $"{needsReview.TotalCount} reservation import item(s) need review.", "OtaNeedsReview", needsReview.Items.FirstOrDefault()?.NeedsReviewItemId, cancellationToken);
        }

        if (reconciliation.TotalCount > 0)
        {
            await EnsureOpenAlertAsync(connection, "Reconciliation", "Warning", "OTA reconciliation mismatches detected", $"{reconciliation.TotalCount} reconciliation run(s) have mismatches.", "OtaReconciliationRun", reconciliation.Items.FirstOrDefault()?.OtaReconciliationRunId, cancellationToken);
        }

        if (paymentIssues.TotalCount > 0)
        {
            await EnsureOpenAlertAsync(connection, "Payment", "Warning", "OTA payment settlement issue detected", $"{paymentIssues.TotalCount} settlement record(s) need action.", "OtaSettlementRecord", paymentIssues.Items.FirstOrDefault()?.OtaSettlementRecordId, cancellationToken);
        }

        if (invoiceIssues.TotalCount > 0)
        {
            await EnsureOpenAlertAsync(connection, "Invoice", "Warning", "OTA GST invoice upload issue detected", $"{invoiceIssues.TotalCount} invoice upload record(s) need action.", "OtaInvoiceUploadRecord", invoiceIssues.Items.FirstOrDefault()?.OtaInvoiceUploadRecordId, cancellationToken);
        }

        foreach (var error in errors.Items)
        {
            var alertType = ClassifyErrorAlert(error);
            await EnsureOpenAlertAsync(connection, alertType, error.Severity.Equals("Critical", StringComparison.OrdinalIgnoreCase) ? "Critical" : "Warning", "OTA operational error detected", error.ErrorMessage, error.RelatedEntityType ?? "OtaErrorLog", error.RelatedEntityId ?? error.OtaErrorLogId, cancellationToken);
        }

        var openAlerts = await _repository.ListOperationalAlertsAsync(new OtaOperationalAlertQuery { OtaConnectionId = connectionId, PageNumber = 1, PageSize = 200 }, cancellationToken);
        var alertCount = openAlerts.Items.Count(item => item.AlertStatus is "Open" or "Acknowledged" or "Escalated");

        var snapshot = await _repository.CreateConnectionHealthSnapshotAsync(new CreateOtaConnectionHealthSnapshotCommand
        {
            OtaConnectionId = connection.OtaConnectionId,
            HotelId = connection.HotelId,
            OtaChannelId = connection.OtaChannelId,
            HealthStatus = health,
            CredentialStatus = credentialStatus,
            MappingStatus = mapping.IsComplete ? "Complete" : "Incomplete",
            AriStatus = connection.IsAriSyncEnabled ? "Enabled" : "Disabled",
            BookingImportStatus = connection.IsReservationImportEnabled ? "Enabled" : "Disabled",
            AlertCount = alertCount,
            FailedSyncCount = failed.TotalCount,
            PendingSyncCount = pending.TotalCount,
            NeedsReviewCount = needsReview.TotalCount,
            LastSuccessfulSyncOnUtc = connection.LastSuccessfulSyncOnUtc,
            LastSuccessfulImportOnUtc = connection.LastSuccessfulImportOnUtc,
            LastFailureOnUtc = errors.Items.FirstOrDefault()?.CreatedOnUtc,
            LatestErrorCode = errors.Items.FirstOrDefault()?.ErrorCode,
            LatestErrorMessage = errors.Items.FirstOrDefault()?.ErrorMessage
        }, cancellationToken);

        return Map(snapshot);
    }

    private async Task EnsureOpenAlertAsync(
        OtaHotelConnectionRecord connection,
        string alertType,
        string severity,
        string title,
        string message,
        string relatedEntityType,
        Guid? relatedEntityId,
        CancellationToken cancellationToken)
    {
        var existing = await _repository.ListOperationalAlertsAsync(new OtaOperationalAlertQuery
        {
            OtaConnectionId = connection.OtaConnectionId,
            AlertType = alertType,
            PageNumber = 1,
            PageSize = 200
        }, cancellationToken);
        var match = existing.Items.FirstOrDefault(item =>
            item.AlertStatus is "Open" or "Acknowledged" or "Escalated" &&
            item.AlertType.Equals(alertType, StringComparison.OrdinalIgnoreCase) &&
            item.RelatedEntityType == relatedEntityType &&
            item.RelatedEntityId == relatedEntityId);

        await _repository.UpsertOperationalAlertAsync(new UpsertOtaOperationalAlertCommand
        {
            OtaOperationalAlertId = match?.OtaOperationalAlertId,
            OtaConnectionId = connection.OtaConnectionId,
            HotelId = connection.HotelId,
            OtaChannelId = connection.OtaChannelId,
            AlertType = alertType,
            Severity = severity,
            AlertStatus = match?.AlertStatus ?? "Open",
            Title = title,
            Message = message,
            RelatedEntityType = relatedEntityType,
            RelatedEntityId = relatedEntityId
        }, cancellationToken);
    }

    private static string CredentialStatus(OtaHotelConnectionRecord connection)
    {
        if (string.IsNullOrWhiteSpace(connection.CredentialReference))
        {
            return "Missing";
        }

        return connection.AccessTokenExpiresOnUtc.HasValue && connection.AccessTokenExpiresOnUtc.Value <= DateTime.UtcNow ? "Expired" : "Configured";
    }

    private static string ClassifyErrorAlert(OtaErrorLogRecord error)
    {
        var text = $"{error.ErrorSource} {error.ErrorCode} {error.ErrorMessage}";
        if (text.Contains("webhook", StringComparison.OrdinalIgnoreCase)) return "Webhook";
        if (text.Contains("duplicate", StringComparison.OrdinalIgnoreCase)) return "Duplicate";
        if (text.Contains("payment", StringComparison.OrdinalIgnoreCase) || text.Contains("settlement", StringComparison.OrdinalIgnoreCase)) return "Payment";
        if (text.Contains("invoice", StringComparison.OrdinalIgnoreCase) || text.Contains("gst", StringComparison.OrdinalIgnoreCase)) return "Invoice";
        if (text.Contains("reconciliation", StringComparison.OrdinalIgnoreCase) || text.Contains("mismatch", StringComparison.OrdinalIgnoreCase)) return "Reconciliation";
        if (text.Contains("import", StringComparison.OrdinalIgnoreCase) || text.Contains("booking", StringComparison.OrdinalIgnoreCase)) return "Import";
        if (text.Contains("sync", StringComparison.OrdinalIgnoreCase) || text.Contains("ari", StringComparison.OrdinalIgnoreCase)) return "Sync";
        return "Operational";
    }

    private static OtaConnectionHealthSnapshotDto Map(OtaConnectionHealthSnapshotRecord record) => new()
    {
        OtaConnectionHealthSnapshotId = record.OtaConnectionHealthSnapshotId,
        OtaConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        OtaChannelId = record.OtaChannelId,
        ChannelCode = record.ChannelCode,
        ChannelName = record.ChannelName,
        ConnectionName = record.ConnectionName,
        HealthStatus = record.HealthStatus,
        CredentialStatus = record.CredentialStatus,
        MappingStatus = record.MappingStatus,
        AriStatus = record.AriStatus,
        BookingImportStatus = record.BookingImportStatus,
        AlertCount = record.AlertCount,
        FailedSyncCount = record.FailedSyncCount,
        PendingSyncCount = record.PendingSyncCount,
        NeedsReviewCount = record.NeedsReviewCount,
        LastSuccessfulSyncOnUtc = record.LastSuccessfulSyncOnUtc,
        LastSuccessfulImportOnUtc = record.LastSuccessfulImportOnUtc,
        LastFailureOnUtc = record.LastFailureOnUtc,
        LatestErrorCode = record.LatestErrorCode,
        LatestErrorMessage = record.LatestErrorMessage,
        CapturedOnUtc = record.CapturedOnUtc
    };

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;
}

public interface IOtaOperationalAlertService
{
    Task<OtaPagedResult<OtaOperationalAlertDto>> ListAlertsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaOperationalAlertDto>> AcknowledgeAsync(Guid alertId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaOperationalAlertDto>> ResolveAsync(Guid alertId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaOperationalAlertDto>> IgnoreAsync(Guid alertId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaOperationalAlertDto>> EscalateAsync(Guid alertId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class OtaOperationalAlertService : IOtaOperationalAlertService
{
    private readonly IOtaRepository _repository;

    public OtaOperationalAlertService(IOtaRepository repository) => _repository = repository;

    public async Task<OtaPagedResult<OtaOperationalAlertDto>> ListAlertsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListOperationalAlertsAsync(new OtaOperationalAlertQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.ConnectionId,
            OtaChannelId = query.OtaChannelId,
            ChannelCode = Normalize(query.ChannelCode),
            AlertStatus = Normalize(query.Status),
            Search = Normalize(query.Search),
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaOperationalAlertDto> { Items = result.Items.Select(Map).ToList(), TotalCount = result.TotalCount, Page = result.PageNumber, PageSize = result.PageSize };
    }

    public Task<OtaApiResponse<OtaOperationalAlertDto>> AcknowledgeAsync(Guid alertId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        UpdateAsync(alertId, "Acknowledged", request.Note, actorId, cancellationToken);

    public Task<OtaApiResponse<OtaOperationalAlertDto>> ResolveAsync(Guid alertId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        UpdateAsync(alertId, "Resolved", request.Note, actorId, cancellationToken);

    public Task<OtaApiResponse<OtaOperationalAlertDto>> IgnoreAsync(Guid alertId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        UpdateAsync(alertId, "Dismissed", request.Note, actorId, cancellationToken);

    public Task<OtaApiResponse<OtaOperationalAlertDto>> EscalateAsync(Guid alertId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        UpdateAsync(alertId, "Escalated", request.Note, actorId, cancellationToken);

    private async Task<OtaApiResponse<OtaOperationalAlertDto>> UpdateAsync(Guid alertId, string status, string? note, Guid actorId, CancellationToken cancellationToken)
    {
        var updated = await _repository.UpdateOperationalAlertStatusAsync(new UpdateOtaOperationalAlertStatusCommand
        {
            OtaOperationalAlertId = alertId,
            AlertStatus = status,
            ResolutionNote = Normalize(note),
            ActorId = actorId
        }, cancellationToken);

        return updated is null
            ? new OtaApiResponse<OtaOperationalAlertDto> { Success = false, Message = "OTA operational alert was not found. (OTA_ALERT_NOT_FOUND)" }
            : new OtaApiResponse<OtaOperationalAlertDto> { Success = true, Message = $"OTA alert {status.ToLowerInvariant()}.", Data = Map(updated) };
    }

    private static OtaOperationalAlertDto Map(OtaOperationalAlertRecord record) => new()
    {
        OtaOperationalAlertId = record.OtaOperationalAlertId,
        OtaConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        OtaChannelId = record.OtaChannelId,
        ChannelCode = record.ChannelCode,
        AlertType = record.AlertType,
        Severity = record.Severity,
        AlertStatus = record.AlertStatus,
        Title = record.Title,
        Message = record.Message,
        RelatedEntityType = record.RelatedEntityType,
        RelatedEntityId = record.RelatedEntityId,
        CreatedOnUtc = record.CreatedOnUtc,
        AcknowledgedBy = record.AcknowledgedBy,
        AcknowledgedOnUtc = record.AcknowledgedOnUtc,
        ResolvedBy = record.ResolvedBy,
        ResolvedOnUtc = record.ResolvedOnUtc,
        ResolutionNote = record.ResolutionNote
    };

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;
}

public interface IOtaSupportActionService
{
    Task<OtaApiResponse<OtaSupportActionResultDto>> TestConnectionAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSupportActionResultDto>> QueueFullAriRefreshAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSupportActionResultDto>> RetryFailedSyncsAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSupportActionResultDto>> RunReconciliationAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSupportActionResultDto>> RefreshTokenAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSupportActionResultDto>> RetryBookingImportAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSupportActionResultDto>> RetryCancellationImportAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSupportActionResultDto>> RetryModificationAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSupportActionResultDto>> LinkBookingAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSupportActionResultDto>> MarkIssueResolvedAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSupportActionResultDto>> IgnoreIssueAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class OtaSupportActionService : IOtaSupportActionService
{
    private readonly IOtaRepository _repository;
    private readonly IOtaConnectionService _connectionService;
    private readonly IOtaAriSyncService _ariSyncService;
    private readonly IOtaReconciliationService _reconciliationService;
    private readonly IAgodaIntegrationService? _agodaService;
    private readonly IGoMmtIntegrationService? _goMmtService;

    public OtaSupportActionService(
        IOtaRepository repository,
        IOtaConnectionService connectionService,
        IOtaAriSyncService ariSyncService,
        IOtaReconciliationService reconciliationService,
        IAgodaIntegrationService? agodaService = null,
        IGoMmtIntegrationService? goMmtService = null)
    {
        _repository = repository;
        _connectionService = connectionService;
        _ariSyncService = ariSyncService;
        _reconciliationService = reconciliationService;
        _agodaService = agodaService;
        _goMmtService = goMmtService;
    }

    public async Task<OtaApiResponse<OtaSupportActionResultDto>> TestConnectionAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return Failure("OTA connection was not found.", "OTA_CONNECTION_NOT_FOUND");
        }

        var action = await StartAsync(connection, "TestConnection", request, actorId, cancellationToken);
        var test = await _connectionService.TestConnectionAsync(connectionId, cancellationToken);
        return await FinishAsync(action, test.Success, test.Message, test, cancellationToken);
    }

    public async Task<OtaApiResponse<OtaSupportActionResultDto>> QueueFullAriRefreshAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return Failure("OTA connection was not found.", "OTA_CONNECTION_NOT_FOUND");
        }

        var action = await StartAsync(connection, "FullAriRefresh", request, actorId, cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var response = await _ariSyncService.QueueFullRefreshAsync(connectionId, new OtaAriFullRefreshRequest
        {
            HotelId = connection.HotelId,
            SyncTypes = request.SyncTypes.Count == 0 ? ["FullAri"] : request.SyncTypes,
            FromDate = request.FromDate ?? today,
            ToDate = request.ToDate ?? today.AddDays(30),
            Reason = request.Reason
        }, actorId, cancellationToken);

        return await FinishAsync(action, response.Success, response.Message, response.Data, cancellationToken);
    }

    public async Task<OtaApiResponse<OtaSupportActionResultDto>> RetryFailedSyncsAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return Failure("OTA connection was not found.", "OTA_CONNECTION_NOT_FOUND");
        }

        var action = await StartAsync(connection, "RetryFailedSyncs", request, actorId, cancellationToken);
        var failed = await _repository.ListSyncQueueAsync(new OtaSyncQueueQuery { OtaConnectionId = connectionId, QueueStatus = "Failed", PageNumber = 1, PageSize = 50 }, cancellationToken);
        var retried = 0;
        foreach (var item in failed.Items)
        {
            var retry = await _ariSyncService.RetryQueueItemAsync(item.OtaSyncQueueId, actorId, cancellationToken);
            if (retry.Success)
            {
                retried++;
            }
        }

        return await FinishAsync(action, true, $"{retried} failed OTA sync item(s) requeued.", new { RetriedCount = retried, FailedCount = failed.TotalCount }, cancellationToken);
    }

    public async Task<OtaApiResponse<OtaSupportActionResultDto>> RunReconciliationAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return Failure("OTA connection was not found.", "OTA_CONNECTION_NOT_FOUND");
        }

        var action = await StartAsync(connection, "RunReconciliation", request, actorId, cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var response = await _reconciliationService.CreateRunAsync(new OtaReconciliationRunRequest
        {
            HotelId = connection.HotelId,
            OtaConnectionId = connectionId,
            RunType = "BookingReference",
            FromDate = request.FromDate ?? today.AddDays(-7),
            ToDate = request.ToDate ?? today
        }, actorId, cancellationToken);

        return await FinishAsync(action, response.Success, response.Message, response.Data, cancellationToken);
    }

    public async Task<OtaApiResponse<OtaSupportActionResultDto>> RefreshTokenAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return Failure("OTA connection was not found.", "OTA_CONNECTION_NOT_FOUND");
        }

        var action = await StartAsync(connection, "RefreshToken", request, actorId, cancellationToken);
        if (connection.ChannelCode.Equals("AGODA", StringComparison.OrdinalIgnoreCase) && _agodaService is not null)
        {
            var result = await _agodaService.RefreshTokenAsync(connectionId, new AgodaTokenRefreshRequest { ForceRefresh = true, Reason = request.Reason }, actorId, cancellationToken);
            return await FinishAsync(action, result.Success, result.Message, result.Data, cancellationToken);
        }

        if (connection.ChannelCode.Equals("GO_MMT", StringComparison.OrdinalIgnoreCase) && _goMmtService is not null)
        {
            var result = await _goMmtService.ValidateTokenAsync(connectionId, new GoMmtTokenValidationRequest { ForceRefresh = true, Reason = request.Reason }, actorId, cancellationToken);
            return await FinishAsync(action, result.Success, result.Message, result.Data, cancellationToken);
        }

        return await FinishAsync(action, false, "Token refresh is not configured for this OTA channel.", new { connection.ChannelCode }, cancellationToken);
    }

    public Task<OtaApiResponse<OtaSupportActionResultDto>> RetryBookingImportAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunIssueActionAsync(connectionId, "RetryBookingImport", request, actorId, async (connection, action, ct) =>
        {
            var importId = request.ReservationImportId ?? request.RelatedEntityId;
            if (importId.HasValue)
            {
                await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
                {
                    OtaReservationImportId = importId.Value,
                    ImportStatus = "Received"
                }, ct);
            }

            return await FinishAsync(action, true, "Booking import retry recorded.", new { importId, request.ExternalReservationId }, ct);
        }, cancellationToken);

    public Task<OtaApiResponse<OtaSupportActionResultDto>> RetryCancellationImportAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunIssueActionAsync(connectionId, "RetryCancellationImport", request, actorId, async (connection, action, ct) =>
        {
            var importId = request.ReservationImportId ?? request.RelatedEntityId;
            if (importId.HasValue)
            {
                await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
                {
                    OtaReservationImportId = importId.Value,
                    ImportStatus = "Received"
                }, ct);
            }

            return await FinishAsync(action, true, "Cancellation import retry recorded.", new { importId, request.ExternalReservationId }, ct);
        }, cancellationToken);

    public Task<OtaApiResponse<OtaSupportActionResultDto>> RetryModificationAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunIssueActionAsync(connectionId, "RetryModification", request, actorId, async (connection, action, ct) =>
        {
            var reviewId = request.RelatedEntityId;
            if (reviewId.HasValue)
            {
                await _repository.MarkModificationReviewAsync(new MarkOtaModificationReviewCommand
                {
                    OtaModificationReviewId = reviewId.Value,
                    ReviewStatus = "Received",
                    ReviewRemarks = request.Note ?? request.Reason,
                    ReviewedBy = actorId
                }, ct);
            }

            return await FinishAsync(action, true, "Modification retry recorded.", new { reviewId }, ct);
        }, cancellationToken);

    public Task<OtaApiResponse<OtaSupportActionResultDto>> LinkBookingAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunIssueActionAsync(connectionId, "LinkBooking", request, actorId, async (connection, action, ct) =>
        {
            var importId = request.ReservationImportId ?? request.RelatedEntityId;
            if (!importId.HasValue || !request.BookingId.HasValue)
            {
                return await FinishAsync(action, false, "Reservation import id and booking id are required to link booking.", new { importId, request.BookingId }, ct);
            }

            await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
            {
                OtaReservationImportId = importId.Value,
                ImportStatus = "Processed",
                LinkedBookingId = request.BookingId
            }, ct);

            await _repository.ResolveNeedsReviewAsync(new ResolveOtaNeedsReviewCommand
            {
                OtaReservationImportId = importId,
                ResolutionAction = "LinkBooking",
                ResolutionNote = request.Note ?? request.Reason,
                BookingId = request.BookingId,
                ActorId = actorId
            }, ct);

            return await FinishAsync(action, true, "Booking linked to OTA import.", new { importId, request.BookingId }, ct);
        }, cancellationToken);

    public Task<OtaApiResponse<OtaSupportActionResultDto>> MarkIssueResolvedAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunIssueActionAsync(connectionId, "MarkIssueResolved", request, actorId, async (connection, action, ct) =>
        {
            if (request.RelatedEntityId.HasValue)
            {
                await _repository.ResolveNeedsReviewAsync(new ResolveOtaNeedsReviewCommand
                {
                    NeedsReviewItemId = request.RelatedEntityId.Value,
                    ResolutionAction = "MarkResolved",
                    ResolutionNote = request.Note ?? request.Reason,
                    ActorId = actorId
                }, ct);

                await _repository.ResolveErrorAsync(new ResolveOtaErrorCommand
                {
                    OtaErrorLogId = request.RelatedEntityId.Value,
                    ResolutionNote = request.Note ?? request.Reason,
                    ActorId = actorId
                }, ct);
            }

            return await FinishAsync(action, true, "OTA issue marked resolved.", new { request.RelatedEntityId }, ct);
        }, cancellationToken);

    public Task<OtaApiResponse<OtaSupportActionResultDto>> IgnoreIssueAsync(Guid connectionId, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunIssueActionAsync(connectionId, "IgnoreIssue", request, actorId, async (connection, action, ct) =>
        {
            if (request.RelatedEntityId.HasValue)
            {
                await _repository.ResolveNeedsReviewAsync(new ResolveOtaNeedsReviewCommand
                {
                    NeedsReviewItemId = request.RelatedEntityId.Value,
                    ResolutionAction = "Ignore",
                    ResolutionNote = request.Note ?? request.Reason,
                    ActorId = actorId
                }, ct);
            }

            return await FinishAsync(action, true, "OTA issue ignored with reason.", new { request.RelatedEntityId, Reason = request.Note ?? request.Reason }, ct);
        }, cancellationToken);

    private async Task<OtaApiResponse<OtaSupportActionResultDto>> RunIssueActionAsync(
        Guid connectionId,
        string actionType,
        OtaSupportActionRequest request,
        Guid actorId,
        Func<OtaHotelConnectionRecord, OtaSupportActionRecord, CancellationToken, Task<OtaApiResponse<OtaSupportActionResultDto>>> handler,
        CancellationToken cancellationToken)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return Failure("OTA connection was not found.", "OTA_CONNECTION_NOT_FOUND");
        }

        var action = await StartAsync(connection, actionType, request, actorId, cancellationToken);
        try
        {
            return await handler(connection, action, cancellationToken);
        }
        catch (Exception ex)
        {
            return await FinishAsync(action, false, ex.Message, new { Error = ex.Message }, cancellationToken);
        }
    }

    private async Task<OtaSupportActionRecord> StartAsync(OtaHotelConnectionRecord connection, string actionType, OtaSupportActionRequest request, Guid actorId, CancellationToken cancellationToken) =>
        await _repository.RecordSupportActionAsync(new RecordOtaSupportActionCommand
        {
            OtaConnectionId = connection.OtaConnectionId,
            HotelId = connection.HotelId,
            ActionType = actionType,
            ActionStatus = "Running",
            RequestJson = MaskJson(JsonSerializer.Serialize(request)),
            ActorId = actorId
        }, cancellationToken);

    private async Task<OtaApiResponse<OtaSupportActionResultDto>> FinishAsync(OtaSupportActionRecord action, bool success, string message, object? result, CancellationToken cancellationToken)
    {
        var updated = await _repository.UpdateSupportActionAsync(new UpdateOtaSupportActionCommand
        {
            OtaSupportActionId = action.OtaSupportActionId,
            ActionStatus = success ? "Completed" : "Failed",
            ResultJson = result is null ? null : MaskJson(JsonSerializer.Serialize(result)),
            ErrorMessage = success ? null : message
        }, cancellationToken);

        return new OtaApiResponse<OtaSupportActionResultDto>
        {
            Success = success,
            Message = message,
            Data = Map(updated ?? action, message)
        };
    }

    private static OtaSupportActionResultDto Map(OtaSupportActionRecord record, string message) => new()
    {
        OtaSupportActionId = record.OtaSupportActionId,
        OtaConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        ActionType = record.ActionType,
        ActionStatus = record.ActionStatus,
        Message = message,
        ResultJson = record.ResultJson,
        CreatedOnUtc = record.CreatedOnUtc,
        CompletedOnUtc = record.CompletedOnUtc
    };

    private static string? MaskJson(string? payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return payload;
        }

        try
        {
            using var document = JsonDocument.Parse(payload);
            return JsonSerializer.Serialize(MaskElement(document.RootElement));
        }
        catch (JsonException)
        {
            return payload;
        }
    }

    private static object? MaskElement(JsonElement element) =>
        element.ValueKind switch
        {
            JsonValueKind.Object => element.EnumerateObject().ToDictionary(
                property => property.Name,
                property => IsSensitiveName(property.Name) ? (object?)"***MASKED***" : MaskElement(property.Value),
                StringComparer.OrdinalIgnoreCase),
            JsonValueKind.Array => element.EnumerateArray().Select(MaskElement).ToList(),
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.TryGetInt64(out var number) ? number : element.GetDecimal(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => null,
            _ => element.ToString()
        };

    private static bool IsSensitiveName(string name) =>
        name.Contains("token", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("secret", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("password", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("credential", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("authorization", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("card", StringComparison.OrdinalIgnoreCase);

    private static OtaApiResponse<OtaSupportActionResultDto> Failure(string message, string code) => new() { Success = false, Message = $"{message} ({code})" };
}
