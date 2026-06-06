using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class AmenityLookupRepository : IAmenityLookupRepository
{
    private readonly IDbConnectionFactory _db;

    public AmenityLookupRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IReadOnlyList<ActiveAmenityRecord>> ListActiveAmenitiesAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var amenities = await connection.QueryAsync<ActiveAmenityRecord>(new CommandDefinition(
            "dbo.sp_Amenities_Amenities_ListActive",
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return amenities.ToList();
    }
}
