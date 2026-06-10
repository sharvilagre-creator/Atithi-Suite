using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;
using Polly;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class NewReservationRepository : INewReservationRepository
{
    private readonly IDbConnectionFactory _db;
    private readonly IAsyncPolicy _retry;

    public NewReservationRepository(IDbConnectionFactory db, IAsyncPolicy retry)
    {
        _db = db;
        _retry = retry;
    }

    public async Task<NewReservationCreateResult> CreateAsync(NewReservationCreateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = BuildCreateParameters(command);

        try
        {
            await _retry.ExecuteAsync(async ct =>
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    "dbo.sp_CreateBooking",
                    parameters,
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: ct));
            }, cancellationToken);
        }
        catch (SqlException ex) when (ex.Number is >= 51000 and <= 51099)
        {
            throw new NewReservationRepositoryException(SafeSqlMessage(ex), isConflict: true, ex);
        }
        catch (SqlException ex)
        {
            throw new NewReservationRepositoryException("Reservation could not be created.", innerException: ex);
        }

        var bookingId = parameters.Get<Guid?>("@CreatedBookingId") ?? command.BookingId;
        var bookingNumber = parameters.Get<string?>("@BookingNumber") ?? string.Empty;
        var customerId = parameters.Get<Guid?>("@CustomerIdOut") ?? command.Customer.CustomerId ?? Guid.Empty;
        var primaryGuestId = parameters.Get<Guid?>("@PrimaryGuestIdOut");
        var bookingStatus = parameters.Get<string?>("@BookingStatusOut") ?? DeriveBookingStatus(command);
        var paidAmount = parameters.Get<decimal?>("@PaidAmountOut") ?? (command.Payment?.PaymentAmount == 0 ? command.Payment?.Amount ?? 0m : command.Payment?.PaymentAmount ?? 0m);
        var balanceAmount = parameters.Get<decimal?>("@BalanceAmountOut") ?? Math.Max(0m, command.Amounts.GrandTotalAmount - paidAmount);
        var paymentStatus = parameters.Get<string?>("@PaymentStatusOut") ?? DeriveBookingPaymentStatus(paidAmount, command.Amounts.GrandTotalAmount);

        return new NewReservationCreateResult
        {
            BookingId = bookingId,
            BookingNumber = bookingNumber,
            HotelId = command.HotelId,
            CustomerId = customerId,
            PrimaryGuestId = primaryGuestId,
            BookingStatus = bookingStatus,
            PaymentStatus = paymentStatus,
            CheckInDate = command.CheckInDate,
            CheckoutDate = command.CheckoutDate,
            Amounts = command.Amounts,
            AmountPaid = paidAmount,
            PaidAmount = paidAmount,
            RefundDueAmount = 0m,
            HoldExpiresOnUtc = command.BookingAction.Equals("HoldBooking", StringComparison.OrdinalIgnoreCase) ? command.HoldExpiresOnUtc : null,
            RoomLines = command.RoomLines.Select(x => new NewReservationRoomLineResult
            {
                BookingRoomLineId = Guid.NewGuid(),
                Id = Guid.Empty,
                LineIndex = x.LineIndex,
                LineNumber = x.LineNumber,
                RoomTypeId = x.RoomTypeId,
                RatePlanId = x.RatePlanId,
                RoomId = x.RoomId,
                Rooms = x.Rooms,
                NumberOfRooms = x.NumberOfRooms,
                Adults = x.Adults,
                Children = x.Children,
                ExtraBeds = x.ExtraBeds,
                LineTotalAmount = x.LineTotalAmount
            }).ToList(),
            Guests = command.Guests.Select(x => new NewReservationGuestResult
            {
                GuestId = x.GuestId ?? Guid.NewGuid(),
                FirstName = x.FirstName,
                LastName = x.LastName,
                IsPrimary = x.IsPrimary,
                IsPrimaryGuest = x.IsPrimaryGuest || x.IsPrimary,
                RoomLineIndex = x.RoomLineIndex,
                RoomLineNumber = x.RoomLineNumber,
                Documents = x.Documents.Select(document => new NewReservationGuestDocumentResult
                {
                    Id = Guid.NewGuid(),
                    DocumentTypeId = document.DocumentTypeId,
                    MaskedDocumentNumber = MaskDocumentNumber(document.DocumentNumber),
                    Status = document.ExpiryDate.HasValue && document.ExpiryDate.Value < DateOnly.FromDateTime(DateTime.UtcNow) ? "Expired" : "Active"
                }).ToList()
            }).ToList(),
            Payments = command.Payment is null || (command.Payment.PaymentAmount == 0 && command.Payment.Amount == 0)
                ? Array.Empty<NewReservationPaymentResult>()
                :
                [
                    new NewReservationPaymentResult
                    {
                        BookingPaymentId = Guid.NewGuid(),
                        Id = Guid.Empty,
                        PaymentStatus = MapBookingPaymentStatus(command.Payment.PaymentStatus),
                        PaymentType = command.Payment.PaymentType,
                        PaymentMode = command.Payment.PaymentMode,
                        Amount = paidAmount,
                        PaymentAmount = paidAmount,
                        TransactionReference = command.Payment.TransactionReference
                    }
                ]
        };
    }

    public async Task<NewReservationConfirmResult?> ConfirmAsync(NewReservationConfirmCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var booking = await connection.QuerySingleOrDefaultAsync<ConfirmBookingRow>(new CommandDefinition(
                """
                SELECT
                    BookingId,
                    BookingNumber,
                    BookingStatus,
                    TotalAmount AS GrandTotalAmount,
                    ISNULL(AmountPaid, 0) AS AmountPaid
                FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
                WHERE BookingId = @BookingId
                """,
                new { command.BookingId },
                transaction,
                cancellationToken: cancellationToken));

            if (booking is null)
            {
                transaction.Rollback();
                return null;
            }

            if (!IsConfirmableStatus(booking.BookingStatus))
            {
                transaction.Rollback();
                throw new NewReservationRepositoryException("Booking cannot be confirmed from the current status.", isConflict: true);
            }

            var newAmountPaid = Math.Min(booking.GrandTotalAmount, booking.AmountPaid + command.AmountPaid);
            var balanceAmount = Math.Max(0m, booking.GrandTotalAmount - newAmountPaid);

            if (command.AmountPaid > 0)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    INSERT INTO dbo.BookingPayments
                        (BookingPaymentId, BookingId, PaymentMethodId, PaymentStatus, Amount, TransactionReference, PaidOnUtc, CreatedOnUtc)
                    VALUES
                        (NEWID(), @BookingId, @PaymentMethodId, @PaymentStatus, @AmountPaid, @TransactionReference, SYSUTCDATETIME(), SYSUTCDATETIME())
                    """,
                    command,
                    transaction,
                    cancellationToken: cancellationToken));
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.Bookings
                SET BookingStatus = 'Confirmed',
                    AmountPaid = @AmountPaid,
                    BalanceAmount = @BalanceAmount,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE BookingId = @BookingId
                """,
                new
                {
                    command.BookingId,
                    AmountPaid = newAmountPaid,
                    BalanceAmount = balanceAmount
                },
                transaction,
                cancellationToken: cancellationToken));

            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.BookingStatusHistories
                    (BookingStatusHistoryId, BookingId, FromStatus, ToStatus, ChangedOnUtc, ChangedBy, Remarks)
                VALUES
                    (NEWID(), @BookingId, @FromStatus, 'Confirmed', SYSUTCDATETIME(), @ActorUserId, @Remarks)
                """,
                new
                {
                    command.BookingId,
                    FromStatus = booking.BookingStatus,
                    command.ActorUserId,
                    command.Remarks
                },
                transaction,
                cancellationToken: cancellationToken));

            transaction.Commit();
            return new NewReservationConfirmResult
            {
                BookingId = command.BookingId,
                BookingNumber = booking.BookingNumber,
                BookingStatus = "Confirmed",
                PaymentStatus = DeriveBookingPaymentStatus(newAmountPaid, booking.GrandTotalAmount),
                AmountPaid = newAmountPaid,
                PaidAmount = newAmountPaid,
                BalanceAmount = balanceAmount
            };
        }
        catch (NewReservationRepositoryException)
        {
            throw;
        }
        catch (SqlException ex) when (ex.Number is >= 51000 and <= 51099)
        {
            RollbackQuietly(transaction);
            throw new NewReservationRepositoryException(SafeSqlMessage(ex), isConflict: true, ex);
        }
        catch (SqlException ex)
        {
            RollbackQuietly(transaction);
            throw new NewReservationRepositoryException("Reservation could not be confirmed.", innerException: ex);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    private static DynamicParameters BuildCreateParameters(NewReservationCreateCommand command)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@BookingId", command.BookingId);
        parameters.Add("@HotelId", command.HotelId);
        parameters.Add("@ActorUserId", command.ActorUserId);
        parameters.Add("@BookingType", command.BookingType);
        parameters.Add("@BookingSourceId", command.BookingSourceId);
        parameters.Add("@CorporateCustomerId", command.CorporateCustomerId);
        parameters.Add("@TravelAgentId", command.TravelAgentId);
        parameters.Add("@SourceReferenceNumber", command.SourceReferenceNumber);
        parameters.Add("@RoomTypeId", command.RoomTypeId);
        parameters.Add("@RatePlanId", command.RatePlanId);
        parameters.Add("@CheckIn", command.CheckInDate.ToDateTime(TimeOnly.MinValue));
        parameters.Add("@CheckOut", command.CheckoutDate.ToDateTime(TimeOnly.MinValue));
        parameters.Add("@ExpectedArrivalTime", command.ExpectedArrivalTime?.ToTimeSpan());
        parameters.Add("@Adults", command.Adults);
        parameters.Add("@Children", command.Children);
        parameters.Add("@Infants", command.Infants);
        parameters.Add("@Rooms", command.Rooms);
        parameters.Add("@TotalRooms", command.TotalRooms);
        parameters.Add("@ExtraBeds", command.ExtraBeds);
        parameters.Add("@QuoteId", command.QuoteId);
        parameters.Add("@AvailabilityOptionId", command.AvailabilityOptionId);
        parameters.Add("@PromoCodeId", command.PromoCodeId);
        parameters.Add("@PromoCode", command.PromoCode);
        parameters.Add("@CancellationPolicyId", command.CancellationPolicyId);
        parameters.Add("@NoShowPolicyId", command.NoShowPolicyId);
        parameters.Add("@PaymentOption", command.PaymentOption);
        parameters.Add("@SpecialRequests", command.SpecialRequests);
        parameters.Add("@SpecialRequest", command.SpecialRequest);
        parameters.Add("@Remarks", command.Remarks);
        parameters.Add("@BookingAction", command.BookingAction);
        parameters.Add("@ConfirmBooking", command.ConfirmBooking);
        parameters.Add("@SendEmail", command.SendEmail);
        parameters.Add("@SendSms", command.SendSms);
        parameters.Add("@SendWhatsApp", command.SendWhatsApp);
        parameters.Add("@HoldExpiresOnUtc", command.HoldExpiresOnUtc);
        parameters.Add("@AssignedRoomId", command.AssignedRoomId);
        parameters.Add("@CurrencyCode", command.Amounts.CurrencyCode);
        parameters.Add("@RoomCharges", command.Amounts.RoomCharges);
        parameters.Add("@ExtraAdultAmount", command.Amounts.ExtraAdultAmount);
        parameters.Add("@ExtraChildAmount", command.Amounts.ExtraChildAmount);
        parameters.Add("@ExtraBedAmount", command.Amounts.ExtraBedAmount);
        parameters.Add("@DiscountAmount", command.Amounts.DiscountAmount);
        parameters.Add("@TaxAmount", command.Amounts.TaxAmount);
        parameters.Add("@GrandTotalAmount", command.Amounts.GrandTotalAmount);
        parameters.Add("@AdvanceRequiredAmount", command.Amounts.AdvanceRequiredAmount);
        parameters.Add("@BalanceAmount", command.Amounts.BalanceAmount);
        parameters.Add("@CustomerId", command.Customer.CustomerId);
        parameters.Add("@CustomerTypeId", command.Customer.CustomerTypeId);
        parameters.Add("@CustomerCode", command.Customer.CustomerCode);
        parameters.Add("@LinkedUserId", command.Customer.LinkedUserId);
        parameters.Add("@CustomerFirstName", command.Customer.FirstName);
        parameters.Add("@CustomerLastName", command.Customer.LastName);
        parameters.Add("@CustomerCompanyName", command.Customer.CompanyName);
        parameters.Add("@CustomerPhone", command.Customer.Phone);
        parameters.Add("@CustomerMobileNumber", command.Customer.MobileNumber);
        parameters.Add("@CustomerEmail", command.Customer.Email);
        parameters.Add("@CustomerIdProofType", command.Customer.IdProofType);
        parameters.Add("@CustomerIdProofNumber", command.Customer.IdProofNumber);
        parameters.Add("@CustomerTaxRegistrationNumber", command.Customer.TaxRegistrationNumber);
        parameters.Add("@CustomerBillingName", command.Customer.BillingName);
        parameters.Add("@CustomerBillingAddress", command.Customer.BillingAddress);
        parameters.Add("@CustomerIsVip", command.Customer.IsVip);
        parameters.Add("@RoomLines", RoomLinesTable(command.RoomLines).AsTableValuedParameter("dbo.BookingRoomLineInput"));
        parameters.Add("@DailyRates", DailyRatesTable(command.DailyRates).AsTableValuedParameter("dbo.BookingDailyRateInput"));
        parameters.Add("@Guests", GuestsTable(command.Guests).AsTableValuedParameter("dbo.BookingGuestInput"));
        parameters.Add("@GuestDocuments", GuestDocumentsTable(command.Guests).AsTableValuedParameter("dbo.GuestDocumentInput"));
        parameters.Add("@Payments", PaymentsTable(command.Payment).AsTableValuedParameter("dbo.BookingPaymentInput"));
        parameters.Add("@CreatedBookingId", dbType: DbType.Guid, direction: ParameterDirection.Output);
        parameters.Add("@BookingNumber", dbType: DbType.String, size: 50, direction: ParameterDirection.Output);
        parameters.Add("@CustomerIdOut", dbType: DbType.Guid, direction: ParameterDirection.Output);
        parameters.Add("@PrimaryGuestIdOut", dbType: DbType.Guid, direction: ParameterDirection.Output);
        parameters.Add("@BookingStatusOut", dbType: DbType.String, size: 30, direction: ParameterDirection.Output);
        parameters.Add("@PaymentStatusOut", dbType: DbType.String, size: 30, direction: ParameterDirection.Output);
        parameters.Add("@PaidAmountOut", dbType: DbType.Decimal, direction: ParameterDirection.Output);
        parameters.Add("@BalanceAmountOut", dbType: DbType.Decimal, direction: ParameterDirection.Output);
        return parameters;
    }

    private static DataTable RoomLinesTable(IReadOnlyList<NewReservationRoomLineCommand> roomLines)
    {
        var table = new DataTable();
        table.Columns.Add("LineNumber", typeof(int));
        table.Columns.Add("RoomTypeId", typeof(Guid));
        table.Columns.Add("RatePlanId", typeof(Guid));
        table.Columns.Add("RoomId", typeof(Guid));
        table.Columns.Add("RoomTypeNameSnapshot", typeof(string));
        table.Columns.Add("RatePlanNameSnapshot", typeof(string));
        table.Columns.Add("NumberOfRooms", typeof(int));
        table.Columns.Add("Adults", typeof(int));
        table.Columns.Add("Children", typeof(int));
        table.Columns.Add("ExtraBedRequired", typeof(bool));
        table.Columns.Add("ExtraBedCount", typeof(int));
        table.Columns.Add("RoomPreference", typeof(string));
        table.Columns.Add("BaseAmount", typeof(decimal));
        table.Columns.Add("ExtraAdultAmount", typeof(decimal));
        table.Columns.Add("ExtraChildAmount", typeof(decimal));
        table.Columns.Add("ExtraBedAmount", typeof(decimal));
        table.Columns.Add("DiscountAmount", typeof(decimal));
        table.Columns.Add("TaxAmount", typeof(decimal));
        table.Columns.Add("LineTotalAmount", typeof(decimal));

        foreach (var line in roomLines)
        {
            table.Rows.Add(
                line.LineNumber == 0 ? line.LineIndex + 1 : line.LineNumber,
                line.RoomTypeId,
                line.RatePlanId,
                ValueOrDbNull(line.RoomId),
                DBNull.Value,
                DBNull.Value,
                line.NumberOfRooms == 0 ? line.Rooms : line.NumberOfRooms,
                line.Adults,
                line.Children,
                line.ExtraBedRequired || line.ExtraBedCount > 0 || line.ExtraBeds > 0,
                line.ExtraBedCount == 0 ? line.ExtraBeds : line.ExtraBedCount,
                ValueOrDbNull(line.RoomPreference),
                line.BaseAmount,
                line.ExtraAdultAmount,
                line.ExtraChildAmount,
                line.ExtraBedAmount,
                line.DiscountAmount,
                line.TaxAmount,
                line.LineTotalAmount);
        }

        return table;
    }

    private static DataTable DailyRatesTable(IReadOnlyList<NewReservationDailyRateCommand> dailyRates)
    {
        var table = new DataTable();
        table.Columns.Add("LineNumber", typeof(int));
        table.Columns.Add("StayDate", typeof(DateTime));
        table.Columns.Add("RoomRate", typeof(decimal));
        table.Columns.Add("ExtraAdultRate", typeof(decimal));
        table.Columns.Add("ExtraChildRate", typeof(decimal));
        table.Columns.Add("ExtraBedRate", typeof(decimal));
        table.Columns.Add("DiscountAmount", typeof(decimal));
        table.Columns.Add("TaxProfileId", typeof(int));
        table.Columns.Add("TaxPercentage", typeof(decimal));
        table.Columns.Add("TaxAmount", typeof(decimal));
        table.Columns.Add("TotalAmount", typeof(decimal));

        foreach (var rate in dailyRates)
        {
            table.Rows.Add(
                rate.LineNumber == 0 ? rate.LineIndex + 1 : rate.LineNumber,
                (rate.StayDate == default ? rate.RateDate : rate.StayDate).ToDateTime(TimeOnly.MinValue),
                rate.RoomRate == 0 ? rate.BaseRate : rate.RoomRate,
                rate.ExtraAdultRate == 0 ? rate.ExtraAdultAmount : rate.ExtraAdultRate,
                rate.ExtraChildRate == 0 ? rate.ExtraChildAmount : rate.ExtraChildRate,
                rate.ExtraBedRate == 0 ? rate.ExtraBedAmount : rate.ExtraBedRate,
                rate.DiscountAmount,
                ValueOrDbNull(rate.TaxProfileId),
                rate.TaxPercentage,
                rate.TaxAmount,
                rate.TotalAmount);
        }

        return table;
    }

    private static DataTable GuestsTable(IReadOnlyList<NewReservationGuestCommand> guests)
    {
        var table = new DataTable();
        table.Columns.Add("GuestInputId", typeof(int));
        table.Columns.Add("GuestId", typeof(Guid));
        table.Columns.Add("GuestTypeId", typeof(int));
        table.Columns.Add("GuestCategoryId", typeof(int));
        table.Columns.Add("RoomLineNumber", typeof(int));
        table.Columns.Add("IsPrimaryGuest", typeof(bool));
        table.Columns.Add("IsBooker", typeof(bool));
        table.Columns.Add("IsPayer", typeof(bool));
        table.Columns.Add("AgeAtCheckIn", typeof(int));
        table.Columns.Add("IdentityVerified", typeof(bool));
        table.Columns.Add("FirstName", typeof(string));
        table.Columns.Add("LastName", typeof(string));
        table.Columns.Add("Gender", typeof(string));
        table.Columns.Add("DateOfBirth", typeof(DateTime));
        table.Columns.Add("MobileNumber", typeof(string));
        table.Columns.Add("Email", typeof(string));
        table.Columns.Add("Nationality", typeof(string));
        table.Columns.Add("AddressLine", typeof(string));
        table.Columns.Add("City", typeof(string));
        table.Columns.Add("State", typeof(string));
        table.Columns.Add("Country", typeof(string));
        table.Columns.Add("PostalCode", typeof(string));
        table.Columns.Add("IsVip", typeof(bool));
        table.Columns.Add("Preferences", typeof(string));
        table.Columns.Add("Remarks", typeof(string));

        for (var index = 0; index < guests.Count; index++)
        {
            var guest = guests[index];
            table.Rows.Add(
                guest.GuestInputId == 0 ? index + 1 : guest.GuestInputId,
                ValueOrDbNull(guest.GuestId),
                guest.GuestTypeId,
                ValueOrDbNull(guest.GuestCategoryId),
                ValueOrDbNull(guest.RoomLineNumber),
                guest.IsPrimaryGuest || guest.IsPrimary,
                guest.IsBooker,
                guest.IsPayer,
                ValueOrDbNull(guest.AgeAtCheckIn ?? guest.Age),
                guest.IdentityVerified,
                guest.FirstName,
                ValueOrDbNull(guest.LastName),
                ValueOrDbNull(guest.Gender),
                ValueOrDbNull(guest.DateOfBirth?.ToDateTime(TimeOnly.MinValue)),
                ValueOrDbNull(guest.MobileNumber ?? guest.Phone),
                ValueOrDbNull(guest.Email),
                ValueOrDbNull(guest.Nationality),
                ValueOrDbNull(guest.AddressLine),
                ValueOrDbNull(guest.City),
                ValueOrDbNull(guest.State),
                ValueOrDbNull(guest.Country),
                ValueOrDbNull(guest.PostalCode),
                guest.IsVip,
                ValueOrDbNull(guest.Preferences),
                ValueOrDbNull(guest.Remarks));
        }

        return table;
    }

    private static DataTable GuestDocumentsTable(IReadOnlyList<NewReservationGuestCommand> guests)
    {
        var table = new DataTable();
        table.Columns.Add("GuestInputId", typeof(int));
        table.Columns.Add("GuestId", typeof(Guid));
        table.Columns.Add("DocumentTypeId", typeof(int));
        table.Columns.Add("DocumentNumber", typeof(string));
        table.Columns.Add("IssuingCountry", typeof(string));
        table.Columns.Add("IssueDate", typeof(DateTime));
        table.Columns.Add("ExpiryDate", typeof(DateTime));
        table.Columns.Add("FileName", typeof(string));
        table.Columns.Add("FileUrl", typeof(string));
        table.Columns.Add("FileStoragePath", typeof(string));
        table.Columns.Add("IsVerified", typeof(bool));
        table.Columns.Add("VerifiedBy", typeof(Guid));
        table.Columns.Add("VerifiedOnUtc", typeof(DateTime));

        foreach (var guest in guests)
        {
            foreach (var document in guest.Documents)
            {
                table.Rows.Add(
                    document.GuestInputId == 0 ? guest.GuestInputId : document.GuestInputId,
                    ValueOrDbNull(document.GuestId ?? guest.GuestId),
                    document.DocumentTypeId,
                    document.DocumentNumber,
                    ValueOrDbNull(document.IssuingCountry),
                    ValueOrDbNull(document.IssueDate?.ToDateTime(TimeOnly.MinValue)),
                    ValueOrDbNull(document.ExpiryDate?.ToDateTime(TimeOnly.MinValue)),
                    ValueOrDbNull(document.FileName),
                    ValueOrDbNull(document.FileUrl),
                    ValueOrDbNull(document.FileStoragePath),
                    document.IsVerified,
                    ValueOrDbNull(document.VerifiedBy),
                    ValueOrDbNull(document.VerifiedOnUtc));
            }
        }

        return table;
    }

    private static DataTable PaymentsTable(NewReservationPaymentCommand? payment)
    {
        var table = new DataTable();
        table.Columns.Add("PaymentMethodId", typeof(int));
        table.Columns.Add("PaymentType", typeof(string));
        table.Columns.Add("PaymentDirection", typeof(string));
        table.Columns.Add("PaymentAmount", typeof(decimal));
        table.Columns.Add("CurrencyCode", typeof(string));
        table.Columns.Add("PaymentStatus", typeof(string));
        table.Columns.Add("PaymentMode", typeof(string));
        table.Columns.Add("ReceiptNumber", typeof(string));
        table.Columns.Add("TransactionReference", typeof(string));
        table.Columns.Add("GatewayTransactionId", typeof(string));
        table.Columns.Add("PaidOnUtc", typeof(DateTime));
        table.Columns.Add("Remarks", typeof(string));

        if (payment is not null)
        {
            var paymentAmount = payment.PaymentAmount == 0 ? payment.Amount : payment.PaymentAmount;
            table.Rows.Add(
                ValueOrDbNull(payment.PaymentMethodId),
                payment.PaymentType,
                payment.PaymentDirection,
                paymentAmount,
                payment.CurrencyCode,
                payment.PaymentStatus,
                payment.PaymentMode,
                ValueOrDbNull(payment.ReceiptNumber),
                ValueOrDbNull(payment.TransactionReference),
                ValueOrDbNull(payment.GatewayTransactionId),
                ValueOrDbNull(payment.PaidOnUtc),
                ValueOrDbNull(payment.Remarks));
        }

        return table;
    }

    private static object ValueOrDbNull<T>(T? value) where T : struct => value.HasValue ? value.Value : DBNull.Value;
    private static object ValueOrDbNull(string? value) => string.IsNullOrWhiteSpace(value) ? DBNull.Value : value;

    private static string DeriveBookingPaymentStatus(decimal paidAmount, decimal grandTotalAmount) =>
        paidAmount <= 0
            ? "Unpaid"
            : paidAmount < grandTotalAmount
                ? "PartiallyPaid"
                : "Paid";

    private static string DeriveBookingStatus(NewReservationCreateCommand command) =>
        command.BookingAction switch
        {
            var action when action.Equals("SaveDraft", StringComparison.OrdinalIgnoreCase) => "Draft",
            var action when action.Equals("HoldBooking", StringComparison.OrdinalIgnoreCase) => "Hold",
            var action when action.Equals("ConfirmAndCheckIn", StringComparison.OrdinalIgnoreCase) => "CheckedIn",
            _ when !command.ConfirmBooking => "PendingPayment",
            _ => "Confirmed"
        };

    private static bool IsConfirmableStatus(string bookingStatus) =>
        bookingStatus.Equals("Draft", StringComparison.OrdinalIgnoreCase) ||
        bookingStatus.Equals("PendingPayment", StringComparison.OrdinalIgnoreCase) ||
        bookingStatus.Equals("Hold", StringComparison.OrdinalIgnoreCase);

    private static string MapBookingPaymentStatus(string paymentStatus) =>
        paymentStatus switch
        {
            "Paid" or "Partial" or "PartiallyPaid" or "Success" => "Success",
            "Unpaid" or "Pending" => "Pending",
            _ => paymentStatus
        };

    private static string MaskDocumentNumber(string documentNumber)
    {
        if (string.IsNullOrWhiteSpace(documentNumber))
        {
            return string.Empty;
        }

        var trimmed = documentNumber.Trim();
        return trimmed.Length <= 4 ? new string('*', trimmed.Length) : $"{new string('*', trimmed.Length - 4)}{trimmed[^4..]}";
    }

    private static void RollbackQuietly(IDbTransaction transaction)
    {
        try
        {
            transaction.Rollback();
        }
        catch
        {
            // Ignore rollback errors and preserve the original exception.
        }
    }

    private static string SafeSqlMessage(SqlException ex)
    {
        foreach (SqlError error in ex.Errors)
        {
            if (error.Number is >= 51000 and <= 51099 && !string.IsNullOrWhiteSpace(error.Message))
            {
                return error.Message;
            }
        }

        return ex.Number switch
        {
            51000 => "Inventory is no longer available for the selected stay.",
            51001 => "Checkout date must be after check-in date.",
            51002 => "Failed to reserve all requested room dates.",
            51003 => "Booking number sequence is not configured.",
            _ => "Reservation could not be completed."
        };
    }

    private sealed class ConfirmBookingRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public string BookingStatus { get; set; } = string.Empty;
        public decimal GrandTotalAmount { get; set; }
        public decimal AmountPaid { get; set; }
    }
}
