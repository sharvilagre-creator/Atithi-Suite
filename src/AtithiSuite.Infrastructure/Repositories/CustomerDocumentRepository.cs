using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class CustomerDocumentRepository : ICustomerDocumentRepository
{
    private readonly IDbConnectionFactory _db;

    public CustomerDocumentRepository(IDbConnectionFactory db) => _db = db;

    public async Task<CustomerDocumentBookingRecord?> GetDocumentBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = ScopeParameters(scope);
        parameters.Add("BookingId", bookingId);
        return await connection.QuerySingleOrDefaultAsync<CustomerDocumentBookingRecord>(new CommandDefinition(
            $"""
            SELECT TOP (1)
                b.BookingId,
                b.HotelId,
                b.CustomerId,
                b.PrimaryGuestId,
                ISNULL(b.BookingStatus, '') AS BookingStatus,
                b.CheckInDate,
                b.CheckoutDate
            FROM dbo.Bookings b
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
            WHERE b.BookingId = @BookingId
              AND {OwnershipPredicate(scope)};
            """,
            parameters,
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerVoucherRecord?> GetVoucherAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = ScopeParameters(scope);
        parameters.Add("BookingId", bookingId);
        return await connection.QuerySingleOrDefaultAsync<CustomerVoucherRecord>(new CommandDefinition(
            $"""
            SELECT
                b.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                CONCAT('Booking voucher ', ISNULL(b.BookingNumber, '')) AS DisplayName,
                'Available' AS Status
            FROM dbo.Bookings b
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
            WHERE b.BookingId = @BookingId
              AND {OwnershipPredicate(scope)};
            """,
            parameters,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<CustomerDocumentRecord>> GetDocumentsAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = ScopeParameters(scope);
        parameters.Add("BookingId", bookingId);
        var rows = await connection.QueryAsync<CustomerDocumentRecord>(new CommandDefinition(
            $"""
            SELECT
                gd.Id AS DocumentId,
                b.BookingId,
                COALESCE(dt.DocumentTypeName, CONCAT('Document ', gd.DocumentTypeId)) AS DocumentType,
                CONCAT(COALESCE(dt.DocumentTypeName, 'Document'), ' ending ', RIGHT(gd.DocumentNumber, 4)) AS DisplayName,
                CASE WHEN gd.IsVerified = 1 THEN 'Verified' ELSE 'PendingVerification' END AS Status,
                gd.CreatedOnUtc AS UploadedOnUtc,
                NULL AS DownloadUrl
            FROM dbo.Bookings b
            INNER JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
            INNER JOIN dbo.GuestDocuments gd ON gd.GuestId = g.GuestId
            LEFT JOIN dbo.DocumentTypes dt ON dt.Id = gd.DocumentTypeId
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
            WHERE b.BookingId = @BookingId
              AND ISNULL(gd.IsDeleted, 0) = 0
              AND ISNULL(gd.Status, 'Active') = 'Active'
              AND {OwnershipPredicate(scope)}
            ORDER BY gd.CreatedOnUtc DESC;
            """,
            parameters,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<CustomerInvoiceRecord>> GetInvoicesAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = ScopeParameters(scope);
        parameters.Add("BookingId", bookingId);
        var rows = await connection.QueryAsync<CustomerInvoiceRecord>(new CommandDefinition(
            $"""
            SELECT
                i.InvoiceId,
                i.BookingId,
                i.InvoiceNumber,
                i.InvoiceDateUtc,
                i.CurrencyCode,
                i.GrandTotalAmount,
                i.PaidAmount,
                i.BalanceAmount,
                i.InvoiceStatus
            FROM dbo.Invoices i
            INNER JOIN dbo.Bookings b ON b.BookingId = i.BookingId
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
            WHERE i.BookingId = @BookingId
              AND ISNULL(i.InvoiceStatus, '') NOT IN ('Cancelled', 'Voided')
              AND {OwnershipPredicate(scope)}
            ORDER BY i.InvoiceDateUtc DESC, i.InvoiceNumber DESC;
            """,
            parameters,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<CustomerInvoiceRecord?> GetLatestInvoiceForBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = ScopeParameters(scope);
        parameters.Add("BookingId", bookingId);
        return await connection.QuerySingleOrDefaultAsync<CustomerInvoiceRecord>(new CommandDefinition(
            $"""
            SELECT TOP (1)
                i.InvoiceId,
                i.BookingId,
                i.InvoiceNumber,
                i.InvoiceDateUtc,
                i.CurrencyCode,
                i.GrandTotalAmount,
                i.PaidAmount,
                i.BalanceAmount,
                i.InvoiceStatus
            FROM dbo.Invoices i
            INNER JOIN dbo.Bookings b ON b.BookingId = i.BookingId
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
            WHERE i.BookingId = @BookingId
              AND ISNULL(i.InvoiceStatus, '') NOT IN ('Cancelled', 'Voided')
              AND {OwnershipPredicate(scope)}
            ORDER BY i.InvoiceDateUtc DESC, i.InvoiceNumber DESC;
            """,
            parameters,
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerInvoiceRecord?> GetInvoiceAsync(Guid invoiceId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = ScopeParameters(scope);
        parameters.Add("InvoiceId", invoiceId);
        return await connection.QuerySingleOrDefaultAsync<CustomerInvoiceRecord>(new CommandDefinition(
            $"""
            SELECT
                i.InvoiceId,
                i.BookingId,
                i.InvoiceNumber,
                i.InvoiceDateUtc,
                i.CurrencyCode,
                i.GrandTotalAmount,
                i.PaidAmount,
                i.BalanceAmount,
                i.InvoiceStatus
            FROM dbo.Invoices i
            INNER JOIN dbo.Bookings b ON b.BookingId = i.BookingId
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
            WHERE i.InvoiceId = @InvoiceId
              AND ISNULL(i.InvoiceStatus, '') NOT IN ('Cancelled', 'Voided')
              AND {OwnershipPredicate(scope)};
            """,
            parameters,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<CustomerReceiptRecord>> GetReceiptsAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = ScopeParameters(scope);
        parameters.Add("BookingId", bookingId);
        var rows = await connection.QueryAsync<CustomerReceiptRecord>(new CommandDefinition(
            $"""
            SELECT
                COALESCE(bp.Id, bp.BookingPaymentId) AS PaymentId,
                bp.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                bp.ReceiptNumber,
                COALESCE(bp.PaymentAmount, bp.Amount, 0) AS Amount,
                ISNULL(bp.CurrencyCode, b.CurrencyCode) AS CurrencyCode,
                ISNULL(bp.PaymentStatus, '') AS PaymentStatus,
                bp.PaidOnUtc
            FROM dbo.BookingPayments bp
            INNER JOIN dbo.Bookings b ON b.BookingId = bp.BookingId
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
            WHERE bp.BookingId = @BookingId
              AND ISNULL(bp.PaymentStatus, '') IN ('Paid', 'Captured', 'Success', 'Succeeded')
              AND {OwnershipPredicate(scope)}
            ORDER BY bp.PaidOnUtc DESC, bp.CreatedOnUtc DESC;
            """,
            parameters,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<CustomerReceiptRecord?> GetReceiptAsync(Guid paymentId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = ScopeParameters(scope);
        parameters.Add("PaymentId", paymentId);
        return await connection.QuerySingleOrDefaultAsync<CustomerReceiptRecord>(new CommandDefinition(
            $"""
            SELECT
                COALESCE(bp.Id, bp.BookingPaymentId) AS PaymentId,
                bp.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                bp.ReceiptNumber,
                COALESCE(bp.PaymentAmount, bp.Amount, 0) AS Amount,
                ISNULL(bp.CurrencyCode, b.CurrencyCode) AS CurrencyCode,
                ISNULL(bp.PaymentStatus, '') AS PaymentStatus,
                bp.PaidOnUtc
            FROM dbo.BookingPayments bp
            INNER JOIN dbo.Bookings b ON b.BookingId = bp.BookingId
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
            WHERE COALESCE(bp.Id, bp.BookingPaymentId) = @PaymentId
              AND {OwnershipPredicate(scope)};
            """,
            parameters,
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerGuestDocumentRecord> AddIdProofAsync(CustomerGuestDocumentCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = ScopeParameters(scope);
        parameters.Add("BookingId", command.BookingId);

        var guestId = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
            $"""
            SELECT TOP (1) COALESCE(b.PrimaryGuestId, bg.GuestId)
            FROM dbo.Bookings b
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
            OUTER APPLY
            (
                SELECT TOP (1) GuestId
                FROM dbo.BookingGuests
                WHERE BookingId = b.BookingId
                  AND ISNULL(Status, 'Active') <> 'Cancelled'
                ORDER BY IsPrimaryGuest DESC, IsPrimary DESC, CreatedOnUtc
            ) bg
            WHERE b.BookingId = @BookingId
              AND {OwnershipPredicate(scope)};
            """,
            parameters,
            cancellationToken: cancellationToken));

        if (!guestId.HasValue)
        {
            throw new InvalidOperationException("Owned booking or primary guest was not found.");
        }

        var documentId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.GuestDocuments
                (Id, GuestId, DocumentTypeId, DocumentNumber, IssuingCountry, FileName, FileUrl, FileStoragePath, IsVerified, Status, CreatedBy, CreatedOnUtc)
            VALUES
                (@DocumentId, @GuestId, @DocumentTypeId, @DocumentNumber, @IssuingCountry, @FileName, @FileUrl, @FileStoragePath, 0, 'Active', @CreatedBy, @CreatedOnUtc);
            """,
            new
            {
                DocumentId = documentId,
                GuestId = guestId.Value,
                command.DocumentTypeId,
                command.DocumentNumber,
                command.IssuingCountry,
                command.FileName,
                command.FileUrl,
                command.FileStoragePath,
                CreatedBy = command.ActorUserId,
                CreatedOnUtc = now
            },
            cancellationToken: cancellationToken));

        return new CustomerGuestDocumentRecord
        {
            DocumentId = documentId,
            BookingId = command.BookingId,
            MaskedDocumentNumber = Mask(command.DocumentNumber),
            Status = "PendingVerification",
            UploadedOnUtc = now
        };
    }

    public async Task<bool> DeleteDocumentAsync(Guid bookingId, Guid documentId, CustomerIdentityScopeRecord scope, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = ScopeParameters(scope);
        parameters.Add("BookingId", bookingId);
        parameters.Add("DocumentId", documentId);
        parameters.Add("ActorUserId", actorUserId);
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            $"""
            UPDATE gd
            SET IsDeleted = 1,
                Status = 'Inactive',
                ModifiedBy = @ActorUserId,
                ModifiedOnUtc = SYSUTCDATETIME()
            FROM dbo.GuestDocuments gd
            INNER JOIN dbo.Guests g ON g.GuestId = gd.GuestId
            INNER JOIN dbo.Bookings b ON b.PrimaryGuestId = g.GuestId
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
            WHERE b.BookingId = @BookingId
              AND gd.Id = @DocumentId
              AND ISNULL(gd.IsDeleted, 0) = 0
              AND ISNULL(gd.IsVerified, 0) = 0
              AND {OwnershipPredicate(scope)};
            """,
            parameters,
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    private static DynamicParameters ScopeParameters(CustomerIdentityScopeRecord scope)
    {
        var parameters = new DynamicParameters();
        parameters.Add("UserId", scope.UserId);
        parameters.Add("CustomerIds", scope.CustomerIds);
        parameters.Add("GuestIds", scope.GuestIds);
        parameters.Add("Email", scope.Email);
        parameters.Add("MobileNumber", scope.MobileNumber);
        return parameters;
    }

    private static string OwnershipPredicate(CustomerIdentityScopeRecord scope)
    {
        var predicates = new List<string> { "ISNULL(b.IsDeleted, 0) = 0" };
        var ownerPredicates = new List<string>
        {
            "c.LinkedUserId = @UserId"
        };

        if (scope.CustomerIds.Count > 0) ownerPredicates.Add("b.CustomerId IN @CustomerIds");
        if (scope.GuestIds.Count > 0) ownerPredicates.Add("b.PrimaryGuestId IN @GuestIds");
        if (!string.IsNullOrWhiteSpace(scope.Email)) ownerPredicates.Add("(c.Email = @Email OR pg.Email = @Email)");
        if (!string.IsNullOrWhiteSpace(scope.MobileNumber)) ownerPredicates.Add("(c.MobileNumber = @MobileNumber OR pg.MobileNumber = @MobileNumber OR pg.Phone = @MobileNumber)");
        predicates.Add($"({string.Join(" OR ", ownerPredicates)})");
        return string.Join(" AND ", predicates);
    }

    private static string Mask(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.Length <= 4) return "****";
        return $"{new string('*', Math.Min(8, trimmed.Length - 4))}{trimmed[^4..]}";
    }
}
