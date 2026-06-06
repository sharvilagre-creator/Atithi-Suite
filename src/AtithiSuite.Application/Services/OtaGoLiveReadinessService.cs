using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaGoLiveReadinessService
{
    Task<OtaPagedResult<OtaGoLiveChecklistDto>> ListChecklistsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaGoLiveChecklistDetailDto?> GetChecklistAsync(Guid checklistId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> CreateChecklistAsync(CreateOtaGoLiveChecklistRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaReadinessValidationResultDto>> RunValidationAsync(Guid checklistId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> ApproveAsync(Guid checklistId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> MarkLiveAsync(Guid checklistId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> SuspendAsync(Guid checklistId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> DisableAsync(Guid checklistId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class OtaGoLiveReadinessService : IOtaGoLiveReadinessService
{
    private static readonly OtaReadinessDefinition[] ReadinessDefinitions =
    [
        new("CONNECTION_ACTIVE", "Connection", "Connection is in Testing or Active state", true, 10),
        new("CREDENTIALS_CONFIGURED", "Connection", "Credential reference is configured", true, 20),
        new("ROOM_RATE_MAPPINGS", "Mappings", "Active room and rate mappings are complete", true, 30),
        new("ARI_SYNC_ENABLED", "ARI", "ARI sync is enabled for the connection", true, 40),
        new("BOOKING_IMPORT_ENABLED", "Reservations", "Reservation import is enabled for the connection", true, 50),
        new("FAILED_SYNC_QUEUE_CLEAR", "Operations", "No failed sync queue items are open", true, 60),
        new("OPEN_ERRORS_CLEAR", "Operations", "No unresolved OTA error center items are open", true, 70),
        new("CERTIFICATION_RUNS_PASSED", "Certification", "Required certification scenarios have passed", false, 80)
    ];

    private readonly IOtaRepository _repository;
    private readonly IAuditLogService? _auditLogService;

    public OtaGoLiveReadinessService(IOtaRepository repository, IAuditLogService? auditLogService = null)
    {
        _repository = repository;
        _auditLogService = auditLogService;
    }

    public async Task<OtaPagedResult<OtaGoLiveChecklistDto>> ListChecklistsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListGoLiveChecklistsAsync(new OtaGoLiveChecklistQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.ConnectionId,
            OtaChannelId = query.OtaChannelId,
            ChannelCode = Normalize(query.ChannelCode),
            ChecklistStatus = Normalize(query.Status),
            Search = Normalize(query.Search),
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaGoLiveChecklistDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<OtaGoLiveChecklistDetailDto?> GetChecklistAsync(Guid checklistId, CancellationToken cancellationToken = default)
    {
        var record = await _repository.GetGoLiveChecklistAsync(checklistId, cancellationToken);
        if (record is null)
        {
            return null;
        }

        return await DetailAsync(record, cancellationToken);
    }

    public async Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> CreateChecklistAsync(CreateOtaGoLiveChecklistRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(request.OtaConnectionId, cancellationToken);
        if (connection is null)
        {
            return Failure<OtaGoLiveChecklistDetailDto>("OTA connection was not found.", "OTA_CONNECTION_NOT_FOUND");
        }

        var checklist = await _repository.CreateGoLiveChecklistAsync(new CreateOtaGoLiveChecklistCommand
        {
            OtaConnectionId = request.OtaConnectionId,
            Notes = Normalize(request.Notes),
            ActorId = actorId
        }, cancellationToken);

        if (checklist is null)
        {
            return Failure<OtaGoLiveChecklistDetailDto>("OTA go-live checklist could not be created.", "OTA_GO_LIVE_CHECKLIST_CREATE_FAILED");
        }

        await SeedPendingItemsAsync(checklist.ChecklistId, cancellationToken);
        await AddHistoryAsync(checklist, "CreateChecklist", null, checklist.ChecklistStatus, request.Notes, actorId, cancellationToken);
        var detail = await DetailAsync(checklist, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaGoLiveChecklist", AuditLogWriter.Create, actorId, checklist.HotelId, checklist.ChecklistId, newValue: new { checklist.OtaConnectionId, checklist.ChecklistStatus }, cancellationToken: cancellationToken);

        return new OtaApiResponse<OtaGoLiveChecklistDetailDto> { Success = true, Message = "OTA go-live checklist created.", Data = detail };
    }

    public async Task<OtaApiResponse<OtaReadinessValidationResultDto>> RunValidationAsync(Guid checklistId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var checklist = await _repository.GetGoLiveChecklistAsync(checklistId, cancellationToken);
        if (checklist is null)
        {
            return Failure<OtaReadinessValidationResultDto>("OTA go-live checklist was not found.", "OTA_GO_LIVE_CHECKLIST_NOT_FOUND");
        }

        var connection = await _repository.GetConnectionAsync(checklist.OtaConnectionId, cancellationToken);
        if (connection is null)
        {
            return Failure<OtaReadinessValidationResultDto>("OTA connection was not found.", "OTA_CONNECTION_NOT_FOUND");
        }

        var completeness = await _repository.GetMappingCompletenessAsync(connection.OtaConnectionId, cancellationToken);
        var roomMappings = await _repository.ListRoomTypeMappingsAsync(connection.OtaConnectionId, cancellationToken);
        var rateMappings = await _repository.ListRatePlanMappingsAsync(connection.OtaConnectionId, cancellationToken);
        var failedQueue = await _repository.ListSyncQueueAsync(new OtaSyncQueueQuery { OtaConnectionId = connection.OtaConnectionId, QueueStatus = "Failed", PageNumber = 1, PageSize = 1 }, cancellationToken);
        var openErrors = await _repository.ListErrorsAsync(new OtaErrorQuery { OtaConnectionId = connection.OtaConnectionId, IsResolved = false, PageNumber = 1, PageSize = 1 }, cancellationToken);
        var scenarioRuns = await _repository.ListTestScenarioRunsAsync(new OtaTestScenarioRunQuery { OtaConnectionId = connection.OtaConnectionId, PageNumber = 1, PageSize = 200 }, cancellationToken);
        var now = DateTime.UtcNow;

        var rows = new List<OtaReadinessStatusRowDto>();
        foreach (var definition in ReadinessDefinitions)
        {
            rows.Add(BuildCheck(definition, connection, completeness, roomMappings, rateMappings, failedQueue.TotalCount, openErrors.TotalCount, scenarioRuns.Items, now));
        }

        foreach (var row in rows)
        {
            await _repository.UpsertGoLiveChecklistItemAsync(new UpsertOtaGoLiveChecklistItemCommand
            {
                ChecklistId = checklist.ChecklistId,
                ItemCode = row.ItemCode,
                Category = row.Category,
                Requirement = row.Requirement,
                IsRequired = row.IsRequired,
                ItemStatus = row.Status,
                Evidence = row.Evidence,
                FailureReason = row.FailureReason,
                SortOrder = ReadinessDefinitions.First(item => item.ItemCode == row.ItemCode).SortOrder
            }, cancellationToken);
        }

        var required = rows.Where(item => item.IsRequired).ToList();
        var passedRequired = required.Count(item => item.Status.Equals("Passed", StringComparison.OrdinalIgnoreCase));
        var failedRequired = required.Count(item => item.Status.Equals("Failed", StringComparison.OrdinalIgnoreCase));
        var warningCount = rows.Count(item => item.Status.Equals("Blocked", StringComparison.OrdinalIgnoreCase));
        var score = required.Count == 0 ? 100 : (int)Math.Round(passedRequired * 100m / required.Count, MidpointRounding.AwayFromZero);
        var readinessStatus = failedRequired > 0 ? "NotReady" : warningCount > 0 ? "Warning" : "Ready";
        var nextStatus = failedRequired == 0 ? "ReadyForApproval" : "ValidationFailed";
        var updated = await _repository.UpdateGoLiveChecklistStatusAsync(new UpdateOtaGoLiveChecklistStatusCommand
        {
            ChecklistId = checklist.ChecklistId,
            ChecklistStatus = nextStatus,
            ReadinessScore = score,
            Notes = Normalize(request.Note),
            ActorId = actorId
        }, cancellationToken);

        await AddHistoryAsync(checklist, "RunValidation", checklist.ChecklistStatus, nextStatus, request.Note, actorId, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "OtaGoLiveChecklist", "Validate", actorId, checklist.HotelId, checklist.ChecklistId, oldValue: new { checklist.ChecklistStatus }, newValue: new { ChecklistStatus = nextStatus, ReadinessScore = score }, cancellationToken: cancellationToken);

        return new OtaApiResponse<OtaReadinessValidationResultDto>
        {
            Success = true,
            Message = nextStatus == "ReadyForApproval" ? "OTA connection is ready for approval." : "OTA readiness validation found blockers.",
            Data = new OtaReadinessValidationResultDto
            {
                ChecklistId = checklist.ChecklistId,
                OtaConnectionId = checklist.OtaConnectionId,
                ChecklistStatus = updated?.ChecklistStatus ?? nextStatus,
                ReadinessStatus = readinessStatus,
                ReadinessScore = updated?.ReadinessScore ?? score,
                CanGoLive = readinessStatus == "Ready",
                Checks = rows
            }
        };
    }

    public Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> ApproveAsync(Guid checklistId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        TransitionAsync(checklistId, "Approved", "Approve", request.Note, actorId, updateConnectionStatus: null, cancellationToken);

    public Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> MarkLiveAsync(Guid checklistId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        TransitionAsync(checklistId, "Live", "MarkLive", request.Note, actorId, updateConnectionStatus: "Active", cancellationToken);

    public Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> SuspendAsync(Guid checklistId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        TransitionAsync(checklistId, "Suspended", "Suspend", request.Note, actorId, updateConnectionStatus: "Paused", cancellationToken);

    public Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> DisableAsync(Guid checklistId, OtaReadinessActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        TransitionAsync(checklistId, "Disabled", "Disable", request.Note, actorId, updateConnectionStatus: "Disabled", cancellationToken);

    private async Task<OtaApiResponse<OtaGoLiveChecklistDetailDto>> TransitionAsync(Guid checklistId, string status, string action, string? note, Guid actorId, string? updateConnectionStatus, CancellationToken cancellationToken)
    {
        var checklist = await _repository.GetGoLiveChecklistAsync(checklistId, cancellationToken);
        if (checklist is null)
        {
            return Failure<OtaGoLiveChecklistDetailDto>("OTA go-live checklist was not found.", "OTA_GO_LIVE_CHECKLIST_NOT_FOUND");
        }

        if (status == "Approved" && checklist.ChecklistStatus != "ReadyForApproval")
        {
            return Failure<OtaGoLiveChecklistDetailDto>("Run readiness validation successfully before approval.", "OTA_GO_LIVE_NOT_READY");
        }

        if (status == "Live" && checklist.ChecklistStatus != "Approved")
        {
            return Failure<OtaGoLiveChecklistDetailDto>("Approve the OTA go-live checklist before marking it live.", "OTA_GO_LIVE_NOT_APPROVED");
        }

        var connection = await _repository.GetConnectionAsync(checklist.OtaConnectionId, cancellationToken);
        if (status == "Live")
        {
            var liveBlocker = await ValidateMarkLiveAsync(checklist, connection, actorId, cancellationToken);
            if (!string.IsNullOrWhiteSpace(liveBlocker))
            {
                return Failure<OtaGoLiveChecklistDetailDto>(liveBlocker, "OTA_GO_LIVE_BLOCKED");
            }
        }

        var now = DateTime.UtcNow;
        var updated = await _repository.UpdateGoLiveChecklistStatusAsync(new UpdateOtaGoLiveChecklistStatusCommand
        {
            ChecklistId = checklist.ChecklistId,
            ChecklistStatus = status,
            ApprovedBy = status == "Approved" ? actorId : null,
            ApprovedOnUtc = status == "Approved" ? now : null,
            LiveOnUtc = status == "Live" ? now : null,
            SuspendedOnUtc = status == "Suspended" ? now : null,
            DisabledOnUtc = status == "Disabled" ? now : null,
            Notes = Normalize(note),
            ActorId = actorId
        }, cancellationToken);

        if (!string.IsNullOrWhiteSpace(updateConnectionStatus))
        {
            if (connection is not null)
            {
                await _repository.SaveConnectionAsync(BuildSaveCommand(connection, updateConnectionStatus, actorId), cancellationToken);
            }
        }

        if (status is "Suspended" or "Disabled")
        {
            await StopConnectionWorkAsync(checklist.OtaConnectionId, actorId, cancellationToken);
        }

        await AddHistoryAsync(checklist, action, checklist.ChecklistStatus, status, note, actorId, cancellationToken);
        var detail = updated is null ? null : await DetailAsync(updated, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaGoLiveChecklist", action, actorId, checklist.HotelId, checklist.ChecklistId, oldValue: new { checklist.ChecklistStatus }, newValue: new { ChecklistStatus = status }, cancellationToken: cancellationToken);

        return detail is null
            ? Failure<OtaGoLiveChecklistDetailDto>("OTA go-live checklist could not be updated.", "OTA_GO_LIVE_UPDATE_FAILED")
            : new OtaApiResponse<OtaGoLiveChecklistDetailDto> { Success = true, Message = $"OTA go-live checklist {status.ToLowerInvariant()}.", Data = detail };
    }

    private async Task<string?> ValidateMarkLiveAsync(OtaGoLiveChecklistRecord checklist, OtaHotelConnectionRecord? connection, Guid actorId, CancellationToken cancellationToken)
    {
        if (connection is null)
        {
            return "OTA connection was not found.";
        }

        if (checklist.ApprovedBy.HasValue && checklist.ApprovedBy.Value == actorId)
        {
            return "Mark Live must be performed by a different authorized user after approval.";
        }

        if (!connection.Environment.Equals("Production", StringComparison.OrdinalIgnoreCase))
        {
            return "Production OTA environment is required before Mark Live.";
        }

        if (string.IsNullOrWhiteSpace(connection.CredentialReference) || string.IsNullOrWhiteSpace(connection.ExternalHotelCode))
        {
            return "Production credential reference and external hotel code are required before Mark Live.";
        }

        if (connection.AccessTokenExpiresOnUtc.HasValue && connection.AccessTokenExpiresOnUtc.Value <= DateTime.UtcNow)
        {
            return "Production OTA credential token has expired.";
        }

        var hasAlertRecipients = await _repository.HasActiveOperationalAlertRecipientAsync(connection.HotelId, connection.OtaConnectionId, cancellationToken);
        if (!hasAlertRecipients)
        {
            return "Active OTA operational alert recipients are required before Mark Live.";
        }

        var checklistItems = await _repository.ListGoLiveChecklistItemsAsync(checklist.ChecklistId, cancellationToken);
        var incompleteRequired = checklistItems.FirstOrDefault(item => item.IsRequired && !item.ItemStatus.Equals("Passed", StringComparison.OrdinalIgnoreCase));
        if (incompleteRequired is not null)
        {
            return $"Required readiness item is not passed: {incompleteRequired.Requirement}.";
        }

        var roomMappings = await _repository.ListRoomTypeMappingsAsync(connection.OtaConnectionId, cancellationToken);
        var rateMappings = await _repository.ListRatePlanMappingsAsync(connection.OtaConnectionId, cancellationToken);
        var latestSetupChangeOnUtc = LatestSetupChangeOnUtc(connection, roomMappings, rateMappings);

        var requiredScenarios = (await _repository.ListTestScenariosAsync(new OtaTestScenarioQuery { ChannelCode = connection.ChannelCode }, cancellationToken))
            .Where(item => item.IsRequired)
            .ToList();
        if (requiredScenarios.Count > 0)
        {
            var scenarioRuns = await _repository.ListTestScenarioRunsAsync(new OtaTestScenarioRunQuery { OtaConnectionId = connection.OtaConnectionId, PageNumber = 1, PageSize = 500 }, cancellationToken);
            var staleCutoff = DateTime.UtcNow.AddDays(-7);
            foreach (var scenario in requiredScenarios)
            {
                var passed = scenarioRuns.Items
                    .Where(item => item.OtaTestScenarioId == scenario.OtaTestScenarioId && item.RunStatus.Equals("Passed", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(item => item.CompletedOnUtc ?? item.StartedOnUtc)
                    .FirstOrDefault();
                if (passed is null)
                {
                    return $"Required certification scenario has not passed: {scenario.ScenarioName}.";
                }

                var evidenceOnUtc = passed.CompletedOnUtc ?? passed.StartedOnUtc;
                if (evidenceOnUtc < staleCutoff)
                {
                    return $"Required certification scenario evidence is stale: {scenario.ScenarioName}.";
                }

                if (evidenceOnUtc < latestSetupChangeOnUtc)
                {
                    return $"Required certification scenario evidence is stale after setup changes: {scenario.ScenarioName}.";
                }
            }
        }

        var health = await _repository.GetLatestConnectionHealthSnapshotAsync(connection.OtaConnectionId, cancellationToken);
        if (health is null)
        {
            return "Capture OTA connection health before Mark Live.";
        }

        if (health.HealthStatus is "Down" or "Error" or "Disabled" or "Suspended" or "NotConfigured")
        {
            return $"OTA connection health is {health.HealthStatus}.";
        }

        if (health.CapturedOnUtc < DateTime.UtcNow.AddHours(-24))
        {
            return "Capture a fresh OTA connection health snapshot before Mark Live.";
        }

        if (health.CapturedOnUtc < latestSetupChangeOnUtc)
        {
            return "Capture OTA connection health after the latest setup changes before Mark Live.";
        }

        var criticalAlerts = await _repository.ListOperationalAlertsAsync(new OtaOperationalAlertQuery
        {
            OtaConnectionId = connection.OtaConnectionId,
            Severity = "Critical",
            PageNumber = 1,
            PageSize = 200
        }, cancellationToken);
        if (criticalAlerts.Items.Any(item => item.AlertStatus is "Open" or "Acknowledged" or "Escalated"))
        {
            return "Resolve critical OTA operational alerts before Mark Live.";
        }

        return null;
    }

    private static DateTime LatestSetupChangeOnUtc(
        OtaHotelConnectionRecord connection,
        IReadOnlyList<OtaRoomTypeMappingRecord> roomMappings,
        IReadOnlyList<OtaRatePlanMappingRecord> rateMappings)
    {
        var latest = connection.ModifiedOnUtc ?? connection.CreatedOnUtc;
        foreach (var timestamp in roomMappings.Where(item => item.IsActive).Select(item => item.LastVerifiedOnUtc)
                     .Concat(rateMappings.Where(item => item.IsActive).Select(item => item.LastVerifiedOnUtc))
                     .OfType<DateTime>())
        {
            if (timestamp > latest)
            {
                latest = timestamp;
            }
        }

        return latest == default ? DateTime.MinValue : latest;
    }

    private async Task StopConnectionWorkAsync(Guid connectionId, Guid actorId, CancellationToken cancellationToken)
    {
        foreach (var status in new[] { "Pending", "Processing" })
        {
            var queue = await _repository.ListSyncQueueAsync(new OtaSyncQueueQuery { OtaConnectionId = connectionId, QueueStatus = status, PageNumber = 1, PageSize = 200 }, cancellationToken);
            foreach (var item in queue.Items)
            {
                await _repository.CancelSyncQueueItemAsync(item.OtaSyncQueueId, actorId, cancellationToken);
            }
        }
    }

    private async Task<OtaGoLiveChecklistDetailDto> DetailAsync(OtaGoLiveChecklistRecord record, CancellationToken cancellationToken)
    {
        var items = await _repository.ListGoLiveChecklistItemsAsync(record.ChecklistId, cancellationToken);
        var history = await _repository.ListGoLiveHistoryAsync(record.ChecklistId, cancellationToken);
        var dto = Map(record);
        return new OtaGoLiveChecklistDetailDto
        {
            ChecklistId = dto.ChecklistId,
            OtaConnectionId = dto.OtaConnectionId,
            HotelId = dto.HotelId,
            OtaChannelId = dto.OtaChannelId,
            ChannelCode = dto.ChannelCode,
            ChannelName = dto.ChannelName,
            ConnectionName = dto.ConnectionName,
            ExternalHotelCode = dto.ExternalHotelCode,
            Environment = dto.Environment,
            ChecklistStatus = dto.ChecklistStatus,
            ReadinessScore = dto.ReadinessScore,
            TotalItems = dto.TotalItems,
            PassedItems = dto.PassedItems,
            FailedItems = dto.FailedItems,
            BlockedItems = dto.BlockedItems,
            RequiredItems = dto.RequiredItems,
            RequiredPassedItems = dto.RequiredPassedItems,
            LastValidatedOnUtc = dto.LastValidatedOnUtc,
            ApprovedBy = dto.ApprovedBy,
            ApprovedOnUtc = dto.ApprovedOnUtc,
            LiveOnUtc = dto.LiveOnUtc,
            SuspendedOnUtc = dto.SuspendedOnUtc,
            DisabledOnUtc = dto.DisabledOnUtc,
            Notes = dto.Notes,
            CreatedOnUtc = dto.CreatedOnUtc,
            ModifiedOnUtc = dto.ModifiedOnUtc,
            Items = items.Select(Map).ToList(),
            History = history.Select(Map).ToList()
        };
    }

    private async Task SeedPendingItemsAsync(Guid checklistId, CancellationToken cancellationToken)
    {
        foreach (var definition in ReadinessDefinitions)
        {
            await _repository.UpsertGoLiveChecklistItemAsync(new UpsertOtaGoLiveChecklistItemCommand
            {
                ChecklistId = checklistId,
                ItemCode = definition.ItemCode,
                Category = definition.Category,
                Requirement = definition.Requirement,
                IsRequired = definition.IsRequired,
                ItemStatus = "Pending",
                SortOrder = definition.SortOrder
            }, cancellationToken);
        }
    }

    private async Task AddHistoryAsync(OtaGoLiveChecklistRecord checklist, string action, string? fromStatus, string? toStatus, string? note, Guid actorId, CancellationToken cancellationToken) =>
        await _repository.AddGoLiveHistoryAsync(new AddOtaGoLiveHistoryCommand
        {
            ChecklistId = checklist.ChecklistId,
            OtaConnectionId = checklist.OtaConnectionId,
            Action = action,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            Note = Normalize(note),
            ActorId = actorId
        }, cancellationToken);

    private static OtaReadinessStatusRowDto BuildCheck(
        OtaReadinessDefinition definition,
        OtaHotelConnectionRecord connection,
        OtaMappingCompletenessRecord completeness,
        IReadOnlyList<OtaRoomTypeMappingRecord> roomMappings,
        IReadOnlyList<OtaRatePlanMappingRecord> rateMappings,
        int failedSyncCount,
        int openErrorCount,
        IReadOnlyList<OtaTestScenarioRunRecord> scenarioRuns,
        DateTime now)
    {
        return definition.ItemCode switch
        {
            "CONNECTION_ACTIVE" => CheckWithWarning(definition, connection.Status is "Testing" or "Active", IsConnectionSettingsStale(connection, now), $"Current status: {connection.Status}", "Connection settings have not been revalidated recently.", "Connection must be Testing or Active."),
            "CREDENTIALS_CONFIGURED" => CheckCredential(definition, connection, now),
            "ROOM_RATE_MAPPINGS" => CheckWithWarning(definition, completeness.IsComplete, HasStaleMappings(roomMappings, rateMappings, now), completeness.IsComplete ? "Room and rate mappings are complete." : "Mappings are incomplete.", "Room or rate mapping evidence is older than 30 days.", "Active room and rate mappings are required."),
            "ARI_SYNC_ENABLED" => CheckWithWarning(definition, connection.IsAriSyncEnabled, IsSyncEvidenceStale(connection.LastSuccessfulSyncOnUtc, now), "ARI sync flag is enabled.", "No successful ARI sync has been captured in the last 14 days.", "ARI sync must be enabled."),
            "BOOKING_IMPORT_ENABLED" => CheckWithWarning(definition, connection.IsReservationImportEnabled, IsSyncEvidenceStale(connection.LastSuccessfulImportOnUtc, now), "Reservation import flag is enabled.", "No successful reservation import has been captured in the last 14 days.", "Reservation import must be enabled."),
            "FAILED_SYNC_QUEUE_CLEAR" => Check(definition, failedSyncCount == 0, $"{failedSyncCount} failed sync queue item(s).", "Resolve failed sync queue items."),
            "OPEN_ERRORS_CLEAR" => Check(definition, openErrorCount == 0, $"{openErrorCount} open error center item(s).", "Resolve open OTA error center items."),
            "CERTIFICATION_RUNS_PASSED" => CheckCertification(definition, scenarioRuns, now),
            _ => Check(definition, false, "No validation implemented.", "Validation is unavailable.")
        };
    }

    private static OtaReadinessStatusRowDto Check(OtaReadinessDefinition definition, bool passed, string evidence, string failureReason) => new()
    {
        ItemCode = definition.ItemCode,
        Category = definition.Category,
        Requirement = definition.Requirement,
        IsRequired = definition.IsRequired,
        Status = passed ? "Passed" : "Failed",
        Evidence = evidence,
        FailureReason = passed ? null : failureReason
    };

    private static OtaReadinessStatusRowDto Warning(OtaReadinessDefinition definition, string evidence, string failureReason) => new()
    {
        ItemCode = definition.ItemCode,
        Category = definition.Category,
        Requirement = definition.Requirement,
        IsRequired = definition.IsRequired,
        Status = "Blocked",
        Evidence = evidence,
        FailureReason = failureReason
    };

    private static OtaReadinessStatusRowDto CheckWithWarning(OtaReadinessDefinition definition, bool passed, bool warning, string evidence, string warningReason, string failureReason)
    {
        if (!passed)
        {
            return Check(definition, false, evidence, failureReason);
        }

        return warning ? Warning(definition, evidence, warningReason) : Check(definition, true, evidence, failureReason);
    }

    private static OtaReadinessStatusRowDto CheckCredential(OtaReadinessDefinition definition, OtaHotelConnectionRecord connection, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(connection.CredentialReference))
        {
            return Check(definition, false, "Credential reference missing.", "Credential reference is missing.");
        }

        if (connection.AccessTokenExpiresOnUtc.HasValue && connection.AccessTokenExpiresOnUtc.Value <= now)
        {
            return Check(definition, false, "Credential token has expired.", "Refresh or rotate OTA credentials before go-live.");
        }

        if (connection.AccessTokenExpiresOnUtc.HasValue && connection.AccessTokenExpiresOnUtc.Value <= now.AddDays(3))
        {
            return Warning(definition, "Credential token is close to expiry.", "Credential expires within 3 days.");
        }

        return Check(definition, true, "Credential reference present.", "Credential reference is missing.");
    }

    private static OtaReadinessStatusRowDto CheckCertification(OtaReadinessDefinition definition, IReadOnlyList<OtaTestScenarioRunRecord> scenarioRuns, DateTime now)
    {
        var latestRun = scenarioRuns.OrderByDescending(item => item.CompletedOnUtc ?? item.StartedOnUtc).FirstOrDefault();
        if (latestRun is null)
        {
            return Warning(definition, "No certification scenario evidence has been recorded.", "Run certification scenarios before requesting OTA go-live.");
        }

        var evidenceTime = latestRun.CompletedOnUtc ?? latestRun.StartedOnUtc;
        if (evidenceTime < now.AddDays(-7))
        {
            return Warning(definition, $"Latest certification run was {evidenceTime:u}.", "Certification scenario evidence is older than 7 days.");
        }

        return Check(definition, scenarioRuns.Any(item => item.RunStatus == "Passed"), "Certification scenario evidence reviewed.", "Run at least one passing certification scenario.");
    }

    private static bool HasStaleMappings(IReadOnlyList<OtaRoomTypeMappingRecord> roomMappings, IReadOnlyList<OtaRatePlanMappingRecord> rateMappings, DateTime now)
    {
        var cutoff = now.AddDays(-30);
        return roomMappings.Any(item => item.LastVerifiedOnUtc.HasValue && item.LastVerifiedOnUtc.Value < cutoff) ||
               rateMappings.Any(item => item.LastVerifiedOnUtc.HasValue && item.LastVerifiedOnUtc.Value < cutoff);
    }

    private static bool IsConnectionSettingsStale(OtaHotelConnectionRecord connection, DateTime now)
    {
        var changedOn = connection.ModifiedOnUtc ?? connection.CreatedOnUtc;
        return changedOn != default && changedOn < now.AddDays(-90);
    }

    private static bool IsSyncEvidenceStale(DateTime? lastSuccessfulOnUtc, DateTime now) =>
        lastSuccessfulOnUtc.HasValue && lastSuccessfulOnUtc.Value < now.AddDays(-14);

    private static SaveOtaConnectionCommand BuildSaveCommand(OtaHotelConnectionRecord connection, string status, Guid actorId) => new()
    {
        OtaConnectionId = connection.OtaConnectionId,
        HotelId = connection.HotelId,
        OtaChannelId = connection.OtaChannelId,
        ExternalHotelCode = connection.ExternalHotelCode,
        Environment = connection.Environment,
        ConnectionName = connection.ConnectionName,
        CredentialReference = connection.CredentialReference ?? string.Empty,
        WebhookSecretReference = connection.WebhookSecretReference,
        CertificateReference = connection.CertificateReference,
        AutoConfirmOtaBookings = connection.AutoConfirmOtaBookings,
        AutoApplyOtaModifications = connection.AutoApplyOtaModifications,
        AutoCancelOnOtaCancellation = connection.AutoCancelOnOtaCancellation,
        IsAriSyncEnabled = connection.IsAriSyncEnabled,
        IsReservationImportEnabled = connection.IsReservationImportEnabled,
        AutoSyncAvailability = connection.AutoSyncAvailability,
        AutoSyncRates = connection.AutoSyncRates,
        AutoSyncRestrictions = connection.AutoSyncRestrictions,
        AriSyncDelaySeconds = connection.AriSyncDelaySeconds,
        AriSyncHorizonDays = connection.AriSyncHorizonDays,
        FullRefreshSchedule = connection.FullRefreshSchedule,
        AriRetryMaxAttempts = connection.AriRetryMaxAttempts,
        RateSyncMode = connection.RateSyncMode,
        RestrictionSyncMode = connection.RestrictionSyncMode,
        SkipSourceOtaAfterOtaBookingImport = connection.SkipSourceOtaAfterOtaBookingImport,
        AutoApplyLowRiskModifications = connection.AutoApplyLowRiskModifications,
        AutoApplyMediumRiskModifications = connection.AutoApplyMediumRiskModifications,
        AutoApplyHighRiskModifications = connection.AutoApplyHighRiskModifications,
        ModificationPriceToleranceAmount = connection.ModificationPriceToleranceAmount,
        ModificationPriceTolerancePercentage = connection.ModificationPriceTolerancePercentage,
        RequireApprovalForDateChange = connection.RequireApprovalForDateChange,
        RequireApprovalForRoomTypeChange = connection.RequireApprovalForRoomTypeChange,
        RequireApprovalForPriceChange = connection.RequireApprovalForPriceChange,
        RequireApprovalForCheckedInBooking = connection.RequireApprovalForCheckedInBooking,
        RetryMaxAttempts = connection.RetryMaxAttempts,
        Status = status,
        ActorId = actorId
    };

    private static OtaGoLiveChecklistDto Map(OtaGoLiveChecklistRecord record) => new()
    {
        ChecklistId = record.ChecklistId,
        OtaConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        OtaChannelId = record.OtaChannelId,
        ChannelCode = record.ChannelCode,
        ChannelName = record.ChannelName,
        ConnectionName = record.ConnectionName,
        ExternalHotelCode = record.ExternalHotelCode,
        Environment = record.Environment,
        ChecklistStatus = record.ChecklistStatus,
        ReadinessStatus = ProjectReadinessStatus(record),
        ReadinessScore = record.ReadinessScore,
        TotalItems = record.TotalItems,
        PassedItems = record.PassedItems,
        FailedItems = record.FailedItems,
        BlockedItems = record.BlockedItems,
        RequiredItems = record.RequiredItems,
        RequiredPassedItems = record.RequiredPassedItems,
        LastValidatedOnUtc = record.LastValidatedOnUtc,
        ApprovedBy = record.ApprovedBy,
        ApprovedOnUtc = record.ApprovedOnUtc,
        LiveOnUtc = record.LiveOnUtc,
        SuspendedOnUtc = record.SuspendedOnUtc,
        DisabledOnUtc = record.DisabledOnUtc,
        Notes = record.Notes,
        CreatedOnUtc = record.CreatedOnUtc,
        ModifiedOnUtc = record.ModifiedOnUtc
    };

    private static OtaGoLiveChecklistItemDto Map(OtaGoLiveChecklistItemRecord record) => new()
    {
        ChecklistItemId = record.ChecklistItemId,
        ChecklistId = record.ChecklistId,
        ItemCode = record.ItemCode,
        Category = record.Category,
        Requirement = record.Requirement,
        IsRequired = record.IsRequired,
        ItemStatus = record.ItemStatus,
        Evidence = record.Evidence,
        LastCheckedOnUtc = record.LastCheckedOnUtc,
        FailureReason = record.FailureReason,
        SortOrder = record.SortOrder
    };

    private static OtaGoLiveHistoryDto Map(OtaGoLiveHistoryRecord record) => new()
    {
        OtaGoLiveHistoryId = record.OtaGoLiveHistoryId,
        ChecklistId = record.ChecklistId,
        OtaConnectionId = record.OtaConnectionId,
        Action = record.Action,
        FromStatus = record.FromStatus,
        ToStatus = record.ToStatus,
        Note = record.Note,
        ActorId = record.ActorId,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static OtaApiResponse<T> Failure<T>(string message, string code) => new() { Success = false, Message = $"{message} ({code})" };
    private static string ProjectReadinessStatus(OtaGoLiveChecklistRecord record)
    {
        if (record.FailedItems > 0)
        {
            return "NotReady";
        }

        if (record.BlockedItems > 0)
        {
            return "Warning";
        }

        return record.ChecklistStatus is "ReadyForApproval" or "Approved" or "Live" ? "Ready" : "NotReady";
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;

    private sealed record OtaReadinessDefinition(string ItemCode, string Category, string Requirement, bool IsRequired, int SortOrder);
}

public interface IOtaCertificationScenarioService
{
    Task<IReadOnlyList<OtaTestScenarioDto>> ListScenariosAsync(string? channelCode, string? category, CancellationToken cancellationToken = default);
    Task<OtaPagedResult<OtaTestScenarioRunDto>> ListRunsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaTestScenarioRunDto>> RunScenarioAsync(Guid scenarioId, RunOtaTestScenarioRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class OtaCertificationScenarioService : IOtaCertificationScenarioService
{
    private readonly IOtaRepository _repository;

    public OtaCertificationScenarioService(IOtaRepository repository) => _repository = repository;

    public async Task<IReadOnlyList<OtaTestScenarioDto>> ListScenariosAsync(string? channelCode, string? category, CancellationToken cancellationToken = default) =>
        (await _repository.ListTestScenariosAsync(new OtaTestScenarioQuery { ChannelCode = Normalize(channelCode), Category = Normalize(category) }, cancellationToken)).Select(Map).ToList();

    public async Task<OtaPagedResult<OtaTestScenarioRunDto>> ListRunsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListTestScenarioRunsAsync(new OtaTestScenarioRunQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.ConnectionId,
            RunStatus = Normalize(query.Status),
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaTestScenarioRunDto> { Items = result.Items.Select(Map).ToList(), TotalCount = result.TotalCount, Page = result.PageNumber, PageSize = result.PageSize };
    }

    public async Task<OtaApiResponse<OtaTestScenarioRunDto>> RunScenarioAsync(Guid scenarioId, RunOtaTestScenarioRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var scenario = await _repository.GetTestScenarioAsync(scenarioId, cancellationToken);
        if (scenario is null)
        {
            return Failure<OtaTestScenarioRunDto>("OTA test scenario was not found.", "OTA_TEST_SCENARIO_NOT_FOUND");
        }

        var connection = await _repository.GetConnectionAsync(request.OtaConnectionId, cancellationToken);
        if (connection is null)
        {
            return Failure<OtaTestScenarioRunDto>("OTA connection was not found.", "OTA_CONNECTION_NOT_FOUND");
        }

        var run = await _repository.CreateTestScenarioRunAsync(new CreateOtaTestScenarioRunCommand
        {
            OtaTestScenarioId = scenarioId,
            OtaConnectionId = request.OtaConnectionId,
            HotelId = connection.HotelId,
            RunStatus = "Running",
            RequestPayload = MaskJson(request.RequestPayload),
            ExecutedBy = actorId
        }, cancellationToken);

        var outcome = await EvaluateScenarioAsync(scenario, connection, cancellationToken);
        var updated = await _repository.UpdateTestScenarioRunAsync(new UpdateOtaTestScenarioRunCommand
        {
            OtaTestScenarioRunId = run.OtaTestScenarioRunId,
            RunStatus = outcome.Status,
            ResponsePayload = MaskJson(JsonSerializer.Serialize(new { scenario.ScenarioCode, outcome.Status, outcome.Message, request.Note })),
            ErrorMessage = outcome.Status == "Failed" ? outcome.Message : null,
            ProviderCorrelationId = $"cert-{DateTime.UtcNow:yyyyMMddHHmmss}"
        }, cancellationToken);

        await RefreshCertificationChecklistEvidenceAsync(connection.OtaConnectionId, cancellationToken);

        return new OtaApiResponse<OtaTestScenarioRunDto>
        {
            Success = outcome.Status is "Passed" or "Skipped",
            Message = outcome.Status switch
            {
                "Passed" => "OTA certification scenario passed.",
                "Skipped" => "OTA certification scenario skipped for this connection.",
                _ => "OTA certification scenario failed."
            },
            Data = updated is null ? Map(run) : Map(updated)
        };
    }

    private async Task<ScenarioOutcome> EvaluateScenarioAsync(OtaTestScenarioRecord scenario, OtaHotelConnectionRecord connection, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(scenario.ChannelCode) &&
            !scenario.ChannelCode.Equals(connection.ChannelCode, StringComparison.OrdinalIgnoreCase))
        {
            return new ScenarioOutcome("Skipped", $"Scenario applies to {scenario.ChannelCode}, not {connection.ChannelCode}.");
        }

        var mapping = await _repository.GetMappingCompletenessAsync(connection.OtaConnectionId, cancellationToken);
        var latestHealth = await _repository.GetLatestConnectionHealthSnapshotAsync(connection.OtaConnectionId, cancellationToken);
        var failedQueue = await _repository.ListSyncQueueAsync(new OtaSyncQueueQuery { OtaConnectionId = connection.OtaConnectionId, QueueStatus = "Failed", PageNumber = 1, PageSize = 1 }, cancellationToken);
        var openErrors = await _repository.ListErrorsAsync(new OtaErrorQuery { OtaConnectionId = connection.OtaConnectionId, IsResolved = false, PageNumber = 1, PageSize = 1 }, cancellationToken);

        var passed = scenario.ScenarioCode switch
        {
            "CONFIG_CONNECTION_TEST" or "CREDENTIAL_REFERENCE" or "SUPPORT_TEST_CONNECTION" => !string.IsNullOrWhiteSpace(connection.CredentialReference),
            "ROOM_MAPPING" => mapping.HasActiveRoomMappings,
            "RATE_MAPPING" => mapping.HasActiveRateMappings,
            "ARI_AVAILABILITY_PUSH" or "ARI_RATE_PUSH" or "ARI_RESTRICTION_PUSH" => connection.IsAriSyncEnabled && mapping.IsComplete,
            "BOOKING_IMPORT" or "DUPLICATE_BOOKING_IMPORT" or "CANCELLATION_IMPORT" or "MODIFICATION_REVIEW" => connection.IsReservationImportEnabled,
            "RECONCILIATION_RUN" => failedQueue.TotalCount == 0 && openErrors.TotalCount == 0,
            "PAYMENT_STATUS_IMPORT" or "GST_INVOICE_UPLOAD" => connection.ChannelCode.Equals("GO_MMT", StringComparison.OrdinalIgnoreCase),
            "MONITORING_HEALTH_CAPTURE" => latestHealth is not null && latestHealth.HealthStatus is not ("Down" or "Error" or "Disabled" or "Suspended" or "NotConfigured"),
            _ => true
        };

        return passed
            ? new ScenarioOutcome("Passed", "Scenario prerequisites are satisfied.")
            : new ScenarioOutcome("Failed", "Connection prerequisites are not complete.");
    }

    private async Task RefreshCertificationChecklistEvidenceAsync(Guid connectionId, CancellationToken cancellationToken)
    {
        var checklist = await _repository.GetGoLiveChecklistByConnectionAsync(connectionId, cancellationToken);
        if (checklist is null)
        {
            return;
        }

        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return;
        }

        var requiredScenarios = (await _repository.ListTestScenariosAsync(new OtaTestScenarioQuery { ChannelCode = connection.ChannelCode }, cancellationToken))
            .Where(item => item.IsRequired)
            .ToList();
        var runs = await _repository.ListTestScenarioRunsAsync(new OtaTestScenarioRunQuery { OtaConnectionId = connectionId, PageNumber = 1, PageSize = 500 }, cancellationToken);
        var staleCutoff = DateTime.UtcNow.AddDays(-7);
        var passedRequired = requiredScenarios.Count(item =>
            runs.Items.Any(run =>
                run.OtaTestScenarioId == item.OtaTestScenarioId &&
                run.RunStatus.Equals("Passed", StringComparison.OrdinalIgnoreCase) &&
                (run.CompletedOnUtc ?? run.StartedOnUtc) >= staleCutoff));

        var status = requiredScenarios.Count == 0 || passedRequired == requiredScenarios.Count ? "Passed" : "Failed";
        await _repository.UpsertGoLiveChecklistItemAsync(new UpsertOtaGoLiveChecklistItemCommand
        {
            ChecklistId = checklist.ChecklistId,
            ItemCode = "CERTIFICATION_RUNS_PASSED",
            Category = "Certification",
            Requirement = "Required certification scenarios have passed",
            IsRequired = false,
            ItemStatus = status,
            Evidence = $"{passedRequired}/{requiredScenarios.Count} required scenario(s) have fresh passing evidence.",
            FailureReason = status == "Passed" ? null : "Run all required certification scenarios successfully within 7 days.",
            SortOrder = 80
        }, cancellationToken);
    }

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

    private static OtaTestScenarioDto Map(OtaTestScenarioRecord record) => new()
    {
        OtaTestScenarioId = record.OtaTestScenarioId,
        ScenarioCode = record.ScenarioCode,
        ScenarioName = record.ScenarioName,
        ChannelCode = record.ChannelCode,
        Category = record.Category,
        IsRequired = record.IsRequired,
        ExpectedResult = record.ExpectedResult,
        SortOrder = record.SortOrder,
        Status = record.Status
    };

    private static OtaTestScenarioRunDto Map(OtaTestScenarioRunRecord record) => new()
    {
        OtaTestScenarioRunId = record.OtaTestScenarioRunId,
        OtaTestScenarioId = record.OtaTestScenarioId,
        ScenarioCode = record.ScenarioCode,
        ScenarioName = record.ScenarioName,
        OtaConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        RunStatus = record.RunStatus,
        StartedOnUtc = record.StartedOnUtc,
        CompletedOnUtc = record.CompletedOnUtc,
        DurationMs = record.DurationMs,
        RequestPayload = record.RequestPayload,
        ResponsePayload = record.ResponsePayload,
        ErrorMessage = record.ErrorMessage,
        ProviderCorrelationId = record.ProviderCorrelationId,
        ExecutedBy = record.ExecutedBy
    };

    private static OtaApiResponse<T> Failure<T>(string message, string code) => new() { Success = false, Message = $"{message} ({code})" };
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;

    private sealed record ScenarioOutcome(string Status, string Message);
}
