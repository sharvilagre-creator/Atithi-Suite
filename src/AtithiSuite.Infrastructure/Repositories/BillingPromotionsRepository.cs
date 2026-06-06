using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class BillingPromotionsRepository : IBillingPromotionsRepository
{
    private readonly IDbConnectionFactory _db;

    public BillingPromotionsRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IReadOnlyList<Hotel>> ListHotelsAsync(
        BillingPromotionsAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<Hotel>(new CommandDefinition(
            "dbo.sp_BillingPromotions_Hotels_List",
            AccessParameters(accessScope),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<IReadOnlyList<BillingPromotionsLookupRow>> ListRoomTypesAsync(
        BillingPromotionsAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<BillingPromotionsLookupRow>(new CommandDefinition(
            "dbo.sp_BillingPromotions_RoomTypes_List",
            AccessParameters(accessScope),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<IReadOnlyList<BillingPromotionsLookupRow>> ListRatePlansAsync(
        BillingPromotionsAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<BillingPromotionsLookupRow>(new CommandDefinition(
            "dbo.sp_BillingPromotions_RatePlans_List",
            AccessParameters(accessScope),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<bool> HotelExistsAsync(
        Guid hotelId,
        BillingPromotionsAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_BillingPromotions_Hotels_Exists",
            AccessParameters(accessScope, new { HotelId = hotelId }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<BillingPromotionsRepositoryPagedResult<PaymentMethod>> ListPaymentMethodsAsync(
        BillingPromotionsPaymentMethodListQuery query,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_BillingPromotions_PaymentMethods_List",
            new
            {
                query.Search,
                query.Status,
                query.Sort,
                query.Page,
                query.Size
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var items = (await multi.ReadAsync<PaymentMethod>()).ToList();
        var total = await multi.ReadSingleAsync<int>();
        return new BillingPromotionsRepositoryPagedResult<PaymentMethod>(items, total);
    }

    public async Task<PaymentMethod?> GetPaymentMethodAsync(int id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<PaymentMethod>(new CommandDefinition(
            "dbo.sp_BillingPromotions_PaymentMethods_Get",
            new { Id = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> PaymentMethodCodeExistsAsync(
        string paymentMethodCode,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_BillingPromotions_PaymentMethods_CodeExists",
            new { PaymentMethodCode = paymentMethodCode, ExcludeId = excludeId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<int> CreatePaymentMethodAsync(PaymentMethod paymentMethod, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_BillingPromotions_PaymentMethods_Create",
            ToPaymentMethodParameters(paymentMethod),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdatePaymentMethodAsync(PaymentMethod paymentMethod, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_BillingPromotions_PaymentMethods_Update",
            ToPaymentMethodParameters(paymentMethod),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<bool> SoftDeletePaymentMethodAsync(int id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_BillingPromotions_PaymentMethods_Delete",
            new { Id = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    public async Task<BillingPromotionsRepositoryPagedResult<PromoCodeRepositoryRow>> ListPromoCodesAsync(
        BillingPromotionsPromoCodeListQuery query,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_BillingPromotions_PromoCodes_List",
            AccessParameters(query.AccessScope, new
            {
                query.HotelId,
                query.Search,
                query.DiscountType,
                query.Status,
                query.Sort,
                query.Page,
                query.Size
            }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var items = (await multi.ReadAsync<PromoCodeRepositoryRow>()).ToList();
        var roomTypeRows = await multi.ReadAsync<PromoAssignmentRow>();
        var ratePlanRows = await multi.ReadAsync<PromoAssignmentRow>();
        var total = await multi.ReadSingleAsync<int>();
        AttachAssignments(items, roomTypeRows, ratePlanRows);
        return new BillingPromotionsRepositoryPagedResult<PromoCodeRepositoryRow>(items, total);
    }

    public async Task<PromoCodeRepositoryRow?> GetPromoCodeAsync(
        Guid id,
        BillingPromotionsAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_BillingPromotions_PromoCodes_Get",
            AccessParameters(accessScope, new { Id = id }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var promoCode = await multi.ReadSingleOrDefaultAsync<PromoCodeRepositoryRow>();
        if (promoCode is null)
        {
            return null;
        }

        var roomTypeRows = await multi.ReadAsync<PromoAssignmentRow>();
        var ratePlanRows = await multi.ReadAsync<PromoAssignmentRow>();
        AttachAssignments([promoCode], roomTypeRows, ratePlanRows);
        return promoCode;
    }

    public async Task<bool> PromoCodeExistsAsync(
        Guid hotelId,
        string code,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "dbo.sp_BillingPromotions_PromoCodes_CodeExists",
            new { HotelId = hotelId, Code = code, ExcludeId = excludeId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<int> CountValidRoomTypesAsync(
        Guid hotelId,
        IReadOnlyCollection<Guid> roomTypeIds,
        BillingPromotionsAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        if (roomTypeIds.Count == 0)
        {
            return 0;
        }

        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_BillingPromotions_RoomTypes_CountValid",
            AccessParameters(accessScope, new { HotelId = hotelId, RoomTypeIdsCsv = ToCsv(roomTypeIds) }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<int> CountValidRatePlansAsync(
        Guid hotelId,
        IReadOnlyCollection<Guid> ratePlanIds,
        BillingPromotionsAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        if (ratePlanIds.Count == 0)
        {
            return 0;
        }

        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_BillingPromotions_RatePlans_CountValid",
            AccessParameters(accessScope, new { HotelId = hotelId, RatePlanIdsCsv = ToCsv(ratePlanIds) }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task CreatePromoCodeAsync(PromoCode promoCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "dbo.sp_BillingPromotions_PromoCodes_Create",
                ToPromoCodeParameters(promoCode),
                transaction,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
            await ReplaceAssignmentsAsync(connection, transaction, promoCode, cancellationToken);
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdatePromoCodeAsync(PromoCode promoCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
                "dbo.sp_BillingPromotions_PromoCodes_Update",
                ToPromoCodeParameters(promoCode),
                transaction,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

            if (affected == 0)
            {
                transaction.Rollback();
                return false;
            }

            await ReplaceAssignmentsAsync(connection, transaction, promoCode, cancellationToken);
            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> SoftDeletePromoCodeAsync(
        Guid id,
        DateTime modifiedOnUtc,
        BillingPromotionsAccessScope accessScope,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_BillingPromotions_PromoCodes_Delete",
            AccessParameters(accessScope, new { Id = id, ModifiedOnUtc = modifiedOnUtc }),
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    private static DynamicParameters AccessParameters(BillingPromotionsAccessScope accessScope, object? values = null)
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

    private static object ToPaymentMethodParameters(PaymentMethod row) => new
    {
        row.Id,
        row.PaymentMethodCode,
        row.PaymentMethodName,
        row.RequiresReferenceNumber,
        row.IsOnline,
        row.DisplayOrder,
        row.Status,
        row.CreatedOnUtc,
        row.IsDeleted
    };

    private static object ToPromoCodeParameters(PromoCode row) => new
    {
        row.Id,
        row.HotelId,
        row.Code,
        row.PromoName,
        row.Description,
        row.DiscountType,
        row.DiscountValue,
        row.MinimumBookingAmount,
        row.MaximumDiscountAmount,
        row.ValidFrom,
        row.ValidTo,
        row.UsageLimit,
        row.PerCustomerLimit,
        row.UsedCount,
        row.IsPublic,
        row.Status,
        row.CreatedBy,
        row.CreatedOnUtc,
        row.ModifiedBy,
        row.ModifiedOnUtc,
        row.IsDeleted
    };

    private static async Task ReplaceAssignmentsAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        PromoCode promoCode,
        CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_BillingPromotions_PromoCodes_ClearAssignments",
            new { PromoCodeId = promoCode.Id },
            transaction,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        foreach (var roomType in promoCode.RoomTypes)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "dbo.sp_BillingPromotions_PromoCodes_AddRoomType",
                new { roomType.PromoCodeId, roomType.HotelId, roomType.RoomTypeId },
                transaction,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
        }

        foreach (var ratePlan in promoCode.RatePlans)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "dbo.sp_BillingPromotions_PromoCodes_AddRatePlan",
                new { ratePlan.PromoCodeId, ratePlan.HotelId, ratePlan.RatePlanId },
                transaction,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
        }
    }

    private static void AttachAssignments(
        IReadOnlyList<PromoCodeRepositoryRow> items,
        IEnumerable<PromoAssignmentRow> roomTypeRows,
        IEnumerable<PromoAssignmentRow> ratePlanRows)
    {
        var roomTypes = roomTypeRows
            .GroupBy(row => row.PromoCodeId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<Guid>)group.Select(row => row.AssignmentId).Distinct().ToArray());
        var ratePlans = ratePlanRows
            .GroupBy(row => row.PromoCodeId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<Guid>)group.Select(row => row.AssignmentId).Distinct().ToArray());

        foreach (var item in items)
        {
            item.ApplicableRoomTypeIds = roomTypes.GetValueOrDefault(item.Id, Array.Empty<Guid>());
            item.ApplicableRatePlanIds = ratePlans.GetValueOrDefault(item.Id, Array.Empty<Guid>());
        }
    }

    private sealed class PromoAssignmentRow
    {
        public Guid PromoCodeId { get; set; }
        public Guid AssignmentId { get; set; }
    }
}
