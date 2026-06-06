using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaConnectionHealthServiceTests
{
    [Theory]
    [InlineData("Active", true, null, null, "Healthy")]
    [InlineData("Active", true, "Pending", null, "Warning")]
    [InlineData("Active", true, "Failed", null, "Error")]
    [InlineData("Paused", true, null, null, "Suspended")]
    [InlineData("Disabled", true, null, null, "Disabled")]
    [InlineData("Active", false, null, null, "NotConfigured")]
    [InlineData("Active", true, null, "Expired", "NotConfigured")]
    public async Task Capture_projects_connection_health_statuses(string connectionStatus, bool hasCredential, string? queueStatus, string? credentialState, string expected)
    {
        var repository = new FakeOtaRepository();
        repository.Connection.Status = connectionStatus;
        repository.Connection.CredentialReference = hasCredential ? "vault://ota" : null;
        repository.Connection.AccessTokenExpiresOnUtc = credentialState == "Expired" ? DateTime.UtcNow.AddMinutes(-1) : null;
        if (queueStatus is not null)
        {
            repository.Queue.Add(new OtaSyncQueueRecord
            {
                OtaSyncQueueId = Guid.NewGuid(),
                OtaConnectionId = repository.Connection.OtaConnectionId,
                HotelId = repository.Connection.HotelId,
                OtaChannelId = repository.Connection.OtaChannelId,
                QueueStatus = queueStatus,
                SyncType = "Availability",
                ScheduledOnUtc = DateTime.UtcNow,
                CreatedOnUtc = DateTime.UtcNow
            });
        }
        var service = new OtaConnectionHealthService(repository);

        var snapshot = await service.CaptureAsync(repository.Connection.OtaConnectionId);

        Assert.NotNull(snapshot);
        Assert.Equal(expected, snapshot!.HealthStatus);
    }

    [Fact]
    public async Task Capture_deduplicates_operational_alerts_for_same_condition()
    {
        var repository = new FakeOtaRepository();
        repository.Queue.Add(new OtaSyncQueueRecord
        {
            OtaSyncQueueId = Guid.Parse("aaaaaaaa-1111-1111-1111-aaaaaaaaaaaa"),
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            QueueStatus = "Failed",
            SyncType = "Rate",
            ScheduledOnUtc = DateTime.UtcNow,
            CreatedOnUtc = DateTime.UtcNow
        });
        var service = new OtaConnectionHealthService(repository);

        await service.CaptureAsync(repository.Connection.OtaConnectionId);
        await service.CaptureAsync(repository.Connection.OtaConnectionId);

        Assert.Single(repository.OperationalAlerts, item => item.AlertType == "Sync");
        Assert.Equal("Critical", repository.OperationalAlerts.Single(item => item.AlertType == "Sync").Severity);
    }

    [Fact]
    public async Task Dashboard_counts_escalated_alerts_as_open_and_critical()
    {
        var repository = new FakeOtaRepository();
        repository.OperationalAlerts.Add(new OtaOperationalAlertRecord
        {
            OtaOperationalAlertId = Guid.NewGuid(),
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            AlertType = "Sync",
            Severity = "Critical",
            AlertStatus = "Escalated",
            Title = "Escalated sync",
            Message = "Escalated sync",
            CreatedOnUtc = DateTime.UtcNow
        });
        var service = new OtaConnectionHealthService(repository);

        var dashboard = await service.GetDashboardAsync(repository.Connection.HotelId);

        Assert.Equal(1, dashboard.OpenAlerts);
        Assert.Equal(1, dashboard.CriticalAlerts);
    }
}
