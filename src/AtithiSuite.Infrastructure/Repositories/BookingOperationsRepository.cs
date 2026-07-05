using System.Data;
using System.Text;
using System.Text.Json;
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
    LEFT JOIN dbo.BookingGuests bg ON bg.BookingId = b.BookingId AND ISNULL(bg.Status, 'Active') <> 'Cancelled'
    LEFT JOIN dbo.Guests g ON g.GuestId = bg.GuestId
    LEFT JOIN dbo.BookingRoomLines brlf ON brlf.BookingId = b.BookingId AND ISNULL(brlf.LineStatus, 'Active') <> 'Cancelled'
    WHERE {whereClause}
)
SELECT COUNT(1) FROM Filtered;

WITH Filtered AS (
    SELECT DISTINCT b.BookingId
    FROM dbo.Bookings b
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
    LEFT JOIN dbo.BookingGuests bg ON bg.BookingId = b.BookingId AND ISNULL(bg.Status, 'Active') <> 'Cancelled'
    LEFT JOIN dbo.Guests g ON g.GuestId = bg.GuestId
    LEFT JOIN dbo.BookingRoomLines brlf ON brlf.BookingId = b.BookingId AND ISNULL(brlf.LineStatus, 'Active') <> 'Cancelled'
    WHERE {whereClause}
),
SummaryRows AS (
    SELECT
        b.BookingId,
        b.BookingStatus,
        b.PaymentStatus,
        amounts.GrandTotalAmount,
        amounts.PaidAmount,
        amounts.BalanceAmount
    FROM dbo.Bookings b
    INNER JOIN Filtered f ON f.BookingId = b.BookingId
    {BookingListAmountApplySql()}
)
SELECT
    COUNT(1) AS TotalBookings,
    SUM(CASE WHEN BookingStatus = 'Confirmed' THEN 1 ELSE 0 END) AS Confirmed,
    SUM(CASE WHEN BookingStatus = 'CheckedIn' THEN 1 ELSE 0 END) AS CheckedIn,
    SUM(CASE WHEN BookingStatus = 'Cancelled' THEN 1 ELSE 0 END) AS Cancelled,
    SUM(CASE WHEN BookingStatus = 'NoShow' THEN 1 ELSE 0 END) AS NoShow,
    SUM(CASE WHEN PaymentStatus = 'Unpaid' THEN 1 ELSE 0 END) AS Unpaid,
    SUM(CASE WHEN PaymentStatus = 'PartiallyPaid' THEN 1 ELSE 0 END) AS PartiallyPaid,
    COALESCE(SUM(GrandTotalAmount), 0) AS TotalRevenue,
    COALESCE(SUM(PaidAmount), 0) AS TotalPaid,
    COALESCE(SUM(BalanceAmount), 0) AS TotalBalance
FROM SummaryRows;

WITH Filtered AS (
    SELECT DISTINCT b.BookingId
    FROM dbo.Bookings b
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
    LEFT JOIN dbo.BookingGuests bg ON bg.BookingId = b.BookingId AND ISNULL(bg.Status, 'Active') <> 'Cancelled'
    LEFT JOIN dbo.Guests g ON g.GuestId = bg.GuestId
    LEFT JOIN dbo.BookingRoomLines brlf ON brlf.BookingId = b.BookingId AND ISNULL(brlf.LineStatus, 'Active') <> 'Cancelled'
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
        COALESCE(NULLIF(assignedRooms.RoomNumberSummary, ''), NULLIF(lineRooms.RoomNumberSummary, ''), '') AS RoomNumberSummary,
        COALESCE(NULLIF(assignedRooms.BedTypeSummary, ''), NULLIF(lineRooms.BedTypeSummary, ''), NULLIF(roomTypeBeds.BedTypeSummary, ''), '') AS BedTypeSummary,
        b.TotalRooms AS Rooms,
        b.Adults,
        b.Children,
        b.Infants,
        amounts.RoomChargesAmount,
        amounts.ExtraChargesAmount,
        amounts.TaxAmount,
        amounts.GrandTotalAmount,
        amounts.PaidAmount,
        amounts.BalanceAmount,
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
        WHERE brl.BookingId = b.BookingId AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
    ) roomSummary
    OUTER APPLY (
        SELECT
            STRING_AGG(RoomNumber, ', ') AS RoomNumberSummary,
            STRING_AGG(BedTypeName, ', ') AS BedTypeSummary
        FROM (
            SELECT DISTINCT r.RoomNumber, bt.BedTypeName
            FROM dbo.BookingRoomAssignments bra
            INNER JOIN dbo.Rooms r ON r.RoomId = bra.RoomId
            LEFT JOIN dbo.BedTypes bt ON bt.Id = r.BedTypeId AND ISNULL(bt.IsDeleted, 0) = 0
            WHERE bra.BookingId = b.BookingId
              AND ISNULL(bra.AssignmentStatus, '') NOT IN ('Cancelled', 'Released', 'Changed')
        ) assigned
    ) assignedRooms
    OUTER APPLY (
        SELECT
            STRING_AGG(RoomNumber, ', ') AS RoomNumberSummary,
            STRING_AGG(BedTypeName, ', ') AS BedTypeSummary
        FROM (
            SELECT DISTINCT r.RoomNumber, bt.BedTypeName
            FROM dbo.BookingRoomLines brl
            INNER JOIN dbo.Rooms r ON r.RoomId = brl.RoomId
            LEFT JOIN dbo.BedTypes bt ON bt.Id = r.BedTypeId AND ISNULL(bt.IsDeleted, 0) = 0
            WHERE brl.BookingId = b.BookingId
              AND brl.RoomId IS NOT NULL
              AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
        ) lineRoom
    ) lineRooms
    OUTER APPLY (
        SELECT STRING_AGG(BedTypeName, ', ') AS BedTypeSummary
        FROM (
            SELECT DISTINCT bt.BedTypeName
            FROM dbo.BookingRoomLines brl
            INNER JOIN dbo.Rooms r ON r.RoomTypeId = brl.RoomTypeId AND r.HotelId = b.HotelId AND ISNULL(r.IsDeleted, 0) = 0
            INNER JOIN dbo.BedTypes bt ON bt.Id = r.BedTypeId AND ISNULL(bt.IsDeleted, 0) = 0
            WHERE brl.BookingId = b.BookingId AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
        ) beds
    ) roomTypeBeds
    {BookingListAmountApplySql()}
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
    COALESCE(NULLIF(assignedRooms.RoomNumberSummary, ''), NULLIF(lineRooms.RoomNumberSummary, ''), '') AS RoomNumberSummary,
    COALESCE(NULLIF(assignedRooms.BedTypeSummary, ''), NULLIF(lineRooms.BedTypeSummary, ''), NULLIF(roomTypeBeds.BedTypeSummary, ''), '') AS BedTypeSummary,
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
    COALESCE(b.ModifiedOnUtc, b.CreatedOnUtc) AS LastModifiedOnUtc,
    b.SubTotalAmount AS SubtotalAmount,
    b.DiscountAmount,
    b.TaxAmount,
    b.CurrencyCode,
    b.ExpectedArrivalTime,
    b.Remarks,
    cir.VehicleNumber,
    cir.Remarks AS CheckInRemarks,
    folio.FolioStatus,
    invoice.InvoiceStatus,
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
    WHERE brl.BookingId = b.BookingId AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
) roomSummary
OUTER APPLY (
    SELECT
        STRING_AGG(RoomNumber, ', ') AS RoomNumberSummary,
        STRING_AGG(BedTypeName, ', ') AS BedTypeSummary
    FROM (
        SELECT DISTINCT r.RoomNumber, bt.BedTypeName
        FROM dbo.BookingRoomAssignments bra
        INNER JOIN dbo.Rooms r ON r.RoomId = bra.RoomId
        LEFT JOIN dbo.BedTypes bt ON bt.Id = r.BedTypeId AND ISNULL(bt.IsDeleted, 0) = 0
        WHERE bra.BookingId = b.BookingId
          AND ISNULL(bra.AssignmentStatus, '') NOT IN ('Cancelled', 'Released', 'Changed')
    ) assigned
) assignedRooms
OUTER APPLY (
    SELECT
        STRING_AGG(RoomNumber, ', ') AS RoomNumberSummary,
        STRING_AGG(BedTypeName, ', ') AS BedTypeSummary
    FROM (
        SELECT DISTINCT r.RoomNumber, bt.BedTypeName
        FROM dbo.BookingRoomLines brl
        INNER JOIN dbo.Rooms r ON r.RoomId = brl.RoomId
        LEFT JOIN dbo.BedTypes bt ON bt.Id = r.BedTypeId AND ISNULL(bt.IsDeleted, 0) = 0
        WHERE brl.BookingId = b.BookingId
          AND brl.RoomId IS NOT NULL
          AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
    ) lineRoom
) lineRooms
OUTER APPLY (
    SELECT STRING_AGG(BedTypeName, ', ') AS BedTypeSummary
    FROM (
        SELECT DISTINCT bt.BedTypeName
        FROM dbo.BookingRoomLines brl
        INNER JOIN dbo.Rooms r ON r.RoomTypeId = brl.RoomTypeId AND r.HotelId = b.HotelId AND ISNULL(r.IsDeleted, 0) = 0
        INNER JOIN dbo.BedTypes bt ON bt.Id = r.BedTypeId AND ISNULL(bt.IsDeleted, 0) = 0
        WHERE brl.BookingId = b.BookingId AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
    ) beds
) roomTypeBeds
OUTER APPLY (
    SELECT TOP (1)
        cr.VehicleNumber,
        cr.Remarks
    FROM dbo.CheckInRecords cr
    WHERE cr.BookingId = b.BookingId AND cr.Status = 'Active'
    ORDER BY cr.ActualCheckInOnUtc DESC, cr.CreatedOnUtc DESC
) cir
OUTER APPLY (
    SELECT TOP (1) gf.FolioStatus
    FROM dbo.GuestFolios gf
    WHERE gf.BookingId = b.BookingId AND gf.FolioType = 'Main'
    ORDER BY CASE WHEN gf.FolioStatus = 'Open' THEN 0 ELSE 1 END, gf.OpenedOnUtc DESC
) folio
OUTER APPLY (
    SELECT TOP (1) i.InvoiceStatus
    FROM dbo.Invoices i
    WHERE i.BookingId = b.BookingId
    ORDER BY i.InvoiceDateUtc DESC, i.InvoiceNumber DESC
) invoice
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
WHERE bg.BookingId = @BookingId AND bg.IsPrimaryGuest = 1 AND ISNULL(bg.Status, 'Active') <> 'Cancelled';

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
    g.City,
    g.State,
    g.Country,
    g.PostalCode,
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
    bra.Id AS AssignmentId,
    bra.BookingId,
    bra.BookingRoomLineId,
    bra.RoomId,
    bra.GuestId,
    r.RoomNumber,
    rt.RoomTypeName,
    f.FloorName,
    LTRIM(RTRIM(CONCAT(g.FirstName, ' ', g.LastName))) AS GuestName,
    bra.AssignedFromDate,
    bra.AssignedToDate,
    bra.AssignmentStatus,
    bra.AssignedOnUtc,
    bra.Remarks
FROM dbo.BookingRoomAssignments bra
INNER JOIN dbo.Rooms r ON r.RoomId = bra.RoomId
LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
LEFT JOIN dbo.Guests g ON g.GuestId = bra.GuestId
WHERE bra.BookingId = @BookingId
ORDER BY bra.AssignedFromDate, r.RoomNumber;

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
    gd.DocumentTypeId,
    dt.DocumentTypeName,
    gd.DocumentNumber,
    gd.FileName,
    gd.FileUrl,
    gd.FileStoragePath,
    gd.IsVerified AS Verified,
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
            RoomAssignments = (await grid.ReadAsync<BookingOperationsRoomAssignmentRecord>()).ToList(),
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

    public async Task<BookingOperationsUpdateResult> UpdateCustomerAsync(Guid bookingId, BookingOperationsCustomerUpdateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        if (connection.State != ConnectionState.Open)
        {
            connection.Open();
        }

        using var transaction = connection.BeginTransaction();
        try
        {
            const string touchBookingSql = """
UPDATE dbo.Bookings
SET
    SourceReferenceNumber = @SourceReferenceNumber,
    ModifiedBy = @ActorId,
    ModifiedOnUtc = SYSUTCDATETIME()
WHERE BookingId = @BookingId
  AND IsDeleted = 0
  AND RowVersion = @BookingRowVersion;
""";

            var bookingRows = await connection.ExecuteAsync(new CommandDefinition(touchBookingSql, new
            {
                BookingId = bookingId,
                command.ActorId,
                command.BookingRowVersion,
                command.SourceReferenceNumber
            }, transaction, cancellationToken: cancellationToken));

            if (bookingRows != 1)
            {
                transaction.Rollback();
                return new BookingOperationsUpdateResult { Conflict = true, Message = "Booking was updated by another user." };
            }

            const string updateCustomerSql = """
UPDATE c
SET
    CustomerTypeId = COALESCE(@CustomerTypeId, c.CustomerTypeId),
    FirstName = @FirstName,
    LastName = @LastName,
    CompanyName = @CompanyName,
    MobileNumber = @MobileNumber,
    Email = @Email,
    TaxRegistrationNumber = @TaxRegistrationNumber,
    BillingName = @BillingName,
    BillingAddress = @BillingAddress,
    ModifiedBy = @ActorId,
    ModifiedOnUtc = SYSUTCDATETIME()
FROM dbo.Customers c
INNER JOIN dbo.Bookings b ON b.CustomerId = c.CustomerId
WHERE b.BookingId = @BookingId
  AND b.IsDeleted = 0
  AND c.IsDeleted = 0
  AND c.RowVersion = @CustomerRowVersion;
""";

            var customerRows = await connection.ExecuteAsync(new CommandDefinition(updateCustomerSql, new
            {
                BookingId = bookingId,
                command.ActorId,
                command.CustomerRowVersion,
                command.CustomerTypeId,
                command.FirstName,
                command.LastName,
                command.CompanyName,
                command.MobileNumber,
                command.Email,
                command.TaxRegistrationNumber,
                command.BillingName,
                command.BillingAddress
            }, transaction, cancellationToken: cancellationToken));

            if (customerRows != 1)
            {
                transaction.Rollback();
                return new BookingOperationsUpdateResult { Conflict = true, Message = "Customer was updated by another user." };
            }

            transaction.Commit();
            return new BookingOperationsUpdateResult { Updated = true };
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<BookingOperationsUpdateResult> UpdateGuestsAsync(Guid bookingId, BookingOperationsGuestUpdateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        if (connection.State != ConnectionState.Open)
        {
            connection.Open();
        }

        using var transaction = connection.BeginTransaction();
        try
        {
            var primaryGuestId = command.Guests.FirstOrDefault(g => g.IsPrimaryGuest && !string.Equals(g.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))?.GuestId;
            const string touchBookingSql = """
UPDATE dbo.Bookings
SET
    PrimaryGuestId = COALESCE(@PrimaryGuestId, PrimaryGuestId),
    ModifiedBy = @ActorId,
    ModifiedOnUtc = SYSUTCDATETIME()
WHERE BookingId = @BookingId
  AND IsDeleted = 0
  AND RowVersion = @BookingRowVersion;
""";

            var bookingRows = await connection.ExecuteAsync(new CommandDefinition(touchBookingSql, new
            {
                BookingId = bookingId,
                command.ActorId,
                command.BookingRowVersion,
                PrimaryGuestId = primaryGuestId
            }, transaction, cancellationToken: cancellationToken));

            if (bookingRows != 1)
            {
                transaction.Rollback();
                return new BookingOperationsUpdateResult { Conflict = true, Message = "Booking was updated by another user." };
            }

            foreach (var guest in command.Guests)
            {
                const string updateGuestSql = """
UPDATE dbo.Guests
SET
    GuestCategoryId = @GuestCategoryId,
    FirstName = @FirstName,
    LastName = @LastName,
    Gender = @Gender,
    DateOfBirth = @DateOfBirth,
    MobileNumber = @MobileNumber,
    Email = @Email,
    Nationality = @Nationality,
    AddressLine = @AddressLine,
    City = @City,
    State = @State,
    Country = @Country,
    PostalCode = @PostalCode,
    Preferences = @Preferences,
    Remarks = @Remarks,
    ModifiedBy = @ActorId,
    ModifiedOnUtc = SYSUTCDATETIME()
WHERE GuestId = @GuestId
  AND IsDeleted = 0;
""";

                var guestRows = await connection.ExecuteAsync(new CommandDefinition(updateGuestSql, new
                {
                    command.ActorId,
                    guest.GuestId,
                    guest.GuestCategoryId,
                    guest.FirstName,
                    guest.LastName,
                    guest.Gender,
                    DateOfBirth = guest.DateOfBirth?.ToDateTime(TimeOnly.MinValue),
                    guest.MobileNumber,
                    guest.Email,
                    guest.Nationality,
                    guest.AddressLine,
                    guest.City,
                    guest.State,
                    guest.Country,
                    guest.PostalCode,
                    guest.Preferences,
                    guest.Remarks
                }, transaction, cancellationToken: cancellationToken));

                if (guestRows != 1)
                {
                    transaction.Rollback();
                    return new BookingOperationsUpdateResult { Conflict = true, Message = "Guest was updated by another user." };
                }

                const string updateBookingGuestSql = """
UPDATE dbo.BookingGuests
SET
    GuestTypeId = COALESCE(@GuestTypeId, GuestTypeId),
    IsPrimaryGuest = @IsPrimaryGuest,
    IdentityVerified = @IdentityVerified,
    Status = @Status,
    ModifiedBy = @ActorId,
    ModifiedOnUtc = SYSUTCDATETIME()
WHERE Id = @BookingGuestId
  AND BookingId = @BookingId
  AND GuestId = @GuestId;
""";

                var bookingGuestRows = await connection.ExecuteAsync(new CommandDefinition(updateBookingGuestSql, new
                {
                    BookingId = bookingId,
                    command.ActorId,
                    guest.BookingGuestId,
                    guest.GuestId,
                    guest.GuestTypeId,
                    guest.IsPrimaryGuest,
                    guest.IdentityVerified,
                    guest.Status
                }, transaction, cancellationToken: cancellationToken));

                if (bookingGuestRows != 1)
                {
                    transaction.Rollback();
                    return new BookingOperationsUpdateResult { Conflict = true, Message = "Booking guest was updated by another user." };
                }

                var hasDocument = guest.DocumentTypeId.HasValue && !string.IsNullOrWhiteSpace(guest.DocumentNumber);
                if (!hasDocument)
                {
                    continue;
                }

                if (guest.DocumentId.HasValue)
                {
                    const string updateDocumentSql = """
UPDATE dbo.GuestDocuments
SET
    DocumentTypeId = @DocumentTypeId,
    DocumentNumber = @DocumentNumber,
    FileName = @DocumentFileName,
    FileUrl = @DocumentFileUrl,
    FileStoragePath = @DocumentFileStoragePath,
    IsVerified = @IdentityVerified,
    VerifiedBy = CASE WHEN @IdentityVerified = 1 THEN @ActorId ELSE NULL END,
    VerifiedOnUtc = CASE WHEN @IdentityVerified = 1 THEN SYSUTCDATETIME() ELSE NULL END,
    Status = 'Active',
    ModifiedBy = @ActorId,
    ModifiedOnUtc = SYSUTCDATETIME()
WHERE Id = @DocumentId
  AND GuestId = @GuestId
  AND IsDeleted = 0;
""";

                    var documentRows = await connection.ExecuteAsync(new CommandDefinition(updateDocumentSql, new
                    {
                        command.ActorId,
                        guest.GuestId,
                        guest.DocumentId,
                        guest.DocumentTypeId,
                        guest.DocumentNumber,
                        guest.DocumentFileName,
                        guest.DocumentFileUrl,
                        guest.DocumentFileStoragePath,
                        guest.IdentityVerified
                    }, transaction, cancellationToken: cancellationToken));

                    if (documentRows != 1)
                    {
                        transaction.Rollback();
                        return new BookingOperationsUpdateResult { Conflict = true, Message = "Guest document was updated by another user." };
                    }
                }
                else
                {
                    const string insertDocumentSql = """
INSERT INTO dbo.GuestDocuments
    (Id, GuestId, DocumentTypeId, DocumentNumber, FileName, FileUrl, FileStoragePath,
     IsVerified, VerifiedBy, VerifiedOnUtc, Status, CreatedBy, CreatedOnUtc, IsDeleted)
VALUES
    (NEWID(), @GuestId, @DocumentTypeId, @DocumentNumber, @DocumentFileName, @DocumentFileUrl, @DocumentFileStoragePath,
     @IdentityVerified, CASE WHEN @IdentityVerified = 1 THEN @ActorId ELSE NULL END,
     CASE WHEN @IdentityVerified = 1 THEN SYSUTCDATETIME() ELSE NULL END, 'Active', @ActorId, SYSUTCDATETIME(), 0);
""";

                    await connection.ExecuteAsync(new CommandDefinition(insertDocumentSql, new
                    {
                        command.ActorId,
                        guest.GuestId,
                        guest.DocumentTypeId,
                        guest.DocumentNumber,
                        guest.DocumentFileName,
                        guest.DocumentFileUrl,
                        guest.DocumentFileStoragePath,
                        guest.IdentityVerified
                    }, transaction, cancellationToken: cancellationToken));
                }
            }

            const string updateCheckInSql = """
UPDATE dbo.CheckInRecords
SET
    VehicleNumber = @VehicleNumber,
    Remarks = @CheckInRemarks,
    IdentityVerified = CASE WHEN @IdentityVerified = 1 THEN 1 ELSE IdentityVerified END,
    ModifiedBy = @ActorId,
    ModifiedOnUtc = SYSUTCDATETIME()
WHERE BookingId = @BookingId
  AND Status = 'Active';
""";
            var identityVerified = command.Guests.Any(g => g.IsPrimaryGuest && g.IdentityVerified);
            var checkInRows = await connection.ExecuteAsync(new CommandDefinition(updateCheckInSql, new
            {
                BookingId = bookingId,
                command.ActorId,
                command.VehicleNumber,
                command.CheckInRemarks,
                IdentityVerified = identityVerified
            }, transaction, cancellationToken: cancellationToken));

            if (checkInRows == 0 && (!string.IsNullOrWhiteSpace(command.VehicleNumber) || !string.IsNullOrWhiteSpace(command.CheckInRemarks)))
            {
                const string insertCheckInSql = """
INSERT INTO dbo.CheckInRecords
    (Id, BookingId, HotelId, PrimaryGuestId, ActualCheckInOnUtc, CheckedInBy,
     IdentityVerified, PaymentVerified, BalanceAllowed, VehicleNumber, Remarks,
     Status, CreatedBy, CreatedOnUtc)
SELECT NEWID(), b.BookingId, b.HotelId, COALESCE(@PrimaryGuestId, b.PrimaryGuestId), SYSUTCDATETIME(), @ActorId,
       @IdentityVerified, CASE WHEN b.BalanceAmount <= 0 THEN 1 ELSE 0 END, CASE WHEN b.BalanceAmount > 0 THEN 1 ELSE 0 END,
       @VehicleNumber, @CheckInRemarks, 'Active', @ActorId, SYSUTCDATETIME()
FROM dbo.Bookings b
WHERE b.BookingId = @BookingId AND b.IsDeleted = 0;
""";

                await connection.ExecuteAsync(new CommandDefinition(insertCheckInSql, new
                {
                    BookingId = bookingId,
                    command.ActorId,
                    PrimaryGuestId = primaryGuestId,
                    command.VehicleNumber,
                    command.CheckInRemarks,
                    IdentityVerified = identityVerified
                }, transaction, cancellationToken: cancellationToken));
            }

            transaction.Commit();
            return new BookingOperationsUpdateResult { Updated = true };
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<BookingOperationsModificationQuoteRecord?> GetModificationQuoteBaseAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        const string sql = """
SELECT
    b.BookingId,
    b.CheckInDate,
    b.CheckoutDate,
    b.TotalRooms,
    b.BookingStatus,
    b.GrandTotalAmount,
    b.TaxAmount,
    b.PaidAmount,
    b.BalanceAmount,
    COALESCE(roomSummary.RoomSummary, CONCAT(b.TotalRooms, ' room(s)')) AS RoomSummary,
    b.RowVersion
FROM dbo.Bookings b
OUTER APPLY (
    SELECT STRING_AGG(CONCAT(CAST(brl.NumberOfRooms AS nvarchar(10)), ' ', COALESCE(brl.RoomTypeNameSnapshot, rt.RoomTypeName, 'Room')), ', ') AS RoomSummary
    FROM dbo.BookingRoomLines brl
    LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
    WHERE brl.BookingId = b.BookingId AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
) roomSummary
WHERE b.BookingId = @BookingId AND b.IsDeleted = 0;
""";

        return await connection.QuerySingleOrDefaultAsync<BookingOperationsModificationQuoteRecord>(
            new CommandDefinition(sql, new { BookingId = bookingId }, cancellationToken: cancellationToken));
    }

    public async Task<BookingOperationsModificationApplyRecord> ApplyStayModificationAsync(Guid bookingId, BookingOperationsStayModificationCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        var nowUtc = DateTime.UtcNow;
        var requestedCheckInDate = SqlDate(command.CheckInDate);
        var requestedCheckoutDate = SqlDate(command.CheckoutDate);

        try
        {
            var booking = await connection.QuerySingleOrDefaultAsync<StayModificationBookingRow>(new CommandDefinition(
                """
                SELECT BookingId, BookingNumber, HotelId, CheckInDate, CheckoutDate, TotalRooms, Adults, Children,
                       BookingStatus, CurrencyCode, SubTotalAmount, DiscountAmount, TaxAmount, GrandTotalAmount,
                       PaidAmount, BalanceAmount, RefundDueAmount, PaymentStatus, RowVersion
                FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
                WHERE BookingId = @BookingId AND IsDeleted = 0;
                """,
                new { BookingId = bookingId },
                transaction,
                cancellationToken: cancellationToken));

            if (booking is null)
            {
                transaction.Rollback();
                return new BookingOperationsModificationApplyRecord { NotFound = true, Message = "Booking was not found." };
            }

            if (!booking.RowVersion.SequenceEqual(command.BookingRowVersion))
            {
                transaction.Rollback();
                return new BookingOperationsModificationApplyRecord { Conflict = true, Message = "Booking was updated by another user. Refresh before applying the modification." };
            }

            if (IsClosedForStayModification(booking.BookingStatus))
            {
                transaction.Rollback();
                return new BookingOperationsModificationApplyRecord { Conflict = true, Message = $"Booking status '{booking.BookingStatus}' does not allow stay modification apply." };
            }

            if (booking.BookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase) && booking.CheckInDate != command.CheckInDate)
            {
                transaction.Rollback();
                return new BookingOperationsModificationApplyRecord { Conflict = true, Message = "Checked-in bookings can only extend or shorten checkout date from Booking Edit." };
            }

            var activeLines = (await connection.QueryAsync<StayModificationRoomLineRow>(new CommandDefinition(
                """
                SELECT brl.Id AS BookingRoomLineId, brl.RoomTypeId, brl.RatePlanId,
                       COALESCE(brl.RoomTypeNameSnapshot, rt.RoomTypeName, 'Room') AS RoomTypeName,
                       COALESCE(brl.RatePlanNameSnapshot, rp.RatePlanName, '') AS RatePlanName,
                       brl.NumberOfRooms, brl.Adults, brl.Children, brl.ExtraBedRequired, brl.ExtraBedCount,
                       brl.LineTotalAmount, brl.TaxAmount
                FROM dbo.BookingRoomLines brl WITH (UPDLOCK, HOLDLOCK)
                LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
                LEFT JOIN dbo.RatePlans rp ON rp.Id = brl.RatePlanId
                WHERE brl.BookingId = @BookingId AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
                ORDER BY brl.LineNumber, brl.CreatedOnUtc;
                """,
                new { BookingId = bookingId },
                transaction,
                cancellationToken: cancellationToken))).ToList();

            if (activeLines.Count == 0)
            {
                transaction.Rollback();
                return new BookingOperationsModificationApplyRecord { Conflict = true, Message = "Booking has no active room line to modify." };
            }

            var totalActiveRooms = activeLines.Sum(line => Math.Max(1, line.NumberOfRooms));
            var singleLineApply = activeLines.Count == 1;
            if (!singleLineApply && command.NumberOfRooms != totalActiveRooms)
            {
                transaction.Rollback();
                return new BookingOperationsModificationApplyRecord { Conflict = true, Message = "Booking Edit can apply stay/date changes for multi-line bookings, but room count changes still use Booking Planner." };
            }

            var newRoomType = await connection.QuerySingleOrDefaultAsync<StayModificationRoomTypeRow>(new CommandDefinition(
                """
                SELECT rt.RoomTypeId, rt.RoomTypeName, rp.Id AS RatePlanId, rp.RatePlanName
                FROM dbo.RoomTypes rt
                INNER JOIN dbo.RatePlans rp ON rp.HotelId = rt.HotelId
                WHERE rt.HotelId = @HotelId
                  AND rt.RoomTypeId = @RoomTypeId
                  AND rp.Id = @RatePlanId
                  AND ISNULL(rt.IsDeleted, 0) = 0
                  AND ISNULL(rt.IsActive, 1) = 1
                  AND ISNULL(rt.Status, 'Active') = 'Active'
                  AND ISNULL(rp.IsDeleted, 0) = 0
                  AND ISNULL(rp.Status, 'Active') = 'Active';
                """,
                new
                {
                    booking.HotelId,
                    command.RoomTypeId,
                    command.RatePlanId
                },
                transaction,
                cancellationToken: cancellationToken));

            if (newRoomType is null)
            {
                transaction.Rollback();
                return new BookingOperationsModificationApplyRecord { Conflict = true, Message = "Room type or rate plan is not active for this hotel." };
            }

            var existingLineShape = activeLines[0];
            var canApplyRequestedTypeToAllLines = activeLines.All(line => line.RoomTypeId == existingLineShape.RoomTypeId && line.RatePlanId == existingLineShape.RatePlanId);
            var linePlans = BuildLinePlans(activeLines, command, newRoomType, singleLineApply || canApplyRequestedTypeToAllLines);
            var lineRoomTypeIds = linePlans.Select(plan => plan.RoomTypeId).ToHashSet();
            var assignments = (await connection.QueryAsync<StayModificationAssignmentRow>(new CommandDefinition(
                """
                SELECT a.Id AS AssignmentId, a.RoomId, r.RoomTypeId, a.AssignmentStatus
                FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN dbo.Rooms r ON r.RoomId = a.RoomId AND r.HotelId = a.HotelId
                WHERE a.BookingId = @BookingId
                  AND a.HotelId = @HotelId
                  AND ISNULL(a.AssignmentStatus, '') NOT IN ('Cancelled', 'Released', 'Changed', 'CheckedOut');
                """,
                new { BookingId = bookingId, booking.HotelId },
                transaction,
                cancellationToken: cancellationToken))).ToList();

            if (assignments.Count > command.NumberOfRooms)
            {
                transaction.Rollback();
                return new BookingOperationsModificationApplyRecord { Conflict = true, Message = "Requested room count is lower than currently assigned physical rooms. Release or change rooms first." };
            }

            if (assignments.Any(assignment => !lineRoomTypeIds.Contains(assignment.RoomTypeId)))
            {
                transaction.Rollback();
                return new BookingOperationsModificationApplyRecord { Conflict = true, Message = "Assigned physical room type does not match the requested room type. Use room assignment or planner workflow first." };
            }

            if (assignments.Count > 0)
            {
                var conflictingRoom = await connection.QueryFirstOrDefaultAsync<Guid?>(new CommandDefinition(
                    """
                    SELECT TOP (1) a.RoomId
                    FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
                    WHERE a.HotelId = @HotelId
                      AND a.BookingId <> @BookingId
                      AND a.RoomId IN @RoomIds
                      AND ISNULL(a.AssignmentStatus, '') IN ('Active', 'Assigned', 'CheckedIn')
                      AND COALESCE(a.AssignedFromDate, @NewCheckInDate) < @NewCheckoutDate
                      AND COALESCE(a.AssignedToDate, @NewCheckoutDate) > @NewCheckInDate;
                    """,
                    new
                    {
                        booking.HotelId,
                        BookingId = bookingId,
                        RoomIds = assignments.Select(assignment => assignment.RoomId).ToArray(),
                        NewCheckInDate = requestedCheckInDate,
                        NewCheckoutDate = requestedCheckoutDate
                    },
                    transaction,
                    cancellationToken: cancellationToken));

                if (conflictingRoom.HasValue)
                {
                    transaction.Rollback();
                    return new BookingOperationsModificationApplyRecord { Conflict = true, Message = "An assigned room is no longer available for the requested stay dates." };
                }
            }

            var newDates = DatesBetween(command.CheckInDate, command.CheckoutDate).ToList();
            var stayDateParameters = newDates.Select(SqlDate).ToArray();
            var oldDates = DatesBetween(booking.CheckInDate, booking.CheckoutDate).ToList();
            var ratePlanKeys = linePlans
                .Select(plan => new { plan.RoomTypeId, plan.RatePlanId })
                .Distinct()
                .ToList();
            var rateRows = (await connection.QueryAsync<StayModificationRateRow>(new CommandDefinition(
                """
                SELECT rrc.RoomTypeId,
                       rrc.RatePlanId,
                       rrc.RateDate AS StayDate,
                       rrc.BaseRate,
                       rrc.ExtraAdultRate,
                       rrc.ExtraChildRate,
                       rrc.ExtraBedRate,
                       rrc.TaxProfileId,
                       COALESCE(tp.TaxPercentage, 0) AS TaxPercentage
                FROM dbo.RoomRateCalendars rrc WITH (UPDLOCK, HOLDLOCK)
                LEFT JOIN dbo.TaxProfiles tp ON tp.Id = rrc.TaxProfileId
                    AND ISNULL(tp.Status, 'Active') = 'Active'
                    AND rrc.RateDate >= tp.EffectiveFrom
                    AND (tp.EffectiveTo IS NULL OR rrc.RateDate <= tp.EffectiveTo)
                WHERE rrc.HotelId = @HotelId
                  AND rrc.RoomTypeId IN @RoomTypeIds
                  AND rrc.RatePlanId IN @RatePlanIds
                  AND rrc.RateDate IN @StayDates
                  AND ISNULL(rrc.Status, 'Active') = 'Active'
                  AND ISNULL(rrc.StopSell, 0) = 0;
                """,
                new
                {
                    booking.HotelId,
                    RoomTypeIds = ratePlanKeys.Select(key => key.RoomTypeId).Distinct().ToArray(),
                    RatePlanIds = ratePlanKeys.Select(key => key.RatePlanId).Distinct().ToArray(),
                    StayDates = stayDateParameters
                },
                transaction,
                cancellationToken: cancellationToken))).ToDictionary(row => (row.RoomTypeId, row.RatePlanId, row.StayDate));

            var missingRatePlan = linePlans
                .SelectMany(plan => newDates.Select(date => new { plan.RoomTypeId, plan.RatePlanId, StayDate = date }))
                .FirstOrDefault(item => !rateRows.ContainsKey((item.RoomTypeId, item.RatePlanId, item.StayDate)));
            if (missingRatePlan is not null)
            {
                transaction.Rollback();
                return new BookingOperationsModificationApplyRecord { Conflict = true, Message = $"Rate calendar is missing or stopped for {missingRatePlan.StayDate:yyyy-MM-dd}." };
            }

            var deltas = InventoryDeltas(oldDates, activeLines, newDates, linePlans);
            foreach (var delta in deltas.Where(delta => delta.RoomDelta > 0))
            {
                var inventory = await connection.QuerySingleOrDefaultAsync<StayModificationInventoryRow>(new CommandDefinition(
                    """
                    SELECT Id, TotalRooms, BookedRooms, BlockedRooms, StopSell, Status
                    FROM dbo.RoomInventories WITH (UPDLOCK, HOLDLOCK)
                    WHERE HotelId = @HotelId
                      AND RoomTypeId = @RoomTypeId
                      AND InventoryDate = @InventoryDate;
                    """,
                    new
                    {
                        booking.HotelId,
                        delta.RoomTypeId,
                        InventoryDate = SqlDate(delta.StayDate)
                    },
                    transaction,
                    cancellationToken: cancellationToken));

                if (inventory is null || inventory.StopSell || !inventory.Status.Equals("Active", StringComparison.OrdinalIgnoreCase) || inventory.TotalRooms - inventory.BookedRooms - inventory.BlockedRooms < delta.RoomDelta)
                {
                    transaction.Rollback();
                    return new BookingOperationsModificationApplyRecord { Conflict = true, Message = $"Inventory is not available for {delta.StayDate:yyyy-MM-dd}." };
                }
            }

            foreach (var delta in deltas.Where(delta => delta.RoomDelta != 0))
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE dbo.RoomInventories
                    SET BookedRooms = CASE WHEN BookedRooms + @RoomDelta < 0 THEN 0 ELSE BookedRooms + @RoomDelta END,
                        ModifiedBy = @ActorId,
                        ModifiedOnUtc = @NowUtc
                    WHERE HotelId = @HotelId
                      AND RoomTypeId = @RoomTypeId
                      AND InventoryDate = @InventoryDate;
                    """,
                    new
                    {
                        booking.HotelId,
                        delta.RoomTypeId,
                        InventoryDate = SqlDate(delta.StayDate),
                        delta.RoomDelta,
                        command.ActorId,
                        NowUtc = nowUtc
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            foreach (var plan in linePlans)
            {
                plan.DailyRates = newDates
                    .Select(date => CalculateDailyRate(rateRows[(plan.RoomTypeId, plan.RatePlanId, date)], plan.NumberOfRooms, plan.Adults, plan.Children, plan.ExtraBedCount))
                    .ToList();
            }

            var roomCharges = linePlans.SelectMany(plan => plan.DailyRates).Sum(rate => rate.RoomCharge);
            var extraAdultAmount = linePlans.SelectMany(plan => plan.DailyRates).Sum(rate => rate.ExtraAdultAmount);
            var extraChildAmount = linePlans.SelectMany(plan => plan.DailyRates).Sum(rate => rate.ExtraChildAmount);
            var extraBedAmount = linePlans.SelectMany(plan => plan.DailyRates).Sum(rate => rate.ExtraBedAmount);
            var discountAmount = linePlans.SelectMany(plan => plan.DailyRates).Sum(rate => rate.DiscountAmount);
            var taxAmount = linePlans.SelectMany(plan => plan.DailyRates).Sum(rate => rate.TaxAmount);
            var grandTotal = linePlans.SelectMany(plan => plan.DailyRates).Sum(rate => rate.TotalAmount);
            var subtotalAmount = roomCharges + extraAdultAmount + extraChildAmount + extraBedAmount;
            var balanceAmount = Math.Max(grandTotal - booking.PaidAmount, 0m);
            var refundDueAmount = Math.Max(booking.PaidAmount - grandTotal, 0m);
            var paymentStatus = PaymentStatusFor(booking.PaidAmount, grandTotal, refundDueAmount);

            var oldRoomSummary = BuildRoomSummary(activeLines);
            var newRoomSummary = BuildRoomSummary(linePlans);
            var oldValueJson = JsonSerializer.Serialize(new
            {
                checkInDate = booking.CheckInDate,
                checkoutDate = booking.CheckoutDate,
                roomLines = activeLines.Select(line => new
                {
                    line.BookingRoomLineId,
                    line.RoomTypeId,
                    line.RatePlanId,
                    line.NumberOfRooms,
                    line.Adults,
                    line.Children
                }),
                adults = booking.Adults,
                children = booking.Children,
                grandTotalAmount = booking.GrandTotalAmount,
                balanceAmount = booking.BalanceAmount,
                refundDueAmount = booking.RefundDueAmount,
                paymentStatus = booking.PaymentStatus
            });
            var newValueJson = JsonSerializer.Serialize(new
            {
                checkInDate = command.CheckInDate,
                checkoutDate = command.CheckoutDate,
                roomLines = linePlans.Select(plan => new
                {
                    plan.BookingRoomLineId,
                    plan.RoomTypeId,
                    plan.RatePlanId,
                    plan.NumberOfRooms,
                    plan.Adults,
                    plan.Children
                }),
                numberOfRooms = command.NumberOfRooms,
                adults = command.Adults,
                children = command.Children,
                grandTotalAmount = grandTotal,
                balanceAmount,
                refundDueAmount,
                paymentStatus
            });

            foreach (var plan in linePlans)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    DELETE dbo.BookingDailyRates
                    WHERE BookingId = @BookingId
                      AND BookingRoomLineId = @BookingRoomLineId;
                    """,
                    new { BookingId = bookingId, plan.BookingRoomLineId },
                    transaction,
                    cancellationToken: cancellationToken));

                foreach (var rate in plan.DailyRates)
                {
                    await connection.ExecuteAsync(new CommandDefinition(
                        """
                        IF COL_LENGTH(N'dbo.BookingDailyRates', N'BookingDailyRateId') IS NOT NULL
                           AND COL_LENGTH(N'dbo.BookingDailyRates', N'RateDate') IS NOT NULL
                           AND COL_LENGTH(N'dbo.BookingDailyRates', N'BaseRate') IS NOT NULL
                           AND COL_LENGTH(N'dbo.BookingDailyRates', N'RoomCharge') IS NOT NULL
                           AND COL_LENGTH(N'dbo.BookingDailyRates', N'ExtraAdultAmount') IS NOT NULL
                           AND COL_LENGTH(N'dbo.BookingDailyRates', N'ExtraChildAmount') IS NOT NULL
                           AND COL_LENGTH(N'dbo.BookingDailyRates', N'ExtraBedAmount') IS NOT NULL
                        BEGIN
                            IF COL_LENGTH(N'dbo.BookingDailyRates', N'Id') IS NOT NULL
                               AND COL_LENGTH(N'dbo.BookingDailyRates', N'StayDate') IS NOT NULL
                               AND COL_LENGTH(N'dbo.BookingDailyRates', N'RoomRate') IS NOT NULL
                               AND COL_LENGTH(N'dbo.BookingDailyRates', N'ExtraAdultRate') IS NOT NULL
                               AND COL_LENGTH(N'dbo.BookingDailyRates', N'ExtraChildRate') IS NOT NULL
                               AND COL_LENGTH(N'dbo.BookingDailyRates', N'ExtraBedRate') IS NOT NULL
                               AND COL_LENGTH(N'dbo.BookingDailyRates', N'TaxPercentage') IS NOT NULL
                               AND COL_LENGTH(N'dbo.BookingDailyRates', N'CreatedOnUtc') IS NOT NULL
                            BEGIN
                                INSERT INTO dbo.BookingDailyRates
                                    (BookingDailyRateId, Id, BookingId, BookingRoomLineId, RateDate, StayDate,
                                     BaseRate, RoomCharge, RoomRate, ExtraAdultAmount, ExtraChildAmount, ExtraBedAmount,
                                     ExtraAdultRate, ExtraChildRate, ExtraBedRate, DiscountAmount, TaxProfileId,
                                     TaxPercentage, TaxAmount, TotalAmount, CreatedOnUtc)
                                VALUES
                                    (NEWID(), NEWID(), @BookingId, @BookingRoomLineId, @StayDate, @StayDate,
                                     @BaseRate, @RoomCharge, @RoomRate, @ExtraAdultAmount, @ExtraChildAmount, @ExtraBedAmount,
                                     @ExtraAdultRate, @ExtraChildRate, @ExtraBedRate, @DiscountAmount, @TaxProfileId,
                                     @TaxPercentage, @TaxAmount, @TotalAmount, @NowUtc);
                            END
                            ELSE
                            BEGIN
                                INSERT INTO dbo.BookingDailyRates
                                    (BookingDailyRateId, BookingId, BookingRoomLineId, RateDate, BaseRate, RoomCharge,
                                     ExtraAdultAmount, ExtraChildAmount, ExtraBedAmount, DiscountAmount, TaxProfileId,
                                     TaxAmount, TotalAmount)
                                VALUES
                                    (NEWID(), @BookingId, @BookingRoomLineId, @StayDate, @BaseRate, @RoomCharge,
                                     @ExtraAdultAmount, @ExtraChildAmount, @ExtraBedAmount, @DiscountAmount, @TaxProfileId,
                                     @TaxAmount, @TotalAmount);
                            END
                        END
                        ELSE
                        BEGIN
                            INSERT INTO dbo.BookingDailyRates
                                (Id, BookingId, BookingRoomLineId, StayDate, RoomRate, ExtraAdultRate,
                                 ExtraChildRate, ExtraBedRate, DiscountAmount, TaxProfileId, TaxPercentage,
                                 TaxAmount, TotalAmount, CreatedOnUtc)
                            VALUES
                                (NEWID(), @BookingId, @BookingRoomLineId, @StayDate, @RoomRate, @ExtraAdultRate,
                                 @ExtraChildRate, @ExtraBedRate, @DiscountAmount, @TaxProfileId, @TaxPercentage,
                                 @TaxAmount, @TotalAmount, @NowUtc);
                        END
                        """,
                        new
                        {
                            BookingId = bookingId,
                            plan.BookingRoomLineId,
                            StayDate = SqlDate(rate.StayDate),
                            rate.BaseRate,
                            rate.RoomCharge,
                            rate.RoomRate,
                            rate.ExtraAdultAmount,
                            rate.ExtraChildAmount,
                            rate.ExtraBedAmount,
                            rate.ExtraAdultRate,
                            rate.ExtraChildRate,
                            rate.ExtraBedRate,
                            rate.DiscountAmount,
                            rate.TaxProfileId,
                            rate.TaxPercentage,
                            rate.TaxAmount,
                            rate.TotalAmount,
                            NowUtc = nowUtc
                        },
                        transaction,
                        cancellationToken: cancellationToken));
                }

                var lineRoomCharges = plan.DailyRates.Sum(rate => rate.RoomCharge);
                var lineExtraAdultAmount = plan.DailyRates.Sum(rate => rate.ExtraAdultAmount);
                var lineExtraChildAmount = plan.DailyRates.Sum(rate => rate.ExtraChildAmount);
                var lineExtraBedAmount = plan.DailyRates.Sum(rate => rate.ExtraBedAmount);
                var lineDiscountAmount = plan.DailyRates.Sum(rate => rate.DiscountAmount);
                var lineTaxAmount = plan.DailyRates.Sum(rate => rate.TaxAmount);
                var lineGrandTotal = plan.DailyRates.Sum(rate => rate.TotalAmount);

                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE dbo.BookingRoomLines
                    SET RoomTypeId = @RoomTypeId,
                        RatePlanId = @RatePlanId,
                        RoomTypeNameSnapshot = @RoomTypeName,
                        RatePlanNameSnapshot = @RatePlanName,
                        NumberOfRooms = @NumberOfRooms,
                        Adults = @Adults,
                        Children = @Children,
                        BaseAmount = @RoomCharges,
                        ExtraAdultAmount = @ExtraAdultAmount,
                        ExtraChildAmount = @ExtraChildAmount,
                        ExtraBedAmount = @ExtraBedAmount,
                        DiscountAmount = @DiscountAmount,
                        TaxAmount = @TaxAmount,
                        LineTotalAmount = @GrandTotal,
                        ModifiedBy = @ActorId,
                        ModifiedOnUtc = @NowUtc
                    WHERE BookingId = @BookingId
                      AND Id = @BookingRoomLineId;
                    """,
                    new
                    {
                        BookingId = bookingId,
                        plan.BookingRoomLineId,
                        plan.RoomTypeId,
                        plan.RatePlanId,
                        plan.RoomTypeName,
                        plan.RatePlanName,
                        plan.NumberOfRooms,
                        plan.Adults,
                        plan.Children,
                        RoomCharges = lineRoomCharges,
                        ExtraAdultAmount = lineExtraAdultAmount,
                        ExtraChildAmount = lineExtraChildAmount,
                        ExtraBedAmount = lineExtraBedAmount,
                        DiscountAmount = lineDiscountAmount,
                        TaxAmount = lineTaxAmount,
                        GrandTotal = lineGrandTotal,
                        command.ActorId,
                        NowUtc = nowUtc
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            var affectedBookingRows = await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.Bookings
                SET CheckInDate = @CheckInDate,
                    CheckoutDate = @CheckoutDate,
                    Adults = @Adults,
                    Children = @Children,
                    TotalRooms = @NumberOfRooms,
                    SubTotalAmount = @SubTotalAmount,
                    DiscountAmount = @DiscountAmount,
                    TaxAmount = @TaxAmount,
                    GrandTotalAmount = @GrandTotal,
                    BalanceAmount = @BalanceAmount,
                    RefundDueAmount = @RefundDueAmount,
                    PaymentStatus = @PaymentStatus,
                    ModifiedBy = @ActorId,
                    ModifiedOnUtc = @NowUtc
                WHERE BookingId = @BookingId
                  AND RowVersion = @BookingRowVersion;
                """,
                new
                {
                    BookingId = bookingId,
                    CheckInDate = requestedCheckInDate,
                    CheckoutDate = requestedCheckoutDate,
                    command.Adults,
                    command.Children,
                    command.NumberOfRooms,
                    SubTotalAmount = subtotalAmount,
                    DiscountAmount = discountAmount,
                    TaxAmount = taxAmount,
                    GrandTotal = grandTotal,
                    BalanceAmount = balanceAmount,
                    RefundDueAmount = refundDueAmount,
                    PaymentStatus = paymentStatus,
                    command.ActorId,
                    NowUtc = nowUtc,
                    command.BookingRowVersion
                },
                transaction,
                cancellationToken: cancellationToken));

            if (affectedBookingRows == 0)
            {
                transaction.Rollback();
                return new BookingOperationsModificationApplyRecord { Conflict = true, Message = "Booking was updated by another user. Refresh before applying the modification." };
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.BookingRoomAssignments
                SET AssignedFromDate = @CheckInDate,
                    AssignedToDate = @CheckoutDate,
                    ModifiedBy = @ActorId,
                    ModifiedOnUtc = @NowUtc
                WHERE BookingId = @BookingId
                  AND HotelId = @HotelId
                  AND ISNULL(AssignmentStatus, '') NOT IN ('Cancelled', 'Released', 'Changed', 'CheckedOut');
                """,
                new
                {
                    BookingId = bookingId,
                    booking.HotelId,
                    CheckInDate = requestedCheckInDate,
                    CheckoutDate = requestedCheckoutDate,
                    command.ActorId,
                    NowUtc = nowUtc
                },
                transaction,
                cancellationToken: cancellationToken));

            await UpdateMainFolioAsync(connection, transaction, bookingId, booking.HotelId, roomCharges + extraAdultAmount + extraChildAmount + extraBedAmount, discountAmount, taxAmount, grandTotal, booking.PaidAmount, nowUtc, command.ActorId, cancellationToken);

            await connection.ExecuteAsync(new CommandDefinition(
                """
                IF OBJECT_ID(N'dbo.BookingModificationHistory', N'U') IS NOT NULL
                BEGIN
                    INSERT INTO dbo.BookingModificationHistory (HotelId, BookingId, ActionType, OldValueJson, NewValueJson, Reason, ModifiedBy, ModifiedOnUtc)
                    VALUES (@HotelId, @BookingId, N'StayModification', @OldValueJson, @NewValueJson, @Reason, @ActorId, @NowUtc);
                END;

                IF OBJECT_ID(N'dbo.BookingStatusHistories', N'U') IS NOT NULL
                BEGIN
                    IF COL_LENGTH(N'dbo.BookingStatusHistories', N'BookingStatusHistoryId') IS NOT NULL
                    BEGIN
                        IF COL_LENGTH(N'dbo.BookingStatusHistories', N'Id') IS NOT NULL
                           AND COL_LENGTH(N'dbo.BookingStatusHistories', N'Reason') IS NOT NULL
                           AND COL_LENGTH(N'dbo.BookingStatusHistories', N'SourceAction') IS NOT NULL
                        BEGIN
                            INSERT INTO dbo.BookingStatusHistories
                                (BookingStatusHistoryId, Id, BookingId, FromStatus, ToStatus, ChangedOnUtc, ChangedBy, Remarks, Reason, SourceAction)
                            VALUES
                                (NEWID(), NEWID(), @BookingId, @BookingStatus, @BookingStatus, @NowUtc, @ActorId,
                                 N'Booking stay modified from Booking Edit.', @Reason, N'BookingEditStayModification');
                        END
                        ELSE
                        BEGIN
                            INSERT INTO dbo.BookingStatusHistories
                                (BookingStatusHistoryId, BookingId, FromStatus, ToStatus, ChangedOnUtc, ChangedBy, Remarks)
                            VALUES
                                (NEWID(), @BookingId, @BookingStatus, @BookingStatus, @NowUtc, @ActorId,
                                 N'Booking stay modified from Booking Edit.');
                        END
                    END
                    ELSE
                    BEGIN
                        INSERT INTO dbo.BookingStatusHistories
                            (Id, BookingId, FromStatus, ToStatus, ChangedOnUtc, ChangedBy, Remarks, Reason, SourceAction)
                        VALUES
                            (NEWID(), @BookingId, @BookingStatus, @BookingStatus, @NowUtc, @ActorId,
                             N'Booking stay modified from Booking Edit.', @Reason, N'BookingEditStayModification');
                    END
                END;
                """,
                new
                {
                    booking.HotelId,
                    BookingId = bookingId,
                    booking.BookingStatus,
                    OldValueJson = oldValueJson,
                    NewValueJson = newValueJson,
                    command.Reason,
                    command.ActorId,
                    NowUtc = nowUtc
                },
                transaction,
                cancellationToken: cancellationToken));

            var updated = await connection.QuerySingleAsync<StayModificationBookingRow>(new CommandDefinition(
                """
                SELECT BookingId, BookingNumber, HotelId, CheckInDate, CheckoutDate, TotalRooms, Adults, Children,
                       BookingStatus, CurrencyCode, SubTotalAmount, DiscountAmount, TaxAmount, GrandTotalAmount,
                       PaidAmount, BalanceAmount, RefundDueAmount, PaymentStatus, RowVersion
                FROM dbo.Bookings
                WHERE BookingId = @BookingId;
                """,
                new { BookingId = bookingId },
                transaction,
                cancellationToken: cancellationToken));

            transaction.Commit();
            return new BookingOperationsModificationApplyRecord
            {
                Updated = true,
                BookingId = updated.BookingId,
                BookingNumber = updated.BookingNumber,
                OldCheckInDate = booking.CheckInDate,
                OldCheckoutDate = booking.CheckoutDate,
                NewCheckInDate = updated.CheckInDate,
                NewCheckoutDate = updated.CheckoutDate,
                OldRoomSummary = oldRoomSummary,
                NewRoomSummary = newRoomSummary,
                OldTotalAmount = booking.GrandTotalAmount,
                NewTotalAmount = updated.GrandTotalAmount,
                OldTaxAmount = booking.TaxAmount,
                NewTaxAmount = updated.TaxAmount,
                OldBalanceAmount = booking.BalanceAmount,
                NewBalanceAmount = updated.BalanceAmount,
                RefundDueAmount = updated.RefundDueAmount,
                PaymentStatus = updated.PaymentStatus,
                AvailabilityStatus = "Applied",
                BookingRowVersion = updated.RowVersion,
                AppliedOnUtc = nowUtc
            };
        }
        catch
        {
            try
            {
                transaction.Rollback();
            }
            catch
            {
                // Nothing useful to do; preserve the original exception.
            }

            throw;
        }
    }

    private static DateTime SqlDate(DateOnly date) => date.ToDateTime(TimeOnly.MinValue);

    private static IEnumerable<DateOnly> DatesBetween(DateOnly checkInDate, DateOnly checkoutDate)
    {
        for (var date = checkInDate; date < checkoutDate; date = date.AddDays(1))
        {
            yield return date;
        }
    }

    private static IReadOnlyList<StayModificationInventoryDelta> InventoryDeltas(
        IReadOnlyList<DateOnly> oldDates,
        Guid oldRoomTypeId,
        int oldRooms,
        IReadOnlyList<DateOnly> newDates,
        Guid newRoomTypeId,
        int newRooms)
    {
        var deltas = new Dictionary<(Guid RoomTypeId, DateOnly StayDate), int>();
        foreach (var date in oldDates)
        {
            deltas[(oldRoomTypeId, date)] = deltas.GetValueOrDefault((oldRoomTypeId, date)) - oldRooms;
        }

        foreach (var date in newDates)
        {
            deltas[(newRoomTypeId, date)] = deltas.GetValueOrDefault((newRoomTypeId, date)) + newRooms;
        }

        return deltas
            .Where(item => item.Value != 0)
            .Select(item => new StayModificationInventoryDelta
            {
                RoomTypeId = item.Key.RoomTypeId,
                StayDate = item.Key.StayDate,
                RoomDelta = item.Value
            })
            .ToList();
    }

    private static IReadOnlyList<StayModificationInventoryDelta> InventoryDeltas(
        IReadOnlyList<DateOnly> oldDates,
        IReadOnlyList<StayModificationRoomLineRow> oldLines,
        IReadOnlyList<DateOnly> newDates,
        IReadOnlyList<StayModificationLinePlan> newLinePlans)
    {
        var deltas = new Dictionary<(Guid RoomTypeId, DateOnly StayDate), int>();
        foreach (var line in oldLines)
        {
            var rooms = Math.Max(1, line.NumberOfRooms);
            foreach (var date in oldDates)
            {
                deltas[(line.RoomTypeId, date)] = deltas.GetValueOrDefault((line.RoomTypeId, date)) - rooms;
            }
        }

        foreach (var plan in newLinePlans)
        {
            foreach (var date in newDates)
            {
                deltas[(plan.RoomTypeId, date)] = deltas.GetValueOrDefault((plan.RoomTypeId, date)) + plan.NumberOfRooms;
            }
        }

        return deltas
            .Where(item => item.Value != 0)
            .Select(item => new StayModificationInventoryDelta
            {
                RoomTypeId = item.Key.RoomTypeId,
                StayDate = item.Key.StayDate,
                RoomDelta = item.Value
            })
            .ToList();
    }

    private static IReadOnlyList<StayModificationLinePlan> BuildLinePlans(
        IReadOnlyList<StayModificationRoomLineRow> activeLines,
        BookingOperationsStayModificationCommand command,
        StayModificationRoomTypeRow requestedRoomType,
        bool applyRequestedTypeToLines)
    {
        var adultAllocation = AllocateCounts(command.Adults, activeLines);
        var childAllocation = AllocateCounts(command.Children, activeLines);
        var singleLine = activeLines.Count == 1;

        return activeLines.Select((line, index) => new StayModificationLinePlan
        {
            BookingRoomLineId = line.BookingRoomLineId,
            RoomTypeId = applyRequestedTypeToLines ? command.RoomTypeId : line.RoomTypeId,
            RatePlanId = applyRequestedTypeToLines ? command.RatePlanId : line.RatePlanId,
            RoomTypeName = applyRequestedTypeToLines ? requestedRoomType.RoomTypeName : line.RoomTypeName,
            RatePlanName = applyRequestedTypeToLines ? requestedRoomType.RatePlanName : line.RatePlanName,
            NumberOfRooms = singleLine ? command.NumberOfRooms : Math.Max(1, line.NumberOfRooms),
            Adults = singleLine ? command.Adults : adultAllocation[index],
            Children = singleLine ? command.Children : childAllocation[index],
            ExtraBedCount = line.ExtraBedCount
        }).ToList();
    }

    private static IReadOnlyList<int> AllocateCounts(int total, IReadOnlyList<StayModificationRoomLineRow> lines)
    {
        if (lines.Count == 0) return Array.Empty<int>();
        if (lines.Count == 1) return [total];

        var totalRooms = lines.Sum(line => Math.Max(1, line.NumberOfRooms));
        var allocations = lines
            .Select(line => total * Math.Max(1, line.NumberOfRooms) / Math.Max(1, totalRooms))
            .ToArray();
        var allocated = allocations.Sum();
        for (var index = 0; allocated < total; index = (index + 1) % allocations.Length)
        {
            allocations[index]++;
            allocated++;
        }

        return allocations;
    }

    private static string BuildRoomSummary(IEnumerable<StayModificationRoomLineRow> lines) =>
        string.Join(", ", lines
            .GroupBy(line => line.RoomTypeName)
            .Select(group => $"{group.Sum(line => Math.Max(1, line.NumberOfRooms))} {group.Key}"));

    private static string BuildRoomSummary(IEnumerable<StayModificationLinePlan> plans) =>
        string.Join(", ", plans
            .GroupBy(plan => plan.RoomTypeName)
            .Select(group => $"{group.Sum(plan => Math.Max(1, plan.NumberOfRooms))} {group.Key}"));

    private static StayModificationDailyRate CalculateDailyRate(StayModificationRateRow rate, int rooms, int adults, int children, int extraBedCount)
    {
        var roomCharge = Money(rate.BaseRate * rooms);
        var chargeableAdults = Math.Max(0, adults - rooms);
        var extraAdultAmount = Money(rate.ExtraAdultRate * chargeableAdults);
        var extraChildAmount = Money(rate.ExtraChildRate * Math.Max(0, children));
        var extraBedAmount = Money(rate.ExtraBedRate * Math.Max(0, extraBedCount));
        var discountAmount = 0m;
        var taxableAmount = Math.Max(roomCharge + extraAdultAmount + extraChildAmount + extraBedAmount - discountAmount, 0m);
        var taxAmount = Money(taxableAmount * rate.TaxPercentage / 100m);

        return new StayModificationDailyRate
        {
            StayDate = rate.StayDate,
            BaseRate = rate.BaseRate,
            RoomRate = rate.BaseRate,
            RoomCharge = roomCharge,
            ExtraAdultRate = rate.ExtraAdultRate,
            ExtraChildRate = rate.ExtraChildRate,
            ExtraBedRate = rate.ExtraBedRate,
            ExtraAdultAmount = extraAdultAmount,
            ExtraChildAmount = extraChildAmount,
            ExtraBedAmount = extraBedAmount,
            DiscountAmount = discountAmount,
            TaxProfileId = rate.TaxProfileId,
            TaxPercentage = rate.TaxPercentage,
            TaxAmount = taxAmount,
            TotalAmount = taxableAmount + taxAmount
        };
    }

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string PaymentStatusFor(decimal paidAmount, decimal grandTotal, decimal refundDueAmount)
    {
        if (refundDueAmount > 0) return "RefundDue";
        if (paidAmount <= 0) return "Unpaid";
        return paidAmount < grandTotal ? "PartiallyPaid" : "Paid";
    }

    private static bool IsClosedForStayModification(string status) =>
        status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("NoShow", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("CheckedOut", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("Expired", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("Failed", StringComparison.OrdinalIgnoreCase);

    private static async Task UpdateMainFolioAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        Guid bookingId,
        Guid hotelId,
        decimal roomChargeAmount,
        decimal discountAmount,
        decimal taxAmount,
        decimal grandTotal,
        decimal paidAmount,
        DateTime nowUtc,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE gf
            SET TotalRoomChargeAmount = @RoomChargeAmount,
                TotalDiscountAmount = @DiscountAmount,
                TotalTaxAmount = @TaxAmount + COALESCE(extra.ExtraTaxAmount, 0),
                TotalExtraChargeAmount = COALESCE(extra.ExtraChargeAmount, 0),
                TotalChargeAmount = @GrandTotal + COALESCE(extra.ExtraChargeAmount, 0),
                TotalPaymentAmount = @PaidAmount,
                BalanceAmount = CASE WHEN (@GrandTotal + COALESCE(extra.ExtraChargeAmount, 0)) > @PaidAmount
                    THEN (@GrandTotal + COALESCE(extra.ExtraChargeAmount, 0)) - @PaidAmount
                    ELSE 0
                END,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = @NowUtc
            FROM dbo.GuestFolios gf
            OUTER APPLY
            (
                SELECT
                    SUM(COALESCE(fc.NetAmount, 0)) AS ExtraChargeAmount,
                    SUM(COALESCE(fc.TaxAmount, 0)) AS ExtraTaxAmount
                FROM dbo.FolioCharges fc
                LEFT JOIN dbo.ChargeTypes ct ON ct.Id = fc.ChargeTypeId
                WHERE fc.FolioId = gf.FolioId
                  AND ISNULL(fc.ChargeStatus, 'Posted') = 'Posted'
                  AND ISNULL(ct.ChargeCategory, 'Other') <> 'Room'
            ) extra
            WHERE gf.BookingId = @BookingId
              AND gf.HotelId = @HotelId
              AND gf.FolioType = 'Main'
              AND gf.FolioStatus = 'Open';
            """,
            new
            {
                BookingId = bookingId,
                HotelId = hotelId,
                RoomChargeAmount = roomChargeAmount,
                DiscountAmount = discountAmount,
                TaxAmount = taxAmount,
                GrandTotal = grandTotal,
                PaidAmount = paidAmount,
                ActorId = actorId,
                NowUtc = nowUtc
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private sealed class StayModificationBookingRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public Guid HotelId { get; set; }
        public DateOnly CheckInDate { get; set; }
        public DateOnly CheckoutDate { get; set; }
        public int TotalRooms { get; set; }
        public int Adults { get; set; }
        public int Children { get; set; }
        public string BookingStatus { get; set; } = string.Empty;
        public string CurrencyCode { get; set; } = "INR";
        public decimal SubTotalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal GrandTotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal BalanceAmount { get; set; }
        public decimal RefundDueAmount { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public byte[] RowVersion { get; set; } = [];
    }

    private sealed class StayModificationRoomLineRow
    {
        public Guid BookingRoomLineId { get; set; }
        public Guid RoomTypeId { get; set; }
        public Guid RatePlanId { get; set; }
        public string RoomTypeName { get; set; } = string.Empty;
        public string RatePlanName { get; set; } = string.Empty;
        public int NumberOfRooms { get; set; }
        public int Adults { get; set; }
        public int Children { get; set; }
        public bool ExtraBedRequired { get; set; }
        public int ExtraBedCount { get; set; }
        public decimal LineTotalAmount { get; set; }
        public decimal TaxAmount { get; set; }
    }

    private sealed class StayModificationRoomTypeRow
    {
        public Guid RoomTypeId { get; set; }
        public string RoomTypeName { get; set; } = string.Empty;
        public Guid RatePlanId { get; set; }
        public string RatePlanName { get; set; } = string.Empty;
    }

    private sealed class StayModificationAssignmentRow
    {
        public Guid AssignmentId { get; set; }
        public Guid RoomId { get; set; }
        public Guid RoomTypeId { get; set; }
        public string AssignmentStatus { get; set; } = string.Empty;
    }

    private sealed class StayModificationRateRow
    {
        public Guid RoomTypeId { get; set; }
        public Guid RatePlanId { get; set; }
        public DateOnly StayDate { get; set; }
        public decimal BaseRate { get; set; }
        public decimal ExtraAdultRate { get; set; }
        public decimal ExtraChildRate { get; set; }
        public decimal ExtraBedRate { get; set; }
        public int? TaxProfileId { get; set; }
        public decimal TaxPercentage { get; set; }
    }

    private sealed class StayModificationInventoryRow
    {
        public Guid Id { get; set; }
        public int TotalRooms { get; set; }
        public int BookedRooms { get; set; }
        public int BlockedRooms { get; set; }
        public bool StopSell { get; set; }
        public string Status { get; set; } = "Active";
    }

    private sealed class StayModificationInventoryDelta
    {
        public Guid RoomTypeId { get; set; }
        public DateOnly StayDate { get; set; }
        public int RoomDelta { get; set; }
    }

    private sealed class StayModificationDailyRate
    {
        public DateOnly StayDate { get; set; }
        public decimal BaseRate { get; set; }
        public decimal RoomCharge { get; set; }
        public decimal RoomRate { get; set; }
        public decimal ExtraAdultAmount { get; set; }
        public decimal ExtraChildAmount { get; set; }
        public decimal ExtraBedAmount { get; set; }
        public decimal ExtraAdultRate { get; set; }
        public decimal ExtraChildRate { get; set; }
        public decimal ExtraBedRate { get; set; }
        public decimal DiscountAmount { get; set; }
        public int? TaxProfileId { get; set; }
        public decimal TaxPercentage { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
    }

    private sealed class StayModificationLinePlan
    {
        public Guid BookingRoomLineId { get; set; }
        public Guid RoomTypeId { get; set; }
        public Guid RatePlanId { get; set; }
        public string RoomTypeName { get; set; } = string.Empty;
        public string RatePlanName { get; set; } = string.Empty;
        public int NumberOfRooms { get; set; }
        public int Adults { get; set; }
        public int Children { get; set; }
        public int ExtraBedCount { get; set; }
        public IReadOnlyList<StayModificationDailyRate> DailyRates { get; set; } = Array.Empty<StayModificationDailyRate>();
    }

    private static string BookingListAmountApplySql() =>
        """
    OUTER APPLY (
        SELECT TOP (1)
            gf.TotalRoomChargeAmount,
            gf.TotalExtraChargeAmount,
            gf.TotalTaxAmount,
            gf.TotalChargeAmount,
            gf.TotalPaymentAmount,
            gf.BalanceAmount
        FROM dbo.GuestFolios gf
        WHERE gf.BookingId = b.BookingId AND gf.FolioType = 'Main'
        ORDER BY CASE WHEN gf.FolioStatus = 'Open' THEN 0 ELSE 1 END, gf.OpenedOnUtc DESC
    ) folio
    OUTER APPLY (
        SELECT
            SUM(ISNULL(bdr.TotalAmount, 0)) AS RoomChargesAmount,
            SUM(ISNULL(bdr.TaxAmount, 0)) AS TaxAmount
        FROM dbo.BookingDailyRates bdr
        WHERE bdr.BookingId = b.BookingId
    ) dailyRateTotals
    OUTER APPLY (
        SELECT
            SUM(ISNULL(brl.LineTotalAmount, 0)) AS RoomChargesAmount,
            SUM(ISNULL(brl.TaxAmount, 0)) AS TaxAmount
        FROM dbo.BookingRoomLines brl
        WHERE brl.BookingId = b.BookingId AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
    ) roomLineTotals
    OUTER APPLY (
        SELECT
            SUM(ISNULL(fc.NetAmount, 0)) AS ExtraChargesAmount,
            SUM(ISNULL(fc.TaxAmount, 0)) AS TaxAmount
        FROM dbo.FolioCharges fc
        INNER JOIN dbo.GuestFolios gf ON gf.FolioId = fc.FolioId
        WHERE gf.BookingId = b.BookingId
          AND gf.FolioType = 'Main'
          AND fc.ChargeStatus = 'Posted'
    ) folioChargeTotals
    OUTER APPLY (
        SELECT
            COUNT(1) AS PaymentCount,
            SUM(CASE WHEN ISNULL(bp.PaymentDirection, 'In') = 'Out' THEN -COALESCE(bp.PaymentAmount, bp.Amount, 0) ELSE COALESCE(bp.PaymentAmount, bp.Amount, 0) END) AS PaidAmount
        FROM dbo.BookingPayments bp
        WHERE bp.BookingId = b.BookingId AND bp.PaymentStatus = 'Success'
    ) paymentTotals
    CROSS APPLY (
        SELECT
            RoomChargesAmount = COALESCE(NULLIF(folio.TotalRoomChargeAmount, 0), NULLIF(dailyRateTotals.RoomChargesAmount, 0), NULLIF(roomLineTotals.RoomChargesAmount, 0), NULLIF(b.SubTotalAmount, 0), NULLIF(b.GrandTotalAmount, 0), 0),
            ExtraChargesAmount = COALESCE(NULLIF(folio.TotalExtraChargeAmount, 0), NULLIF(folioChargeTotals.ExtraChargesAmount, 0), 0),
            TaxAmount = COALESCE(NULLIF(folio.TotalTaxAmount, 0), NULLIF(ISNULL(dailyRateTotals.TaxAmount, 0) + ISNULL(folioChargeTotals.TaxAmount, 0), 0), NULLIF(roomLineTotals.TaxAmount, 0), b.TaxAmount, 0),
            PaidAmount = CASE
                WHEN paymentTotals.PaymentCount > 0 THEN ISNULL(paymentTotals.PaidAmount, 0)
                ELSE COALESCE(NULLIF(folio.TotalPaymentAmount, 0), b.PaidAmount, 0)
            END
    ) amountBase
    CROSS APPLY (
        SELECT GrandTotalAmount = COALESCE(NULLIF(folio.TotalChargeAmount, 0), NULLIF(amountBase.RoomChargesAmount + amountBase.ExtraChargesAmount, 0), NULLIF(b.GrandTotalAmount, 0), 0)
    ) amountTotal
    CROSS APPLY (
        SELECT
            RoomChargesAmount = amountBase.RoomChargesAmount,
            ExtraChargesAmount = amountBase.ExtraChargesAmount,
            TaxAmount = amountBase.TaxAmount,
            GrandTotalAmount = amountTotal.GrandTotalAmount,
            PaidAmount = amountBase.PaidAmount,
            BalanceAmount = CASE
                WHEN amountTotal.GrandTotalAmount - amountBase.PaidAmount > 0 THEN amountTotal.GrandTotalAmount - amountBase.PaidAmount
                ELSE 0
            END
    ) amounts
""";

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
        "roomsummary" => "RoomSummary",
        "roomtypesummary" => "RoomTypeSummary",
        "roomnumbersummary" => "RoomNumberSummary",
        "bedtypesummary" => "BedTypeSummary",
        "mobilenumber" => "MobileNumber",
        "checkindate" => "CheckInDate",
        "checkoutdate" => "CheckoutDate",
        "bookingstatus" => "BookingStatus",
        "paymentstatus" => "PaymentStatus",
        "roomchargesamount" => "RoomChargesAmount",
        "extrachargesamount" => "ExtraChargesAmount",
        "taxamount" => "TaxAmount",
        "grandtotalamount" => "GrandTotalAmount",
        "balanceamount" => "BalanceAmount",
        _ => "CreatedOnUtc"
    };
}
