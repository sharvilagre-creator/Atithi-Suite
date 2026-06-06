using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class CommunicationRepository : ICommunicationRepository
{
    private readonly IDbConnectionFactory _db;

    public CommunicationRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IReadOnlyList<Hotel>> ListHotelsAsync(
        Guid? currentUserId,
        bool canViewAll,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<Hotel>(new CommandDefinition(
            "dbo.sp_Communication_Hotels_List",
            new { CurrentUserId = currentUserId, CanViewAll = canViewAll },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<bool> HotelExistsAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_Communication_Hotels_Exists",
            new { HotelId = hotelId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }
}
