using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class SourceChannelRepository : ISourceChannelRepository
{
    private readonly IDbConnectionFactory _db;

    public SourceChannelRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IReadOnlyList<Hotel>> ListHotelsAsync(
        SourceChannelAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<Hotel>(new CommandDefinition(
            "dbo.sp_SourceChannels_Hotels_List",
            AccessParameters(accessScope),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<bool> HotelExistsAsync(
        Guid hotelId,
        SourceChannelAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_SourceChannels_Hotels_Exists",
            AccessParameters(accessScope, new { HotelId = hotelId }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<SourceChannelRepositoryPagedResult<BookingSource>> ListBookingSourcesAsync(
        SourceChannelBookingSourceListQuery query,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_SourceChannels_BookingSources_List",
            new
            {
                query.Search,
                query.SourceType,
                query.Status,
                query.Sort,
                query.Page,
                query.Size
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var items = (await multi.ReadAsync<BookingSource>()).ToList();
        var total = await multi.ReadSingleAsync<int>();
        return new SourceChannelRepositoryPagedResult<BookingSource>(items, total);
    }

    public async Task<BookingSource?> GetBookingSourceAsync(int id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<BookingSource>(new CommandDefinition(
            "dbo.sp_SourceChannels_BookingSources_Get",
            new { Id = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> BookingSourceCodeExistsAsync(
        string bookingSourceCode,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_SourceChannels_BookingSources_CodeExists",
            new { BookingSourceCode = bookingSourceCode, ExcludeId = excludeId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<int> CreateBookingSourceAsync(BookingSource bookingSource, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_SourceChannels_BookingSources_Create",
            ToBookingSourceParameters(bookingSource),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateBookingSourceAsync(BookingSource bookingSource, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_SourceChannels_BookingSources_Update",
            ToBookingSourceParameters(bookingSource),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<bool> SoftDeleteBookingSourceAsync(
        int id,
        DateTime modifiedOnUtc,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_SourceChannels_BookingSources_Delete",
            new { Id = id, ModifiedOnUtc = modifiedOnUtc },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<SourceChannelRepositoryPagedResult<TravelAgentRepositoryRow>> ListTravelAgentsAsync(
        SourceChannelTravelAgentListQuery query,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_SourceChannels_TravelAgents_List",
            AccessParameters(query.AccessScope, new
            {
                query.HotelId,
                query.Search,
                query.AgentType,
                query.Status,
                query.Sort,
                query.Page,
                query.Size
            }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var items = (await multi.ReadAsync<TravelAgentRepositoryRow>()).ToList();
        var total = await multi.ReadSingleAsync<int>();
        return new SourceChannelRepositoryPagedResult<TravelAgentRepositoryRow>(items, total);
    }

    public async Task<TravelAgentRepositoryRow?> GetTravelAgentAsync(
        Guid hotelId,
        Guid id,
        SourceChannelAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<TravelAgentRepositoryRow>(new CommandDefinition(
            "dbo.sp_SourceChannels_TravelAgents_Get",
            AccessParameters(accessScope, new { HotelId = hotelId, Id = id }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> TravelAgentCodeExistsAsync(
        Guid hotelId,
        string agentCode,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_SourceChannels_TravelAgents_CodeExists",
            new { HotelId = hotelId, AgentCode = agentCode, ExcludeId = excludeId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task CreateTravelAgentAsync(TravelAgent travelAgent, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_SourceChannels_TravelAgents_Create",
            ToTravelAgentParameters(travelAgent),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateTravelAgentAsync(TravelAgent travelAgent, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_SourceChannels_TravelAgents_Update",
            ToTravelAgentParameters(travelAgent),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<bool> SoftDeleteTravelAgentAsync(
        Guid hotelId,
        Guid id,
        DateTime modifiedOnUtc,
        SourceChannelAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_SourceChannels_TravelAgents_Delete",
            AccessParameters(accessScope, new { HotelId = hotelId, Id = id, ModifiedOnUtc = modifiedOnUtc }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    private static DynamicParameters AccessParameters(SourceChannelAccessScope accessScope, object? values = null)
    {
        var parameters = new DynamicParameters(values);
        parameters.Add("CurrentUserId", accessScope.CurrentUserId);
        parameters.Add("CanViewAll", accessScope.CanViewAll);
        parameters.Add("HotelAccessIdsCsv", ToCsv(accessScope.HotelAccessIds));
        return parameters;
    }

    private static string? ToCsv(IReadOnlyCollection<Guid>? values)
    {
        var ids = values?
            .Where(value => value != Guid.Empty)
            .Distinct()
            .Select(value => value.ToString("D"))
            .ToArray();

        return ids is { Length: > 0 } ? string.Join(",", ids) : null;
    }

    private static object ToBookingSourceParameters(BookingSource row) => new
    {
        row.Id,
        row.BookingSourceCode,
        row.BookingSourceName,
        row.SourceType,
        row.CommissionApplicable,
        row.DefaultCommissionType,
        row.DefaultCommissionValue,
        row.ExternalSourceCode,
        row.DisplayOrder,
        row.Status,
        row.CreatedOnUtc,
        row.ModifiedOnUtc,
        row.IsDeleted
    };

    private static object ToTravelAgentParameters(TravelAgent row) => new
    {
        row.Id,
        row.HotelId,
        row.AgentCode,
        row.AgentName,
        row.AgentType,
        row.ContactPersonName,
        row.Email,
        row.Phone,
        row.BillingAddress,
        row.TaxRegistrationNumber,
        row.CommissionType,
        row.CommissionValue,
        row.PaymentTermsDays,
        row.ExternalAgentCode,
        row.Status,
        row.CreatedBy,
        row.CreatedOnUtc,
        row.ModifiedBy,
        row.ModifiedOnUtc,
        row.IsDeleted,
        row.Remarks
    };
}
