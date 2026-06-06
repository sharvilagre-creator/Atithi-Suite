using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaReconciliationServiceTests
{
    [Fact]
    public async Task CreateRun_QueuesPlannedMismatchShell()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaReconciliationService(repository);

        var result = await service.CreateRunAsync(new OtaReconciliationRunRequest
        {
            HotelId = repository.Connection.HotelId,
            OtaConnectionId = repository.Connection.OtaConnectionId,
            RunType = "BookingReference",
            FromDate = new DateOnly(2026, 6, 1),
            ToDate = new DateOnly(2026, 6, 7)
        }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("Queued", result.Data!.RunStatus);
        Assert.Contains("mismatches", result.Data.SummaryJson);
    }

    [Fact]
    public async Task ListAriMatrixRows_ReturnsMismatchRowsFromRepository()
    {
        var repository = new FakeOtaRepository();
        repository.AriMatrixRows.Add(new()
        {
            Date = new DateOnly(2026, 6, 1),
            RoomTypeId = Guid.NewGuid(),
            RoomTypeName = "Deluxe",
            PmsRoomsToSell = 4,
            LastPushedRoomsToSell = 3,
            HasMismatch = true
        });
        var service = new OtaReconciliationService(repository);

        var rows = await service.ListAriMatrixRowsAsync(new OtaAriMatrixQueryDto
        {
            HotelId = repository.Connection.HotelId,
            ConnectionId = repository.Connection.OtaConnectionId,
            FromDate = new DateOnly(2026, 6, 1),
            ToDate = new DateOnly(2026, 6, 1),
            MismatchOnly = true
        });

        var row = Assert.Single(rows);
        Assert.True(row.HasMismatch);
        Assert.Equal(4, row.PmsRoomsToSell);
        Assert.Equal(3, row.LastPushedRoomsToSell);
    }
}
