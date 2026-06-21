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
    cir.VehicleNumber,
    cir.Remarks AS CheckInRemarks,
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
    SELECT TOP (1)
        cr.VehicleNumber,
        cr.Remarks
    FROM dbo.CheckInRecords cr
    WHERE cr.BookingId = b.BookingId AND cr.Status = 'Active'
    ORDER BY cr.ActualCheckInOnUtc DESC, cr.CreatedOnUtc DESC
) cir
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
    WHERE brl.BookingId = b.BookingId AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
) roomSummary
WHERE b.BookingId = @BookingId AND b.IsDeleted = 0;
""";

        return await connection.QuerySingleOrDefaultAsync<BookingOperationsModificationQuoteRecord>(
            new CommandDefinition(sql, new { BookingId = bookingId }, cancellationToken: cancellationToken));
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
