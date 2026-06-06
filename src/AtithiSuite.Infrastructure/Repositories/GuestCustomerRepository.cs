using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class GuestCustomerRepository : IGuestCustomerRepository
{
    private readonly IDbConnectionFactory _db;

    public GuestCustomerRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IReadOnlyList<Hotel>> ListHotelsAsync(
        GuestCustomerAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<Hotel>(new CommandDefinition(
            "dbo.sp_GuestCustomer_Hotels_List",
            AccessParameters(accessScope),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<IReadOnlyList<GuestCustomerLookupRow>> ListRatePlansAsync(
        Guid? hotelId,
        GuestCustomerAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<GuestCustomerLookupRow>(new CommandDefinition(
            "dbo.sp_GuestCustomer_RatePlans_List",
            AccessParameters(accessScope, new { HotelId = hotelId }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<bool> HotelExistsAsync(
        Guid hotelId,
        GuestCustomerAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_GuestCustomer_Hotels_Exists",
            AccessParameters(accessScope, new { HotelId = hotelId }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> RatePlanExistsAsync(
        Guid hotelId,
        Guid ratePlanId,
        GuestCustomerAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_GuestCustomer_RatePlans_Exists",
            AccessParameters(accessScope, new { HotelId = hotelId, RatePlanId = ratePlanId }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<GuestCustomerRepositoryPagedResult<GuestCustomerSimpleMasterRow>> ListSimpleMastersAsync(
        GuestCustomerSimpleMasterListQuery query,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_GuestCustomer_SimpleMasters_List",
            new
            {
                query.MasterType,
                query.Search,
                query.Status,
                query.Page,
                query.Size
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var items = (await multi.ReadAsync<GuestCustomerSimpleMasterRow>()).ToList();
        var total = await multi.ReadSingleAsync<int>();
        return new GuestCustomerRepositoryPagedResult<GuestCustomerSimpleMasterRow>(items, total);
    }

    public async Task<GuestCustomerSimpleMasterRow?> GetSimpleMasterAsync(
        string masterType,
        int id,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<GuestCustomerSimpleMasterRow>(new CommandDefinition(
            "dbo.sp_GuestCustomer_SimpleMasters_Get",
            new { MasterType = masterType, Id = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> SimpleMasterCodeExistsAsync(
        string masterType,
        string code,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_GuestCustomer_SimpleMasters_CodeExists",
            new { MasterType = masterType, Code = code, ExcludeId = excludeId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<int> CreateSimpleMasterAsync(
        GuestCustomerSimpleMasterRow row,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_GuestCustomer_SimpleMasters_Create",
            row,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateSimpleMasterAsync(
        GuestCustomerSimpleMasterRow row,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_GuestCustomer_SimpleMasters_Update",
            row,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<bool> SoftDeleteSimpleMasterAsync(
        string masterType,
        int id,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_GuestCustomer_SimpleMasters_Delete",
            new { MasterType = masterType, Id = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<GuestCustomerRepositoryPagedResult<CorporateCustomerRepositoryRow>> ListCorporateCustomersAsync(
        GuestCustomerCorporateCustomerListQuery query,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_GuestCustomer_CorporateCustomers_List",
            AccessParameters(query.AccessScope, new
            {
                query.HotelId,
                query.ContractRatePlanId,
                query.CompanyName,
                query.CorporateCode,
                query.Search,
                query.Status,
                query.Page,
                query.Size
            }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var items = (await multi.ReadAsync<CorporateCustomerRepositoryRow>()).ToList();
        var total = await multi.ReadSingleAsync<int>();
        return new GuestCustomerRepositoryPagedResult<CorporateCustomerRepositoryRow>(items, total);
    }

    public async Task<CorporateCustomerRepositoryRow?> GetCorporateCustomerAsync(
        Guid id,
        GuestCustomerAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CorporateCustomerRepositoryRow>(new CommandDefinition(
            "dbo.sp_GuestCustomer_CorporateCustomers_Get",
            AccessParameters(accessScope, new { Id = id }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> CorporateCustomerCodeExistsAsync(
        Guid hotelId,
        string code,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_GuestCustomer_CorporateCustomers_CodeExists",
            new { HotelId = hotelId, CorporateCode = code, ExcludeId = excludeId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task CreateCorporateCustomerAsync(
        CorporateCustomer corporateCustomer,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_GuestCustomer_CorporateCustomers_Create",
            ToCorporateParameters(corporateCustomer),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateCorporateCustomerAsync(
        CorporateCustomer corporateCustomer,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_GuestCustomer_CorporateCustomers_Update",
            ToCorporateParameters(corporateCustomer),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<bool> SoftDeleteCorporateCustomerAsync(
        Guid id,
        DateTime modifiedOnUtc,
        GuestCustomerAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_GuestCustomer_CorporateCustomers_Delete",
            AccessParameters(accessScope, new { Id = id, ModifiedOnUtc = modifiedOnUtc }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    private static DynamicParameters AccessParameters(GuestCustomerAccessScope accessScope, object? values = null)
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

    private static object ToCorporateParameters(CorporateCustomer row) => new
    {
        row.Id,
        row.HotelId,
        row.CorporateCode,
        row.CompanyName,
        row.ContactPersonName,
        row.Email,
        row.Phone,
        row.BillingAddress,
        row.TaxRegistrationNumber,
        row.CreditLimit,
        row.PaymentTermsDays,
        row.ContractRatePlanId,
        row.Status,
        row.CreatedBy,
        row.CreatedOnUtc,
        row.ModifiedBy,
        row.ModifiedOnUtc,
        row.IsDeleted,
        row.Remarks
    };
}
