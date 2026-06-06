using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class ExpediaReconciliationTests
{
    [Fact]
    public async Task CreateRunAsync_IncludesExpediaMismatchTypes()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.ChannelCode = "EXPEDIA";
        repository.Connection.ChannelName = "Expedia";
        repository.Connection.OtaChannelId = 3;
        var service = new OtaReconciliationService(repository);

        var result = await service.CreateRunAsync(new OtaReconciliationRunRequest
        {
            HotelId = repository.Connection.HotelId,
            OtaConnectionId = repository.Connection.OtaConnectionId,
            RunType = "ExpediaOperational"
        }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Contains("EXPEDIA", result.Data!.SummaryJson, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PmsMissingBooking", result.Data.SummaryJson, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UnconfirmedImport", result.Data.SummaryJson, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PmsStillConfirmedAfterCancellation", result.Data.SummaryJson, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("StaleAriState", result.Data.SummaryJson, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UnresolvedModification", result.Data.SummaryJson, StringComparison.OrdinalIgnoreCase);
    }
}
