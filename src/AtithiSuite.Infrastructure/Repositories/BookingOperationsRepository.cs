using System.Data;
using System.Text;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class BookingOperationsRepository : IBookingOperationsRepository
{
    private readonly IDbConnectionFactory _db;

    public BookingOperationsRepository(IDbConnectionFactory db) => _db = db;

    public async Task<BookingOperationsListResult> SearchAsync(BookingOperationsListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = BuildListParameters(command);
        var whereClause = BuildWhereClause(command);
        var orderBy = SortColumn(command.SortBy);
        var direction = string.Equals(command.SortDirection, "asc", StringComparison.OrdinalIgnoreCase) ? "ASC" : "DESC";
        var offset = (command.PageNumber - 1) * command.PageSize;
        parameters.Add("Offset", offset);

        var sql = $"""
WITH Filtered AS (
    SELECT DISTINCT b.BookingId
    FROM dbo.Bookings b
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
    LEFT JOIN dbo.BookingGuests bg ON bg.BookingId = b.BookingId AND bg.Status <> 'Cancelled'
    LEFT JOIN dbo.Guests g ON g.GuestId = bg.GuestId
    LEFT JOIN dbo.BookingRoomLines brlf ON brlf.BookingId = b.BookingId AND brlf.LineStatus <> 'Cancelled'
    WHERE {whereClause}
)
SELECT COUNT(1) FROM Filtered;

WITH Filtered AS (
    SELECT DISTINCT b.BookingId
    FROM dbo.Bookings b
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
    LEFT JOIN dbo.BookingGuests bg ON bg.BookingId = b.BookingId AND bg.Status <> 'Cancelled'
    LEFT JOIN dbo.Guests g ON g.GuestId = bg.GuestId
    LEFT JOIN dbo.BookingRoomLines brlf ON brlf.BookingId = b.BookingId AND brlf.LineStatus <> 'Cancelled'
    WHERE {whereClause}
)
SELECT
    COUNT(1) AS TotalBookings,
    SUM(CASE WHEN b.BookingStatus = 'Confirmed' THEN 1 ELSE 0 END) AS Confirmed,
    SUM(CASE WHEN b.BookingStatus = 'CheckedIn' THEN 1 ELSE 0 END) AS CheckedIn,
    SUM(CASE WHEN b.BookingStatus = 'Cancelled' THEN 1 ELSE 0 END) AS Cancelled,
    SUM(CASE WHEN b.BookingStatus = 'NoShow' THEN 1 ELSE 0 END) AS NoShow,
    SUM(CASE WHEN b.PaymentStatus = 'Unpaid' THEN 1 ELSE 0 END) AS Unpaid,
    SUM(CASE WHEN b.PaymentStatus = 'PartiallyPaid' THEN 1 ELSE 0 END) AS PartiallyPaid,
    COALESCE(SUM(b.GrandTotalAmount), 0) AS TotalRevenue,
    COALESCE(SUM(b.PaidAmount), 0) AS TotalPaid,
    COALESCE(SUM(b.BalanceAmount), 0) AS TotalBalance
FROM dbo.Bookings b
INNER JOIN Filtered f ON f.BookingId = b.BookingId;

WITH Filtered AS (
    SELECT DISTINCT b.BookingId
    FROM dbo.Bookings b
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
    LEFT JOIN dbo.BookingGuests bg ON bg.BookingId = b.BookingId AND bg.Status <> 'Cancelled'
    LEFT JOIN dbo.Guests g ON g.GuestId = bg.GuestId
    LEFT JOIN dbo.BookingRoomLines brlf ON brlf.BookingId = b.BookingId AND brlf.LineStatus <> 'Cancelled'
    WHERE {whereClause}
),
Rows AS (
    SELECT
        b.BookingId,
        b.BookingNumber,
        LTRIM(RTRIM(COALESCE(NULLIF(CONCAT(pg.FirstName, ' ', pg.LastName), ' '), NULLIF(CONCAT(c.FirstName, ' ', c.LastName), ' '), c.CompanyName, ''))) AS PrimaryGuestName,
        COALESCE(pg.MobileNumber, c.MobileNumber) AS MobileNumber,
        COALESCE(pg.Email, c.Email) AS Email,
        b.HotelId,
        h.HotelName AS HotelName,
        b.CheckInDate,
        b.CheckoutDate,
        DATEDIFF(DAY, b.CheckInDate, b.CheckoutDate) AS TotalNights,
        COALESCE(roomSummary.RoomSummary, CONCAT(b.TotalRooms, ' room(s)')) AS RoomSummary,
        COALESCE(roomSummary.RoomTypeSummary, '') AS RoomTypeSummary,
        b.TotalRooms AS Rooms,
        b.Adults,
        b.Children,
        b.Infants,
        b.GrandTotalAmount,
        b.PaidAmount,
        b.BalanceAmount,
        b.RefundDueAmount,
        b.BookingSourceId,
        bs.BookingSourceName,
        b.BookingType,
        b.BookingStatus,
        b.PaymentStatus,
        b.SourceReferenceNumber,
        b.SpecialRequest,
        b.CreatedOnUtc,
        b.RowVersion
    FROM dbo.Bookings b
    INNER JOIN Filtered f ON f.BookingId = b.BookingId
    INNER JOIN dbo.Hotels h ON h.HotelId = b.HotelId
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
    LEFT JOIN dbo.BookingSources bs ON bs.Id = b.BookingSourceId
    OUTER APPLY (
        SELECT
            STRING_AGG(CONCAT(CAST(brl.NumberOfRooms AS nvarchar(10)), ' ', COALESCE(brl.RoomTypeNameSnapshot, rt.RoomTypeName, 'Room')), ', ') AS RoomSummary,
            STRING_AGG(COALESCE(brl.RoomTypeNameSnapshot, rt.RoomTypeName, 'Room'), ', ') AS RoomTypeSummary
        FROM dbo.BookingRoomLines brl
        LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
        WHERE brl.BookingId = b.BookingId AND brl.LineStatus <> 'Cancelled'
    ) roomSummary
)
SELECT *
FROM Rows
ORDER BY {orderBy} {direction}, BookingNumber ASC
OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
""";

        using var grid = await connection.QueryMultipleAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        var total = await grid.ReadFirstAsync<int>();
        var summary = await grid.ReadSingleOrDefaultAsync<BookingOperationsSummaryRecord>() ?? new BookingOperationsSummaryRecord();
        var items = (await grid.ReadAsync<BookingOperationsListRecord>()).ToList();

        return new BookingOperationsListResult
        {
            Items = items,
            Summary = summary,
            TotalRecords = total
        };
    }

    public async Task<BookingOperationsDetailRecord?> GetDetailAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = new DynamicParameters();
        parameters.Add("BookingId", bookingId);

        const string sql = """
SELECT
    b.BookingId,
    b.BookingNumber,
    LTRIM(RTRIM(COALESCE(NULLIF(CONCAT(pg.FirstName, ' ', pg.LastName), ' '), NULLIF(CONCAT(c.FirstName, ' ', c.LastName), ' '), c.CompanyName, ''))) AS PrimaryGuestName,
    COALESCE(pg.MobileNumber, c.MobileNumber) AS MobileNumber,
    COALESCE(pg.Email, c.Email) AS Email,
    b.HotelId,
    h.HotelName AS HotelName,
    b.CheckInDate,
    b.CheckoutDate,
    DATEDIFF(DAY, b.CheckInDate, b.CheckoutDate) AS TotalNights,
    COALESCE(roomSummary.RoomSummary, CONCAT(b.TotalRooms, ' room(s)')) AS RoomSummary,
    COALESCE(roomSummary.RoomTypeSummary, '') AS RoomTypeSummary,
    b.TotalRooms AS Rooms,
    b.Adults,
    b.Children,
    b.Infants,
    b.GrandTotalAmount,
    b.PaidAmount,
    b.BalanceAmount,
    b.RefundDueAmount,
    b.BookingSourceId,
    bs.BookingSourceName,
    b.BookingType,
    b.BookingStatus,
    b.PaymentStatus,
    b.SourceReferenceNumber,
    b.SpecialRequest,
    b.CreatedOnUtc,
    b.RowVersion,
    b.SubTotalAmount AS SubtotalAmount,
    b.DiscountAmount,
    b.TaxAmount,
    b.CurrencyCode,
    b.ExpectedArrivalTime,
    b.Remarks,
    NULL AS CreatedByName
FROM dbo.Bookings b
INNER JOIN dbo.Hotels h ON h.HotelId = b.HotelId
LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
LEFT JOIN dbo.BookingSources bs ON bs.Id = b.BookingSourceId
OUTER APPLY (
    SELECT
        STRING_AGG(CONCAT(CAST(brl.NumberOfRooms AS nvarchar(10)), ' ', COALESCE(brl.RoomTypeNameSnapshot, rt.RoomTypeName, 'Room')), ', ') AS RoomSummary,
        STRING_AGG(COALESCE(brl.RoomTypeNameSnapshot, rt.RoomTypeName, 'Room'), ', ') AS RoomTypeSummary
    FROM dbo.BookingRoomLines brl
    LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
    WHERE brl.BookingId = b.BookingId AND brl.LineStatus <> 'Cancelled'
) roomSummary
WHERE b.BookingId = @BookingId AND b.IsDeleted = 0;

SELECT
    c.CustomerId,
    c.CustomerTypeId,
    ct.CustomerTypeName,
    c.CustomerCode,
    c.FirstName,
    c.LastName,
    c.CompanyName,
    c.MobileNumber,
    c.Email,
    c.TaxRegistrationNumber,
    c.BillingName,
    c.BillingAddress,
    c.IsVip,
    c.IsBlacklisted,
    c.RowVersion
FROM dbo.Bookings b
INNER JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
LEFT JOIN dbo.CustomerTypes ct ON ct.Id = c.CustomerTypeId
WHERE b.BookingId = @BookingId AND b.IsDeleted = 0;

SELECT TOP (1)
    g.GuestId,
    LTRIM(RTRIM(CONCAT(g.FirstName, ' ', g.LastName))) AS GuestName,
    g.MobileNumber,
    bg.IdentityVerified
FROM dbo.BookingGuests bg
INNER JOIN dbo.Guests g ON g.GuestId = bg.GuestId
WHERE bg.BookingId = @BookingId AND bg.IsPrimaryGuest = 1 AND bg.Status <> 'Cancelled';

SELECT
    bg.Id AS BookingGuestId,
    bg.GuestId,
    bg.BookingRoomLineId,
    bg.GuestTypeId,
    g.GuestCategoryId,
    LTRIM(RTRIM(CONCAT(g.FirstName, ' ', g.LastName))) AS GuestName,
    g.FirstName,
    g.LastName,
    g.Gender,
    g.DateOfBirth,
    g.MobileNumber,
    g.Email,
    g.Nationality,
    g.AddressLine,
    g.Preferences,
    g.Remarks,
    bg.IsPrimaryGuest,
    bg.IdentityVerified,
    bg.Status
FROM dbo.BookingGuests bg
INNER JOIN dbo.Guests g ON g.GuestId = bg.GuestId
WHERE bg.BookingId = @BookingId
ORDER BY bg.IsPrimaryGuest DESC, g.FirstName, g.LastName;

SELECT
    brl.Id AS BookingRoomLineId,
    brl.LineNumber,
    brl.RoomTypeId,
    brl.RatePlanId,
    COALESCE(brl.RoomTypeNameSnapshot, rt.RoomTypeName, 'Room') AS RoomTypeName,
    COALESCE(brl.RatePlanNameSnapshot, rp.RatePlanName, '') AS RatePlanName,
    brl.NumberOfRooms,
    brl.Adults,
    brl.Children,
    brl.ExtraBedRequired,
    brl.ExtraBedCount,
    brl.RoomPreference,
    brl.LineTotalAmount,
    brl.LineStatus
FROM dbo.BookingRoomLines brl
LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
LEFT JOIN dbo.RatePlans rp ON rp.Id = brl.RatePlanId
WHERE brl.BookingId = @BookingId
ORDER BY brl.LineNumber;

SELECT
    bdr.Id AS DailyRateId,
    bdr.BookingRoomLineId,
    bdr.StayDate,
    bdr.RoomRate,
    bdr.ExtraAdultRate,
    bdr.ExtraChildRate,
    bdr.ExtraBedRate,
    bdr.DiscountAmount,
    bdr.TaxPercentage,
    bdr.TaxAmount,
    bdr.TotalAmount
FROM dbo.BookingDailyRates bdr
WHERE bdr.BookingId = @BookingId
ORDER BY bdr.StayDate;

SELECT
    bp.Id AS PaymentId,
    bp.ReceiptNumber,
    bp.PaymentType,
    bp.PaymentMode,
    bp.PaymentAmount,
    bp.PaymentStatus,
    bp.TransactionReference,
    bp.PaidOnUtc,
    bp.Remarks
FROM dbo.BookingPayments bp
WHERE bp.BookingId = @BookingId
ORDER BY bp.CreatedOnUtc DESC;

SELECT
    gd.Id AS DocumentId,
    gd.GuestId,
    dt.DocumentTypeName,
    gd.DocumentNumber,
    gd.FileName,
    gd.FileUrl,
    CASE WHEN gd.Status = 'Verified' THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END AS Verified,
    gd.VerifiedOnUtc,
    gd.Status
FROM dbo.BookingGuests bg
INNER JOIN dbo.GuestDocuments gd ON gd.GuestId = bg.GuestId AND gd.IsDeleted = 0
LEFT JOIN dbo.DocumentTypes dt ON dt.Id = gd.DocumentTypeId
WHERE bg.BookingId = @BookingId
ORDER BY gd.CreatedOnUtc DESC;

SELECT
    bsh.Id,
    bsh.FromStatus AS OldStatus,
    bsh.ToStatus AS NewStatus,
    bsh.Reason,
    bsh.Remarks,
    bsh.ChangedBy,
    bsh.ChangedOnUtc,
    bsh.SourceAction
FROM dbo.BookingStatusHistories bsh
WHERE bsh.BookingId = @BookingId
ORDER BY bsh.ChangedOnUtc DESC;
""";

        using var grid = await connection.QueryMultipleAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        var header = await grid.ReadSingleOrDefaultAsync<BookingOperationsHeaderRecord>();
        if (header is null) return null;

        return new BookingOperationsDetailRecord
        {
            Booking = header,
            Customer = await grid.ReadSingleOrDefaultAsync<BookingOperationsCustomerRecord>(),
            PrimaryGuest = await grid.ReadSingleOrDefaultAsync<BookingOperationsPrimaryGuestRecord>(),
            Guests = (await grid.ReadAsync<BookingOperationsGuestRecord>()).ToList(),
            RoomLines = (await grid.ReadAsync<BookingOperationsRoomLineRecord>()).ToList(),
            DailyRates = (await grid.ReadAsync<BookingOperationsDailyRateRecord>()).ToList(),
            Payments = (await grid.ReadAsync<BookingOperationsPaymentRecord>()).ToList(),
            Documents = (await grid.ReadAsync<BookingOperationsDocumentRecord>()).ToList(),
            StatusHistory = (await grid.ReadAsync<BookingOperationsStatusHistoryRecord>()).ToList()
        };
    }

    public async Task<BookingOperationsUpdateResult> UpdateBasicAsync(Guid bookingId, BookingOperationsBasicUpdateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var sql = """
UPDATE dbo.Bookings
SET
    SourceReferenceNumber = @SourceReferenceNumber,
    SpecialRequest = @SpecialRequest,
    Remarks = @Remarks,
    ExpectedArrivalTime = @ExpectedArrivalTime,
    ModifiedBy = @ActorId,
    ModifiedOnUtc = SYSUTCDATETIME()
WHERE BookingId = @BookingId
  AND IsDeleted = 0
  AND RowVersion = @RowVersion;
""";

        var rows = await connection.ExecuteAsync(new CommandDefinition(sql, new
        {
            BookingId = bookingId,
            command.ActorId,
            command.RowVersion,
            command.SourceReferenceNumber,
            command.SpecialRequest,
            command.Remarks,
            ExpectedArrivalTime = command.ExpectedArrivalTime?.ToTimeSpan()
        }, cancellationToken: cancellationToken));

        return rows == 1
            ? new BookingOperationsUpdateResult { Updated = true }
            : new BookingOperationsUpdateResult { Conflict = true, Message = "Booking was updated by another user." };
    }

    public Task<BookingOperationsUpdateResult> UpdateCustomerAsync(Guid bookingId, BookingOperationsCustomerUpdateCommand command, CancellationToken cancellationToken = default)
        => Task.FromResult(new BookingOperationsUpdateResult { Updated = false, Message = "Customer edit is not implemented in this foundation slice." });

    public Task<BookingOperationsUpdateResult> UpdateGuestsAsync(Guid bookingId, BookingOperationsGuestUpdateCommand command, CancellationToken cancellationToken = default)
        => Task.FromResult(new BookingOperationsUpdateResult { Updated = false, Message = "Guest edit is not implemented in this foundation slice." });

    public async Task<BookingOperationsModificationQuoteRecord?> GetModificationQuoteBaseAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        const string sql = """
SELECT
    b.BookingId,
    b.CheckInDate,
    b.CheckoutDate,
    b.GrandTotalAmount,
    b.TaxAmount,
    b.BalanceAmount,
    COALESCE(roomSummary.RoomSummary, CONCAT(b.TotalRooms, ' room(s)')) AS RoomSummary,
    b.RowVersion
FROM dbo.Bookings b
OUTER APPLY (
    SELECT STRING_AGG(CONCAT(CAST(brl.NumberOfRooms AS nvarchar(10)), ' ', COALESCE(brl.RoomTypeNameSnapshot, rt.RoomTypeName, 'Room')), ', ') AS RoomSummary
    FROM dbo.BookingRoomLines brl
    LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
    WHERE brl.BookingId = b.BookingId AND brl.LineStatus <> 'Cancelled'
) roomSummary
WHERE b.BookingId = @BookingId AND b.IsDeleted = 0;
""";

        return await connection.QuerySingleOrDefaultAsync<BookingOperationsModificationQuoteRecord>(
            new CommandDefinition(sql, new { BookingId = bookingId }, cancellationToken: cancellationToken));
    }

    private static DynamicParameters BuildListParameters(BookingOperationsListCommand command)
    {
        var parameters = new DynamicParameters();
        parameters.Add("HotelId", command.HotelId);
        parameters.Add("FromDate", command.FromDate.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("ToDate", command.ToDate.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("BookingStatus", command.BookingStatus);
        parameters.Add("PaymentStatus", command.PaymentStatus);
        parameters.Add("BookingSourceId", command.BookingSourceId);
        parameters.Add("BookingType", command.BookingType);
        parameters.Add("RoomTypeId", command.RoomTypeId);
        parameters.Add("CustomerTypeId", command.CustomerTypeId);
        parameters.Add("Search", command.Search);
        parameters.Add("PageSize", command.PageSize);
        return parameters;
    }

    private static string BuildWhereClause(BookingOperationsListCommand command)
    {
        var where = new StringBuilder("b.HotelId = @HotelId AND b.IsDeleted = 0");

        where.Append(command.DateType.ToLowerInvariant() switch
        {
            "checkout" => " AND b.CheckoutDate >= @FromDate AND b.CheckoutDate <= @ToDate",
            "created" => " AND CAST(b.CreatedOnUtc AS date) >= @FromDate AND CAST(b.CreatedOnUtc AS date) <= @ToDate",
            "stay" => " AND b.CheckInDate <= @ToDate AND b.CheckoutDate > @FromDate AND b.BookingStatus IN ('Confirmed','CheckedIn')",
            "cancelled" => " AND b.CancelledOnUtc IS NOT NULL AND CAST(b.CancelledOnUtc AS date) >= @FromDate AND CAST(b.CancelledOnUtc AS date) <= @ToDate",
            "noshow" => " AND b.NoShowOnUtc IS NOT NULL AND CAST(b.NoShowOnUtc AS date) >= @FromDate AND CAST(b.NoShowOnUtc AS date) <= @ToDate",
            _ => " AND b.CheckInDate >= @FromDate AND b.CheckInDate <= @ToDate"
        });

        if (!string.IsNullOrWhiteSpace(command.BookingStatus)) where.Append(" AND b.BookingStatus = @BookingStatus");
        if (!string.IsNullOrWhiteSpace(command.PaymentStatus)) where.Append(" AND b.PaymentStatus = @PaymentStatus");
        if (command.BookingSourceId.HasValue) where.Append(" AND b.BookingSourceId = @BookingSourceId");
        if (!string.IsNullOrWhiteSpace(command.BookingType)) where.Append(" AND b.BookingType = @BookingType");
        if (command.CustomerTypeId.HasValue) where.Append(" AND c.CustomerTypeId = @CustomerTypeId");
        if (command.RoomTypeId.HasValue) where.Append(" AND brlf.RoomTypeId = @RoomTypeId");
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            where.Append("""
 AND (
    b.BookingNumber LIKE '%' + @Search + '%'
    OR g.FirstName LIKE '%' + @Search + '%'
    OR g.LastName LIKE '%' + @Search + '%'
    OR pg.FirstName LIKE '%' + @Search + '%'
    OR pg.LastName LIKE '%' + @Search + '%'
    OR g.MobileNumber LIKE '%' + @Search + '%'
    OR pg.MobileNumber LIKE '%' + @Search + '%'
    OR c.MobileNumber LIKE '%' + @Search + '%'
    OR c.Email LIKE '%' + @Search + '%'
 )
""");
        }

        return where.ToString();
    }

    private static string SortColumn(string sortBy) => sortBy.ToLowerInvariant() switch
    {
        "bookingnumber" => "BookingNumber",
        "primaryguestname" => "PrimaryGuestName",
        "checkindate" => "CheckInDate",
        "checkoutdate" => "CheckoutDate",
        "bookingstatus" => "BookingStatus",
        "paymentstatus" => "PaymentStatus",
        "grandtotalamount" => "GrandTotalAmount",
        "balanceamount" => "BalanceAmount",
        _ => "CreatedOnUtc"
    };
}
