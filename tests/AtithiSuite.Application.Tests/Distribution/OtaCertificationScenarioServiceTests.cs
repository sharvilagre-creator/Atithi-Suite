using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaCertificationScenarioServiceTests
{
    [Fact]
    public async Task RunScenario_masks_sensitive_payloads_and_updates_checklist_evidence()
    {
        var repository = new FakeOtaRepository();
        var readiness = new OtaGoLiveReadinessService(repository);
        await readiness.CreateChecklistAsync(new CreateOtaGoLiveChecklistRequest { OtaConnectionId = repository.Connection.OtaConnectionId }, Guid.NewGuid());
        var service = new OtaCertificationScenarioService(repository);
        var scenario = repository.TestScenarios.First(item => item.ScenarioCode == "CONFIG_CONNECTION_TEST");

        var result = await service.RunScenarioAsync(scenario.OtaTestScenarioId, new RunOtaTestScenarioRequest
        {
            OtaConnectionId = repository.Connection.OtaConnectionId,
            RequestPayload = """{"credentialReference":"vault://ota","token":"plain","nested":{"cardNumber":"4111111111111111"}}"""
        }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("Passed", result.Data!.RunStatus);
        Assert.Contains("***MASKED***", repository.TestScenarioRuns.Single().RequestPayload, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(repository.GoLiveChecklistItems, item => item.ItemCode == "CERTIFICATION_RUNS_PASSED");
    }

    [Fact]
    public async Task RunScenario_fails_mapping_and_ari_checks_when_prerequisites_are_missing()
    {
        var repository = new FakeOtaRepository { MappingComplete = false };
        repository.Connection.IsAriSyncEnabled = true;
        var service = new OtaCertificationScenarioService(repository);
        var roomMapping = repository.TestScenarios.First(item => item.ScenarioCode == "ROOM_MAPPING");
        var ari = repository.TestScenarios.First(item => item.ScenarioCode == "ARI_AVAILABILITY_PUSH");

        var mappingResult = await service.RunScenarioAsync(roomMapping.OtaTestScenarioId, new RunOtaTestScenarioRequest { OtaConnectionId = repository.Connection.OtaConnectionId }, Guid.NewGuid());
        var ariResult = await service.RunScenarioAsync(ari.OtaTestScenarioId, new RunOtaTestScenarioRequest { OtaConnectionId = repository.Connection.OtaConnectionId }, Guid.NewGuid());

        Assert.False(mappingResult.Success);
        Assert.Equal("Failed", mappingResult.Data!.RunStatus);
        Assert.False(ariResult.Success);
        Assert.Equal("Failed", ariResult.Data!.RunStatus);
    }

    [Fact]
    public async Task RunScenario_skips_channel_specific_scenarios_for_other_channels()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaCertificationScenarioService(repository);
        var goMmtPayment = repository.TestScenarios.First(item => item.ScenarioCode == "PAYMENT_STATUS_IMPORT");

        var result = await service.RunScenarioAsync(goMmtPayment.OtaTestScenarioId, new RunOtaTestScenarioRequest { OtaConnectionId = repository.Connection.OtaConnectionId }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("Skipped", result.Data!.RunStatus);
    }

    [Fact]
    public async Task ListRuns_applies_connection_status_and_paging_filters()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaCertificationScenarioService(repository);
        var scenario = repository.TestScenarios.First();
        repository.TestScenarioRuns.Add(new OtaTestScenarioRunRecord
        {
            OtaTestScenarioRunId = Guid.NewGuid(),
            OtaTestScenarioId = scenario.OtaTestScenarioId,
            ScenarioCode = scenario.ScenarioCode,
            ScenarioName = scenario.ScenarioName,
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            RunStatus = "Failed",
            StartedOnUtc = DateTime.UtcNow,
            ExecutedBy = Guid.NewGuid()
        });

        var runs = await service.ListRunsAsync(new OtaListQueryDto { ConnectionId = repository.Connection.OtaConnectionId, Status = "Failed", PageSize = 10 });

        Assert.Single(runs.Items);
        Assert.Equal("Failed", runs.Items[0].RunStatus);
    }
}
