using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class OtaBookingImportLookupRepository : IOtaBookingImportLookupRepository
{
    private readonly IDbConnectionFactory _db;

    public OtaBookingImportLookupRepository(IDbConnectionFactory db) => _db = db;

    public Task<int?> ResolveBookingSourceIdAsync(CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<int?>("dbo.sp_Distribution_OtaBookingImport_BookingSourceResolve", null, cancellationToken);

    public Task<int?> ResolveCustomerTypeIdAsync(CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<int?>("dbo.sp_Distribution_OtaBookingImport_CustomerTypeResolve", null, cancellationToken);

    public Task<int?> ResolveGuestTypeIdAsync(CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<int?>("dbo.sp_Distribution_OtaBookingImport_GuestTypeResolve", null, cancellationToken);

    public Task<Guid?> ResolveTravelAgentIdAsync(
        Guid hotelId,
        string? channelCode,
        string? channelName,
        string? externalHotelCode,
        CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<Guid?>(
            "dbo.sp_Distribution_OtaBookingImport_TravelAgentResolve",
            new
            {
                HotelId = hotelId,
                ChannelCode = NormalizeToken(channelCode),
                ChannelName = NormalizeToken(channelName),
                ExternalHotelCode = NormalizeToken(externalHotelCode)
            },
            cancellationToken);

    private async Task<T?> QuerySingleOrDefaultAsync<T>(string procedureName, object? parameters, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<T>(new CommandDefinition(
            procedureName,
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    private static string? NormalizeToken(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : new string(value.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
}
