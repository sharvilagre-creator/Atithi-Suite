using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;
using Polly;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class LinenLaundryRepository : ILinenLaundryRepository
{
    private readonly IDbConnectionFactory _db;
    private readonly IAsyncPolicy _retry;

    public LinenLaundryRepository(IDbConnectionFactory db, IAsyncPolicy retry)
    {
        _db = db;
        _retry = retry;
    }

    public async Task<LinenDashboardRecord> GetDashboardAsync(LinenDashboardCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var summary = await connection.QuerySingleAsync<LinenDashboardSummaryRecord>(new CommandDefinition(
            """
            SELECT
                SUM(CASE WHEN b.ConditionStatus = 'Clean' THEN b.QuantityOnHand ELSE 0 END) AS CleanStock,
                SUM(CASE WHEN b.ConditionStatus = 'Dirty' THEN b.QuantityOnHand ELSE 0 END) AS DirtyStock,
                SUM(CASE WHEN b.ConditionStatus = 'InLaundry' THEN b.QuantityOnHand ELSE 0 END) AS InLaundryStock,
                SUM(CASE WHEN b.ConditionStatus = 'Damaged' THEN b.QuantityOnHand ELSE 0 END) AS DamagedStock,
                SUM(CASE WHEN b.ConditionStatus = 'Lost' THEN b.QuantityOnHand ELSE 0 END) AS LostStock,
                (SELECT COUNT(1) FROM dbo.LaundryOutwards o WHERE o.HotelId = @HotelId AND o.Status IN ('Sent','PartiallyReceived')) AS PendingOutwards,
                (SELECT COUNT(1) FROM dbo.LaundryInwards i WHERE i.HotelId = @HotelId AND i.Status = 'Draft') AS PendingInwards,
                SUM(b.QuantityOnHand * i.ReplacementCost) AS ReplacementValue,
                (SELECT COALESCE(SUM(CleaningChargeAmount), 0) FROM dbo.LaundryInwards li WHERE li.HotelId = @HotelId AND li.Status = 'Posted' AND li.ReceivedDateTimeUtc >= DATEFROMPARTS(YEAR(SYSUTCDATETIME()), MONTH(SYSUTCDATETIME()), 1)) AS LaundryChargesMonthToDate
            FROM dbo.LinenStockBalances b
            JOIN dbo.LinenItems i ON i.LinenItemId = b.LinenItemId
            WHERE b.HotelId = @HotelId
              AND (@LocationId IS NULL OR b.LinenLocationId = @LocationId);
            """,
            command,
            cancellationToken: cancellationToken));

        var lowStock = await ListStockBalancesAsync(new LinenStockBalanceListCommand
        {
            HotelId = command.HotelId,
            LowStockOnly = true,
            PageNumber = 1,
            PageSize = 10
        }, cancellationToken);

        var pending = await ListDocumentsAsync("laundry-outwards", new LinenDocumentListCommand
        {
            HotelId = command.HotelId,
            Status = "Sent",
            PageNumber = 1,
            PageSize = 10
        }, cancellationToken);

        return new LinenDashboardRecord
        {
            HotelId = command.HotelId,
            BusinessDate = command.BusinessDate,
            Summary = summary,
            LowStockItems = lowStock.Items,
            PendingLaundry = pending.Items
        };
    }

    public async Task<LinenPagedRecord<LinenCategoryRecord>> ListCategoriesAsync(LinenListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var where = new List<string> { "HotelId = @HotelId" };
        var parameters = Params(command);
        if (!string.IsNullOrWhiteSpace(command.Status)) where.Add("Status = @Status");
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            where.Add("(CategoryCode LIKE @SearchLike OR CategoryName LIKE @SearchLike)");
            parameters.Add("SearchLike", $"%{command.Search}%");
        }

        var whereSql = string.Join(" AND ", where);
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(1) FROM dbo.LinenItemCategories WHERE {whereSql};", parameters, cancellationToken: cancellationToken));
        var rows = (await connection.QueryAsync<LinenCategoryRecord>(new CommandDefinition(
            $"""
            SELECT LinenItemCategoryId, HotelId, CategoryCode, CategoryName, Description, Status, CreatedOnUtc, ModifiedOnUtc, RowVersion
            FROM dbo.LinenItemCategories
            WHERE {whereSql}
            ORDER BY CategoryName
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """,
            parameters,
            cancellationToken: cancellationToken))).AsList();
        return Page(command.HotelId, rows, total, command.PageNumber, command.PageSize);
    }

    public async Task<LinenCategoryRecord> SaveCategoryAsync(SaveLinenCategoryCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await QuerySingleWithSqlHandlingAsync<LinenCategoryRecord>(connection, new CommandDefinition(
            """
            DECLARE @Id UNIQUEIDENTIFIER = COALESCE(@LinenItemCategoryId, NEWID());
            IF EXISTS (SELECT 1 FROM dbo.LinenItemCategories WHERE LinenItemCategoryId = @Id AND HotelId = @HotelId)
                UPDATE dbo.LinenItemCategories
                SET CategoryName = @CategoryName,
                    Description = @Description,
                    Status = @Status,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE LinenItemCategoryId = @Id AND HotelId = @HotelId;
            ELSE
                INSERT INTO dbo.LinenItemCategories (LinenItemCategoryId, HotelId, CategoryCode, CategoryName, Description, Status, CreatedBy)
                VALUES (@Id, @HotelId, @CategoryCode, @CategoryName, @Description, @Status, @ActorUserId);

            SELECT LinenItemCategoryId, HotelId, CategoryCode, CategoryName, Description, Status, CreatedOnUtc, ModifiedOnUtc, RowVersion
            FROM dbo.LinenItemCategories
            WHERE LinenItemCategoryId = @Id;
            """,
            command,
            cancellationToken: cancellationToken));
    }

    public async Task<LinenPagedRecord<LinenItemRecord>> ListItemsAsync(LinenItemListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var where = new List<string> { "i.HotelId = @HotelId" };
        var parameters = Params(command);
        if (!string.IsNullOrWhiteSpace(command.Status)) where.Add("i.Status = @Status");
        if (command.CategoryId.HasValue) where.Add("i.LinenItemCategoryId = @CategoryId");
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            where.Add("(i.ItemCode LIKE @SearchLike OR i.ItemName LIKE @SearchLike OR c.CategoryName LIKE @SearchLike)");
            parameters.Add("SearchLike", $"%{command.Search}%");
        }

        var whereSql = string.Join(" AND ", where);
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(1) FROM dbo.LinenItems i JOIN dbo.LinenItemCategories c ON c.LinenItemCategoryId = i.LinenItemCategoryId WHERE {whereSql};", parameters, cancellationToken: cancellationToken));
        var rows = (await connection.QueryAsync<LinenItemRecord>(new CommandDefinition(
            $"""
            SELECT i.LinenItemId, i.HotelId, i.LinenItemCategoryId, c.CategoryName, i.ItemCode, i.ItemName,
                   i.UnitOfMeasure, i.StandardIssueQty, i.ReplacementCost, i.ExpectedLifeCycles,
                   i.Reusable, i.TrackSerialNumber, i.Status, i.CreatedOnUtc, i.ModifiedOnUtc, i.RowVersion
            FROM dbo.LinenItems i
            JOIN dbo.LinenItemCategories c ON c.LinenItemCategoryId = i.LinenItemCategoryId
            WHERE {whereSql}
            ORDER BY i.ItemName
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """,
            parameters,
            cancellationToken: cancellationToken))).AsList();
        return Page(command.HotelId, rows, total, command.PageNumber, command.PageSize);
    }

    public async Task<LinenItemRecord> SaveItemAsync(SaveLinenItemCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await QuerySingleWithSqlHandlingAsync<LinenItemRecord>(connection, new CommandDefinition(
            """
            DECLARE @Id UNIQUEIDENTIFIER = COALESCE(@LinenItemId, NEWID());
            IF NOT EXISTS (SELECT 1 FROM dbo.LinenItemCategories WHERE LinenItemCategoryId = @LinenItemCategoryId AND HotelId = @HotelId)
                THROW 51010, 'Linen item category does not belong to the selected hotel.', 1;

            IF EXISTS (SELECT 1 FROM dbo.LinenItems WHERE LinenItemId = @Id AND HotelId = @HotelId)
                UPDATE dbo.LinenItems
                SET LinenItemCategoryId = @LinenItemCategoryId,
                    ItemName = @ItemName,
                    UnitOfMeasure = @UnitOfMeasure,
                    StandardIssueQty = @StandardIssueQty,
                    ReplacementCost = @ReplacementCost,
                    ExpectedLifeCycles = @ExpectedLifeCycles,
                    Reusable = @Reusable,
                    TrackSerialNumber = @TrackSerialNumber,
                    Status = @Status,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE LinenItemId = @Id AND HotelId = @HotelId;
            ELSE
                INSERT INTO dbo.LinenItems (LinenItemId, HotelId, LinenItemCategoryId, ItemCode, ItemName, UnitOfMeasure, StandardIssueQty, ReplacementCost, ExpectedLifeCycles, Reusable, TrackSerialNumber, Status, CreatedBy)
                VALUES (@Id, @HotelId, @LinenItemCategoryId, @ItemCode, @ItemName, @UnitOfMeasure, @StandardIssueQty, @ReplacementCost, @ExpectedLifeCycles, @Reusable, @TrackSerialNumber, @Status, @ActorUserId);

            SELECT i.LinenItemId, i.HotelId, i.LinenItemCategoryId, c.CategoryName, i.ItemCode, i.ItemName,
                   i.UnitOfMeasure, i.StandardIssueQty, i.ReplacementCost, i.ExpectedLifeCycles,
                   i.Reusable, i.TrackSerialNumber, i.Status, i.CreatedOnUtc, i.ModifiedOnUtc, i.RowVersion
            FROM dbo.LinenItems i
            JOIN dbo.LinenItemCategories c ON c.LinenItemCategoryId = i.LinenItemCategoryId
            WHERE i.LinenItemId = @Id;
            """,
            command,
            cancellationToken: cancellationToken));
    }

    public async Task<LinenPagedRecord<LinenLocationRecord>> ListLocationsAsync(LinenLocationListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var where = new List<string> { "HotelId = @HotelId" };
        var parameters = Params(command);
        if (!string.IsNullOrWhiteSpace(command.Status)) where.Add("Status = @Status");
        if (!string.IsNullOrWhiteSpace(command.LocationType)) where.Add("LocationType = @LocationType");
        if (command.StockHoldingOnly == true) where.Add("IsStockHolding = 1");
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            where.Add("(LocationCode LIKE @SearchLike OR LocationName LIKE @SearchLike)");
            parameters.Add("SearchLike", $"%{command.Search}%");
        }

        var whereSql = string.Join(" AND ", where);
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(1) FROM dbo.LinenLocations WHERE {whereSql};", parameters, cancellationToken: cancellationToken));
        var rows = (await connection.QueryAsync<LinenLocationRecord>(new CommandDefinition(
            $"""
            SELECT LinenLocationId, HotelId, LocationCode, LocationName, LocationType, RoomId, FloorId, VendorId, IsStockHolding, Status, CreatedOnUtc, ModifiedOnUtc, RowVersion
            FROM dbo.LinenLocations
            WHERE {whereSql}
            ORDER BY LocationType, LocationName
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """,
            parameters,
            cancellationToken: cancellationToken))).AsList();
        return Page(command.HotelId, rows, total, command.PageNumber, command.PageSize);
    }

    public async Task<LinenLocationRecord> SaveLocationAsync(SaveLinenLocationCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await QuerySingleWithSqlHandlingAsync<LinenLocationRecord>(connection, new CommandDefinition(
            """
            DECLARE @Id UNIQUEIDENTIFIER = COALESCE(@LinenLocationId, NEWID());
            IF @RoomId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Rooms WHERE RoomId = @RoomId AND HotelId = @HotelId)
                THROW 51011, 'Room does not belong to the selected hotel.', 1;

            IF EXISTS (SELECT 1 FROM dbo.LinenLocations WHERE LinenLocationId = @Id AND HotelId = @HotelId)
                UPDATE dbo.LinenLocations
                SET LocationName = @LocationName,
                    LocationType = @LocationType,
                    RoomId = @RoomId,
                    FloorId = @FloorId,
                    VendorId = @VendorId,
                    IsStockHolding = @IsStockHolding,
                    Status = @Status,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE LinenLocationId = @Id AND HotelId = @HotelId;
            ELSE
                INSERT INTO dbo.LinenLocations (LinenLocationId, HotelId, LocationCode, LocationName, LocationType, RoomId, FloorId, VendorId, IsStockHolding, Status, CreatedBy)
                VALUES (@Id, @HotelId, @LocationCode, @LocationName, @LocationType, @RoomId, @FloorId, @VendorId, @IsStockHolding, @Status, @ActorUserId);

            SELECT LinenLocationId, HotelId, LocationCode, LocationName, LocationType, RoomId, FloorId, VendorId, IsStockHolding, Status, CreatedOnUtc, ModifiedOnUtc, RowVersion
            FROM dbo.LinenLocations
            WHERE LinenLocationId = @Id;
            """,
            command,
            cancellationToken: cancellationToken));
    }

    public async Task<LinenParLevelRecord> SaveParLevelAsync(SaveLinenParLevelCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await QuerySingleWithSqlHandlingAsync<LinenParLevelRecord>(connection, new CommandDefinition(
            """
            DECLARE @Id UNIQUEIDENTIFIER = COALESCE(@LinenParLevelId, NEWID());
            IF NOT EXISTS (SELECT 1 FROM dbo.LinenLocations WHERE LinenLocationId = @LinenLocationId AND HotelId = @HotelId)
                THROW 51012, 'Linen location does not belong to the selected hotel.', 1;
            IF NOT EXISTS (SELECT 1 FROM dbo.LinenItems WHERE LinenItemId = @LinenItemId AND HotelId = @HotelId)
                THROW 51013, 'Linen item does not belong to the selected hotel.', 1;

            IF EXISTS (SELECT 1 FROM dbo.LinenParLevels WHERE LinenParLevelId = @Id AND HotelId = @HotelId)
                UPDATE dbo.LinenParLevels
                SET MinimumStockQty = @MinimumStockQty,
                    MaximumStockQty = @MaximumStockQty,
                    ReorderQty = @ReorderQty,
                    Status = @Status,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE LinenParLevelId = @Id AND HotelId = @HotelId;
            ELSE IF EXISTS (SELECT 1 FROM dbo.LinenParLevels WHERE HotelId = @HotelId AND LinenLocationId = @LinenLocationId AND LinenItemId = @LinenItemId)
                UPDATE dbo.LinenParLevels
                SET MinimumStockQty = @MinimumStockQty,
                    MaximumStockQty = @MaximumStockQty,
                    ReorderQty = @ReorderQty,
                    Status = @Status,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE HotelId = @HotelId AND LinenLocationId = @LinenLocationId AND LinenItemId = @LinenItemId;
            ELSE
                INSERT INTO dbo.LinenParLevels (LinenParLevelId, HotelId, LinenLocationId, LinenItemId, MinimumStockQty, MaximumStockQty, ReorderQty, Status, CreatedBy)
                VALUES (@Id, @HotelId, @LinenLocationId, @LinenItemId, @MinimumStockQty, @MaximumStockQty, @ReorderQty, @Status, @ActorUserId);

            SELECT TOP (1) LinenParLevelId, HotelId, LinenLocationId, LinenItemId, MinimumStockQty, MaximumStockQty, ReorderQty, Status
            FROM dbo.LinenParLevels
            WHERE HotelId = @HotelId AND LinenLocationId = @LinenLocationId AND LinenItemId = @LinenItemId
            ORDER BY CreatedOnUtc DESC;
            """,
            command,
            cancellationToken: cancellationToken));
    }

    public async Task<LinenPagedRecord<LinenStockBalanceRecord>> ListStockBalancesAsync(LinenStockBalanceListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var where = new List<string> { "b.HotelId = @HotelId" };
        var parameters = Params(command);
        if (command.CategoryId.HasValue) where.Add("i.LinenItemCategoryId = @CategoryId");
        if (command.LinenItemId.HasValue) where.Add("b.LinenItemId = @LinenItemId");
        if (command.LinenLocationId.HasValue) where.Add("b.LinenLocationId = @LinenLocationId");
        if (!string.IsNullOrWhiteSpace(command.ConditionStatus)) where.Add("b.ConditionStatus = @ConditionStatus");
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            where.Add("(i.ItemCode LIKE @SearchLike OR i.ItemName LIKE @SearchLike OR l.LocationCode LIKE @SearchLike OR l.LocationName LIKE @SearchLike)");
            parameters.Add("SearchLike", $"%{command.Search}%");
        }
        if (command.LowStockOnly) where.Add("b.QuantityOnHand <= COALESCE(pl.MinimumStockQty, 0) AND COALESCE(pl.MinimumStockQty, 0) > 0");

        var whereSql = string.Join(" AND ", where);
        var from = """
            FROM dbo.LinenStockBalances b
            JOIN dbo.LinenItems i ON i.LinenItemId = b.LinenItemId
            JOIN dbo.LinenLocations l ON l.LinenLocationId = b.LinenLocationId
            LEFT JOIN dbo.LinenParLevels pl ON pl.HotelId = b.HotelId AND pl.LinenItemId = b.LinenItemId AND pl.LinenLocationId = b.LinenLocationId AND pl.Status = 'Active'
            """;
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(1) {from} WHERE {whereSql};", parameters, cancellationToken: cancellationToken));
        var rows = (await connection.QueryAsync<LinenStockBalanceRecord>(new CommandDefinition(
            $"""
            SELECT b.LinenStockBalanceId, b.HotelId, b.LinenItemId, i.ItemCode, i.ItemName,
                   b.LinenLocationId, l.LocationCode, l.LocationName, b.ConditionStatus, b.QuantityOnHand,
                   pl.MinimumStockQty,
                   CAST(CASE WHEN b.QuantityOnHand <= COALESCE(pl.MinimumStockQty, 0) AND COALESCE(pl.MinimumStockQty, 0) > 0 THEN 1 ELSE 0 END AS BIT) AS IsLowStock,
                   b.LastMovementOnUtc
            {from}
            WHERE {whereSql}
            ORDER BY i.ItemName, l.LocationName, b.ConditionStatus
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """,
            parameters,
            cancellationToken: cancellationToken))).AsList();
        return Page(command.HotelId, rows, total, command.PageNumber, command.PageSize);
    }

    public async Task<LinenPagedRecord<LinenStockLedgerRecord>> ListStockLedgerAsync(LinenStockLedgerListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var where = new List<string> { "h.HotelId = @HotelId" };
        var parameters = Params(command);
        if (command.LinenItemId.HasValue) where.Add("ln.LinenItemId = @LinenItemId");
        if (command.LinenLocationId.HasValue) where.Add("(ln.FromLocationId = @LinenLocationId OR ln.ToLocationId = @LinenLocationId)");
        if (!string.IsNullOrWhiteSpace(command.TransactionType)) where.Add("h.TransactionType = @TransactionType");
        if (command.FromDate.HasValue) where.Add("h.BusinessDate >= @FromDate");
        if (command.ToDate.HasValue) where.Add("h.BusinessDate <= @ToDate");
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            where.Add("(h.TransactionNumber LIKE @SearchLike OR h.SourceDocumentNumber LIKE @SearchLike OR i.ItemName LIKE @SearchLike)");
            parameters.Add("SearchLike", $"%{command.Search}%");
        }

        var whereSql = string.Join(" AND ", where);
        var from = """
            FROM dbo.LinenStockTransactionLines ln
            JOIN dbo.LinenStockTransactionHeaders h ON h.LinenStockTransactionHeaderId = ln.LinenStockTransactionHeaderId
            JOIN dbo.LinenItems i ON i.LinenItemId = ln.LinenItemId
            LEFT JOIN dbo.LinenLocations fl ON fl.LinenLocationId = ln.FromLocationId
            LEFT JOIN dbo.LinenLocations tl ON tl.LinenLocationId = ln.ToLocationId
            LEFT JOIN dbo.Users u ON u.UserId = h.PostedBy
            """;
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(1) {from} WHERE {whereSql};", parameters, cancellationToken: cancellationToken));
        var rows = (await connection.QueryAsync<LinenStockLedgerRecord>(new CommandDefinition(
            $"""
            SELECT ln.LinenStockTransactionLineId, h.LinenStockTransactionHeaderId, h.HotelId, h.TransactionNumber,
                   h.TransactionType, h.SourceDocumentType, h.SourceDocumentId, h.SourceDocumentNumber,
                   ln.LinenItemId, i.ItemCode, i.ItemName, fl.LocationName AS FromLocationName, tl.LocationName AS ToLocationName,
                   ln.FromConditionStatus, ln.ToConditionStatus, ln.Quantity, h.PostedBy,
                   COALESCE(NULLIF(u.FullName, N''), NULLIF(LTRIM(RTRIM(CONCAT(ISNULL(u.FirstName, N''), N' ', ISNULL(u.LastName, N'')))), N''), u.Email) AS PostedByName,
                   h.PostedOnUtc
            {from}
            WHERE {whereSql}
            ORDER BY h.PostedOnUtc DESC, h.TransactionNumber DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """,
            parameters,
            cancellationToken: cancellationToken))).AsList();
        return Page(command.HotelId, rows, total, command.PageNumber, command.PageSize);
    }

    public Task<LinenDocumentRecord> SaveStockAdjustmentAsync(SaveLinenDocumentCommand command, CancellationToken cancellationToken = default) =>
        SaveAdjustmentCoreAsync(command, cancellationToken);

    public async Task<LinenDocumentRecord?> PostStockAdjustmentAsync(Guid hotelId, Guid adjustmentId, Guid actorId, DateOnly businessDate, string? remarks, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            var doc = await ReadAdjustmentAsync(connection, transaction, hotelId, adjustmentId, cancellationToken);
            if (doc is null)
            {
                transaction.Rollback();
                return null;
            }
            if (doc.Status.Equals("Posted", StringComparison.OrdinalIgnoreCase))
            {
                transaction.Commit();
                return doc;
            }

            var postingLines = doc.Lines.Select(line =>
            {
                var location = line.SourceLineId ?? line.LineId;
                return line.Direction?.Equals("Decrease", StringComparison.OrdinalIgnoreCase) == true
                    ? new PostingLine(line.LinenItemId, location, null, line.ConditionStatus, null, line.Quantity, null, line.LineId)
                    : new PostingLine(line.LinenItemId, null, location, null, line.ConditionStatus, line.Quantity, null, line.LineId);
            }).ToList();

            var post = await PostStockAsync(connection, transaction, doc.HotelId, doc.RecordType ?? "StockAdjustment", "LinenStockAdjustment", doc.DocumentId, doc.DocumentNumber, businessDate, actorId, remarks ?? doc.Remarks, postingLines, cancellationToken);
            await connection.ExecuteAsync(new CommandDefinition(
                "UPDATE dbo.LinenStockAdjustments SET Status = 'Posted', PostedTransactionId = @TransactionId, ModifiedBy = @ActorUserId, ModifiedOnUtc = SYSUTCDATETIME() WHERE LinenStockAdjustmentId = @DocumentId;",
                new { TransactionId = post.LinenStockTransactionHeaderId, ActorUserId = actorId, doc.DocumentId },
                transaction,
                cancellationToken: cancellationToken));
            transaction.Commit();
            return await GetAdjustmentAsync(connection, hotelId, adjustmentId, cancellationToken);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<LinenPagedRecord<LinenDocumentRecord>> ListDocumentsAsync(string documentType, LinenDocumentListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var definition = DocumentDefinition.For(documentType);
        var where = new List<string> { $"h.HotelId = @HotelId" };
        var parameters = Params(command);
        if (!string.IsNullOrWhiteSpace(command.Status)) where.Add("h.Status = @Status");
        if (command.FromDate.HasValue) where.Add($"CONVERT(date, h.{definition.DateColumn}) >= @FromDate");
        if (command.ToDate.HasValue) where.Add($"CONVERT(date, h.{definition.DateColumn}) <= @ToDate");
        if (command.RoomId.HasValue && definition.HasRoom) where.Add("h.RoomId = @RoomId");
        if (command.LocationId.HasValue) where.Add($"({definition.LocationFilterSql})");
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            where.Add($"(h.{definition.NumberColumn} LIKE @SearchLike OR h.Remarks LIKE @SearchLike)");
            parameters.Add("SearchLike", $"%{command.Search}%");
        }

        var whereSql = string.Join(" AND ", where);
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(1) FROM {definition.TableName} h WHERE {whereSql};", parameters, cancellationToken: cancellationToken));
        var rows = (await connection.QueryAsync<LinenDocumentRecord>(new CommandDefinition(
            $"""
            SELECT {definition.SelectColumns}
            FROM {definition.TableName} h
            {definition.Joins}
            WHERE {whereSql}
            ORDER BY h.{definition.DateColumn} DESC, h.{definition.NumberColumn} DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """,
            parameters,
            cancellationToken: cancellationToken))).AsList();
        return Page(command.HotelId, rows, total, command.PageNumber, command.PageSize);
    }

    public async Task<LinenDocumentRecord?> GetDocumentAsync(Guid hotelId, string documentType, Guid documentId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return documentType.Equals("stock-adjustments", StringComparison.OrdinalIgnoreCase)
            ? await GetAdjustmentAsync(connection, hotelId, documentId, cancellationToken)
            : await ReadDocumentAsync(connection, null, DocumentDefinition.For(documentType), hotelId, documentId, cancellationToken);
    }

    public Task<LinenDocumentRecord> SaveDocumentAsync(string documentType, SaveLinenDocumentCommand command, CancellationToken cancellationToken = default) =>
        SaveDocumentCoreAsync(DocumentDefinition.For(documentType), command, cancellationToken);

    public async Task<LinenDocumentRecord?> PostDocumentAsync(Guid hotelId, string documentType, Guid documentId, Guid actorId, DateOnly businessDate, string? remarks, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            var definition = DocumentDefinition.For(documentType);
            var doc = await ReadDocumentAsync(connection, transaction, definition, hotelId, documentId, cancellationToken);
            if (doc is null)
            {
                transaction.Rollback();
                return null;
            }
            if (doc.Status.Equals(definition.PostedStatus, StringComparison.OrdinalIgnoreCase))
            {
                transaction.Commit();
                return doc;
            }

            if (definition.Type.Equals("laundry-inwards", StringComparison.OrdinalIgnoreCase))
            {
                await EnsureLaundryInwardReceiptWithinRemainingAsync(connection, transaction, doc.HotelId, doc.LaundryOutwardId, doc.Lines.Select(line =>
                    new LaundryReceiptRequest(line.SourceLineId, line.LinenItemId, line.ReceivedCleanQuantity + line.DamagedQuantity + line.LostQuantity + line.RejectedQuantity)), cancellationToken);
            }

            var lines = BuildPostingLines(definition, doc, connection, transaction, cancellationToken);
            var post = await PostStockAsync(connection, transaction, doc.HotelId, definition.TransactionType(doc), definition.SourceDocumentType, doc.DocumentId, doc.DocumentNumber, businessDate, actorId, remarks ?? doc.Remarks, lines, cancellationToken);
            await connection.ExecuteAsync(new CommandDefinition(
                $"UPDATE {definition.TableName} SET Status = @Status, PostedTransactionId = @TransactionId, ModifiedBy = @ActorUserId, ModifiedOnUtc = SYSUTCDATETIME() WHERE {definition.IdColumn} = @DocumentId;",
                new { Status = definition.PostedStatus, TransactionId = post.LinenStockTransactionHeaderId, ActorUserId = actorId, doc.DocumentId },
                transaction,
                cancellationToken: cancellationToken));

            if (definition.Type.Equals("laundry-inwards", StringComparison.OrdinalIgnoreCase))
            {
                await ApplyLaundryInwardReceiptAsync(connection, transaction, doc, cancellationToken);
            }

            transaction.Commit();
            return await ReadDocumentAsync(connection, null, definition, hotelId, documentId, cancellationToken);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<LinenDocumentRecord?> CancelDocumentAsync(Guid hotelId, string documentType, Guid documentId, Guid actorId, string? remarks, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var definition = DocumentDefinition.For(documentType);
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            $"""
            UPDATE {definition.TableName}
            SET Status = 'Cancelled',
                Remarks = COALESCE(@Remarks, Remarks),
                ModifiedBy = @ActorUserId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE {definition.IdColumn} = @DocumentId
              AND HotelId = @HotelId
              AND PostedTransactionId IS NULL
              AND Status <> 'Cancelled';
            """,
            new { HotelId = hotelId, DocumentId = documentId, ActorUserId = actorId, Remarks = remarks },
            cancellationToken: cancellationToken));

        if (affected == 0)
        {
            var existing = await ReadDocumentAsync(connection, null, definition, hotelId, documentId, cancellationToken);
            if (existing is null) return null;
            if (existing.PostedTransactionId.HasValue)
            {
                throw new LinenLaundryRepositoryException("Posted linen documents cannot be cancelled.", isConflict: true);
            }
        }

        return await ReadDocumentAsync(connection, null, definition, hotelId, documentId, cancellationToken);
    }

    public async Task<LinenDocumentRecord?> ApproveDamageLossAsync(Guid hotelId, Guid damageLossId, Guid actorId, bool approved, string? remarks, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.LinenDamageLosses
            SET Status = @Status,
                ApprovedBy = CASE WHEN @Approved = 1 THEN @ActorUserId ELSE NULL END,
                ApprovedOnUtc = CASE WHEN @Approved = 1 THEN SYSUTCDATETIME() ELSE NULL END,
                Remarks = COALESCE(@Remarks, Remarks),
                ModifiedBy = @ActorUserId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE LinenDamageLossId = @DamageLossId
              AND HotelId = @HotelId
              AND Status IN ('Draft','Submitted','Approved','Rejected');
            """,
            new { HotelId = hotelId, DamageLossId = damageLossId, ActorUserId = actorId, Approved = approved, Status = approved ? "Approved" : "Rejected", Remarks = remarks },
            cancellationToken: cancellationToken));
        if (affected == 0 && await ReadDocumentAsync(connection, null, DocumentDefinition.For("damage-loss"), hotelId, damageLossId, cancellationToken) is null)
        {
            return null;
        }
        return await ReadDocumentAsync(connection, null, DocumentDefinition.For("damage-loss"), hotelId, damageLossId, cancellationToken);
    }

    public async Task<CreateLinenGuestChargeRecord?> CreateGuestChargeAsync(Guid hotelId, Guid damageLossId, Guid? folioId, Guid actorId, string? description, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            var doc = await ReadDocumentAsync(connection, transaction, DocumentDefinition.For("damage-loss"), hotelId, damageLossId, cancellationToken);
            if (doc is null)
            {
                transaction.Rollback();
                return null;
            }
            if (doc.GuestFolioChargeId.HasValue)
            {
                transaction.Commit();
                return new CreateLinenGuestChargeRecord { DamageLossId = damageLossId, GuestFolioId = doc.GuestFolioId, GuestFolioChargeId = doc.GuestFolioChargeId, Created = false, Message = "Linen guest charge already exists." };
            }
            if (!doc.Status.Equals("Approved", StringComparison.OrdinalIgnoreCase) && !doc.Status.Equals("Posted", StringComparison.OrdinalIgnoreCase))
            {
                transaction.Rollback();
                throw new LinenLaundryRepositoryException("Guest charge can be created only after approval.", isConflict: true);
            }

            var targetFolioId = folioId ?? doc.GuestFolioId;
            if (!targetFolioId.HasValue)
            {
                targetFolioId = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
                    "SELECT TOP (1) FolioId FROM dbo.GuestFolios WHERE HotelId = @HotelId AND BookingId = @BookingId ORDER BY OpenedOnUtc DESC;",
                    new { doc.HotelId, doc.BookingId },
                    transaction,
                    cancellationToken: cancellationToken));
            }
            if (!targetFolioId.HasValue)
            {
                transaction.Rollback();
                throw new LinenLaundryRepositoryException("Guest folio is required for linen guest charge.", isConflict: true);
            }

            var folio = await connection.QuerySingleOrDefaultAsync<FolioChargeContext>(new CommandDefinition(
                "SELECT FolioId, HotelId, BookingId FROM dbo.GuestFolios WHERE FolioId = @FolioId AND HotelId = @HotelId;",
                new { FolioId = targetFolioId.Value, doc.HotelId },
                transaction,
                cancellationToken: cancellationToken));
            if (folio is null)
            {
                transaction.Rollback();
                throw new LinenLaundryRepositoryException("Guest folio was not found.", isConflict: true);
            }

            var amount = doc.Lines.Sum(line => line.RecoveryAmount > 0 ? line.RecoveryAmount : line.ReplacementCost * line.Quantity);
            var chargeTypeId = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT TOP (1) Id FROM dbo.ChargeTypes ORDER BY Id;",
                transaction: transaction,
                cancellationToken: cancellationToken));
            var chargeId = Guid.NewGuid();
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.FolioCharges
                    (Id, FolioId, BookingId, HotelId, ChargeTypeId, ChargeDateUtc, ServiceDate, Description, Quantity, UnitAmount,
                     GrossAmount, DiscountAmount, TaxPercentage, TaxAmount, NetAmount, ChargeSource, SourceReferenceNumber,
                     ChargeStatus, PostedBy, PostedOnUtc, Remarks, CreatedBy, CreatedOnUtc)
                VALUES
                    (@ChargeId, @FolioId, @BookingId, @HotelId, @ChargeTypeId, SYSUTCDATETIME(), CONVERT(date, SYSUTCDATETIME()),
                     @Description, 1, @Amount, @Amount, 0, 0, 0, @Amount, 'Laundry', @SourceReferenceNumber,
                     'Posted', @ActorUserId, SYSUTCDATETIME(), @Remarks, @ActorUserId, SYSUTCDATETIME());
                UPDATE dbo.GuestFolios
                SET TotalExtraChargeAmount = TotalExtraChargeAmount + @Amount,
                    TotalChargeAmount = TotalChargeAmount + @Amount,
                    BalanceAmount = BalanceAmount + @Amount,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE FolioId = @FolioId;
                UPDATE dbo.LinenDamageLosses
                SET GuestFolioId = @FolioId,
                    GuestFolioChargeId = @ChargeId,
                    Status = 'GuestChargeCreated',
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE LinenDamageLossId = @DamageLossId;
                """,
                new
                {
                    ChargeId = chargeId,
                    folio.FolioId,
                    folio.BookingId,
                    folio.HotelId,
                    ChargeTypeId = chargeTypeId,
                    Amount = amount,
                    Description = description ?? $"Linen damage/loss charge {doc.DocumentNumber}",
                    SourceReferenceNumber = doc.DocumentNumber,
                    ActorUserId = actorId,
                    Remarks = doc.Remarks,
                    DamageLossId = damageLossId
                },
                transaction,
                cancellationToken: cancellationToken));

            transaction.Commit();
            return new CreateLinenGuestChargeRecord { DamageLossId = damageLossId, GuestFolioId = folio.FolioId, GuestFolioChargeId = chargeId, Created = true, Message = "Linen guest charge created." };
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<LinenPagedRecord<LinenReportRowRecord>> GetReportAsync(string reportType, LinenReportCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = new DynamicParameters();
        parameters.Add("HotelId", command.HotelId);
        parameters.Add("ReportType", reportType);
        parameters.Add("FromDate", command.FromDate);
        parameters.Add("ToDate", command.ToDate);
        parameters.Add("LinenItemId", command.LinenItemId);
        parameters.Add("LinenLocationId", command.LinenLocationId);
        parameters.Add("Status", command.Status);
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            parameters.Add("SearchLike", $"%{command.Search}%");
        }

        var sql = reportType switch
        {
            "laundry-pending" => BuildReportSql(
                [
                    "HotelId = @HotelId",
                    "Status IN ('Sent','PartiallyReceived')"
                ],
                "SentDateTimeUtc",
                "(FromLocationId = @LinenLocationId OR ToLaundryLocationId = @LinenLocationId)",
                "(OutwardNumber LIKE @SearchLike OR Remarks LIKE @SearchLike)",
                """
                SELECT @HotelId AS HotelId, @ReportType AS ReportType, Status AS GroupKey, Status AS GroupName, COUNT(1) AS Quantity, CAST(0 AS DECIMAL(18,2)) AS Amount, COUNT(1) AS DocumentCount
                FROM dbo.LaundryOutwards
                WHERE {0}
                GROUP BY Status
                ORDER BY Status;
                """, command, statusColumn: "Status"),
            "damage-loss" => BuildReportSql(
                [
                    "h.HotelId = @HotelId"
                ],
                "h.ReportedDateTimeUtc",
                "h.SourceLocationId = @LinenLocationId",
                "(h.DocumentNumber LIKE @SearchLike OR h.Remarks LIKE @SearchLike OR line.Reason LIKE @SearchLike)",
                """
                SELECT @HotelId AS HotelId, @ReportType AS ReportType, ResponsibleParty AS GroupKey, ResponsibleParty AS GroupName, COALESCE(SUM(line.Quantity), 0) AS Quantity, COALESCE(SUM(line.RecoveryAmount), 0) AS Amount, COUNT(DISTINCT h.LinenDamageLossId) AS DocumentCount
                FROM dbo.LinenDamageLosses h
                JOIN dbo.LinenDamageLossLines line ON line.LinenDamageLossId = h.LinenDamageLossId
                WHERE {0}
                GROUP BY ResponsibleParty
                ORDER BY ResponsibleParty;
                """, command, "line.LinenItemId", "h.Status"),
            "laundry-cost" => BuildReportSql(
                [
                    "h.HotelId = @HotelId"
                ],
                "h.ReceivedDateTimeUtc",
                "(h.CleanDestinationLocationId = @LinenLocationId OR h.DamagedDestinationLocationId = @LinenLocationId OR h.LostDestinationLocationId = @LinenLocationId)",
                "(h.InwardNumber LIKE @SearchLike OR h.VendorInvoiceNumber LIKE @SearchLike OR h.Remarks LIKE @SearchLike)",
                """
                SELECT @HotelId AS HotelId, @ReportType AS ReportType, COALESCE(VendorInvoiceNumber, 'Unbilled') AS GroupKey, COALESCE(VendorInvoiceNumber, 'Unbilled') AS GroupName, COUNT(DISTINCT h.LaundryInwardId) AS Quantity, COALESCE(SUM(CleaningChargeAmount), 0) AS Amount, COUNT(DISTINCT h.LaundryInwardId) AS DocumentCount
                FROM dbo.LaundryInwards h
                WHERE {0}
                GROUP BY COALESCE(VendorInvoiceNumber, 'Unbilled')
                ORDER BY GroupName;
                """, command, itemColumn: null, statusColumn: "h.Status", itemExistsSql: "EXISTS (SELECT 1 FROM dbo.LaundryInwardLines line WHERE line.LaundryInwardId = h.LaundryInwardId AND line.LinenItemId = @LinenItemId)"),
            _ => BuildReportSql(
                [
                    "b.HotelId = @HotelId"
                ],
                "b.LastMovementOnUtc",
                "b.LinenLocationId = @LinenLocationId",
                "(i.ItemCode LIKE @SearchLike OR i.ItemName LIKE @SearchLike OR b.ConditionStatus LIKE @SearchLike)",
                """
                SELECT @HotelId AS HotelId, @ReportType AS ReportType, b.ConditionStatus AS GroupKey, b.ConditionStatus AS GroupName, COALESCE(SUM(b.QuantityOnHand), 0) AS Quantity, COALESCE(SUM(b.QuantityOnHand * i.ReplacementCost), 0) AS Amount, COUNT(1) AS DocumentCount
                FROM dbo.LinenStockBalances b
                JOIN dbo.LinenItems i ON i.LinenItemId = b.LinenItemId
                WHERE {0}
                GROUP BY b.ConditionStatus
                ORDER BY b.ConditionStatus;
                """, command, "b.LinenItemId", "b.ConditionStatus")
        };

        var rows = (await connection.QueryAsync<LinenReportRowRecord>(new CommandDefinition(
            sql,
            parameters,
            cancellationToken: cancellationToken))).AsList();
        return Page(command.HotelId, rows, rows.Count, command.PageNumber, command.PageSize);
    }

    private static string BuildReportSql(List<string> where, string dateColumn, string locationFilterSql, string searchSql, string template, LinenReportCommand command, string? itemColumn = null, string? statusColumn = null, string? itemExistsSql = null)
    {
        if (command.FromDate.HasValue) where.Add($"{dateColumn} IS NOT NULL AND CONVERT(date, {dateColumn}) >= @FromDate");
        if (command.ToDate.HasValue) where.Add($"{dateColumn} IS NOT NULL AND CONVERT(date, {dateColumn}) <= @ToDate");
        if (command.LinenLocationId.HasValue) where.Add(locationFilterSql);
        if (command.LinenItemId.HasValue)
        {
            where.Add(itemColumn is not null ? $"{itemColumn} = @LinenItemId" : itemExistsSql ?? "1 = 1");
        }
        if (!string.IsNullOrWhiteSpace(command.Status) && statusColumn is not null) where.Add($"{statusColumn} = @Status");
        if (!string.IsNullOrWhiteSpace(command.Search)) where.Add(searchSql);

        return string.Format(template, string.Join(" AND ", where));
    }

    public async Task<LinenTaskSummaryRecord> GetTaskSummaryAsync(Guid hotelId, Guid taskId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var dirty = (await connection.QueryAsync<LinenDocumentRecord>(new CommandDefinition(
            $"""
            SELECT {DocumentDefinition.For("dirty-collections").SelectColumns}
            FROM dbo.DirtyLinenCollections h
            LEFT JOIN dbo.Rooms r ON r.RoomId = h.RoomId
            WHERE h.HotelId = @HotelId AND h.HousekeepingTaskId = @TaskId
            ORDER BY h.CollectionDateTimeUtc DESC;
            """,
            new { HotelId = hotelId, TaskId = taskId },
            cancellationToken: cancellationToken))).AsList();
        var issues = (await connection.QueryAsync<LinenDocumentRecord>(new CommandDefinition(
            $"""
            SELECT {DocumentDefinition.For("issues").SelectColumns}
            FROM dbo.LinenIssues h
            LEFT JOIN dbo.Rooms r ON r.RoomId = h.RoomId
            WHERE h.HotelId = @HotelId AND h.HousekeepingTaskId = @TaskId
            ORDER BY h.IssuedDateTimeUtc DESC;
            """,
            new { HotelId = hotelId, TaskId = taskId },
            cancellationToken: cancellationToken))).AsList();

        return new LinenTaskSummaryRecord
        {
            HousekeepingTaskId = taskId,
            DirtyCollections = dirty,
            Issues = issues
        };
    }

    private async Task<LinenDocumentRecord> SaveAdjustmentCoreAsync(SaveLinenDocumentCommand command, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            var id = command.DocumentId ?? Guid.NewGuid();
            await EnsureStockAdjustmentReferencesBelongToHotelAsync(connection, transaction, command, cancellationToken);
            var number = await NextNumberAsync(connection, transaction, command.HotelId, "LINEN_ADJUSTMENT", "LADJ-", cancellationToken);
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.LinenStockAdjustments
                    (LinenStockAdjustmentId, HotelId, AdjustmentNumber, AdjustmentType, BusinessDate, Reason, Status, CreatedBy)
                VALUES
                    (@Id, @HotelId, @Number, @AdjustmentType, @BusinessDate, @Reason, 'Draft', @ActorUserId);
                """,
                new { Id = id, command.HotelId, Number = number, AdjustmentType = command.RecordType ?? "StockAdjustment", command.BusinessDate, Reason = command.Remarks ?? "Linen stock adjustment", command.ActorUserId },
                transaction,
                cancellationToken: cancellationToken));

            foreach (var line in command.Lines)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    INSERT INTO dbo.LinenStockAdjustmentLines
                        (LinenStockAdjustmentLineId, LinenStockAdjustmentId, HotelId, LinenItemId, LinenLocationId, ConditionStatus, Quantity, Direction, Remarks)
                    VALUES
                        (NEWID(), @AdjustmentId, @HotelId, @LinenItemId, @LocationId, @ConditionStatus, @Quantity, @Direction, @Remarks);
                    """,
                    new
                    {
                        AdjustmentId = id,
                        command.HotelId,
                        line.LinenItemId,
                        LocationId = command.ToLocationId ?? command.FromLocationId ?? line.SourceLineId ?? Guid.Empty,
                        ConditionStatus = line.ConditionStatus ?? "Clean",
                        Quantity = line.Quantity,
                        Direction = line.Direction ?? "Increase",
                        line.Remarks
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            transaction.Commit();
            return await GetAdjustmentAsync(connection, command.HotelId, id, cancellationToken) ?? throw new LinenLaundryRepositoryException("Linen stock adjustment could not be saved.");
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    private async Task<LinenDocumentRecord> SaveDocumentCoreAsync(DocumentDefinition definition, SaveLinenDocumentCommand command, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            var id = command.DocumentId ?? Guid.NewGuid();
            await EnsureDocumentReferencesBelongToHotelAsync(connection, transaction, definition.Type, command, cancellationToken);
            if (definition.Type.Equals("laundry-inwards", StringComparison.OrdinalIgnoreCase))
            {
                await EnsureLaundryInwardReceiptWithinRemainingAsync(connection, transaction, command.HotelId, command.LaundryOutwardId, command.Lines.Select(line =>
                    new LaundryReceiptRequest(line.SourceLineId, line.LinenItemId, line.ReceivedCleanQuantity + line.DamagedQuantity + line.LostQuantity + line.RejectedQuantity)), cancellationToken);
            }
            var number = await NextNumberAsync(connection, transaction, command.HotelId, definition.SequenceType, definition.Prefix, cancellationToken);
            await connection.ExecuteAsync(new CommandDefinition(definition.InsertHeaderSql, definition.HeaderParameters(id, number, command), transaction, cancellationToken: cancellationToken));
            foreach (var line in command.Lines)
            {
                await connection.ExecuteAsync(new CommandDefinition(definition.InsertLineSql, definition.LineParameters(id, command.HotelId, line), transaction, cancellationToken: cancellationToken));
            }

            transaction.Commit();
            return await ReadDocumentAsync(connection, null, definition, command.HotelId, id, cancellationToken) ?? throw new LinenLaundryRepositoryException("Linen document could not be saved.");
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    private static async Task<LinenDocumentRecord?> GetAdjustmentAsync(IDbConnection connection, Guid hotelId, Guid adjustmentId, CancellationToken cancellationToken) =>
        await ReadAdjustmentAsync(connection, null, hotelId, adjustmentId, cancellationToken);

    private static async Task EnsureStockAdjustmentReferencesBelongToHotelAsync(IDbConnection connection, IDbTransaction transaction, SaveLinenDocumentCommand command, CancellationToken cancellationToken)
    {
        await EnsureAllBelongToHotelAsync(connection, transaction, "dbo.LinenItems", "LinenItemId", command.HotelId, command.Lines.Select(line => (Guid?)line.LinenItemId), "Linen item does not belong to the selected hotel.", cancellationToken);
        var resolvedLineLocations = command.Lines
            .Select(line => command.ToLocationId ?? command.FromLocationId ?? line.SourceLineId)
            .ToArray();
        if (resolvedLineLocations.Any(locationId => !locationId.HasValue || locationId.Value == Guid.Empty))
        {
            throw new LinenLaundryRepositoryException("Linen location does not belong to the selected hotel.", isConflict: true);
        }
        await EnsureAllBelongToHotelAsync(connection, transaction, "dbo.LinenLocations", "LinenLocationId", command.HotelId,
            resolvedLineLocations
                .Append(command.FromLocationId)
                .Append(command.ToLocationId),
            "Linen location does not belong to the selected hotel.", cancellationToken);
    }

    private static async Task EnsureDocumentReferencesBelongToHotelAsync(IDbConnection connection, IDbTransaction transaction, string documentType, SaveLinenDocumentCommand command, CancellationToken cancellationToken)
    {
        await EnsureAllBelongToHotelAsync(connection, transaction, "dbo.LinenItems", "LinenItemId", command.HotelId, command.Lines.Select(line => (Guid?)line.LinenItemId), "Linen item does not belong to the selected hotel.", cancellationToken);
        await EnsureAllBelongToHotelAsync(connection, transaction, "dbo.LinenLocations", "LinenLocationId", command.HotelId, new[]
        {
            command.SourceLocationId,
            command.FromLocationId,
            command.ToLocationId,
            command.DirtyDestinationLocationId,
            command.CleanDestinationLocationId,
            command.DamagedDestinationLocationId,
            command.LostDestinationLocationId
        }, "Linen location does not belong to the selected hotel.", cancellationToken);
        await EnsureAllBelongToHotelAsync(connection, transaction, "dbo.Rooms", "RoomId", command.HotelId, [command.RoomId], "Room does not belong to the selected hotel.", cancellationToken);
        await EnsureAllBelongToHotelAsync(connection, transaction, "dbo.Bookings", "BookingId", command.HotelId, [command.BookingId], "Booking does not belong to the selected hotel.", cancellationToken);
        await EnsureAllBelongToHotelAsync(connection, transaction, "dbo.HousekeepingTasks", "Id", command.HotelId, [command.HousekeepingTaskId], "Housekeeping task does not belong to the selected hotel.", cancellationToken);
        await EnsureAllBelongToHotelAsync(connection, transaction, "dbo.GuestFolios", "FolioId", command.HotelId, [command.GuestFolioId], "Guest folio does not belong to the selected hotel.", cancellationToken);
        await EnsureAllBelongToHotelAsync(connection, transaction, "dbo.LaundryProviders", "LaundryProviderId", command.HotelId, [command.LaundryProviderId], "Laundry provider does not belong to the selected hotel.", cancellationToken);
        await EnsureAllBelongToHotelAsync(connection, transaction, "dbo.LaundryOutwards", "LaundryOutwardId", command.HotelId, [command.LaundryOutwardId], "Laundry outward does not belong to the selected hotel.", cancellationToken);

        if (documentType.Equals("laundry-inwards", StringComparison.OrdinalIgnoreCase))
        {
            await EnsureAllBelongToHotelAsync(connection, transaction, "dbo.LaundryOutwardLines", "LaundryOutwardLineId", command.HotelId, command.Lines.Select(line => line.SourceLineId), "Laundry outward line does not belong to the selected hotel.", cancellationToken);
        }
    }

    private static async Task EnsureLaundryInwardReceiptWithinRemainingAsync(IDbConnection connection, IDbTransaction transaction, Guid hotelId, Guid? outwardId, IEnumerable<LaundryReceiptRequest> requests, CancellationToken cancellationToken)
    {
        var groupedRequests = requests
            .Where(request => request.SourceLineId.HasValue && request.SourceLineId.Value != Guid.Empty)
            .GroupBy(request => request.SourceLineId!.Value)
            .Select(group => new
            {
                SourceLineId = group.Key,
                ItemIds = group.Select(request => request.LinenItemId).Distinct().ToArray(),
                Quantity = group.Sum(request => request.Quantity)
            })
            .ToList();

        if (groupedRequests.Count == 0)
        {
            return;
        }

        var rows = (await connection.QueryAsync<LaundryOutwardLineReceiptContext>(new CommandDefinition(
            """
            SELECT LaundryOutwardLineId, LaundryOutwardId, LinenItemId, SentQuantity,
                   ReceivedCleanQuantity, DamagedQuantity, LostQuantity, RejectedQuantity
            FROM dbo.LaundryOutwardLines
            WHERE HotelId = @HotelId
              AND LaundryOutwardLineId IN @LineIds;
            """,
            new { HotelId = hotelId, LineIds = groupedRequests.Select(request => request.SourceLineId).ToArray() },
            transaction,
            cancellationToken: cancellationToken))).ToDictionary(row => row.LaundryOutwardLineId);

        foreach (var request in groupedRequests)
        {
            if (!rows.TryGetValue(request.SourceLineId, out var line))
            {
                throw new LinenLaundryRepositoryException("Laundry outward line does not belong to the selected hotel.", isConflict: true);
            }
            if (outwardId.HasValue && line.LaundryOutwardId != outwardId.Value)
            {
                throw new LinenLaundryRepositoryException("Laundry inward line must reference the selected outward document.", isConflict: true);
            }
            if (request.ItemIds.Any(itemId => itemId != line.LinenItemId))
            {
                throw new LinenLaundryRepositoryException("Laundry inward item must match the outward line item.", isConflict: true);
            }

            var alreadyReceived = line.ReceivedCleanQuantity + line.DamagedQuantity + line.LostQuantity + line.RejectedQuantity;
            var remaining = line.SentQuantity - alreadyReceived;
            if (request.Quantity > remaining)
            {
                throw new LinenLaundryRepositoryException("Laundry inward quantity cannot exceed the remaining outward quantity.", isConflict: true);
            }
        }
    }

    private static async Task EnsureAllBelongToHotelAsync(IDbConnection connection, IDbTransaction transaction, string tableName, string keyColumn, Guid hotelId, IEnumerable<Guid?> ids, string message, CancellationToken cancellationToken)
    {
        var values = ids.Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToArray();
        if (values.Length == 0)
        {
            return;
        }
        if (values.Any(id => id == Guid.Empty))
        {
            throw new LinenLaundryRepositoryException(message, isConflict: true);
        }

        var count = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            $"SELECT COUNT(DISTINCT {keyColumn}) FROM {tableName} WHERE HotelId = @HotelId AND {keyColumn} IN @Ids;",
            new { HotelId = hotelId, Ids = values },
            transaction,
            cancellationToken: cancellationToken));

        if (count != values.Length)
        {
            throw new LinenLaundryRepositoryException(message, isConflict: true);
        }
    }

    private static async Task<LinenDocumentRecord?> ReadAdjustmentAsync(IDbConnection connection, IDbTransaction? transaction, Guid hotelId, Guid adjustmentId, CancellationToken cancellationToken)
    {
        var header = await connection.QuerySingleOrDefaultAsync<LinenDocumentRecord>(new CommandDefinition(
            """
            SELECT LinenStockAdjustmentId AS DocumentId, 'stock-adjustments' AS DocumentType, HotelId, AdjustmentNumber AS DocumentNumber,
                   Status, CAST(BusinessDate AS DATETIME2) AS DocumentDateTimeUtc, BusinessDate, CAST(NULL AS UNIQUEIDENTIFIER) AS RoomId,
                   CAST(NULL AS INT) AS FloorId, CAST(NULL AS UNIQUEIDENTIFIER) AS BookingId,
                   CAST(NULL AS NVARCHAR(50)) AS RoomNumber, CAST(NULL AS UNIQUEIDENTIFIER) AS SourceLocationId,
                   CAST(NULL AS UNIQUEIDENTIFIER) AS FromLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS ToLocationId,
                   CAST(NULL AS UNIQUEIDENTIFIER) AS DirtyDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS CleanDestinationLocationId,
                   CAST(NULL AS UNIQUEIDENTIFIER) AS DamagedDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS LostDestinationLocationId,
                   CAST(NULL AS UNIQUEIDENTIFIER) AS LaundryProviderId, CAST(NULL AS NVARCHAR(30)) AS LaundryType,
                   CAST(NULL AS UNIQUEIDENTIFIER) AS LaundryOutwardId, CAST(NULL AS DATE) AS ExpectedReturnDate,
                   CAST(NULL AS NVARCHAR(100)) AS ChallanNumber, CAST(0 AS DECIMAL(18,2)) AS CleaningChargeAmount,
                   CAST(NULL AS NVARCHAR(100)) AS VendorInvoiceNumber, CAST(NULL AS UNIQUEIDENTIFIER) AS HousekeepingTaskId,
                   CAST(NULL AS NVARCHAR(30)) AS IssueToType, AdjustmentType AS RecordType, CAST(NULL AS NVARCHAR(30)) AS ResponsibleParty,
                   CAST(0 AS BIT) AS ApprovalRequired, CAST(NULL AS UNIQUEIDENTIFIER) AS ApprovedBy, CAST(NULL AS DATETIME2) AS ApprovedOnUtc,
                   CAST(NULL AS UNIQUEIDENTIFIER) AS GuestFolioId, CAST(NULL AS UNIQUEIDENTIFIER) AS GuestFolioChargeId,
                   PostedTransactionId, Reason AS Remarks, RowVersion
            FROM dbo.LinenStockAdjustments
            WHERE LinenStockAdjustmentId = @AdjustmentId
              AND HotelId = @HotelId;
            """,
            new { HotelId = hotelId, AdjustmentId = adjustmentId },
            transaction,
            cancellationToken: cancellationToken));
        if (header is null) return null;

        header.Lines = (await connection.QueryAsync<LinenDocumentLineRecord>(new CommandDefinition(
            """
            SELECT l.LinenStockAdjustmentLineId AS LineId, l.LinenLocationId AS SourceLineId, l.LinenItemId, i.ItemCode, i.ItemName,
                   l.Quantity, CAST(NULL AS DECIMAL(18,3)) AS DirtyQuantity, CAST(NULL AS DECIMAL(18,3)) AS SentQuantity,
                   CAST(0 AS DECIMAL(18,3)) AS ReceivedCleanQuantity, CAST(0 AS DECIMAL(18,3)) AS DamagedQuantity,
                   CAST(0 AS DECIMAL(18,3)) AS LostQuantity, CAST(0 AS DECIMAL(18,3)) AS RejectedQuantity,
                   CAST(0 AS DECIMAL(18,2)) AS ReplacementCost, CAST(0 AS DECIMAL(18,2)) AS RecoveryAmount,
                   l.ConditionStatus, l.Direction, CAST(NULL AS NVARCHAR(500)) AS Reason, l.Remarks
            FROM dbo.LinenStockAdjustmentLines l
            JOIN dbo.LinenItems i ON i.LinenItemId = l.LinenItemId
            WHERE l.LinenStockAdjustmentId = @AdjustmentId
            ORDER BY i.ItemName;
            """,
            new { AdjustmentId = adjustmentId },
            transaction,
            cancellationToken: cancellationToken))).AsList();
        return header;
    }

    private static async Task<LinenDocumentRecord?> ReadDocumentAsync(IDbConnection connection, IDbTransaction? transaction, DocumentDefinition definition, Guid hotelId, Guid documentId, CancellationToken cancellationToken)
    {
        var header = await connection.QuerySingleOrDefaultAsync<LinenDocumentRecord>(new CommandDefinition(
            $"""
            SELECT {definition.SelectColumns}
            FROM {definition.TableName} h
            {definition.Joins}
            WHERE h.{definition.IdColumn} = @DocumentId
              AND h.HotelId = @HotelId;
            """,
            new { HotelId = hotelId, DocumentId = documentId },
            transaction,
            cancellationToken: cancellationToken));
        if (header is null) return null;

        header.Lines = (await connection.QueryAsync<LinenDocumentLineRecord>(new CommandDefinition(
            definition.SelectLinesSql,
            new { DocumentId = documentId },
            transaction,
            cancellationToken: cancellationToken))).AsList();
        return header;
    }

    private static List<PostingLine> BuildPostingLines(DocumentDefinition definition, LinenDocumentRecord doc, IDbConnection connection, IDbTransaction transaction, CancellationToken cancellationToken)
    {
        if (definition.Type.Equals("dirty-collections", StringComparison.OrdinalIgnoreCase))
        {
            return doc.Lines.Select(line => new PostingLine(line.LinenItemId, doc.SourceLocationId, doc.DirtyDestinationLocationId, doc.SourceLocationId.HasValue ? "Clean" : null, "Dirty", line.Quantity, null, line.LineId)).ToList();
        }

        if (definition.Type.Equals("laundry-outwards", StringComparison.OrdinalIgnoreCase))
        {
            return doc.Lines.Select(line => new PostingLine(line.LinenItemId, doc.FromLocationId, doc.ToLocationId, "Dirty", "InLaundry", line.SentQuantity ?? line.Quantity, null, line.LineId)).ToList();
        }

        if (definition.Type.Equals("laundry-inwards", StringComparison.OrdinalIgnoreCase))
        {
            var outward = connection.QuerySingle<LaundryOutwardPostingContext>(new CommandDefinition(
                "SELECT ToLaundryLocationId FROM dbo.LaundryOutwards WHERE LaundryOutwardId = @LaundryOutwardId;",
                new { doc.LaundryOutwardId },
                transaction,
                cancellationToken: cancellationToken));
            var lines = new List<PostingLine>();
            foreach (var line in doc.Lines)
            {
                if (line.ReceivedCleanQuantity > 0) lines.Add(new PostingLine(line.LinenItemId, outward.ToLaundryLocationId, doc.CleanDestinationLocationId, "InLaundry", "Clean", line.ReceivedCleanQuantity, null, line.LineId));
                if (line.DamagedQuantity > 0) lines.Add(new PostingLine(line.LinenItemId, outward.ToLaundryLocationId, doc.DamagedDestinationLocationId, "InLaundry", "Damaged", line.DamagedQuantity, null, line.LineId));
                if (line.LostQuantity > 0) lines.Add(new PostingLine(line.LinenItemId, outward.ToLaundryLocationId, doc.LostDestinationLocationId, "InLaundry", "Lost", line.LostQuantity, null, line.LineId));
                if (line.RejectedQuantity > 0) lines.Add(new PostingLine(line.LinenItemId, outward.ToLaundryLocationId, doc.CleanDestinationLocationId, "InLaundry", "Dirty", line.RejectedQuantity, null, line.LineId));
            }
            return lines;
        }

        if (definition.Type.Equals("issues", StringComparison.OrdinalIgnoreCase))
        {
            return doc.Lines.Select(line => new PostingLine(line.LinenItemId, doc.FromLocationId, doc.ToLocationId, "Clean", "Clean", line.Quantity, null, line.LineId)).ToList();
        }

        return doc.Lines.Select(line =>
        {
            var toCondition = doc.RecordType switch
            {
                "Lost" => "Lost",
                "Discard" or "WriteOff" => "Discarded",
                "UnderRepair" => "UnderRepair",
                _ => "Damaged"
            };
            var toLocation = (toCondition == "Lost" ? doc.LostDestinationLocationId : doc.DamagedDestinationLocationId) ?? doc.SourceLocationId;
            return new PostingLine(line.LinenItemId, doc.SourceLocationId, toLocation, "Clean", toCondition, line.Quantity, line.ReplacementCost, line.LineId);
        }).ToList();
    }

    private static async Task ApplyLaundryInwardReceiptAsync(IDbConnection connection, IDbTransaction transaction, LinenDocumentRecord doc, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE outwardLine
            SET ReceivedCleanQuantity = outwardLine.ReceivedCleanQuantity + inwardLine.ReceivedCleanQuantity,
                DamagedQuantity = outwardLine.DamagedQuantity + inwardLine.DamagedQuantity,
                LostQuantity = outwardLine.LostQuantity + inwardLine.LostQuantity,
                RejectedQuantity = outwardLine.RejectedQuantity + inwardLine.RejectedQuantity
            FROM dbo.LaundryOutwardLines outwardLine
            JOIN dbo.LaundryInwardLines inwardLine ON inwardLine.LaundryOutwardLineId = outwardLine.LaundryOutwardLineId
            WHERE inwardLine.LaundryInwardId = @InwardId;

            UPDATE outward
            SET Status =
                CASE
                    WHEN NOT EXISTS (
                        SELECT 1 FROM dbo.LaundryOutwardLines line
                        WHERE line.LaundryOutwardId = outward.LaundryOutwardId
                          AND line.ReceivedCleanQuantity + line.DamagedQuantity + line.LostQuantity + line.RejectedQuantity < line.SentQuantity
                    ) THEN 'Received'
                    ELSE 'PartiallyReceived'
                END,
                ModifiedOnUtc = SYSUTCDATETIME()
            FROM dbo.LaundryOutwards outward
            WHERE outward.LaundryOutwardId = @OutwardId;
            """,
            new { InwardId = doc.DocumentId, OutwardId = doc.LaundryOutwardId },
            transaction,
            cancellationToken: cancellationToken));
    }

    private async Task<PostTransactionResult> PostStockAsync(IDbConnection connection, IDbTransaction transaction, Guid hotelId, string transactionType, string sourceDocumentType, Guid sourceDocumentId, string sourceDocumentNumber, DateOnly businessDate, Guid postedBy, string? remarks, IReadOnlyList<PostingLine> lines, CancellationToken cancellationToken)
    {
        var parameters = new DynamicParameters();
        parameters.Add("HotelId", hotelId);
        parameters.Add("TransactionType", transactionType);
        parameters.Add("SourceDocumentType", sourceDocumentType);
        parameters.Add("SourceDocumentId", sourceDocumentId);
        parameters.Add("SourceDocumentNumber", sourceDocumentNumber);
        parameters.Add("BusinessDate", businessDate);
        parameters.Add("PostedBy", postedBy);
        parameters.Add("Remarks", remarks);
        parameters.Add("Lines", ToPostingLineTable(lines).AsTableValuedParameter("dbo.LinenStockPostingLineType"));

        try
        {
            return await _retry.ExecuteAsync(async ct =>
                await connection.QuerySingleAsync<PostTransactionResult>(new CommandDefinition(
                    "dbo.sp_LinenStock_PostTransaction",
                    parameters,
                    transaction,
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: ct)), cancellationToken);
        }
        catch (SqlException ex) when (ex.Number is >= 51000 and <= 51099)
        {
            throw new LinenLaundryRepositoryException(SafeSqlMessage(ex), isConflict: true, ex);
        }
    }

    private static DataTable ToPostingLineTable(IReadOnlyList<PostingLine> lines)
    {
        var table = new DataTable();
        table.Columns.Add("LinenItemId", typeof(Guid));
        table.Columns.Add("FromLocationId", typeof(Guid));
        table.Columns.Add("ToLocationId", typeof(Guid));
        table.Columns.Add("FromConditionStatus", typeof(string));
        table.Columns.Add("ToConditionStatus", typeof(string));
        table.Columns.Add("Quantity", typeof(decimal));
        table.Columns.Add("UnitCost", typeof(decimal));
        table.Columns.Add("SourceLineId", typeof(Guid));

        foreach (var line in lines)
        {
            table.Rows.Add(line.LinenItemId, Value(line.FromLocationId), Value(line.ToLocationId), Value(line.FromConditionStatus), Value(line.ToConditionStatus), line.Quantity, Value(line.UnitCost), Value(line.SourceLineId));
        }

        return table;
    }

    private static object Value<T>(T? value) where T : struct => value.HasValue ? value.Value : DBNull.Value;
    private static object Value(string? value) => string.IsNullOrWhiteSpace(value) ? DBNull.Value : value;

    private static DynamicParameters Params(LinenListCommand command)
    {
        var parameters = new DynamicParameters(command);
        parameters.Add("Offset", (Math.Max(1, command.PageNumber) - 1) * Math.Clamp(command.PageSize, 1, 200));
        parameters.Add("PageSize", Math.Clamp(command.PageSize, 1, 200));
        return parameters;
    }

    private static LinenPagedRecord<T> Page<T>(Guid hotelId, IReadOnlyList<T> rows, int total, int pageNumber = 1, int pageSize = 50) => new()
    {
        HotelId = hotelId,
        Items = rows,
        TotalCount = total,
        PageNumber = Math.Max(1, pageNumber),
        PageSize = Math.Clamp(pageSize, 1, 200)
    };

    private static async Task<string> NextNumberAsync(IDbConnection connection, IDbTransaction transaction, Guid hotelId, string sequenceType, string fallbackPrefix, CancellationToken cancellationToken)
    {
        var sequence = await connection.QuerySingleOrDefaultAsync<NumberSequenceRow>(new CommandDefinition(
            """
            SELECT TOP (1) Id, Prefix, Suffix, CurrentNumber, NumberLength
            FROM dbo.HotelNumberSequences WITH (UPDLOCK, HOLDLOCK)
            WHERE HotelId = @HotelId AND SequenceType = @SequenceType AND Status = 'Active'
            ORDER BY CreatedOnUtc;
            """,
            new { HotelId = hotelId, SequenceType = sequenceType },
            transaction,
            cancellationToken: cancellationToken));

        if (sequence is null)
        {
            return $"{fallbackPrefix}{DateTime.UtcNow:yyyyMMddHHmmssfff}";
        }

        var next = sequence.CurrentNumber + 1;
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE dbo.HotelNumberSequences SET CurrentNumber = @Next, ModifiedOnUtc = SYSUTCDATETIME() WHERE Id = @Id;",
            new { Next = next, sequence.Id },
            transaction,
            cancellationToken: cancellationToken));
        return $"{sequence.Prefix ?? fallbackPrefix}{next.ToString().PadLeft(sequence.NumberLength <= 0 ? 6 : sequence.NumberLength, '0')}{sequence.Suffix}";
    }

    private static async Task<T> QuerySingleWithSqlHandlingAsync<T>(IDbConnection connection, CommandDefinition command)
    {
        try
        {
            return await connection.QuerySingleAsync<T>(command);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            throw new LinenLaundryRepositoryException("A linen record with the same code or number already exists.", isConflict: true, ex);
        }
        catch (SqlException ex) when (ex.Number is >= 51000 and <= 51099)
        {
            throw new LinenLaundryRepositoryException(SafeSqlMessage(ex), isConflict: true, ex);
        }
    }

    private static string SafeSqlMessage(SqlException ex) => ex.Errors.Count > 0 ? ex.Errors[0].Message : ex.Message;
    private static void RollbackQuietly(IDbTransaction transaction) { try { transaction.Rollback(); } catch { } }

    private sealed record NumberSequenceRow(Guid Id, string? Prefix, string? Suffix, long CurrentNumber, int NumberLength);
    private sealed record PostingLine(Guid LinenItemId, Guid? FromLocationId, Guid? ToLocationId, string? FromConditionStatus, string? ToConditionStatus, decimal Quantity, decimal? UnitCost, Guid? SourceLineId);
    private sealed record PostTransactionResult(Guid LinenStockTransactionHeaderId, string TransactionNumber);
    private sealed record LaundryOutwardPostingContext(Guid ToLaundryLocationId);
    private sealed record LaundryReceiptRequest(Guid? SourceLineId, Guid LinenItemId, decimal Quantity);
    private sealed record LaundryOutwardLineReceiptContext(Guid LaundryOutwardLineId, Guid LaundryOutwardId, Guid LinenItemId, decimal SentQuantity, decimal ReceivedCleanQuantity, decimal DamagedQuantity, decimal LostQuantity, decimal RejectedQuantity);
    private sealed record FolioChargeContext(Guid FolioId, Guid HotelId, Guid BookingId);

    private sealed class DocumentDefinition
    {
        private DocumentDefinition(string type, string tableName, string idColumn, string numberColumn, string dateColumn, string sequenceType, string prefix, string postedStatus, string sourceDocumentType, bool hasRoom, string selectColumns, string joins, string selectLinesSql, string insertHeaderSql, string insertLineSql, string locationFilterSql, Func<LinenDocumentRecord, string> transactionType)
        {
            Type = type; TableName = tableName; IdColumn = idColumn; NumberColumn = numberColumn; DateColumn = dateColumn; SequenceType = sequenceType; Prefix = prefix; PostedStatus = postedStatus; SourceDocumentType = sourceDocumentType; HasRoom = hasRoom; SelectColumns = selectColumns; Joins = joins; SelectLinesSql = selectLinesSql; InsertHeaderSql = insertHeaderSql; InsertLineSql = insertLineSql; LocationFilterSql = locationFilterSql; TransactionType = transactionType;
        }

        public string Type { get; }
        public string TableName { get; }
        public string IdColumn { get; }
        public string NumberColumn { get; }
        public string DateColumn { get; }
        public string SequenceType { get; }
        public string Prefix { get; }
        public string PostedStatus { get; }
        public string SourceDocumentType { get; }
        public bool HasRoom { get; }
        public string SelectColumns { get; }
        public string Joins { get; }
        public string SelectLinesSql { get; }
        public string InsertHeaderSql { get; }
        public string InsertLineSql { get; }
        public string LocationFilterSql { get; }
        public Func<LinenDocumentRecord, string> TransactionType { get; }

        public object HeaderParameters(Guid id, string number, SaveLinenDocumentCommand c) => Type switch
        {
            "dirty-collections" => new { Id = id, c.HotelId, Number = number, c.RoomId, c.SourceLocationId, c.HousekeepingTaskId, CollectedBy = c.ActorUserId, c.DocumentDateTimeUtc, c.DirtyDestinationLocationId, c.Remarks, c.ActorUserId },
            "laundry-outwards" => new { Id = id, c.HotelId, Number = number, LaundryType = c.LaundryType ?? "ExternalVendor", c.LaundryProviderId, c.FromLocationId, ToLaundryLocationId = c.ToLocationId ?? c.CleanDestinationLocationId, c.DocumentDateTimeUtc, c.ExpectedReturnDate, c.ChallanNumber, SentBy = c.ActorUserId, c.Remarks, c.ActorUserId },
            "laundry-inwards" => new { Id = id, c.HotelId, Number = number, c.LaundryOutwardId, c.DocumentDateTimeUtc, ReceivedBy = c.ActorUserId, c.CleanDestinationLocationId, c.DamagedDestinationLocationId, c.LostDestinationLocationId, c.CleaningChargeAmount, c.VendorInvoiceNumber, c.Remarks, c.ActorUserId },
            "issues" => new { Id = id, c.HotelId, Number = number, c.FromLocationId, IssueToType = c.IssueToType ?? "Department", c.ToLocationId, c.RoomId, c.FloorId, c.HousekeepingTaskId, IssuedBy = c.ActorUserId, c.DocumentDateTimeUtc, c.Remarks, c.ActorUserId },
            _ => new { Id = id, c.HotelId, Number = number, RecordType = c.RecordType ?? "Damage", c.SourceLocationId, c.RoomId, c.BookingId, c.HousekeepingTaskId, ResponsibleParty = c.ResponsibleParty ?? "Unknown", ReportedBy = c.ActorUserId, c.DocumentDateTimeUtc, c.ApprovalRequired, c.GuestFolioId, c.Remarks, c.ActorUserId }
        };

        public object LineParameters(Guid id, Guid hotelId, SaveLinenDocumentLineCommand l) => Type switch
        {
            "dirty-collections" => new { HeaderId = id, HotelId = hotelId, l.LinenItemId, l.Quantity, ConditionStatus = l.ConditionStatus ?? "Dirty", l.Remarks },
            "laundry-outwards" => new { HeaderId = id, HotelId = hotelId, l.LinenItemId, DirtyQuantity = l.DirtyQuantity, SentQuantity = l.SentQuantity ?? l.Quantity, l.Remarks },
            "laundry-inwards" => new { HeaderId = id, HotelId = hotelId, LaundryOutwardLineId = l.SourceLineId, l.LinenItemId, SentQuantity = l.SentQuantity ?? l.Quantity, l.ReceivedCleanQuantity, l.DamagedQuantity, l.LostQuantity, l.RejectedQuantity, l.Reason, l.Remarks },
            "issues" => new { HeaderId = id, HotelId = hotelId, l.LinenItemId, l.Quantity, l.Remarks },
            _ => new { HeaderId = id, HotelId = hotelId, l.LinenItemId, l.Quantity, l.ReplacementCost, l.RecoveryAmount, Reason = l.Reason ?? "Linen damage/loss", l.Remarks }
        };

        public static DocumentDefinition For(string type) => type switch
        {
            "dirty-collections" => Dirty(),
            "laundry-outwards" => Outward(),
            "laundry-inwards" => Inward(),
            "issues" => Issue(),
            "damage-loss" => DamageLoss(),
            _ => throw new ArgumentOutOfRangeException(nameof(type), "Unsupported linen document type.")
        };

        private static string CommonSelect(string type, string id, string number, string date, string businessDateExpression, string roomExpression, string floorExpression, string bookingExpression, string extra) =>
            $"""
            h.{id} AS DocumentId, '{type}' AS DocumentType, h.HotelId, h.{number} AS DocumentNumber, h.Status,
            h.{date} AS DocumentDateTimeUtc, {businessDateExpression} AS BusinessDate,
            {roomExpression} AS RoomId, {floorExpression} AS FloorId, {bookingExpression} AS BookingId, r.RoomNumber,
            {extra}, h.PostedTransactionId, h.Remarks, h.RowVersion
            """;

        private static DocumentDefinition Dirty() => new(
            "dirty-collections", "dbo.DirtyLinenCollections", "DirtyLinenCollectionId", "CollectionNumber", "CollectionDateTimeUtc", "LINEN_COLLECTION", "LC-", "Submitted", "DirtyCollection", true,
            CommonSelect("dirty-collections", "DirtyLinenCollectionId", "CollectionNumber", "CollectionDateTimeUtc", "CONVERT(date, h.CollectionDateTimeUtc)", "h.RoomId", "CAST(NULL AS INT)", "CAST(NULL AS UNIQUEIDENTIFIER)",
                "h.SourceLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS FromLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS ToLocationId, h.DirtyDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS CleanDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS DamagedDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS LostDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS LaundryProviderId, CAST(NULL AS NVARCHAR(30)) AS LaundryType, CAST(NULL AS UNIQUEIDENTIFIER) AS LaundryOutwardId, CAST(NULL AS DATE) AS ExpectedReturnDate, CAST(NULL AS NVARCHAR(100)) AS ChallanNumber, CAST(0 AS DECIMAL(18,2)) AS CleaningChargeAmount, CAST(NULL AS NVARCHAR(100)) AS VendorInvoiceNumber, h.HousekeepingTaskId, CAST(NULL AS NVARCHAR(30)) AS IssueToType, CAST(NULL AS NVARCHAR(30)) AS RecordType, CAST(NULL AS NVARCHAR(30)) AS ResponsibleParty, CAST(0 AS BIT) AS ApprovalRequired, CAST(NULL AS UNIQUEIDENTIFIER) AS ApprovedBy, CAST(NULL AS DATETIME2) AS ApprovedOnUtc, CAST(NULL AS UNIQUEIDENTIFIER) AS GuestFolioId, CAST(NULL AS UNIQUEIDENTIFIER) AS GuestFolioChargeId"),
            "LEFT JOIN dbo.Rooms r ON r.RoomId = h.RoomId",
            LineSql("dbo.DirtyLinenCollectionLines", "DirtyLinenCollectionId", "DirtyLinenCollectionLineId", "Quantity, CAST(NULL AS DECIMAL(18,3)) AS DirtyQuantity, CAST(NULL AS DECIMAL(18,3)) AS SentQuantity, CAST(0 AS DECIMAL(18,3)) AS ReceivedCleanQuantity, CAST(0 AS DECIMAL(18,3)) AS DamagedQuantity, CAST(0 AS DECIMAL(18,3)) AS LostQuantity, CAST(0 AS DECIMAL(18,3)) AS RejectedQuantity, CAST(0 AS DECIMAL(18,2)) AS ReplacementCost, CAST(0 AS DECIMAL(18,2)) AS RecoveryAmount, ConditionStatus, CAST(NULL AS NVARCHAR(20)) AS Direction, CAST(NULL AS NVARCHAR(500)) AS Reason"),
            "INSERT INTO dbo.DirtyLinenCollections (DirtyLinenCollectionId, HotelId, CollectionNumber, RoomId, SourceLocationId, HousekeepingTaskId, CollectedBy, CollectionDateTimeUtc, DirtyDestinationLocationId, Remarks, Status, CreatedBy) VALUES (@Id, @HotelId, @Number, @RoomId, @SourceLocationId, @HousekeepingTaskId, @CollectedBy, @DocumentDateTimeUtc, @DirtyDestinationLocationId, @Remarks, 'Draft', @ActorUserId);",
            "INSERT INTO dbo.DirtyLinenCollectionLines (DirtyLinenCollectionLineId, DirtyLinenCollectionId, HotelId, LinenItemId, Quantity, ConditionStatus, Remarks) VALUES (NEWID(), @HeaderId, @HotelId, @LinenItemId, @Quantity, @ConditionStatus, @Remarks);",
            "h.SourceLocationId = @LocationId OR h.DirtyDestinationLocationId = @LocationId",
            _ => "DirtyCollection");

        private static DocumentDefinition Outward() => new(
            "laundry-outwards", "dbo.LaundryOutwards", "LaundryOutwardId", "OutwardNumber", "SentDateTimeUtc", "LAUNDRY_OUTWARD", "LO-", "Sent", "LaundryOutward", false,
            CommonSelect("laundry-outwards", "LaundryOutwardId", "OutwardNumber", "SentDateTimeUtc", "CONVERT(date, h.SentDateTimeUtc)", "CAST(NULL AS UNIQUEIDENTIFIER)", "CAST(NULL AS INT)", "CAST(NULL AS UNIQUEIDENTIFIER)",
                "CAST(NULL AS UNIQUEIDENTIFIER) AS SourceLocationId, h.FromLocationId, h.ToLaundryLocationId AS ToLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS DirtyDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS CleanDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS DamagedDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS LostDestinationLocationId, h.LaundryProviderId, h.LaundryType, CAST(NULL AS UNIQUEIDENTIFIER) AS LaundryOutwardId, h.ExpectedReturnDate, h.ChallanNumber, CAST(0 AS DECIMAL(18,2)) AS CleaningChargeAmount, CAST(NULL AS NVARCHAR(100)) AS VendorInvoiceNumber, CAST(NULL AS UNIQUEIDENTIFIER) AS HousekeepingTaskId, CAST(NULL AS NVARCHAR(30)) AS IssueToType, CAST(NULL AS NVARCHAR(30)) AS RecordType, CAST(NULL AS NVARCHAR(30)) AS ResponsibleParty, CAST(0 AS BIT) AS ApprovalRequired, CAST(NULL AS UNIQUEIDENTIFIER) AS ApprovedBy, CAST(NULL AS DATETIME2) AS ApprovedOnUtc, CAST(NULL AS UNIQUEIDENTIFIER) AS GuestFolioId, CAST(NULL AS UNIQUEIDENTIFIER) AS GuestFolioChargeId"),
            "LEFT JOIN dbo.Rooms r ON 1 = 0",
            LineSql("dbo.LaundryOutwardLines", "LaundryOutwardId", "LaundryOutwardLineId", "SentQuantity AS Quantity, DirtyQuantity, SentQuantity, ReceivedCleanQuantity, DamagedQuantity, LostQuantity, RejectedQuantity, CAST(0 AS DECIMAL(18,2)) AS ReplacementCost, CAST(0 AS DECIMAL(18,2)) AS RecoveryAmount, CAST(NULL AS NVARCHAR(30)) AS ConditionStatus, CAST(NULL AS NVARCHAR(20)) AS Direction, CAST(NULL AS NVARCHAR(500)) AS Reason"),
            "INSERT INTO dbo.LaundryOutwards (LaundryOutwardId, HotelId, OutwardNumber, LaundryType, LaundryProviderId, FromLocationId, ToLaundryLocationId, SentDateTimeUtc, ExpectedReturnDate, ChallanNumber, SentBy, Remarks, Status, CreatedBy) VALUES (@Id, @HotelId, @Number, @LaundryType, @LaundryProviderId, @FromLocationId, @ToLaundryLocationId, @DocumentDateTimeUtc, @ExpectedReturnDate, @ChallanNumber, @SentBy, @Remarks, 'Draft', @ActorUserId);",
            "INSERT INTO dbo.LaundryOutwardLines (LaundryOutwardLineId, LaundryOutwardId, HotelId, LinenItemId, DirtyQuantity, SentQuantity, Remarks) VALUES (NEWID(), @HeaderId, @HotelId, @LinenItemId, @DirtyQuantity, @SentQuantity, @Remarks);",
            "h.FromLocationId = @LocationId OR h.ToLaundryLocationId = @LocationId",
            _ => "LaundryOutward");

        private static DocumentDefinition Inward() => new(
            "laundry-inwards", "dbo.LaundryInwards", "LaundryInwardId", "InwardNumber", "ReceivedDateTimeUtc", "LAUNDRY_INWARD", "LI-", "Posted", "LaundryInward", false,
            CommonSelect("laundry-inwards", "LaundryInwardId", "InwardNumber", "ReceivedDateTimeUtc", "CONVERT(date, h.ReceivedDateTimeUtc)", "CAST(NULL AS UNIQUEIDENTIFIER)", "CAST(NULL AS INT)", "CAST(NULL AS UNIQUEIDENTIFIER)",
                "CAST(NULL AS UNIQUEIDENTIFIER) AS SourceLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS FromLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS ToLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS DirtyDestinationLocationId, h.CleanDestinationLocationId, h.DamagedDestinationLocationId, h.LostDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS LaundryProviderId, CAST(NULL AS NVARCHAR(30)) AS LaundryType, h.LaundryOutwardId, CAST(NULL AS DATE) AS ExpectedReturnDate, CAST(NULL AS NVARCHAR(100)) AS ChallanNumber, h.CleaningChargeAmount, h.VendorInvoiceNumber, CAST(NULL AS UNIQUEIDENTIFIER) AS HousekeepingTaskId, CAST(NULL AS NVARCHAR(30)) AS IssueToType, CAST(NULL AS NVARCHAR(30)) AS RecordType, CAST(NULL AS NVARCHAR(30)) AS ResponsibleParty, CAST(0 AS BIT) AS ApprovalRequired, CAST(NULL AS UNIQUEIDENTIFIER) AS ApprovedBy, CAST(NULL AS DATETIME2) AS ApprovedOnUtc, CAST(NULL AS UNIQUEIDENTIFIER) AS GuestFolioId, CAST(NULL AS UNIQUEIDENTIFIER) AS GuestFolioChargeId"),
            "LEFT JOIN dbo.Rooms r ON 1 = 0",
            LineSql("dbo.LaundryInwardLines", "LaundryInwardId", "LaundryInwardLineId", "SentQuantity AS Quantity, CAST(NULL AS DECIMAL(18,3)) AS DirtyQuantity, SentQuantity, ReceivedCleanQuantity, DamagedQuantity, LostQuantity, RejectedQuantity, CAST(0 AS DECIMAL(18,2)) AS ReplacementCost, CAST(0 AS DECIMAL(18,2)) AS RecoveryAmount, CAST(NULL AS NVARCHAR(30)) AS ConditionStatus, CAST(NULL AS NVARCHAR(20)) AS Direction, Reason", "LaundryOutwardLineId"),
            "INSERT INTO dbo.LaundryInwards (LaundryInwardId, HotelId, InwardNumber, LaundryOutwardId, ReceivedDateTimeUtc, ReceivedBy, CleanDestinationLocationId, DamagedDestinationLocationId, LostDestinationLocationId, CleaningChargeAmount, VendorInvoiceNumber, Remarks, Status, CreatedBy) VALUES (@Id, @HotelId, @Number, @LaundryOutwardId, @DocumentDateTimeUtc, @ReceivedBy, @CleanDestinationLocationId, @DamagedDestinationLocationId, @LostDestinationLocationId, @CleaningChargeAmount, @VendorInvoiceNumber, @Remarks, 'Draft', @ActorUserId);",
            "INSERT INTO dbo.LaundryInwardLines (LaundryInwardLineId, LaundryInwardId, LaundryOutwardLineId, HotelId, LinenItemId, SentQuantity, ReceivedCleanQuantity, DamagedQuantity, LostQuantity, RejectedQuantity, Reason, Remarks) VALUES (NEWID(), @HeaderId, @LaundryOutwardLineId, @HotelId, @LinenItemId, @SentQuantity, @ReceivedCleanQuantity, @DamagedQuantity, @LostQuantity, @RejectedQuantity, @Reason, @Remarks);",
            "h.CleanDestinationLocationId = @LocationId OR h.DamagedDestinationLocationId = @LocationId OR h.LostDestinationLocationId = @LocationId",
            _ => "LaundryInward");

        private static DocumentDefinition Issue() => new(
            "issues", "dbo.LinenIssues", "LinenIssueId", "IssueNumber", "IssuedDateTimeUtc", "LINEN_ISSUE", "ISS-", "Posted", "LinenIssue", true,
            CommonSelect("issues", "LinenIssueId", "IssueNumber", "IssuedDateTimeUtc", "CONVERT(date, h.IssuedDateTimeUtc)", "h.RoomId", "h.FloorId", "CAST(NULL AS UNIQUEIDENTIFIER)",
                "CAST(NULL AS UNIQUEIDENTIFIER) AS SourceLocationId, h.FromLocationId, h.ToLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS DirtyDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS CleanDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS DamagedDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS LostDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS LaundryProviderId, CAST(NULL AS NVARCHAR(30)) AS LaundryType, CAST(NULL AS UNIQUEIDENTIFIER) AS LaundryOutwardId, CAST(NULL AS DATE) AS ExpectedReturnDate, CAST(NULL AS NVARCHAR(100)) AS ChallanNumber, CAST(0 AS DECIMAL(18,2)) AS CleaningChargeAmount, CAST(NULL AS NVARCHAR(100)) AS VendorInvoiceNumber, h.HousekeepingTaskId, h.IssueToType, CAST(NULL AS NVARCHAR(30)) AS RecordType, CAST(NULL AS NVARCHAR(30)) AS ResponsibleParty, CAST(0 AS BIT) AS ApprovalRequired, CAST(NULL AS UNIQUEIDENTIFIER) AS ApprovedBy, CAST(NULL AS DATETIME2) AS ApprovedOnUtc, CAST(NULL AS UNIQUEIDENTIFIER) AS GuestFolioId, CAST(NULL AS UNIQUEIDENTIFIER) AS GuestFolioChargeId"),
            "LEFT JOIN dbo.Rooms r ON r.RoomId = h.RoomId",
            LineSql("dbo.LinenIssueLines", "LinenIssueId", "LinenIssueLineId", "Quantity, CAST(NULL AS DECIMAL(18,3)) AS DirtyQuantity, CAST(NULL AS DECIMAL(18,3)) AS SentQuantity, CAST(0 AS DECIMAL(18,3)) AS ReceivedCleanQuantity, CAST(0 AS DECIMAL(18,3)) AS DamagedQuantity, CAST(0 AS DECIMAL(18,3)) AS LostQuantity, CAST(0 AS DECIMAL(18,3)) AS RejectedQuantity, CAST(0 AS DECIMAL(18,2)) AS ReplacementCost, CAST(0 AS DECIMAL(18,2)) AS RecoveryAmount, CAST(NULL AS NVARCHAR(30)) AS ConditionStatus, CAST(NULL AS NVARCHAR(20)) AS Direction, CAST(NULL AS NVARCHAR(500)) AS Reason"),
            "INSERT INTO dbo.LinenIssues (LinenIssueId, HotelId, IssueNumber, FromLocationId, IssueToType, ToLocationId, RoomId, FloorId, HousekeepingTaskId, IssuedBy, IssuedDateTimeUtc, Remarks, Status, CreatedBy) VALUES (@Id, @HotelId, @Number, @FromLocationId, @IssueToType, @ToLocationId, @RoomId, @FloorId, @HousekeepingTaskId, @IssuedBy, @DocumentDateTimeUtc, @Remarks, 'Draft', @ActorUserId);",
            "INSERT INTO dbo.LinenIssueLines (LinenIssueLineId, LinenIssueId, HotelId, LinenItemId, Quantity, Remarks) VALUES (NEWID(), @HeaderId, @HotelId, @LinenItemId, @Quantity, @Remarks);",
            "h.FromLocationId = @LocationId OR h.ToLocationId = @LocationId",
            _ => "LinenIssue");

        private static DocumentDefinition DamageLoss() => new(
            "damage-loss", "dbo.LinenDamageLosses", "LinenDamageLossId", "DocumentNumber", "ReportedDateTimeUtc", "LINEN_DAMAGE", "LD-", "Posted", "LinenDamageLoss", true,
            CommonSelect("damage-loss", "LinenDamageLossId", "DocumentNumber", "ReportedDateTimeUtc", "CONVERT(date, h.ReportedDateTimeUtc)", "h.RoomId", "CAST(NULL AS INT)", "h.BookingId",
                "h.SourceLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS FromLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS ToLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS DirtyDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS CleanDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS DamagedDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS LostDestinationLocationId, CAST(NULL AS UNIQUEIDENTIFIER) AS LaundryProviderId, CAST(NULL AS NVARCHAR(30)) AS LaundryType, CAST(NULL AS UNIQUEIDENTIFIER) AS LaundryOutwardId, CAST(NULL AS DATE) AS ExpectedReturnDate, CAST(NULL AS NVARCHAR(100)) AS ChallanNumber, CAST(0 AS DECIMAL(18,2)) AS CleaningChargeAmount, CAST(NULL AS NVARCHAR(100)) AS VendorInvoiceNumber, h.HousekeepingTaskId, CAST(NULL AS NVARCHAR(30)) AS IssueToType, h.RecordType, h.ResponsibleParty, h.ApprovalRequired, h.ApprovedBy, h.ApprovedOnUtc, h.GuestFolioId, h.GuestFolioChargeId"),
            "LEFT JOIN dbo.Rooms r ON r.RoomId = h.RoomId",
            LineSql("dbo.LinenDamageLossLines", "LinenDamageLossId", "LinenDamageLossLineId", "Quantity, CAST(NULL AS DECIMAL(18,3)) AS DirtyQuantity, CAST(NULL AS DECIMAL(18,3)) AS SentQuantity, CAST(0 AS DECIMAL(18,3)) AS ReceivedCleanQuantity, CAST(0 AS DECIMAL(18,3)) AS DamagedQuantity, CAST(0 AS DECIMAL(18,3)) AS LostQuantity, CAST(0 AS DECIMAL(18,3)) AS RejectedQuantity, ReplacementCost, RecoveryAmount, CAST(NULL AS NVARCHAR(30)) AS ConditionStatus, CAST(NULL AS NVARCHAR(20)) AS Direction, Reason"),
            "INSERT INTO dbo.LinenDamageLosses (LinenDamageLossId, HotelId, DocumentNumber, RecordType, SourceLocationId, RoomId, BookingId, HousekeepingTaskId, ResponsibleParty, ReportedBy, ReportedDateTimeUtc, ApprovalRequired, GuestFolioId, Remarks, Status, CreatedBy) VALUES (@Id, @HotelId, @Number, @RecordType, @SourceLocationId, @RoomId, @BookingId, @HousekeepingTaskId, @ResponsibleParty, @ReportedBy, @DocumentDateTimeUtc, @ApprovalRequired, @GuestFolioId, @Remarks, 'Draft', @ActorUserId);",
            "INSERT INTO dbo.LinenDamageLossLines (LinenDamageLossLineId, LinenDamageLossId, HotelId, LinenItemId, Quantity, ReplacementCost, RecoveryAmount, Reason, Remarks) VALUES (NEWID(), @HeaderId, @HotelId, @LinenItemId, @Quantity, @ReplacementCost, @RecoveryAmount, @Reason, @Remarks);",
            "h.SourceLocationId = @LocationId",
            doc => doc.RecordType switch { "Lost" => "LostMark", "WriteOff" or "Discard" => "WriteOff", "VendorRecovery" => "VendorRecovery", _ => "DamageMark" });

        private static string LineSql(string table, string fk, string id, string quantityProjection, string sourceLineColumn = "CAST(NULL AS UNIQUEIDENTIFIER)")
        {
            var sourceProjection = sourceLineColumn.Contains('(') || sourceLineColumn.Contains(' ')
                ? sourceLineColumn
                : $"l.{sourceLineColumn}";
            return $"""
            SELECT l.{id} AS LineId, {sourceProjection} AS SourceLineId, l.LinenItemId, i.ItemCode, i.ItemName,
                   {quantityProjection}, l.Remarks
            FROM {table} l
            JOIN dbo.LinenItems i ON i.LinenItemId = l.LinenItemId
            WHERE l.{fk} = @DocumentId
            ORDER BY i.ItemName;
            """;
        }
    }
}
