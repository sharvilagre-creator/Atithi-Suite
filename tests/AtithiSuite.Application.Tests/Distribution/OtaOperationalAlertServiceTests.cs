using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaOperationalAlertServiceTests
{
    [Fact]
    public async Task Alert_lifecycle_supports_acknowledge_resolve_ignore_and_escalate()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaOperationalAlertService(repository);
        var actorId = Guid.NewGuid();
        var alert = await repository.UpsertOperationalAlertAsync(new UpsertOtaOperationalAlertCommand
        {
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            AlertType = "Sync",
            Severity = "Warning",
            AlertStatus = "Open",
            Title = "Sync issue",
            Message = "Sync issue"
        });

        var acknowledged = await service.AcknowledgeAsync(alert.OtaOperationalAlertId, new OtaReadinessActionRequest { Note = "checking" }, actorId);
        var escalated = await service.EscalateAsync(alert.OtaOperationalAlertId, new OtaReadinessActionRequest { Note = "urgent" }, actorId);
        var ignored = await service.IgnoreAsync(alert.OtaOperationalAlertId, new OtaReadinessActionRequest { Note = "duplicate" }, actorId);
        repository.OperationalAlerts[0].AlertStatus = "Open";
        var resolved = await service.ResolveAsync(alert.OtaOperationalAlertId, new OtaReadinessActionRequest { Note = "fixed" }, actorId);

        Assert.True(acknowledged.Success);
        Assert.Equal("Acknowledged", acknowledged.Data!.AlertStatus);
        Assert.True(escalated.Success);
        Assert.Equal("Escalated", escalated.Data!.AlertStatus);
        Assert.True(ignored.Success);
        Assert.Equal("Dismissed", ignored.Data!.AlertStatus);
        Assert.True(resolved.Success);
        Assert.Equal("Resolved", resolved.Data!.AlertStatus);
    }

    [Fact]
    public async Task Alert_update_returns_failure_when_missing()
    {
        var service = new OtaOperationalAlertService(new FakeOtaRepository());

        var result = await service.ResolveAsync(Guid.NewGuid(), new OtaReadinessActionRequest(), Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Contains("OTA_ALERT_NOT_FOUND", result.Message);
    }
}
