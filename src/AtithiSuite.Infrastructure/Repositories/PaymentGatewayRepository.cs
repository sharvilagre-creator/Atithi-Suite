using System.Data;
using System.Text;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class PaymentGatewayRepository : IPaymentGatewayRepository
{
    private readonly IDbConnectionFactory _db;

    public PaymentGatewayRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IReadOnlyList<PaymentGatewayProviderRecord>> ListProvidersAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<PaymentGatewayProviderRecord>(new CommandDefinition(
            """
            SELECT Id, ProviderCode, ProviderName, SupportsRefund, SupportsWebhook, SupportsPartialPayment, DisplayOrder, Status
            FROM dbo.PaymentGatewayProviders
            ORDER BY DisplayOrder, ProviderName;
            """,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<PaymentGatewayProviderRecord?> GetProviderAsync(string providerCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<PaymentGatewayProviderRecord>(new CommandDefinition(
            """
            SELECT Id, ProviderCode, ProviderName, SupportsRefund, SupportsWebhook, SupportsPartialPayment, DisplayOrder, Status
            FROM dbo.PaymentGatewayProviders
            WHERE ProviderCode = @ProviderCode AND Status = 'Active';
            """,
            new { ProviderCode = providerCode.Trim().ToUpperInvariant() },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<PaymentGatewaySettingRecord>> ListSettingsAsync(Guid? hotelId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var sql = SettingsSelect() + (hotelId.HasValue ? " WHERE s.HotelId = @HotelId" : string.Empty) + " ORDER BY s.IsDefault DESC, p.DisplayOrder, s.CreatedOnUtc DESC;";
        var rows = await connection.QueryAsync<PaymentGatewaySettingRecord>(new CommandDefinition(sql, new { HotelId = hotelId }, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<PaymentGatewaySettingRecord?> GetDefaultSettingAsync(Guid hotelId, string? providerCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var sql = SettingsSelect() + " " + """
            WHERE s.HotelId = @HotelId
              AND s.IsEnabled = 1
              AND s.Status = 'Active'
              AND p.Status = 'Active'
              AND (@ProviderCode IS NULL OR p.ProviderCode = @ProviderCode)
            ORDER BY CASE WHEN s.IsDefault = 1 THEN 0 ELSE 1 END, p.DisplayOrder, s.CreatedOnUtc DESC;
            """;
        return await connection.QuerySingleOrDefaultAsync<PaymentGatewaySettingRecord>(new CommandDefinition(
            sql,
            new { HotelId = hotelId, ProviderCode = string.IsNullOrWhiteSpace(providerCode) ? null : providerCode.Trim().ToUpperInvariant() },
            cancellationToken: cancellationToken));
    }

    public async Task<PaymentGatewaySettingRecord> SaveSettingAsync(SavePaymentGatewaySettingCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var providerId = await connection.ExecuteScalarAsync<int?>(new CommandDefinition(
                "SELECT Id FROM dbo.PaymentGatewayProviders WHERE ProviderCode = @ProviderCode;",
                new { command.ProviderCode },
                transaction,
                cancellationToken: cancellationToken)) ?? throw new InvalidOperationException("Payment provider was not found.");

            var id = command.Id.GetValueOrDefault(Guid.NewGuid());
            if (command.IsDefault)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE dbo.PaymentGatewaySettings
                    SET IsDefault = 0, ModifiedBy = @ActorId, ModifiedOnUtc = SYSUTCDATETIME()
                    WHERE HotelId = @HotelId AND Id <> @Id;
                    """,
                    new { command.HotelId, Id = id, command.ActorId },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            var existingHotelId = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
                "SELECT HotelId FROM dbo.PaymentGatewaySettings WHERE Id = @Id;",
                new { Id = id },
                transaction,
                cancellationToken: cancellationToken));

            if (existingHotelId.HasValue && existingHotelId.Value != command.HotelId)
            {
                throw new InvalidOperationException("Payment gateway setting does not belong to this hotel.");
            }

            if (existingHotelId.HasValue)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE dbo.PaymentGatewaySettings
                    SET ProviderId = @ProviderId,
                        Environment = @Environment,
                        MerchantId = @MerchantId,
                        ApiKeyReference = @ApiKeyReference,
                        SecretReference = @SecretReference,
                        WebhookSecretReference = @WebhookSecretReference,
                        WebhookUrl = @WebhookUrl,
                        SuccessRedirectUrl = @SuccessRedirectUrl,
                        FailureRedirectUrl = @FailureRedirectUrl,
                        IsDefault = @IsDefault,
                        IsEnabled = @IsEnabled,
                        Status = @Status,
                        ModifiedBy = @ActorId,
                        ModifiedOnUtc = SYSUTCDATETIME()
                    WHERE Id = @Id AND HotelId = @HotelId;
                    """,
                    new
                    {
                        Id = id,
                        command.HotelId,
                        ProviderId = providerId,
                        command.Environment,
                        command.MerchantId,
                        command.ApiKeyReference,
                        command.SecretReference,
                        command.WebhookSecretReference,
                        command.WebhookUrl,
                        command.SuccessRedirectUrl,
                        command.FailureRedirectUrl,
                        command.IsDefault,
                        command.IsEnabled,
                        command.Status,
                        command.ActorId
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }
            else
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    INSERT INTO dbo.PaymentGatewaySettings
                        (Id, HotelId, ProviderId, Environment, MerchantId, ApiKeyReference, SecretReference, WebhookSecretReference,
                         WebhookUrl, SuccessRedirectUrl, FailureRedirectUrl, IsDefault, IsEnabled, Status, CreatedBy)
                    VALUES
                        (@Id, @HotelId, @ProviderId, @Environment, @MerchantId, @ApiKeyReference, @SecretReference, @WebhookSecretReference,
                         @WebhookUrl, @SuccessRedirectUrl, @FailureRedirectUrl, @IsDefault, @IsEnabled, @Status, @ActorId);
                    """,
                    new
                    {
                        Id = id,
                        command.HotelId,
                        ProviderId = providerId,
                        command.Environment,
                        command.MerchantId,
                        command.ApiKeyReference,
                        command.SecretReference,
                        command.WebhookSecretReference,
                        command.WebhookUrl,
                        command.SuccessRedirectUrl,
                        command.FailureRedirectUrl,
                        command.IsDefault,
                        command.IsEnabled,
                        command.Status,
                        command.ActorId
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            transaction.Commit();
            return (await GetSettingByIdAsync(id, cancellationToken))!;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<PaymentSessionRecord> CreatePaymentSessionAsync(CreatePaymentSessionCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.PaymentSessions
                SET PaymentSessionStatus = 'Cancelled',
                    CancelledOnUtc = SYSUTCDATETIME(),
                    ModifiedBy = @CreatedBy,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE BookingId = @BookingId
                  AND PaymentSessionStatus IN ('Created','Initiated','Authorized')
                  AND (ExpiresOnUtc IS NULL OR ExpiresOnUtc > SYSUTCDATETIME());
                """,
                command,
                transaction,
                cancellationToken: cancellationToken));

            var id = Guid.NewGuid();
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.PaymentSessions
                    (PaymentSessionId, HotelId, BookingId, PaymentGatewaySettingId, ProviderId, SessionNumber, Amount, AmountInSubUnits,
                     CurrencyCode, PaymentPurpose, PaymentSessionStatus, CustomerName, CustomerEmail, CustomerMobile,
                     ProviderRequestJson, ProviderResponseJson, ReturnUrl, CancelUrl, ExpiresOnUtc, IdempotencyKey, CreatedBy)
                VALUES
                    (@PaymentSessionId, @HotelId, @BookingId, @PaymentGatewaySettingId, @ProviderId, @SessionNumber, @Amount, @AmountInSubUnits,
                     @CurrencyCode, @PaymentPurpose, 'Created', @CustomerName, @CustomerEmail, @CustomerMobile,
                     @ProviderRequestJson, @ProviderResponseJson, @ReturnUrl, @CancelUrl, @ExpiresOnUtc, @IdempotencyKey, @CreatedBy);
                """,
                new
                {
                    PaymentSessionId = id,
                    command.HotelId,
                    command.BookingId,
                    command.PaymentGatewaySettingId,
                    command.ProviderId,
                    command.SessionNumber,
                    command.Amount,
                    command.AmountInSubUnits,
                    command.CurrencyCode,
                    command.PaymentPurpose,
                    command.CustomerName,
                    command.CustomerEmail,
                    command.CustomerMobile,
                    command.ProviderRequestJson,
                    command.ProviderResponseJson,
                    command.ReturnUrl,
                    command.CancelUrl,
                    command.ExpiresOnUtc,
                    command.IdempotencyKey,
                    command.CreatedBy
                },
                transaction,
                cancellationToken: cancellationToken));

            transaction.Commit();
            return (await GetPaymentSessionAsync(id, cancellationToken))!;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task UpdatePaymentSessionProviderAsync(UpdatePaymentSessionProviderCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.PaymentSessions
            SET GatewayOrderId = COALESCE(@GatewayOrderId, GatewayOrderId),
                GatewayPaymentId = COALESCE(@GatewayPaymentId, GatewayPaymentId),
                GatewaySignature = COALESCE(@GatewaySignature, GatewaySignature),
                PaymentSessionStatus = @PaymentSessionStatus,
                ProviderRequestJson = COALESCE(@ProviderRequestJson, ProviderRequestJson),
                ProviderResponseJson = COALESCE(@ProviderResponseJson, ProviderResponseJson),
                FailureCode = @FailureCode,
                FailureReason = @FailureReason,
                ModifiedBy = @ModifiedBy,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE PaymentSessionId = @PaymentSessionId;
            """,
            command,
            cancellationToken: cancellationToken));
    }

    public async Task<PaymentSessionRecord?> GetPaymentSessionAsync(Guid paymentSessionId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<PaymentSessionRecord>(new CommandDefinition(
            PaymentSessionSelect() + " WHERE ps.PaymentSessionId = @PaymentSessionId;",
            new { PaymentSessionId = paymentSessionId },
            cancellationToken: cancellationToken));
    }

    public async Task<PaymentSessionRecord?> GetLatestPaymentSessionForBookingAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<PaymentSessionRecord>(new CommandDefinition(
            PaymentSessionSelect() + " WHERE ps.BookingId = @BookingId ORDER BY ps.CreatedOnUtc DESC;",
            new { BookingId = bookingId },
            cancellationToken: cancellationToken));
    }

    public async Task<PaymentSessionRecord?> GetPaymentSessionByGatewayOrderAsync(int providerId, string gatewayOrderId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<PaymentSessionRecord>(new CommandDefinition(
            PaymentSessionSelect() + " WHERE ps.ProviderId = @ProviderId AND ps.GatewayOrderId = @GatewayOrderId ORDER BY ps.CreatedOnUtc DESC;",
            new { ProviderId = providerId, GatewayOrderId = gatewayOrderId },
            cancellationToken: cancellationToken));
    }

    public async Task<PaymentSessionRecord?> GetPaymentSessionByGatewayPaymentAsync(int providerId, string gatewayPaymentId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<PaymentSessionRecord>(new CommandDefinition(
            PaymentSessionSelect() + " WHERE ps.ProviderId = @ProviderId AND ps.GatewayPaymentId = @GatewayPaymentId ORDER BY ps.CreatedOnUtc DESC;",
            new { ProviderId = providerId, GatewayPaymentId = gatewayPaymentId },
            cancellationToken: cancellationToken));
    }

    public async Task<PagedResult<PaymentSessionListRecord>> ListPaymentSessionsAsync(PaymentSessionListQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildSessionWhere(query, parameters);
        var pageSize = NormalizePageSize(query.PageSize);
        var page = NormalizePage(query.PageNumber);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var rows = await connection.QueryAsync<PaymentSessionListRecord>(new CommandDefinition(
            PaymentSessionSelect() + $" {where} ORDER BY ps.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken));
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            $"SELECT COUNT(1) FROM dbo.PaymentSessions ps INNER JOIN dbo.Bookings b ON b.BookingId = ps.BookingId INNER JOIN dbo.PaymentGatewayProviders p ON p.Id = ps.ProviderId {where};",
            parameters,
            cancellationToken: cancellationToken));

        return new PagedResult<PaymentSessionListRecord> { Items = rows.ToList(), TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<PaymentGatewayEventRecord> InsertGatewayEventAsync(RecordPaymentGatewayEventCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        if (!string.IsNullOrWhiteSpace(command.EventId))
        {
            var existing = await connection.QuerySingleOrDefaultAsync<PaymentGatewayEventRecord>(new CommandDefinition(
                GatewayEventSelect() + " WHERE e.ProviderId = @ProviderId AND e.EventId = @EventId;",
                new { command.ProviderId, command.EventId },
                cancellationToken: cancellationToken));
            if (existing is not null)
            {
                existing.ProcessingStatus = "Duplicate";
                return existing;
            }
        }

        var id = Guid.NewGuid();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.PaymentGatewayEvents
                (PaymentGatewayEventId, HotelId, ProviderId, EventId, EventType, GatewayOrderId, GatewayPaymentId,
                 PaymentSessionId, BookingId, RawPayload, HeadersJson, SignatureHeader, IsSignatureVerified, ProcessingStatus, ErrorMessage)
            VALUES
                (@PaymentGatewayEventId, @HotelId, @ProviderId, @EventId, @EventType, @GatewayOrderId, @GatewayPaymentId,
                 @PaymentSessionId, @BookingId, @RawPayload, @HeadersJson, @SignatureHeader, @IsSignatureVerified, @ProcessingStatus, @ErrorMessage);
            """,
            new
            {
                PaymentGatewayEventId = id,
                command.HotelId,
                command.ProviderId,
                command.EventId,
                command.EventType,
                command.GatewayOrderId,
                command.GatewayPaymentId,
                command.PaymentSessionId,
                command.BookingId,
                command.RawPayload,
                command.HeadersJson,
                command.SignatureHeader,
                command.IsSignatureVerified,
                command.ProcessingStatus,
                command.ErrorMessage
            },
            cancellationToken: cancellationToken));

        return (await GetGatewayEventAsync(id, cancellationToken))!;
    }

    public async Task<PagedResult<PaymentGatewayEventRecord>> ListGatewayEventsAsync(PaymentGatewayEventListQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildEventWhere(query, parameters);
        var pageSize = NormalizePageSize(query.PageSize);
        var page = NormalizePage(query.PageNumber);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var rows = await connection.QueryAsync<PaymentGatewayEventRecord>(new CommandDefinition(
            GatewayEventSelect() + $" {where} ORDER BY e.ReceivedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken));
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            $"SELECT COUNT(1) FROM dbo.PaymentGatewayEvents e INNER JOIN dbo.PaymentGatewayProviders p ON p.Id = e.ProviderId LEFT JOIN dbo.Bookings b ON b.BookingId = e.BookingId {where};",
            parameters,
            cancellationToken: cancellationToken));

        return new PagedResult<PaymentGatewayEventRecord> { Items = rows.ToList(), TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<PaymentGatewayEventRecord?> GetGatewayEventAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<PaymentGatewayEventRecord>(new CommandDefinition(
            GatewayEventSelect() + " WHERE e.PaymentGatewayEventId = @EventId;",
            new { EventId = eventId },
            cancellationToken: cancellationToken));
    }

    public async Task MarkGatewayEventAsync(Guid eventId, string processingStatus, string? errorMessage, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.PaymentGatewayEvents
            SET ProcessingStatus = @ProcessingStatus,
                ProcessedOnUtc = SYSUTCDATETIME(),
                ErrorMessage = @ErrorMessage
            WHERE PaymentGatewayEventId = @EventId;
            """,
            new { EventId = eventId, ProcessingStatus = processingStatus, ErrorMessage = errorMessage },
            cancellationToken: cancellationToken));
    }

    public async Task<PaymentSuccessProcessingResult> ProcessSuccessfulPaymentAsync(ProcessGatewayPaymentSuccessCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var session = await connection.QuerySingleOrDefaultAsync<PaymentSuccessSqlRow>(new CommandDefinition(
                """
                SELECT
                    ps.PaymentSessionId, ps.BookingId, ps.HotelId, ps.Amount, ps.AmountInSubUnits, ps.CurrencyCode, ps.PaymentPurpose,
                    ps.PaymentSessionStatus, b.BookingNumber, b.BookingStatus, ISNULL(b.PaymentStatus, 'Unpaid') AS BookingPaymentStatus,
                    COALESCE(b.GrandTotalAmount, b.TotalAmount, 0) AS GrandTotalAmount,
                    COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
                    ISNULL(b.BalanceAmount, 0) AS BalanceAmount
                FROM dbo.PaymentSessions ps WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN dbo.Bookings b WITH (UPDLOCK, HOLDLOCK) ON b.BookingId = ps.BookingId
                WHERE ps.PaymentSessionId = @PaymentSessionId;
                """,
                command,
                transaction,
                cancellationToken: cancellationToken)) ?? throw new InvalidOperationException("Payment session was not found.");

            if (session.PaymentSessionStatus.Equals("Paid", StringComparison.OrdinalIgnoreCase))
            {
                transaction.Commit();
                return new PaymentSuccessProcessingResult
                {
                    Replayed = true,
                    PaymentSessionId = session.PaymentSessionId,
                    BookingId = session.BookingId,
                    BookingNumber = session.BookingNumber,
                    BookingStatus = session.BookingStatus,
                    PaymentStatus = session.BookingPaymentStatus
                };
            }

            if (session.PaymentSessionStatus.Equals("Expired", StringComparison.OrdinalIgnoreCase) ||
                session.BookingStatus.Equals("Expired", StringComparison.OrdinalIgnoreCase))
            {
                if (command.PaymentGatewayEventId.HasValue)
                {
                    await MarkEventAsync(connection, transaction, command.PaymentGatewayEventId.Value, "Failed", "Payment arrived after the booking hold expired.", cancellationToken);
                }

                throw new InvalidOperationException("Payment arrived after the booking hold expired.");
            }

            if (session.AmountInSubUnits != command.AmountInSubUnits || !session.CurrencyCode.Equals(command.CurrencyCode, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Gateway amount or currency does not match payment session.");
            }

            var duplicate = await connection.QuerySingleOrDefaultAsync<DuplicatePaymentSqlRow>(new CommandDefinition(
                """
                SELECT TOP 1 COALESCE(Id, BookingPaymentId) AS PaymentId, ReceiptNumber
                FROM dbo.BookingPayments WITH (UPDLOCK, HOLDLOCK)
                WHERE BookingId = @BookingId
                  AND PaymentDirection = 'In'
                  AND (GatewayTransactionId = @GatewayPaymentId OR TransactionReference = @GatewayPaymentId);
                """,
                new { session.BookingId, command.GatewayPaymentId },
                transaction,
                cancellationToken: cancellationToken));
            if (duplicate is not null)
            {
                await MarkSessionPaidAsync(connection, transaction, session.PaymentSessionId, command, cancellationToken);
                transaction.Commit();
                return new PaymentSuccessProcessingResult
                {
                    Replayed = true,
                    PaymentSessionId = session.PaymentSessionId,
                    BookingId = session.BookingId,
                    BookingNumber = session.BookingNumber,
                    BookingPaymentId = duplicate.PaymentId,
                    ReceiptNumber = duplicate.ReceiptNumber,
                    BookingStatus = session.BookingStatus,
                    PaymentStatus = session.BookingPaymentStatus
                };
            }

            var receiptNumber = await GenerateReceiptNumberAsync(connection, transaction, session.HotelId, cancellationToken);
            var bookingPaymentId = Guid.NewGuid();
            var paymentMethodId = await PaymentGatewayMethodIdAsync(connection, transaction, cancellationToken);

            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.BookingPayments
                    (Id, BookingPaymentId, BookingId, HotelId, PaymentMethodId, PaymentType, PaymentDirection, PaymentAmount, Amount,
                     CurrencyCode, PaymentStatus, PaymentMode, ReceiptNumber, TransactionReference, GatewayTransactionId, PaidOnUtc, Remarks, CreatedBy)
                VALUES
                    (@BookingPaymentId, @BookingPaymentId, @BookingId, @HotelId, @PaymentMethodId, @PaymentType, 'In', @PaymentAmount, @PaymentAmount,
                     @CurrencyCode, 'Success', 'PaymentGateway', @ReceiptNumber, @GatewayPaymentId, @GatewayPaymentId, @PaidOnUtc, @Remarks, @ActorId);
                """,
                new
                {
                    BookingPaymentId = bookingPaymentId,
                    session.BookingId,
                    session.HotelId,
                    PaymentMethodId = paymentMethodId,
                    PaymentType = session.PaymentPurpose is "BookingAdvance" ? "Advance" : session.PaymentPurpose,
                    PaymentAmount = session.Amount,
                    session.CurrencyCode,
                    ReceiptNumber = receiptNumber,
                    command.GatewayPaymentId,
                    command.PaidOnUtc,
                    Remarks = "Verified online payment gateway webhook.",
                    command.ActorId
                },
                transaction,
                cancellationToken: cancellationToken));

            var paidAmount = await connection.ExecuteScalarAsync<decimal>(new CommandDefinition(
                """
                SELECT ISNULL(SUM(PaymentAmount), 0)
                FROM dbo.BookingPayments WITH (HOLDLOCK)
                WHERE BookingId = @BookingId AND PaymentDirection = 'In' AND PaymentStatus = 'Success';
                """,
                new { session.BookingId },
                transaction,
                cancellationToken: cancellationToken));
            var balance = Math.Max(0m, session.GrandTotalAmount - paidAmount);
            var paymentStatus = paidAmount <= 0 ? "Unpaid" : paidAmount < session.GrandTotalAmount ? "PartiallyPaid" : "Paid";
            var bookingStatus = session.BookingStatus is "Hold" or "PendingPayment" ? "Confirmed" : session.BookingStatus;

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.Bookings
                SET PaidAmount = @PaidAmount,
                    AmountPaid = @PaidAmount,
                    BalanceAmount = @BalanceAmount,
                    PaymentStatus = @PaymentStatus,
                    BookingStatus = @BookingStatus,
                    ConfirmedOnUtc = CASE WHEN @BookingStatus = 'Confirmed' THEN COALESCE(ConfirmedOnUtc, SYSUTCDATETIME()) ELSE ConfirmedOnUtc END,
                    ModifiedBy = @ActorId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE BookingId = @BookingId;
                """,
                new
                {
                    session.BookingId,
                    PaidAmount = paidAmount,
                    BalanceAmount = balance,
                    PaymentStatus = paymentStatus,
                    BookingStatus = bookingStatus,
                    command.ActorId
                },
                transaction,
                cancellationToken: cancellationToken));

            if (!session.BookingStatus.Equals(bookingStatus, StringComparison.OrdinalIgnoreCase))
            {
                await InsertStatusHistoryAsync(connection, transaction, session.BookingId, session.BookingStatus, bookingStatus, command.ActorId, "PaymentVerified", cancellationToken);
            }

            await MarkSessionPaidAsync(connection, transaction, session.PaymentSessionId, command, cancellationToken);
            if (command.PaymentGatewayEventId.HasValue)
            {
                await MarkEventAsync(connection, transaction, command.PaymentGatewayEventId.Value, "Processed", null, cancellationToken);
            }

            transaction.Commit();
            return new PaymentSuccessProcessingResult
            {
                PaymentSessionId = session.PaymentSessionId,
                BookingId = session.BookingId,
                BookingNumber = session.BookingNumber,
                BookingPaymentId = bookingPaymentId,
                ReceiptNumber = receiptNumber,
                BookingStatus = bookingStatus,
                PaymentStatus = paymentStatus
            };
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task MarkPaymentFailedAsync(MarkGatewayPaymentFailedCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.PaymentSessions
                SET PaymentSessionStatus = 'Failed',
                    GatewayPaymentId = COALESCE(@GatewayPaymentId, GatewayPaymentId),
                    FailedOnUtc = SYSUTCDATETIME(),
                    FailureCode = @FailureCode,
                    FailureReason = @FailureReason,
                    ModifiedBy = @ActorId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE PaymentSessionId = @PaymentSessionId AND PaymentSessionStatus <> 'Paid';
                """,
                command,
                transaction,
                cancellationToken: cancellationToken));

            if (command.PaymentGatewayEventId.HasValue)
            {
                await MarkEventAsync(connection, transaction, command.PaymentGatewayEventId.Value, "Processed", command.FailureReason, cancellationToken);
            }

            transaction.Commit();
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<int> ExpirePaymentHoldsAsync(DateTime utcNow, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var bookings = (await connection.QueryAsync<ExpiredBookingSqlRow>(new CommandDefinition(
                """
                SELECT b.BookingId, b.BookingStatus
                FROM dbo.Bookings b WITH (UPDLOCK, HOLDLOCK)
                WHERE b.BookingStatus IN ('Hold','PendingPayment')
                  AND b.HoldExpiresOnUtc IS NOT NULL
                  AND b.HoldExpiresOnUtc <= @UtcNow
                  AND NOT EXISTS (
                      SELECT 1 FROM dbo.PaymentSessions ps
                      WHERE ps.BookingId = b.BookingId AND ps.PaymentSessionStatus = 'Paid'
                  );
                """,
                new { UtcNow = utcNow },
                transaction,
                cancellationToken: cancellationToken))).ToList();

            foreach (var booking in bookings)
            {
                await InsertStatusHistoryAsync(connection, transaction, booking.BookingId, booking.BookingStatus, "Expired", actorId, "BookingPaymentHoldExpired", cancellationToken);
            }

            if (bookings.Count == 0)
            {
                transaction.Commit();
                return 0;
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE ps
                SET PaymentSessionStatus = 'Expired',
                    ModifiedBy = @ActorId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                FROM dbo.PaymentSessions ps
                INNER JOIN dbo.Bookings b ON b.BookingId = ps.BookingId
                WHERE b.BookingStatus IN ('Hold','PendingPayment')
                  AND b.HoldExpiresOnUtc IS NOT NULL
                  AND b.HoldExpiresOnUtc <= @UtcNow
                  AND ps.PaymentSessionStatus IN ('Created','Initiated','Authorized','Failed');

                ;WITH ReleaseLines AS
                (
                    SELECT
                        b.HotelId,
                        brl.RoomTypeId,
                        b.CheckInDate,
                        b.CheckoutDate,
                        SUM(COALESCE(NULLIF(brl.NumberOfRooms, 0), NULLIF(brl.Rooms, 0), 1)) AS NumberOfRooms
                    FROM dbo.Bookings b
                    INNER JOIN dbo.BookingRoomLines brl ON brl.BookingId = b.BookingId
                    WHERE b.BookingId IN @BookingIds
                      AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
                    GROUP BY b.HotelId, brl.RoomTypeId, b.CheckInDate, b.CheckoutDate
                )
                UPDATE ri
                SET BookedRooms = CASE
                        WHEN ri.BookedRooms >= rl.NumberOfRooms THEN ri.BookedRooms - rl.NumberOfRooms
                        ELSE 0
                    END
                FROM dbo.RoomInventories ri WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN ReleaseLines rl
                    ON rl.HotelId = ri.HotelId
                   AND rl.RoomTypeId = ri.RoomTypeId
                   AND ri.InventoryDate >= rl.CheckInDate
                   AND ri.InventoryDate < rl.CheckoutDate;

                UPDATE b
                SET BookingStatus = 'Expired',
                    PaymentStatus = CASE WHEN ISNULL(PaidAmount, 0) > 0 THEN PaymentStatus ELSE 'Failed' END,
                    ModifiedBy = @ActorId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                FROM dbo.Bookings b
                WHERE b.BookingId IN @BookingIds;

                IF OBJECT_ID(N'dbo.NotificationQueue', N'U') IS NOT NULL
                BEGIN
                    INSERT INTO dbo.NotificationQueue
                        (HotelId, EventCode, Channel, RecipientType, RecipientName, RecipientAddress,
                         Subject, Body, RelatedEntityType, RelatedEntityId, Priority, QueueStatus,
                         ScheduledOnUtc, IdempotencyKey, CreatedBy)
                    SELECT
                        b.HotelId,
                        N'BOOKING_HOLD_EXPIRED',
                        N'Email',
                        N'Guest',
                        NULLIF(LTRIM(RTRIM(COALESCE(CONCAT(pg.FirstName, N' ', pg.LastName), CONCAT(c.FirstName, N' ', c.LastName), N'Guest'))), N''),
                        COALESCE(pg.Email, c.Email),
                        CONCAT(N'Booking ', ISNULL(b.BookingNumber, N''), N' hold expired'),
                        N'Your online payment hold expired before payment verification was completed. Please start a new booking to reserve inventory again.',
                        N'Booking',
                        b.BookingId,
                        N'Normal',
                        N'Pending',
                        SYSUTCDATETIME(),
                        CONCAT(N'booking-hold-expired:', CONVERT(nvarchar(36), b.BookingId)),
                        @ActorId
                    FROM dbo.Bookings b
                    LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
                    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
                    WHERE b.BookingId IN @BookingIds
                      AND COALESCE(pg.Email, c.Email) IS NOT NULL
                      AND NOT EXISTS (
                          SELECT 1
                          FROM dbo.NotificationQueue nq
                          WHERE nq.IdempotencyKey = CONCAT(N'booking-hold-expired:', CONVERT(nvarchar(36), b.BookingId))
                      );
                END
                """,
                new { UtcNow = utcNow, ActorId = actorId, BookingIds = bookings.Select(x => x.BookingId).ToArray() },
                transaction,
                cancellationToken: cancellationToken));

            transaction.Commit();
            return bookings.Count;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<GatewayRefundCandidateRecord?> GetRefundCandidateAsync(Guid bookingId, Guid? paymentSessionId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<GatewayRefundCandidateRecord>(new CommandDefinition(
            """
            SELECT TOP 1
                b.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                b.HotelId,
                ISNULL(b.PaymentStatus, 'Unpaid') AS PaymentStatus,
                ISNULL(b.RefundDueAmount, 0) AS RefundDueAmount,
                ISNULL(b.CurrencyCode, ps.CurrencyCode) AS CurrencyCode,
                ps.PaymentSessionId,
                ps.ProviderId,
                p.ProviderCode,
                p.ProviderName,
                ps.GatewayPaymentId,
                s.ApiKeyReference,
                s.SecretReference,
                COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
                COALESCE(b.GrandTotalAmount, b.TotalAmount, 0) AS GrandTotalAmount
            FROM dbo.PaymentSessions ps
            INNER JOIN dbo.Bookings b ON b.BookingId = ps.BookingId
            INNER JOIN dbo.PaymentGatewayProviders p ON p.Id = ps.ProviderId
            INNER JOIN dbo.PaymentGatewaySettings s ON s.Id = ps.PaymentGatewaySettingId
            WHERE ps.BookingId = @BookingId
              AND ps.PaymentSessionStatus = 'Paid'
              AND ps.GatewayPaymentId IS NOT NULL
              AND (@PaymentSessionId IS NULL OR ps.PaymentSessionId = @PaymentSessionId)
            ORDER BY ps.CapturedOnUtc DESC, ps.CreatedOnUtc DESC;
            """,
            new { BookingId = bookingId, PaymentSessionId = paymentSessionId },
            cancellationToken: cancellationToken));
    }

    public async Task<PaymentGatewayRefundRecord> CreateGatewayRefundAsync(CreateGatewayRefundCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.PaymentGatewayRefunds
                (PaymentGatewayRefundId, HotelId, BookingId, PaymentSessionId, ProviderId, GatewayPaymentId,
                 RefundAmount, RefundAmountInSubUnits, CurrencyCode, RefundReason, RefundStatus, ProviderRequestJson, RequestedBy)
            VALUES
                (@PaymentGatewayRefundId, @HotelId, @BookingId, @PaymentSessionId, @ProviderId, @GatewayPaymentId,
                 @RefundAmount, @RefundAmountInSubUnits, @CurrencyCode, @RefundReason, 'Requested', @ProviderRequestJson, @RequestedBy);
            """,
            command,
            cancellationToken: cancellationToken));

        return (await GetGatewayRefundAsync(command.PaymentGatewayRefundId, cancellationToken))!;
    }

    public async Task<PaymentGatewayRefundRecord> CompleteGatewayRefundAsync(CompleteGatewayRefundCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var refund = await connection.QuerySingleOrDefaultAsync<GatewayRefundSqlRow>(new CommandDefinition(
                """
                SELECT
                    r.PaymentGatewayRefundId, r.HotelId, r.BookingId, ISNULL(b.BookingNumber, '') AS BookingNumber,
                    r.PaymentSessionId, r.BookingPaymentId, r.ProviderId, p.ProviderCode, p.ProviderName,
                    r.GatewayPaymentId, r.GatewayRefundId, r.RefundAmount, r.RefundAmountInSubUnits,
                    r.CurrencyCode, r.RefundReason, r.RefundStatus, r.RequestedOnUtc,
                    ISNULL(b.PaymentStatus, 'Unpaid') AS PaymentStatus,
                    ISNULL(b.RefundDueAmount, 0) AS RefundDueAmount
                FROM dbo.PaymentGatewayRefunds r WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN dbo.Bookings b WITH (UPDLOCK, HOLDLOCK) ON b.BookingId = r.BookingId
                INNER JOIN dbo.PaymentGatewayProviders p ON p.Id = r.ProviderId
                WHERE r.PaymentGatewayRefundId = @PaymentGatewayRefundId;
                """,
                command,
                transaction,
                cancellationToken: cancellationToken)) ?? throw new InvalidOperationException("Payment gateway refund was not found.");

            var normalizedStatus = NormalizeRefundStatus(command.RefundStatus);
            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.PaymentGatewayRefunds
                SET GatewayRefundId = COALESCE(@GatewayRefundId, GatewayRefundId),
                    RefundStatus = @RefundStatus,
                    ProviderResponseJson = COALESCE(@ProviderResponseJson, ProviderResponseJson),
                    ProcessedOnUtc = CASE WHEN @RefundStatus = 'Processed' THEN COALESCE(ProcessedOnUtc, SYSUTCDATETIME()) ELSE ProcessedOnUtc END,
                    FailedOnUtc = CASE WHEN @RefundStatus = 'Failed' THEN COALESCE(FailedOnUtc, SYSUTCDATETIME()) ELSE FailedOnUtc END,
                    FailureReason = @FailureReason
                WHERE PaymentGatewayRefundId = @PaymentGatewayRefundId;
                """,
                new
                {
                    command.PaymentGatewayRefundId,
                    command.GatewayRefundId,
                    RefundStatus = normalizedStatus,
                    command.ProviderResponseJson,
                    command.FailureReason
                },
                transaction,
                cancellationToken: cancellationToken));

            if (normalizedStatus == "Processed" && refund.BookingPaymentId is null)
            {
                var gatewayRefundId = string.IsNullOrWhiteSpace(command.GatewayRefundId)
                    ? refund.PaymentGatewayRefundId.ToString()
                    : command.GatewayRefundId.Trim();
                var duplicate = await connection.QuerySingleOrDefaultAsync<DuplicatePaymentSqlRow>(new CommandDefinition(
                    """
                    SELECT TOP 1 COALESCE(Id, BookingPaymentId) AS PaymentId, ReceiptNumber
                    FROM dbo.BookingPayments WITH (UPDLOCK, HOLDLOCK)
                    WHERE BookingId = @BookingId
                      AND PaymentDirection = 'Out'
                      AND (GatewayTransactionId = @GatewayRefundId OR TransactionReference = @GatewayRefundId);
                    """,
                    new { refund.BookingId, GatewayRefundId = gatewayRefundId },
                    transaction,
                    cancellationToken: cancellationToken));

                var bookingPaymentId = duplicate?.PaymentId ?? Guid.NewGuid();
                var receiptNumber = duplicate?.ReceiptNumber ?? await GenerateReceiptNumberAsync(connection, transaction, refund.HotelId, cancellationToken);
                if (duplicate is null)
                {
                    var paymentMethodId = await PaymentGatewayMethodIdAsync(connection, transaction, cancellationToken);
                    var paymentStatus = normalizedStatus == "Processed" ? "Success" : "Pending";
                    var paidOnUtc = normalizedStatus == "Processed" ? DateTime.UtcNow : (DateTime?)null;

                    await connection.ExecuteAsync(new CommandDefinition(
                        """
                        INSERT INTO dbo.BookingPayments
                            (Id, BookingPaymentId, BookingId, HotelId, PaymentMethodId, PaymentType, PaymentDirection, PaymentAmount, Amount,
                             CurrencyCode, PaymentStatus, PaymentMode, ReceiptNumber, TransactionReference, GatewayTransactionId, PaidOnUtc, Remarks, CreatedBy)
                        VALUES
                            (@BookingPaymentId, @BookingPaymentId, @BookingId, @HotelId, @PaymentMethodId, 'Refund', 'Out', @RefundAmount, @RefundAmount,
                             @CurrencyCode, @PaymentStatus, 'PaymentGateway', @ReceiptNumber, @GatewayRefundId, @GatewayRefundId, @PaidOnUtc, @Remarks, @ActorId);
                        """,
                        new
                        {
                            BookingPaymentId = bookingPaymentId,
                            refund.BookingId,
                            refund.HotelId,
                            PaymentMethodId = paymentMethodId,
                            refund.RefundAmount,
                            refund.CurrencyCode,
                            PaymentStatus = paymentStatus,
                            ReceiptNumber = receiptNumber,
                            GatewayRefundId = gatewayRefundId,
                            PaidOnUtc = paidOnUtc,
                            Remarks = refund.RefundReason,
                            command.ActorId
                        },
                        transaction,
                        cancellationToken: cancellationToken));
                }

                var refundDue = Math.Max(0m, refund.RefundDueAmount - refund.RefundAmount);
                var paymentStatusAfterRefund = refundDue <= 0 ? "Refunded" : "RefundDue";
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE dbo.PaymentGatewayRefunds
                    SET BookingPaymentId = @BookingPaymentId
                    WHERE PaymentGatewayRefundId = @PaymentGatewayRefundId;

                    UPDATE dbo.Bookings
                    SET RefundDueAmount = @RefundDueAmount,
                        PaymentStatus = @PaymentStatus,
                        ModifiedBy = @ActorId,
                        ModifiedOnUtc = SYSUTCDATETIME()
                    WHERE BookingId = @BookingId;
                    """,
                    new
                    {
                        command.PaymentGatewayRefundId,
                        BookingPaymentId = bookingPaymentId,
                        refund.BookingId,
                        RefundDueAmount = refundDue,
                        PaymentStatus = paymentStatusAfterRefund,
                        command.ActorId
                    },
                    transaction,
                    cancellationToken: cancellationToken));

                if (!refund.PaymentStatus.Equals(paymentStatusAfterRefund, StringComparison.OrdinalIgnoreCase))
                {
                    await InsertStatusHistoryAsync(connection, transaction, refund.BookingId, refund.PaymentStatus, paymentStatusAfterRefund, command.ActorId, "GatewayRefundProcessed", cancellationToken);
                }
            }

            if (command.PaymentGatewayEventId.HasValue)
            {
                await MarkEventAsync(connection, transaction, command.PaymentGatewayEventId.Value, "Processed", command.FailureReason, cancellationToken);
            }

            transaction.Commit();
            return (await GetGatewayRefundAsync(command.PaymentGatewayRefundId, cancellationToken))!;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<PaymentGatewayRefundRecord?> GetGatewayRefundAsync(Guid paymentGatewayRefundId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<PaymentGatewayRefundRecord>(new CommandDefinition(
            GatewayRefundSelect() + " WHERE r.PaymentGatewayRefundId = @PaymentGatewayRefundId;",
            new { PaymentGatewayRefundId = paymentGatewayRefundId },
            cancellationToken: cancellationToken));
    }

    public async Task<PaymentGatewayRefundRecord?> GetGatewayRefundByGatewayRefundIdAsync(int providerId, string gatewayRefundId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<PaymentGatewayRefundRecord>(new CommandDefinition(
            GatewayRefundSelect() + " WHERE r.ProviderId = @ProviderId AND r.GatewayRefundId = @GatewayRefundId;",
            new { ProviderId = providerId, GatewayRefundId = gatewayRefundId },
            cancellationToken: cancellationToken));
    }

    private async Task<PaymentGatewaySettingRecord?> GetSettingByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<PaymentGatewaySettingRecord>(new CommandDefinition(
            SettingsSelect() + " WHERE s.Id = @Id;",
            new { Id = id },
            cancellationToken: cancellationToken));
    }

    private static async Task MarkSessionPaidAsync(IDbConnection connection, IDbTransaction transaction, Guid paymentSessionId, ProcessGatewayPaymentSuccessCommand command, CancellationToken cancellationToken) =>
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.PaymentSessions
            SET PaymentSessionStatus = 'Paid',
                GatewayPaymentId = @GatewayPaymentId,
                GatewaySignature = COALESCE(@GatewaySignature, GatewaySignature),
                CapturedOnUtc = COALESCE(CapturedOnUtc, @PaidOnUtc),
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE PaymentSessionId = @PaymentSessionId;
            """,
            new { PaymentSessionId = paymentSessionId, command.GatewayPaymentId, command.GatewaySignature, command.PaidOnUtc, command.ActorId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task MarkEventAsync(IDbConnection connection, IDbTransaction transaction, Guid eventId, string status, string? error, CancellationToken cancellationToken) =>
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.PaymentGatewayEvents
            SET ProcessingStatus = @Status,
                ProcessedOnUtc = SYSUTCDATETIME(),
                ErrorMessage = @Error
            WHERE PaymentGatewayEventId = @EventId;
            """,
            new { EventId = eventId, Status = status, Error = error },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task InsertStatusHistoryAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, string oldStatus, string newStatus, Guid actorId, string reason, CancellationToken cancellationToken)
    {
        var availableColumns = await TableColumnsAsync(connection, "BookingStatusHistories", cancellationToken, transaction);
        if (availableColumns.Count == 0) return;

        var columns = new List<string>();
        var values = new List<string>();
        AddInsert(availableColumns, columns, values, "BookingStatusHistoryId", "NEWID()");
        AddInsert(availableColumns, columns, values, "Id", "NEWID()");
        AddInsert(availableColumns, columns, values, "BookingId", "@BookingId");
        AddInsert(availableColumns, columns, values, "FromStatus", "@FromStatus");
        AddInsert(availableColumns, columns, values, "ToStatus", "@ToStatus");
        AddInsert(availableColumns, columns, values, "Reason", "@Reason");
        AddInsert(availableColumns, columns, values, "Remarks", "@Reason");
        AddInsert(availableColumns, columns, values, "ChangedBy", "@ActorId");
        AddInsert(availableColumns, columns, values, "ChangedOnUtc", "SYSUTCDATETIME()");
        AddInsert(availableColumns, columns, values, "SourceAction", "@Reason");

        if (!columns.Contains("BookingId", StringComparer.OrdinalIgnoreCase) ||
            !columns.Contains("ToStatus", StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        var sql = $"INSERT INTO dbo.BookingStatusHistories ({string.Join(", ", columns)}) VALUES ({string.Join(", ", values)});";
        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { BookingId = bookingId, FromStatus = oldStatus, ToStatus = newStatus, Reason = reason, ActorId = actorId },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task<HashSet<string>> TableColumnsAsync(IDbConnection connection, string tableName, CancellationToken cancellationToken, IDbTransaction? transaction = null)
    {
        var rows = await connection.QueryAsync<string>(new CommandDefinition(
            """
            SELECT COLUMN_NAME
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = 'dbo'
              AND TABLE_NAME = @TableName;
            """,
            new { TableName = tableName },
            transaction,
            cancellationToken: cancellationToken));
        return new HashSet<string>(rows, StringComparer.OrdinalIgnoreCase);
    }

    private static void AddInsert(HashSet<string> availableColumns, List<string> insertColumns, List<string> values, string column, string value)
    {
        if (!availableColumns.Contains(column)) return;
        insertColumns.Add(column);
        values.Add(value);
    }

    private static async Task<int?> PaymentGatewayMethodIdAsync(IDbConnection connection, IDbTransaction transaction, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<int?>(new CommandDefinition(
            """
            SELECT TOP 1 Id
            FROM dbo.PaymentMethods
            WHERE ISNULL(IsDeleted, 0) = 0
              AND ISNULL(Status, 'Active') = 'Active'
              AND (PaymentMethodCode IN ('PAYMENT_GATEWAY','GATEWAY','ONLINE') OR PaymentMethodName LIKE '%Gateway%')
            ORDER BY DisplayOrder, Id;
            """,
            transaction: transaction,
            cancellationToken: cancellationToken));

    private static async Task<string> GenerateReceiptNumberAsync(IDbConnection connection, IDbTransaction transaction, Guid hotelId, CancellationToken cancellationToken)
    {
        var row = await connection.QuerySingleOrDefaultAsync<SequenceSqlRow>(new CommandDefinition(
            """
            SELECT TOP 1 Id,
                   ISNULL(Prefix, 'RCT') AS Prefix,
                   ISNULL(CurrentNumber, 0) + 1 AS NextNumber,
                   ISNULL(NumberLength, 6) AS NumberLength
            FROM dbo.HotelNumberSequences WITH (UPDLOCK, HOLDLOCK)
            WHERE HotelId = @HotelId AND SequenceType = 'Receipt' AND Status = 'Active'
            ORDER BY CreatedOnUtc DESC;
            """,
            new { HotelId = hotelId },
            transaction,
            cancellationToken: cancellationToken));

        if (row is null)
        {
            return $"RCT-{DateTime.UtcNow:yyyy}-{DateTime.UtcNow:MMddHHmmssfff}";
        }

        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE dbo.HotelNumberSequences SET CurrentNumber = @NextNumber, ModifiedOnUtc = SYSUTCDATETIME() WHERE Id = @Id;",
            new { row.Id, row.NextNumber },
            transaction,
            cancellationToken: cancellationToken));
        return $"{row.Prefix}-{DateTime.UtcNow:yyyy}-{row.NextNumber.ToString().PadLeft(row.NumberLength, '0')}";
    }

    private static string SettingsSelect() =>
        """
        SELECT s.Id, s.HotelId, s.ProviderId, p.ProviderCode, p.ProviderName, s.Environment, s.MerchantId,
               s.ApiKeyReference, s.SecretReference, s.WebhookSecretReference, s.WebhookUrl,
               s.SuccessRedirectUrl, s.FailureRedirectUrl, s.IsDefault, s.IsEnabled, s.Status,
               s.CreatedOnUtc, s.ModifiedOnUtc
        FROM dbo.PaymentGatewaySettings s
        INNER JOIN dbo.PaymentGatewayProviders p ON p.Id = s.ProviderId
        """;

    private static string PaymentSessionSelect() =>
        """
        SELECT ps.PaymentSessionId, ps.HotelId, ps.BookingId, ISNULL(b.BookingNumber, '') AS BookingNumber,
               ps.PaymentGatewaySettingId, ps.ProviderId, p.ProviderCode, p.ProviderName, ps.SessionNumber,
               ps.GatewayOrderId, ps.GatewayPaymentId, ps.GatewaySignature, ps.Amount, ps.AmountInSubUnits,
               ps.CurrencyCode, ps.PaymentPurpose, ps.PaymentSessionStatus, ps.CustomerName, ps.CustomerEmail,
               ps.CustomerMobile, ps.ReturnUrl, ps.CancelUrl, ps.ExpiresOnUtc, ps.InitiatedOnUtc, ps.CreatedOnUtc,
               s.ApiKeyReference, s.SecretReference, s.WebhookSecretReference, ps.FailureCode, ps.FailureReason
        FROM dbo.PaymentSessions ps
        INNER JOIN dbo.Bookings b ON b.BookingId = ps.BookingId
        INNER JOIN dbo.PaymentGatewayProviders p ON p.Id = ps.ProviderId
        INNER JOIN dbo.PaymentGatewaySettings s ON s.Id = ps.PaymentGatewaySettingId
        """;

    private static string GatewayEventSelect() =>
        """
        SELECT e.PaymentGatewayEventId, e.HotelId, e.ProviderId, p.ProviderCode, p.ProviderName, e.EventId,
               e.EventType, e.GatewayOrderId, e.GatewayPaymentId, e.PaymentSessionId, e.BookingId,
               b.BookingNumber, e.RawPayload, e.HeadersJson, e.SignatureHeader, e.IsSignatureVerified,
               e.ProcessingStatus, e.ProcessedOnUtc, e.ErrorMessage, e.ReceivedOnUtc
        FROM dbo.PaymentGatewayEvents e
        INNER JOIN dbo.PaymentGatewayProviders p ON p.Id = e.ProviderId
        LEFT JOIN dbo.Bookings b ON b.BookingId = e.BookingId
        """;

    private static string GatewayRefundSelect() =>
        """
        SELECT r.PaymentGatewayRefundId, r.HotelId, r.BookingId, ISNULL(b.BookingNumber, '') AS BookingNumber,
               r.PaymentSessionId, r.BookingPaymentId, r.ProviderId, p.ProviderCode, p.ProviderName,
               r.GatewayPaymentId, r.GatewayRefundId, r.RefundAmount, r.RefundAmountInSubUnits,
               r.CurrencyCode, r.RefundReason, r.RefundStatus, r.RequestedOnUtc, r.ProcessedOnUtc,
               r.FailedOnUtc, r.FailureReason, bp.ReceiptNumber AS RefundReceiptNumber,
               ISNULL(b.RefundDueAmount, 0) AS RefundDueAmount, ISNULL(b.PaymentStatus, '') AS PaymentStatus
        FROM dbo.PaymentGatewayRefunds r
        INNER JOIN dbo.Bookings b ON b.BookingId = r.BookingId
        INNER JOIN dbo.PaymentGatewayProviders p ON p.Id = r.ProviderId
        LEFT JOIN dbo.BookingPayments bp ON bp.Id = r.BookingPaymentId OR bp.BookingPaymentId = r.BookingPaymentId
        """;

    private static string BuildSessionWhere(PaymentSessionListQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.HotelId.HasValue) { where.Append(" AND ps.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (!string.IsNullOrWhiteSpace(query.ProviderCode)) { where.Append(" AND p.ProviderCode = @ProviderCode"); parameters.Add("ProviderCode", query.ProviderCode); }
        if (!string.IsNullOrWhiteSpace(query.PaymentSessionStatus)) { where.Append(" AND ps.PaymentSessionStatus = @PaymentSessionStatus"); parameters.Add("PaymentSessionStatus", query.PaymentSessionStatus); }
        if (!string.IsNullOrWhiteSpace(query.BookingNumber)) { where.Append(" AND b.BookingNumber LIKE @BookingNumber"); parameters.Add("BookingNumber", $"%{query.BookingNumber}%"); }
        if (!string.IsNullOrWhiteSpace(query.GatewayOrderId)) { where.Append(" AND ps.GatewayOrderId LIKE @GatewayOrderId"); parameters.Add("GatewayOrderId", $"%{query.GatewayOrderId}%"); }
        if (!string.IsNullOrWhiteSpace(query.GatewayPaymentId)) { where.Append(" AND ps.GatewayPaymentId LIKE @GatewayPaymentId"); parameters.Add("GatewayPaymentId", $"%{query.GatewayPaymentId}%"); }
        if (!string.IsNullOrWhiteSpace(query.CustomerMobile)) { where.Append(" AND ps.CustomerMobile LIKE @CustomerMobile"); parameters.Add("CustomerMobile", $"%{query.CustomerMobile}%"); }
        if (query.DateFrom.HasValue) { where.Append(" AND CONVERT(date, ps.CreatedOnUtc) >= @DateFrom"); parameters.Add("DateFrom", query.DateFrom.Value); }
        if (query.DateTo.HasValue) { where.Append(" AND CONVERT(date, ps.CreatedOnUtc) <= @DateTo"); parameters.Add("DateTo", query.DateTo.Value); }
        return where.ToString();
    }

    private static string BuildEventWhere(PaymentGatewayEventListQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.HotelId.HasValue) { where.Append(" AND e.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (!string.IsNullOrWhiteSpace(query.ProviderCode)) { where.Append(" AND p.ProviderCode = @ProviderCode"); parameters.Add("ProviderCode", query.ProviderCode); }
        if (!string.IsNullOrWhiteSpace(query.EventType)) { where.Append(" AND e.EventType = @EventType"); parameters.Add("EventType", query.EventType); }
        if (!string.IsNullOrWhiteSpace(query.ProcessingStatus)) { where.Append(" AND e.ProcessingStatus = @ProcessingStatus"); parameters.Add("ProcessingStatus", query.ProcessingStatus); }
        if (!string.IsNullOrWhiteSpace(query.GatewayOrderId)) { where.Append(" AND e.GatewayOrderId LIKE @GatewayOrderId"); parameters.Add("GatewayOrderId", $"%{query.GatewayOrderId}%"); }
        if (!string.IsNullOrWhiteSpace(query.GatewayPaymentId)) { where.Append(" AND e.GatewayPaymentId LIKE @GatewayPaymentId"); parameters.Add("GatewayPaymentId", $"%{query.GatewayPaymentId}%"); }
        if (!string.IsNullOrWhiteSpace(query.BookingNumber)) { where.Append(" AND b.BookingNumber LIKE @BookingNumber"); parameters.Add("BookingNumber", $"%{query.BookingNumber}%"); }
        if (query.DateFrom.HasValue) { where.Append(" AND CONVERT(date, e.ReceivedOnUtc) >= @DateFrom"); parameters.Add("DateFrom", query.DateFrom.Value); }
        if (query.DateTo.HasValue) { where.Append(" AND CONVERT(date, e.ReceivedOnUtc) <= @DateTo"); parameters.Add("DateTo", query.DateTo.Value); }
        return where.ToString();
    }

    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;
    private static string NormalizeRefundStatus(string status) =>
        status.Equals("Processed", StringComparison.OrdinalIgnoreCase) ? "Processed" :
        status.Equals("Failed", StringComparison.OrdinalIgnoreCase) ? "Failed" :
        status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase) ? "Cancelled" :
        "Processing";

    private static void RollbackQuietly(IDbTransaction transaction)
    {
        try { transaction.Rollback(); }
        catch { }
    }

    private sealed class PaymentSuccessSqlRow
    {
        public Guid PaymentSessionId { get; set; }
        public Guid BookingId { get; set; }
        public Guid HotelId { get; set; }
        public decimal Amount { get; set; }
        public long AmountInSubUnits { get; set; }
        public string CurrencyCode { get; set; } = "INR";
        public string PaymentPurpose { get; set; } = string.Empty;
        public string PaymentSessionStatus { get; set; } = string.Empty;
        public string BookingNumber { get; set; } = string.Empty;
        public string BookingStatus { get; set; } = string.Empty;
        public string BookingPaymentStatus { get; set; } = string.Empty;
        public decimal GrandTotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal BalanceAmount { get; set; }
    }

    private sealed class DuplicatePaymentSqlRow
    {
        public Guid PaymentId { get; set; }
        public string? ReceiptNumber { get; set; }
    }

    private sealed class SequenceSqlRow
    {
        public Guid Id { get; set; }
        public string Prefix { get; set; } = string.Empty;
        public int NextNumber { get; set; }
        public int NumberLength { get; set; }
    }

    private sealed class ExpiredBookingSqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingStatus { get; set; } = string.Empty;
    }

    private sealed class GatewayRefundSqlRow
    {
        public Guid PaymentGatewayRefundId { get; set; }
        public Guid HotelId { get; set; }
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public Guid? PaymentSessionId { get; set; }
        public Guid? BookingPaymentId { get; set; }
        public int ProviderId { get; set; }
        public string ProviderCode { get; set; } = string.Empty;
        public string ProviderName { get; set; } = string.Empty;
        public string GatewayPaymentId { get; set; } = string.Empty;
        public string? GatewayRefundId { get; set; }
        public decimal RefundAmount { get; set; }
        public long RefundAmountInSubUnits { get; set; }
        public string CurrencyCode { get; set; } = "INR";
        public string? RefundReason { get; set; }
        public string RefundStatus { get; set; } = string.Empty;
        public DateTime RequestedOnUtc { get; set; }
        public decimal RefundDueAmount { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
    }
}
