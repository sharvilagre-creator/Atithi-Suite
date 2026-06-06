using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaGoLiveReadinessServiceTests
{
    [Fact]
    public async Task RunValidation_marks_checklist_ready_when_required_checks_pass()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaGoLiveReadinessService(repository, new RecordingAuditLogService());
        var actorId = Guid.Parse("33333333-3333-3333-3333-333333333333");

        var created = await service.CreateChecklistAsync(new CreateOtaGoLiveChecklistRequest
        {
            OtaConnectionId = repository.Connection.OtaConnectionId
        }, actorId);
        SeedPassedScenarioRun(repository, "CONFIG_CONNECTION_TEST");

        var result = await service.RunValidationAsync(created.Data!.ChecklistId, new OtaReadinessActionRequest(), actorId);

        Assert.True(result.Success);
        Assert.True(result.Data!.CanGoLive);
        Assert.Equal("Ready", result.Data.ReadinessStatus);
        Assert.Equal("ReadyForApproval", result.Data.ChecklistStatus);
        Assert.Equal(100, result.Data.ReadinessScore);
        Assert.All(repository.GoLiveChecklistItems.Where(item => item.IsRequired), item => Assert.Equal("Passed", item.ItemStatus));
    }

    [Fact]
    public async Task RunValidation_marks_required_gate_failures_not_ready()
    {
        var repository = new FakeOtaRepository { MappingComplete = false };
        repository.Connection.CredentialReference = null;
        repository.Connection.IsAriSyncEnabled = false;
        repository.Connection.IsReservationImportEnabled = false;
        repository.Queue.Add(new OtaSyncQueueRecord
        {
            OtaSyncQueueId = Guid.NewGuid(),
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            QueueStatus = "Failed",
            SyncType = "Availability",
            ScheduledOnUtc = DateTime.UtcNow,
            CreatedOnUtc = DateTime.UtcNow
        });
        repository.Errors.Add(new OtaErrorLogRecord
        {
            OtaErrorLogId = Guid.NewGuid(),
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            ErrorSource = "ARI",
            ErrorMessage = "Failed sync",
            IsResolved = false,
            CreatedOnUtc = DateTime.UtcNow
        });
        var service = new OtaGoLiveReadinessService(repository);
        var created = await service.CreateChecklistAsync(new CreateOtaGoLiveChecklistRequest { OtaConnectionId = repository.Connection.OtaConnectionId }, Guid.NewGuid());

        var result = await service.RunValidationAsync(created.Data!.ChecklistId, new OtaReadinessActionRequest(), Guid.NewGuid());

        Assert.True(result.Success);
        Assert.False(result.Data!.CanGoLive);
        Assert.Equal("NotReady", result.Data.ReadinessStatus);
        Assert.Equal("ValidationFailed", result.Data.ChecklistStatus);
        Assert.Contains(result.Data.Checks, item => item.ItemCode == "CREDENTIALS_CONFIGURED" && item.Status == "Failed");
        Assert.Contains(result.Data.Checks, item => item.ItemCode == "ROOM_RATE_MAPPINGS" && item.Status == "Failed");
        Assert.Contains(result.Data.Checks, item => item.ItemCode == "FAILED_SYNC_QUEUE_CLEAR" && item.Status == "Failed");
        Assert.Contains(result.Data.Checks, item => item.ItemCode == "OPEN_ERRORS_CLEAR" && item.Status == "Failed");
    }

    [Fact]
    public async Task RunValidation_projects_warning_for_stale_evidence()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.AccessTokenExpiresOnUtc = DateTime.UtcNow.AddDays(1);
        SeedPassedScenarioRun(repository, "CONFIG_CONNECTION_TEST", DateTime.UtcNow.AddDays(-9));
        var service = new OtaGoLiveReadinessService(repository);
        var created = await service.CreateChecklistAsync(new CreateOtaGoLiveChecklistRequest { OtaConnectionId = repository.Connection.OtaConnectionId }, Guid.NewGuid());

        var result = await service.RunValidationAsync(created.Data!.ChecklistId, new OtaReadinessActionRequest(), Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("Warning", result.Data!.ReadinessStatus);
        Assert.False(result.Data.CanGoLive);
        Assert.Contains(result.Data.Checks, item => item.Status == "Blocked" && item.FailureReason!.Contains("expires within 3 days", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Data.Checks, item => item.ItemCode == "CERTIFICATION_RUNS_PASSED" && item.Status == "Blocked");
    }

    [Fact]
    public async Task MarkLive_requires_different_actor_health_scenario_evidence_and_no_critical_alerts()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.Environment = "Production";
        var service = new OtaGoLiveReadinessService(repository);
        var approver = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var liveActor = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var created = await service.CreateChecklistAsync(new CreateOtaGoLiveChecklistRequest { OtaConnectionId = repository.Connection.OtaConnectionId }, approver);
        SeedPassedScenarioRuns(repository);
        await service.RunValidationAsync(created.Data!.ChecklistId, new OtaReadinessActionRequest(), approver);
        await service.ApproveAsync(created.Data.ChecklistId, new OtaReadinessActionRequest(), approver);

        var missingHealth = await service.MarkLiveAsync(created.Data.ChecklistId, new OtaReadinessActionRequest(), liveActor);
        repository.ConnectionHealthSnapshots.Add(new OtaConnectionHealthSnapshotRecord
        {
            OtaConnectionHealthSnapshotId = Guid.NewGuid(),
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            HealthStatus = "Healthy",
            CredentialStatus = "Configured",
            MappingStatus = "Complete",
            AriStatus = "Enabled",
            BookingImportStatus = "Enabled",
            CapturedOnUtc = DateTime.UtcNow
        });
        repository.OperationalAlerts.Add(new OtaOperationalAlertRecord
        {
            OtaOperationalAlertId = Guid.NewGuid(),
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            AlertType = "Sync",
            Severity = "Critical",
            AlertStatus = "Open",
            Title = "Critical",
            Message = "Critical",
            CreatedOnUtc = DateTime.UtcNow
        });
        var criticalAlert = await service.MarkLiveAsync(created.Data.ChecklistId, new OtaReadinessActionRequest(), liveActor);
        repository.OperationalAlerts.Clear();
        var sameActor = await service.MarkLiveAsync(created.Data.ChecklistId, new OtaReadinessActionRequest(), approver);
        var live = await service.MarkLiveAsync(created.Data.ChecklistId, new OtaReadinessActionRequest(), liveActor);

        Assert.False(missingHealth.Success);
        Assert.Contains("Capture OTA connection health", missingHealth.Message);
        Assert.False(criticalAlert.Success);
        Assert.Contains("critical", criticalAlert.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(sameActor.Success);
        Assert.True(live.Success);
        Assert.Equal("Live", live.Data!.ChecklistStatus);
        Assert.Equal("Active", repository.Connection.Status);
    }

    [Fact]
    public async Task MarkLive_blocks_non_production_environment_and_missing_alert_recipients()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaGoLiveReadinessService(repository);
        var approver = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var liveActor = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var created = await service.CreateChecklistAsync(new CreateOtaGoLiveChecklistRequest { OtaConnectionId = repository.Connection.OtaConnectionId }, approver);
        SeedPassedScenarioRuns(repository);
        await service.RunValidationAsync(created.Data!.ChecklistId, new OtaReadinessActionRequest(), approver);
        await service.ApproveAsync(created.Data.ChecklistId, new OtaReadinessActionRequest(), approver);
        repository.ConnectionHealthSnapshots.Add(HealthySnapshot(repository));

        var sandbox = await service.MarkLiveAsync(created.Data.ChecklistId, new OtaReadinessActionRequest(), liveActor);
        repository.Connection.Environment = "Production";
        repository.HasActiveAlertRecipients = false;
        var missingRecipients = await service.MarkLiveAsync(created.Data.ChecklistId, new OtaReadinessActionRequest(), liveActor);

        Assert.False(sandbox.Success);
        Assert.Contains("Production OTA environment", sandbox.Message);
        Assert.False(missingRecipients.Success);
        Assert.Contains("alert recipients", missingRecipients.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task MarkLive_blocks_scenario_evidence_older_than_setup_changes()
    {
        var evidenceOnUtc = DateTime.UtcNow.AddHours(-2);
        var repository = new FakeOtaRepository
        {
            MappingLastVerifiedOnUtc = DateTime.UtcNow.AddMinutes(-30)
        };
        repository.Connection.Environment = "Production";
        repository.Connection.CreatedOnUtc = evidenceOnUtc.AddHours(-1);
        var service = new OtaGoLiveReadinessService(repository);
        var approver = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var liveActor = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var created = await service.CreateChecklistAsync(new CreateOtaGoLiveChecklistRequest { OtaConnectionId = repository.Connection.OtaConnectionId }, approver);
        SeedPassedScenarioRuns(repository, evidenceOnUtc);
        await service.RunValidationAsync(created.Data!.ChecklistId, new OtaReadinessActionRequest(), approver);
        await service.ApproveAsync(created.Data.ChecklistId, new OtaReadinessActionRequest(), approver);
        repository.ConnectionHealthSnapshots.Add(HealthySnapshot(repository));

        var result = await service.MarkLiveAsync(created.Data.ChecklistId, new OtaReadinessActionRequest(), liveActor);

        Assert.False(result.Success);
        Assert.Contains("stale after setup changes", result.Message);
    }

    [Fact]
    public async Task Suspend_and_disable_pause_connection_and_cancel_pending_work()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaGoLiveReadinessService(repository);
        var actorId = Guid.NewGuid();
        var created = await service.CreateChecklistAsync(new CreateOtaGoLiveChecklistRequest { OtaConnectionId = repository.Connection.OtaConnectionId }, actorId);
        repository.GoLiveChecklists[0].ChecklistStatus = "Live";
        repository.Queue.Add(new OtaSyncQueueRecord
        {
            OtaSyncQueueId = Guid.NewGuid(),
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            QueueStatus = "Pending",
            SyncType = "Rate",
            ScheduledOnUtc = DateTime.UtcNow,
            CreatedOnUtc = DateTime.UtcNow
        });
        repository.Queue.Add(new OtaSyncQueueRecord
        {
            OtaSyncQueueId = Guid.NewGuid(),
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            QueueStatus = "Processing",
            SyncType = "Availability",
            ScheduledOnUtc = DateTime.UtcNow,
            ProcessingStartedOnUtc = DateTime.UtcNow,
            CreatedOnUtc = DateTime.UtcNow
        });

        var suspended = await service.SuspendAsync(created.Data!.ChecklistId, new OtaReadinessActionRequest(), actorId);
        repository.GoLiveChecklists[0].ChecklistStatus = "Live";
        var disabled = await service.DisableAsync(created.Data.ChecklistId, new OtaReadinessActionRequest(), actorId);

        Assert.True(suspended.Success);
        Assert.True(disabled.Success);
        Assert.Equal("Disabled", repository.Connection.Status);
        Assert.All(repository.Queue, item => Assert.Equal("Cancelled", item.QueueStatus));
        Assert.Contains(repository.GoLiveHistory, item => item.Action == "Suspend");
        Assert.Contains(repository.GoLiveHistory, item => item.Action == "Disable");
    }

    private static void SeedPassedScenarioRuns(FakeOtaRepository repository, DateTime? completedOnUtc = null)
    {
        foreach (var scenario in repository.TestScenarios.Where(item => item.IsRequired && (item.ChannelCode is null || item.ChannelCode == repository.Connection.ChannelCode)))
        {
            SeedPassedScenarioRun(repository, scenario.ScenarioCode, completedOnUtc);
        }
    }

    private static OtaConnectionHealthSnapshotRecord HealthySnapshot(FakeOtaRepository repository) => new()
    {
        OtaConnectionHealthSnapshotId = Guid.NewGuid(),
        OtaConnectionId = repository.Connection.OtaConnectionId,
        HotelId = repository.Connection.HotelId,
        OtaChannelId = repository.Connection.OtaChannelId,
        HealthStatus = "Healthy",
        CredentialStatus = "Configured",
        MappingStatus = "Complete",
        AriStatus = "Enabled",
        BookingImportStatus = "Enabled",
        CapturedOnUtc = DateTime.UtcNow
    };

    private static void SeedPassedScenarioRun(FakeOtaRepository repository, string scenarioCode, DateTime? completedOnUtc = null)
    {
        var scenario = repository.TestScenarios.First(item => item.ScenarioCode == scenarioCode);
        repository.TestScenarioRuns.Add(new OtaTestScenarioRunRecord
        {
            OtaTestScenarioRunId = Guid.NewGuid(),
            OtaTestScenarioId = scenario.OtaTestScenarioId,
            ScenarioCode = scenario.ScenarioCode,
            ScenarioName = scenario.ScenarioName,
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            RunStatus = "Passed",
            StartedOnUtc = completedOnUtc ?? DateTime.UtcNow,
            CompletedOnUtc = completedOnUtc ?? DateTime.UtcNow,
            ExecutedBy = Guid.NewGuid()
        });
    }
}
