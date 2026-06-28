using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IPaymentGatewayService
{
    Task<CreateGatewayOrderResult> CreateOrderAsync(CreateGatewayOrderRequest request, CancellationToken cancellationToken = default);
    Task<VerifyPaymentResult> VerifyPaymentAsync(VerifyPaymentRequest request, CancellationToken cancellationToken = default);
    Task<VerifyWebhookResult> VerifyWebhookAsync(VerifyWebhookRequest request, CancellationToken cancellationToken = default);
    Task<RefundResult> CreateRefundAsync(CreateRefundRequest request, CancellationToken cancellationToken = default);
    Task<GatewayPaymentStatusResult> GetPaymentStatusAsync(string gatewayPaymentId, CancellationToken cancellationToken = default);
}

public interface IPaymentGatewayFactory
{
    IPaymentGatewayService GetService(string providerCode);
}

public interface IPaymentGatewayApplicationService
{
    long ToSubUnits(decimal amount, string currencyCode);
    Task<PaymentSessionDto> CreatePaymentSessionForBookingAsync(CustomerOwnedBookingRecord booking, CreateCustomerPaymentSessionRequest request, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<PaymentSessionDto> GetPaymentSessionAsync(Guid paymentSessionId, Guid actorUserId, Func<Guid, Guid, CancellationToken, Task<bool>> ownershipCheck, CancellationToken cancellationToken = default);
    Task<PaymentSessionDto> ConfirmCustomerPaymentAsync(Guid paymentSessionId, string? providerOrderId, string? providerPaymentId, string? providerSignature, Guid actorUserId, Func<Guid, Guid, CancellationToken, Task<bool>> ownershipCheck, CancellationToken cancellationToken = default);
    Task<BookingPaymentStatusDto> GetBookingPaymentStatusAsync(CustomerOwnedBookingRecord booking, CancellationToken cancellationToken = default);
    Task<PaymentGatewayWebhookResult> ProcessWebhookAsync(string providerCode, string rawPayload, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PaymentGatewayProviderDto>> ListProvidersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PaymentGatewaySettingDto>> ListSettingsAsync(Guid? hotelId, CancellationToken cancellationToken = default);
    Task<PaymentGatewaySettingDto> SaveSettingAsync(SavePaymentGatewaySettingRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<PaymentGatewayPagedResult<PaymentSessionDto>> ListSessionsAsync(PaymentSessionListQueryDto query, CancellationToken cancellationToken = default);
    Task<PaymentGatewayPagedResult<PaymentGatewayEventDto>> ListEventsAsync(PaymentGatewayEventListQueryDto query, bool includePayload, CancellationToken cancellationToken = default);
    Task<PaymentGatewayEventDto?> GetEventAsync(Guid eventId, CancellationToken cancellationToken = default);
    Task<PaymentReconcileResponse> ReconcileAsync(Guid paymentSessionId, Guid actorId, CancellationToken cancellationToken = default);
    Task<PaymentGatewayRefundDto> CreateRefundAsync(Guid bookingId, CreatePaymentGatewayRefundRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<int> ExpireHoldsAsync(DateTime utcNow, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class PaymentGatewayApplicationService : IPaymentGatewayApplicationService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> ActiveSessionStatuses = new(StringComparer.OrdinalIgnoreCase) { "Created", "Initiated", "Authorized" };

    private readonly IPaymentGatewayRepository _repository;
    private readonly IPaymentGatewayFactory _factory;
    private readonly INotificationEventPublisher _notifications;
    private readonly ILogger<PaymentGatewayApplicationService> _logger;
    private readonly ICustomerPaymentHoldExpiryRepository? _customerHoldExpiry;

    public PaymentGatewayApplicationService(
        IPaymentGatewayRepository repository,
        IPaymentGatewayFactory factory,
        INotificationEventPublisher notifications,
        ILogger<PaymentGatewayApplicationService> logger,
        ICustomerPaymentHoldExpiryRepository? customerHoldExpiry = null)
    {
        _repository = repository;
        _factory = factory;
        _notifications = notifications;
        _logger = logger;
        _customerHoldExpiry = customerHoldExpiry;
    }

    public long ToSubUnits(decimal amount, string currencyCode)
    {
        var normalized = (currencyCode ?? "INR").Trim().ToUpperInvariant();
        return normalized switch
        {
            "JPY" => (long)Math.Round(amount, 0, MidpointRounding.AwayFromZero),
            _ => (long)Math.Round(amount * 100m, 0, MidpointRounding.AwayFromZero)
        };
    }

    public async Task<PaymentSessionDto> CreatePaymentSessionForBookingAsync(CustomerOwnedBookingRecord booking, CreateCustomerPaymentSessionRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (booking.BalanceAmount <= 0)
        {
            throw new PaymentGatewayValidationException("This booking has no payable balance.", Error("bookingId", "No payable balance is due."));
        }

        if (booking.BookingStatus.Equals("Expired", StringComparison.OrdinalIgnoreCase) ||
            booking.BookingStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
        {
            throw new PaymentGatewayConflictException("Payment cannot be created for the current booking status.");
        }

        var latest = await _repository.GetLatestPaymentSessionForBookingAsync(booking.BookingId, cancellationToken);
        if (latest is not null && ActiveSessionStatuses.Contains(latest.PaymentSessionStatus) && latest.ExpiresOnUtc > DateTime.UtcNow)
        {
            return MapSession(latest, BuildCheckout(latest));
        }

        var setting = await _repository.GetDefaultSettingAsync(booking.HotelId, Normalize(request.ProviderCode), cancellationToken)
            ?? throw new PaymentGatewayConflictException("No active payment gateway setting is configured for this hotel.");
        var amount = Money(booking.BalanceAmount);
        var subUnits = ToSubUnits(amount, booking.CurrencyCode);
        var expires = DateTime.UtcNow.AddMinutes(15);
        var sessionNumber = $"PS-{DateTime.UtcNow:yyyyMMddHHmmss}-{RandomNumberGenerator.GetInt32(1000, 9999)}";

        var session = await _repository.CreatePaymentSessionAsync(new CreatePaymentSessionCommand
        {
            HotelId = booking.HotelId,
            BookingId = booking.BookingId,
            PaymentGatewaySettingId = setting.Id,
            ProviderId = setting.ProviderId,
            SessionNumber = sessionNumber,
            Amount = amount,
            AmountInSubUnits = subUnits,
            CurrencyCode = booking.CurrencyCode,
            PaymentPurpose = Normalize(request.PaymentPurpose) ?? "BookingPayment",
            CustomerName = booking.GuestName,
            CustomerEmail = booking.GuestEmail,
            CustomerMobile = booking.GuestMobileNumber,
            ReturnUrl = Normalize(request.ReturnUrl),
            CancelUrl = Normalize(request.CancelUrl),
            ExpiresOnUtc = expires,
            IdempotencyKey = Normalize(request.IdempotencyKey),
            CreatedBy = actorUserId
        }, cancellationToken);

        var provider = _factory.GetService(setting.ProviderCode);
        var orderRequest = new CreateGatewayOrderRequest
        {
            ProviderCode = setting.ProviderCode,
            ApiKeyReference = setting.ApiKeyReference,
            SecretReference = setting.SecretReference,
            Amount = amount,
            AmountInSubUnits = subUnits,
            CurrencyCode = booking.CurrencyCode,
            Receipt = session.SessionNumber,
            BookingId = booking.BookingId,
            BookingNumber = booking.BookingNumber,
            HotelId = booking.HotelId,
            CustomerName = booking.GuestName,
            CustomerEmail = booking.GuestEmail,
            CustomerMobile = booking.GuestMobileNumber
        };
        var order = await provider.CreateOrderAsync(orderRequest, cancellationToken);
        await _repository.UpdatePaymentSessionProviderAsync(new UpdatePaymentSessionProviderCommand
        {
            PaymentSessionId = session.PaymentSessionId,
            GatewayOrderId = order.GatewayOrderId,
            PaymentSessionStatus = "Created",
            ProviderRequestJson = JsonSerializer.Serialize(orderRequest, JsonOptions),
            ProviderResponseJson = order.RawResponseJson,
            ModifiedBy = actorUserId
        }, cancellationToken);

        session = await _repository.GetPaymentSessionAsync(session.PaymentSessionId, cancellationToken) ?? session;
        return MapSession(session, BuildCheckout(session, order.PublicKey));
    }

    public async Task<PaymentSessionDto> GetPaymentSessionAsync(Guid paymentSessionId, Guid actorUserId, Func<Guid, Guid, CancellationToken, Task<bool>> ownershipCheck, CancellationToken cancellationToken = default)
    {
        var session = await _repository.GetPaymentSessionAsync(paymentSessionId, cancellationToken)
            ?? throw new PaymentGatewayNotFoundException("Payment session was not found.");
        if (!await ownershipCheck(session.BookingId, actorUserId, cancellationToken))
        {
            throw new PaymentGatewayForbiddenException("Payment session does not belong to this customer.");
        }

        return MapSession(session, BuildCheckout(session));
    }

    public async Task<PaymentSessionDto> ConfirmCustomerPaymentAsync(
        Guid paymentSessionId,
        string? providerOrderId,
        string? providerPaymentId,
        string? providerSignature,
        Guid actorUserId,
        Func<Guid, Guid, CancellationToken, Task<bool>> ownershipCheck,
        CancellationToken cancellationToken = default)
    {
        var session = await _repository.GetPaymentSessionAsync(paymentSessionId, cancellationToken)
            ?? throw new PaymentGatewayNotFoundException("Payment session was not found.");
        if (!await ownershipCheck(session.BookingId, actorUserId, cancellationToken))
        {
            throw new PaymentGatewayForbiddenException("Payment session does not belong to this customer.");
        }

        if (session.PaymentSessionStatus.Equals("Paid", StringComparison.OrdinalIgnoreCase))
        {
            return MapSession(session, BuildCheckout(session));
        }

        var gatewayOrderId = Normalize(providerOrderId);
        var gatewayPaymentId = Normalize(providerPaymentId);
        var gatewaySignature = Normalize(providerSignature);
        if (string.IsNullOrWhiteSpace(gatewayOrderId))
        {
            throw new PaymentGatewayValidationException("Payment order id is required.", Error("providerOrderId", "Payment order id is required."));
        }
        if (string.IsNullOrWhiteSpace(gatewayPaymentId))
        {
            throw new PaymentGatewayValidationException("Payment id is required.", Error("providerPaymentId", "Payment id is required."));
        }
        if (string.IsNullOrWhiteSpace(gatewaySignature))
        {
            throw new PaymentGatewayValidationException("Payment signature is required.", Error("providerSignature", "Payment signature is required."));
        }
        if (!gatewayOrderId.Equals(session.GatewayOrderId, StringComparison.Ordinal))
        {
            throw new PaymentGatewayValidationException("Payment order does not match this session.", Error("providerOrderId", "Payment order does not match this session."));
        }

        var verification = await _factory.GetService(session.ProviderCode).VerifyPaymentAsync(new VerifyPaymentRequest
        {
            SecretReference = session.SecretReference,
            GatewayOrderId = gatewayOrderId,
            GatewayPaymentId = gatewayPaymentId,
            GatewaySignature = gatewaySignature
        }, cancellationToken);
        if (!verification.IsVerified)
        {
            throw new PaymentGatewayValidationException(
                verification.ErrorMessage ?? "Payment signature verification failed.",
                Error("providerSignature", verification.ErrorMessage ?? "Payment signature verification failed."));
        }

        try
        {
            await _repository.ProcessSuccessfulPaymentAsync(new ProcessGatewayPaymentSuccessCommand
            {
                PaymentSessionId = session.PaymentSessionId,
                GatewayPaymentId = gatewayPaymentId,
                GatewaySignature = gatewaySignature,
                Amount = session.Amount,
                AmountInSubUnits = session.AmountInSubUnits,
                CurrencyCode = session.CurrencyCode,
                ActorId = actorUserId,
                PaidOnUtc = DateTime.UtcNow
            }, cancellationToken);
        }
        catch (InvalidOperationException ex) when (IsExpiredPaymentException(ex))
        {
            throw new PaymentGatewayConflictException("Payment was captured after the booking hold expired; manual review is required.");
        }

        session = await _repository.GetPaymentSessionAsync(session.PaymentSessionId, cancellationToken) ?? session;
        return MapSession(session, BuildCheckout(session));
    }

    public async Task<BookingPaymentStatusDto> GetBookingPaymentStatusAsync(CustomerOwnedBookingRecord booking, CancellationToken cancellationToken = default)
    {
        var latest = await _repository.GetLatestPaymentSessionForBookingAsync(booking.BookingId, cancellationToken);
        return new BookingPaymentStatusDto
        {
            BookingId = booking.BookingId,
            BookingStatus = booking.BookingStatus,
            PaymentStatus = booking.PaymentStatus,
            PaymentSessionId = latest?.PaymentSessionId,
            PaymentSessionStatus = latest?.PaymentSessionStatus,
            HoldExpiresOnUtc = latest?.ExpiresOnUtc
        };
    }

    public async Task<PaymentGatewayWebhookResult> ProcessWebhookAsync(string providerCode, string rawPayload, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken = default)
    {
        var provider = await _repository.GetProviderAsync(providerCode, cancellationToken)
            ?? throw new PaymentGatewayValidationException("Payment provider is not supported.", Error("providerCode", "Provider is not supported."));
        var extracted = GatewayWebhookParser.Parse(provider.ProviderCode, rawPayload);
        extracted.EventId ??= Header(headers, "X-Razorpay-Event-Id") ?? Header(headers, "X-Webhook-Event-Id");
        PaymentSessionRecord? session = null;
        if (!string.IsNullOrWhiteSpace(extracted.GatewayOrderId))
        {
            session = await _repository.GetPaymentSessionByGatewayOrderAsync(provider.Id, extracted.GatewayOrderId!, cancellationToken);
        }
        if (session is null && !string.IsNullOrWhiteSpace(extracted.GatewayPaymentId))
        {
            session = await _repository.GetPaymentSessionByGatewayPaymentAsync(provider.Id, extracted.GatewayPaymentId!, cancellationToken);
        }

        PaymentGatewayRefundRecord? refund = null;
        if (extracted.IsRefund && !string.IsNullOrWhiteSpace(extracted.GatewayRefundId))
        {
            refund = await _repository.GetGatewayRefundByGatewayRefundIdAsync(provider.Id, extracted.GatewayRefundId!, cancellationToken);
            if (session is null && refund?.PaymentSessionId is Guid refundSessionId)
            {
                session = await _repository.GetPaymentSessionAsync(refundSessionId, cancellationToken);
            }
        }

        var signatureHeader = Header(headers, "X-Razorpay-Signature") ?? Header(headers, "Stripe-Signature") ?? Header(headers, "X-Webhook-Signature");
        var verify = await _factory.GetService(provider.ProviderCode).VerifyWebhookAsync(new VerifyWebhookRequest
        {
            ProviderCode = provider.ProviderCode,
            RawPayload = rawPayload,
            Headers = headers,
            WebhookSecretReference = session?.WebhookSecretReference,
            SignatureHeader = signatureHeader
        }, cancellationToken);

        var eventRecord = await _repository.InsertGatewayEventAsync(new RecordPaymentGatewayEventCommand
        {
            HotelId = session?.HotelId ?? refund?.HotelId,
            ProviderId = provider.Id,
            EventId = extracted.EventId,
            EventType = extracted.EventType,
            GatewayOrderId = extracted.GatewayOrderId,
            GatewayPaymentId = extracted.GatewayPaymentId,
            PaymentSessionId = session?.PaymentSessionId ?? refund?.PaymentSessionId,
            BookingId = session?.BookingId ?? refund?.BookingId,
            RawPayload = rawPayload,
            HeadersJson = JsonSerializer.Serialize(headers, JsonOptions),
            SignatureHeader = signatureHeader,
            IsSignatureVerified = verify.IsVerified,
            ProcessingStatus = verify.IsDuplicate ? "Duplicate" : verify.IsVerified ? "Verified" : "Failed",
            ErrorMessage = verify.ErrorMessage
        }, cancellationToken);

        if (eventRecord.ProcessingStatus.Equals("Duplicate", StringComparison.OrdinalIgnoreCase))
        {
            return new PaymentGatewayWebhookResult { Accepted = true, Duplicate = true, Message = "Duplicate webhook acknowledged." };
        }

        if (!verify.IsVerified)
        {
            return new PaymentGatewayWebhookResult { Accepted = false, Message = verify.ErrorMessage ?? "Webhook signature verification failed." };
        }

        if (extracted.IsRefund)
        {
            if (refund is null)
            {
                await _repository.MarkGatewayEventAsync(eventRecord.PaymentGatewayEventId, "Ignored", "No matching payment gateway refund was found.", cancellationToken);
                return new PaymentGatewayWebhookResult { Accepted = true, Message = "Refund webhook stored; no matching refund was found." };
            }

            if (extracted.AmountInSubUnits.HasValue && extracted.AmountInSubUnits.Value != refund.RefundAmountInSubUnits)
            {
                await _repository.MarkGatewayEventAsync(eventRecord.PaymentGatewayEventId, "Failed", "Gateway refund amount does not match requested refund amount.", cancellationToken);
                return new PaymentGatewayWebhookResult { Accepted = true, Message = "Refund webhook stored as failed because amount mismatch was detected." };
            }

            if (!string.IsNullOrWhiteSpace(extracted.CurrencyCode) && !extracted.CurrencyCode.Equals(refund.CurrencyCode, StringComparison.OrdinalIgnoreCase))
            {
                await _repository.MarkGatewayEventAsync(eventRecord.PaymentGatewayEventId, "Failed", "Gateway refund currency does not match requested refund currency.", cancellationToken);
                return new PaymentGatewayWebhookResult { Accepted = true, Message = "Refund webhook stored as failed because currency mismatch was detected." };
            }

            var refundStatus = MapRefundStatus(extracted.RefundStatus ?? extracted.EventType);
            var completed = await _repository.CompleteGatewayRefundAsync(new CompleteGatewayRefundCommand
            {
                PaymentGatewayRefundId = refund.PaymentGatewayRefundId,
                GatewayRefundId = extracted.GatewayRefundId,
                RefundStatus = refundStatus,
                ProviderResponseJson = rawPayload,
                FailureReason = refundStatus == "Failed" ? extracted.FailureReason : null,
                PaymentGatewayEventId = eventRecord.PaymentGatewayEventId,
                ActorId = Guid.Empty
            }, cancellationToken);

            if (completed.RefundStatus.Equals("Processed", StringComparison.OrdinalIgnoreCase))
            {
                await QueueRefundProcessedNotificationAsync(completed, cancellationToken);
            }

            return new PaymentGatewayWebhookResult { Accepted = true, Message = "Refund webhook processed." };
        }

        if (session is null)
        {
            return new PaymentGatewayWebhookResult { Accepted = true, Message = "Webhook stored; no matching payment session was found." };
        }

        if (extracted.IsPaid)
        {
            if (IsExpiredPaymentHold(session))
            {
                await _repository.MarkGatewayEventAsync(eventRecord.PaymentGatewayEventId, "Failed", "Payment arrived after the booking hold expired.", cancellationToken);
                return new PaymentGatewayWebhookResult { Accepted = true, Message = "Webhook stored as failed because payment arrived after the booking hold expired." };
            }

            if (extracted.AmountInSubUnits.HasValue && extracted.AmountInSubUnits.Value != session.AmountInSubUnits)
            {
                await _repository.MarkPaymentFailedAsync(new MarkGatewayPaymentFailedCommand
                {
                    PaymentSessionId = session.PaymentSessionId,
                    PaymentGatewayEventId = eventRecord.PaymentGatewayEventId,
                    GatewayPaymentId = extracted.GatewayPaymentId,
                    FailureCode = "AMOUNT_MISMATCH",
                    FailureReason = "Gateway amount does not match payment session amount.",
                    ActorId = Guid.Empty
                }, cancellationToken);
                return new PaymentGatewayWebhookResult { Accepted = true, Message = "Webhook stored as failed because amount mismatch was detected." };
            }

            PaymentSuccessProcessingResult result;
            try
            {
                result = await _repository.ProcessSuccessfulPaymentAsync(new ProcessGatewayPaymentSuccessCommand
                {
                    PaymentSessionId = session.PaymentSessionId,
                    PaymentGatewayEventId = eventRecord.PaymentGatewayEventId,
                    GatewayPaymentId = extracted.GatewayPaymentId ?? string.Empty,
                    Amount = session.Amount,
                    AmountInSubUnits = session.AmountInSubUnits,
                    CurrencyCode = session.CurrencyCode,
                    PaymentMethod = extracted.PaymentMethod,
                    ActorId = Guid.Empty,
                    PaidOnUtc = DateTime.UtcNow
                }, cancellationToken);
            }
            catch (InvalidOperationException ex) when (IsExpiredPaymentException(ex))
            {
                await _repository.MarkGatewayEventAsync(eventRecord.PaymentGatewayEventId, "Failed", ex.Message, cancellationToken);
                return new PaymentGatewayWebhookResult { Accepted = true, Message = "Webhook stored as failed because payment arrived after the booking hold expired." };
            }

            await QueuePaymentNotificationsAsync(result, cancellationToken);
            return new PaymentGatewayWebhookResult { Accepted = true, Message = result.Replayed ? "Payment already processed." : "Payment processed successfully." };
        }

        if (extracted.IsFailed)
        {
            await _repository.MarkPaymentFailedAsync(new MarkGatewayPaymentFailedCommand
            {
                PaymentSessionId = session.PaymentSessionId,
                PaymentGatewayEventId = eventRecord.PaymentGatewayEventId,
                GatewayPaymentId = extracted.GatewayPaymentId,
                FailureCode = extracted.FailureCode,
                FailureReason = extracted.FailureReason,
                ActorId = Guid.Empty
            }, cancellationToken);
            await _notifications.PublishAsync(new NotificationEventPayload
            {
                EventCode = "PAYMENT_FAILED",
                HotelId = session.HotelId,
                RelatedEntityType = "Booking",
                RelatedEntityId = session.BookingId,
                Subject = "Payment failed",
                Body = "Your online payment could not be completed."
            }, cancellationToken);
            return new PaymentGatewayWebhookResult { Accepted = true, Message = "Payment failure recorded." };
        }

        return new PaymentGatewayWebhookResult { Accepted = true, Message = "Webhook stored; event type ignored for payment confirmation." };
    }

    public async Task<IReadOnlyList<PaymentGatewayProviderDto>> ListProvidersAsync(CancellationToken cancellationToken = default) =>
        (await _repository.ListProvidersAsync(cancellationToken)).Select(Map).ToList();

    public async Task<IReadOnlyList<PaymentGatewaySettingDto>> ListSettingsAsync(Guid? hotelId, CancellationToken cancellationToken = default) =>
        (await _repository.ListSettingsAsync(hotelId, cancellationToken)).Select(Map).ToList();

    public async Task<PaymentGatewaySettingDto> SaveSettingAsync(SavePaymentGatewaySettingRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (request.HotelId == Guid.Empty) throw new PaymentGatewayValidationException("Hotel is required.", Error("hotelId", "Hotel is required."));
        if (string.IsNullOrWhiteSpace(request.ProviderCode)) throw new PaymentGatewayValidationException("Provider is required.", Error("providerCode", "Provider is required."));
        if (string.IsNullOrWhiteSpace(request.ApiKeyReference)) throw new PaymentGatewayValidationException("API key reference is required.", Error("apiKeyReference", "API key reference is required."));
        if (string.IsNullOrWhiteSpace(request.SecretReference)) throw new PaymentGatewayValidationException("Secret reference is required.", Error("secretReference", "Secret reference is required."));
        if (string.IsNullOrWhiteSpace(request.WebhookSecretReference)) throw new PaymentGatewayValidationException("Webhook secret reference is required.", Error("webhookSecretReference", "Webhook secret reference is required."));

        return Map(await _repository.SaveSettingAsync(new SavePaymentGatewaySettingCommand
        {
            Id = request.Id,
            HotelId = request.HotelId,
            ProviderCode = request.ProviderCode.Trim().ToUpperInvariant(),
            Environment = Normalize(request.Environment) ?? "Sandbox",
            MerchantId = Normalize(request.MerchantId),
            ApiKeyReference = Normalize(request.ApiKeyReference),
            SecretReference = Normalize(request.SecretReference),
            WebhookSecretReference = Normalize(request.WebhookSecretReference),
            WebhookUrl = Normalize(request.WebhookUrl),
            SuccessRedirectUrl = Normalize(request.SuccessRedirectUrl),
            FailureRedirectUrl = Normalize(request.FailureRedirectUrl),
            IsDefault = request.IsDefault,
            IsEnabled = request.IsEnabled,
            Status = Normalize(request.Status) ?? "Active",
            ActorId = actorId
        }, cancellationToken));
    }

    public async Task<PaymentGatewayPagedResult<PaymentSessionDto>> ListSessionsAsync(PaymentSessionListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListPaymentSessionsAsync(new PaymentSessionListQuery
        {
            HotelId = query.HotelId,
            ProviderCode = Normalize(query.ProviderCode),
            PaymentSessionStatus = Normalize(query.PaymentSessionStatus),
            BookingNumber = Normalize(query.BookingNumber),
            GatewayOrderId = Normalize(query.GatewayOrderId),
            GatewayPaymentId = Normalize(query.GatewayPaymentId),
            CustomerMobile = Normalize(query.CustomerMobile),
            DateFrom = query.DateFrom,
            DateTo = query.DateTo,
            PageNumber = Page(query.Page),
            PageSize = PageSize(query.PageSize)
        }, cancellationToken);
        return new PaymentGatewayPagedResult<PaymentSessionDto>
        {
            Items = result.Items.Select(x => MapSession(x, null)).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<PaymentGatewayPagedResult<PaymentGatewayEventDto>> ListEventsAsync(PaymentGatewayEventListQueryDto query, bool includePayload, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListGatewayEventsAsync(new PaymentGatewayEventListQuery
        {
            HotelId = query.HotelId,
            ProviderCode = Normalize(query.ProviderCode),
            EventType = Normalize(query.EventType),
            ProcessingStatus = Normalize(query.ProcessingStatus),
            GatewayOrderId = Normalize(query.GatewayOrderId),
            GatewayPaymentId = Normalize(query.GatewayPaymentId),
            BookingNumber = Normalize(query.BookingNumber),
            DateFrom = query.DateFrom,
            DateTo = query.DateTo,
            PageNumber = Page(query.Page),
            PageSize = PageSize(query.PageSize)
        }, cancellationToken);
        return new PaymentGatewayPagedResult<PaymentGatewayEventDto>
        {
            Items = result.Items.Select(x => Map(x, includePayload)).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<PaymentGatewayEventDto?> GetEventAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        var record = await _repository.GetGatewayEventAsync(eventId, cancellationToken);
        return record is null ? null : Map(record, includePayload: true);
    }

    public async Task<PaymentReconcileResponse> ReconcileAsync(Guid paymentSessionId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var session = await _repository.GetPaymentSessionAsync(paymentSessionId, cancellationToken)
            ?? throw new PaymentGatewayNotFoundException("Payment session was not found.");
        if (string.IsNullOrWhiteSpace(session.GatewayPaymentId))
        {
            return new PaymentReconcileResponse { PaymentSessionId = paymentSessionId, Status = session.PaymentSessionStatus, Message = "No gateway payment id is recorded yet." };
        }

        var providerStatus = await _factory.GetService(session.ProviderCode).GetPaymentStatusAsync(session.GatewayPaymentId, cancellationToken);
        if (providerStatus.IsPaid && session.PaymentSessionStatus != "Paid")
        {
            if (IsExpiredPaymentHold(session))
            {
                return new PaymentReconcileResponse { PaymentSessionId = paymentSessionId, Status = session.PaymentSessionStatus, Message = "Gateway payment was captured after the booking hold expired; manual refund or review is required." };
            }

            try
            {
                await _repository.ProcessSuccessfulPaymentAsync(new ProcessGatewayPaymentSuccessCommand
                {
                    PaymentSessionId = session.PaymentSessionId,
                    GatewayPaymentId = session.GatewayPaymentId,
                    Amount = session.Amount,
                    AmountInSubUnits = session.AmountInSubUnits,
                    CurrencyCode = session.CurrencyCode,
                    ActorId = actorId,
                    PaidOnUtc = DateTime.UtcNow
                }, cancellationToken);
            }
            catch (InvalidOperationException ex) when (IsExpiredPaymentException(ex))
            {
                return new PaymentReconcileResponse { PaymentSessionId = paymentSessionId, Status = session.PaymentSessionStatus, Message = "Gateway payment was captured after the booking hold expired; manual refund or review is required." };
            }

            return new PaymentReconcileResponse { PaymentSessionId = paymentSessionId, Status = "Paid", Message = "Payment session reconciled as paid." };
        }

        return new PaymentReconcileResponse { PaymentSessionId = paymentSessionId, Status = session.PaymentSessionStatus, Message = "No safe reconciliation change was applied." };
    }

    public async Task<PaymentGatewayRefundDto> CreateRefundAsync(Guid bookingId, CreatePaymentGatewayRefundRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty)
        {
            throw new PaymentGatewayValidationException("Booking is required.", Error("bookingId", "Booking is required."));
        }

        if (request.RefundAmount <= 0)
        {
            throw new PaymentGatewayValidationException("Refund amount is invalid.", Error("refundAmount", "Refund amount must be greater than zero."));
        }

        var candidate = await _repository.GetRefundCandidateAsync(bookingId, request.PaymentSessionId, cancellationToken)
            ?? throw new PaymentGatewayConflictException("No paid gateway payment is available for refund.");
        if (candidate.RefundDueAmount <= 0)
        {
            throw new PaymentGatewayConflictException("Booking has no refund due.");
        }

        var currencyCode = Normalize(request.CurrencyCode) ?? candidate.CurrencyCode;
        if (!currencyCode.Equals(candidate.CurrencyCode, StringComparison.OrdinalIgnoreCase))
        {
            throw new PaymentGatewayValidationException("Refund currency is invalid.", Error("currencyCode", "Currency must match the original booking."));
        }

        var amount = Money(request.RefundAmount);
        if (amount > candidate.RefundDueAmount)
        {
            throw new PaymentGatewayValidationException("Refund amount exceeds refund due.", Error("refundAmount", "Refund amount cannot exceed refund due amount."));
        }

        var refundId = Guid.NewGuid();
        var providerRequest = new CreateRefundRequest
        {
            ApiKeyReference = candidate.ApiKeyReference,
            SecretReference = candidate.SecretReference,
            GatewayPaymentId = candidate.GatewayPaymentId,
            Amount = amount,
            AmountInSubUnits = ToSubUnits(amount, currencyCode),
            CurrencyCode = currencyCode,
            Reason = Normalize(request.RefundReason),
            Receipt = $"RF-{refundId:N}",
            BookingId = candidate.BookingId,
            BookingNumber = candidate.BookingNumber,
            HotelId = candidate.HotelId,
            PaymentGatewayRefundId = refundId
        };

        var refund = await _repository.CreateGatewayRefundAsync(new CreateGatewayRefundCommand
        {
            PaymentGatewayRefundId = refundId,
            HotelId = candidate.HotelId,
            BookingId = candidate.BookingId,
            PaymentSessionId = candidate.PaymentSessionId,
            ProviderId = candidate.ProviderId,
            GatewayPaymentId = candidate.GatewayPaymentId,
            RefundAmount = amount,
            RefundAmountInSubUnits = providerRequest.AmountInSubUnits,
            CurrencyCode = currencyCode,
            RefundReason = providerRequest.Reason,
            ProviderRequestJson = JsonSerializer.Serialize(providerRequest, JsonOptions),
            RequestedBy = actorId
        }, cancellationToken);

        try
        {
            var result = await _factory.GetService(candidate.ProviderCode).CreateRefundAsync(providerRequest, cancellationToken);
            refund = await _repository.CompleteGatewayRefundAsync(new CompleteGatewayRefundCommand
            {
                PaymentGatewayRefundId = refund.PaymentGatewayRefundId,
                GatewayRefundId = result.GatewayRefundId,
                RefundStatus = MapRefundStatus(result.Status),
                ProviderResponseJson = result.RawResponseJson,
                FailureReason = MapRefundStatus(result.Status) == "Failed" ? result.RawResponseJson : null,
                ActorId = actorId
            }, cancellationToken);

            if (refund.RefundStatus.Equals("Processed", StringComparison.OrdinalIgnoreCase))
            {
                await QueueRefundProcessedNotificationAsync(refund, cancellationToken);
            }

            return Map(refund);
        }
        catch (Exception ex)
        {
            await _repository.CompleteGatewayRefundAsync(new CompleteGatewayRefundCommand
            {
                PaymentGatewayRefundId = refund.PaymentGatewayRefundId,
                RefundStatus = "Failed",
                FailureReason = ex.Message,
                ActorId = actorId
            }, cancellationToken);
            throw;
        }
    }

    public async Task<int> ExpireHoldsAsync(DateTime utcNow, Guid actorId, CancellationToken cancellationToken = default)
    {
        var gatewayExpired = await _repository.ExpirePaymentHoldsAsync(utcNow, actorId, cancellationToken);
        var customerExpired = _customerHoldExpiry is null
            ? 0
            : await _customerHoldExpiry.ExpireCustomerPaymentHoldsAsync(utcNow, actorId, cancellationToken);

        return gatewayExpired + customerExpired;
    }

    private async Task QueuePaymentNotificationsAsync(PaymentSuccessProcessingResult result, CancellationToken cancellationToken)
    {
        await _notifications.PublishAsync(new NotificationEventPayload
        {
            EventCode = "BOOKING_CONFIRMED",
            RelatedEntityType = "Booking",
            RelatedEntityId = result.BookingId,
            Subject = $"Booking {result.BookingNumber} confirmed",
            Body = "Your booking is confirmed after online payment verification."
        }, cancellationToken);

        await _notifications.PublishAsync(new NotificationEventPayload
        {
            EventCode = "PAYMENT_RECEIVED",
            RelatedEntityType = "Booking",
            RelatedEntityId = result.BookingId,
            Subject = $"Payment received for {result.BookingNumber}",
            Body = "Your online payment has been received."
        }, cancellationToken);
    }

    private async Task QueueRefundProcessedNotificationAsync(PaymentGatewayRefundRecord refund, CancellationToken cancellationToken)
    {
        await _notifications.PublishAsync(new NotificationEventPayload
        {
            EventCode = "REFUND_PROCESSED",
            HotelId = refund.HotelId,
            RelatedEntityType = "Booking",
            RelatedEntityId = refund.BookingId,
            Subject = $"Refund processed for {refund.BookingNumber}",
            Body = "Your online payment gateway refund has been processed."
        }, cancellationToken);
    }

    private static PaymentCheckoutOptionsDto? BuildCheckout(PaymentSessionRecord session, string? publicKey = null)
    {
        if (string.IsNullOrWhiteSpace(session.GatewayOrderId))
        {
            return null;
        }

        return new PaymentCheckoutOptionsDto
        {
            Key = publicKey ?? string.Empty,
            OrderId = session.GatewayOrderId!,
            Name = "Atithi Suite",
            Description = $"Booking {session.BookingNumber}",
            Amount = session.Amount,
            AmountInSubUnits = session.AmountInSubUnits,
            CurrencyCode = session.CurrencyCode,
            Prefill = new PaymentCheckoutPrefillDto
            {
                Name = session.CustomerName,
                Email = session.CustomerEmail,
                Contact = session.CustomerMobile
            }
        };
    }

    private static PaymentSessionDto MapSession(PaymentSessionRecord record, PaymentCheckoutOptionsDto? checkout) => new()
    {
        PaymentSessionId = record.PaymentSessionId,
        HotelId = record.HotelId,
        BookingId = record.BookingId,
        BookingNumber = record.BookingNumber,
        ProviderCode = record.ProviderCode,
        ProviderName = record.ProviderName,
        SessionNumber = record.SessionNumber,
        GatewayOrderId = record.GatewayOrderId,
        GatewayPaymentId = record.GatewayPaymentId,
        Amount = record.Amount,
        AmountInSubUnits = record.AmountInSubUnits,
        CurrencyCode = record.CurrencyCode,
        PaymentPurpose = record.PaymentPurpose,
        PaymentSessionStatus = record.PaymentSessionStatus,
        CustomerName = record.CustomerName,
        CustomerEmail = record.CustomerEmail,
        CustomerMobile = record.CustomerMobile,
        ExpiresOnUtc = record.ExpiresOnUtc,
        InitiatedOnUtc = record.InitiatedOnUtc,
        FailureCode = record.FailureCode,
        FailureReason = record.FailureReason,
        CheckoutOptions = checkout
    };

    private static PaymentGatewayProviderDto Map(PaymentGatewayProviderRecord record) => new()
    {
        Id = record.Id,
        ProviderCode = record.ProviderCode,
        ProviderName = record.ProviderName,
        SupportsRefund = record.SupportsRefund,
        SupportsWebhook = record.SupportsWebhook,
        SupportsPartialPayment = record.SupportsPartialPayment,
        DisplayOrder = record.DisplayOrder,
        Status = record.Status
    };

    private static PaymentGatewaySettingDto Map(PaymentGatewaySettingRecord record) => new()
    {
        Id = record.Id,
        HotelId = record.HotelId,
        ProviderId = record.ProviderId,
        ProviderCode = record.ProviderCode,
        ProviderName = record.ProviderName,
        Environment = record.Environment,
        MerchantId = record.MerchantId,
        ApiKeyReference = record.ApiKeyReference,
        SecretReference = record.SecretReference,
        WebhookSecretReference = record.WebhookSecretReference,
        WebhookUrl = record.WebhookUrl,
        SuccessRedirectUrl = record.SuccessRedirectUrl,
        FailureRedirectUrl = record.FailureRedirectUrl,
        IsDefault = record.IsDefault,
        IsEnabled = record.IsEnabled,
        Status = record.Status,
        CreatedOnUtc = record.CreatedOnUtc,
        ModifiedOnUtc = record.ModifiedOnUtc
    };

    private static PaymentGatewayEventDto Map(PaymentGatewayEventRecord record, bool includePayload) => new()
    {
        PaymentGatewayEventId = record.PaymentGatewayEventId,
        HotelId = record.HotelId,
        ProviderCode = record.ProviderCode,
        ProviderName = record.ProviderName,
        EventId = record.EventId,
        EventType = record.EventType,
        GatewayOrderId = record.GatewayOrderId,
        GatewayPaymentId = record.GatewayPaymentId,
        PaymentSessionId = record.PaymentSessionId,
        BookingId = record.BookingId,
        BookingNumber = record.BookingNumber,
        RawPayload = includePayload ? record.RawPayload : null,
        HeadersJson = includePayload ? record.HeadersJson : null,
        IsSignatureVerified = record.IsSignatureVerified,
        ProcessingStatus = record.ProcessingStatus,
        ProcessedOnUtc = record.ProcessedOnUtc,
        ErrorMessage = record.ErrorMessage,
        ReceivedOnUtc = record.ReceivedOnUtc
    };

    private static PaymentGatewayRefundDto Map(PaymentGatewayRefundRecord record) => new()
    {
        PaymentGatewayRefundId = record.PaymentGatewayRefundId,
        HotelId = record.HotelId,
        BookingId = record.BookingId,
        BookingNumber = record.BookingNumber,
        PaymentSessionId = record.PaymentSessionId,
        BookingPaymentId = record.BookingPaymentId,
        ProviderCode = record.ProviderCode,
        ProviderName = record.ProviderName,
        GatewayPaymentId = record.GatewayPaymentId,
        GatewayRefundId = record.GatewayRefundId,
        RefundAmount = record.RefundAmount,
        RefundAmountInSubUnits = record.RefundAmountInSubUnits,
        CurrencyCode = record.CurrencyCode,
        RefundReason = record.RefundReason,
        RefundStatus = record.RefundStatus,
        RequestedOnUtc = record.RequestedOnUtc,
        ProcessedOnUtc = record.ProcessedOnUtc,
        FailedOnUtc = record.FailedOnUtc,
        FailureReason = record.FailureReason,
        RefundReceiptNumber = record.RefundReceiptNumber,
        RefundDueAmount = record.RefundDueAmount,
        PaymentStatus = record.PaymentStatus
    };

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
    private static string MapRefundStatus(string status) =>
        status.Equals("Processed", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("Succeeded", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("Success", StringComparison.OrdinalIgnoreCase)
            ? "Processed"
            : status.Equals("Failed", StringComparison.OrdinalIgnoreCase)
                ? "Failed"
                : "Processing";
    private static bool IsExpiredPaymentHold(PaymentSessionRecord session) =>
        session.PaymentSessionStatus.Equals("Expired", StringComparison.OrdinalIgnoreCase);

    private static bool IsExpiredPaymentException(Exception ex) =>
        ex.Message.Contains("booking hold expired", StringComparison.OrdinalIgnoreCase);

    private static int Page(int value) => value < 1 ? 1 : value;
    private static int PageSize(int value) => value is < 1 or > 200 ? 25 : value;
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static Dictionary<string, string[]> Error(string field, string message) => new() { [field] = [message] };
    private static string? Header(IReadOnlyDictionary<string, string> headers, string name) =>
        headers.TryGetValue(name, out var value) ? value : headers.FirstOrDefault(x => x.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;
}

public sealed class CreateGatewayOrderRequest
{
    public string ProviderCode { get; set; } = string.Empty;
    public string? ApiKeyReference { get; set; }
    public string? SecretReference { get; set; }
    public decimal Amount { get; set; }
    public long AmountInSubUnits { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string Receipt { get; set; } = string.Empty;
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerMobile { get; set; }
}

public sealed class CreateGatewayOrderResult
{
    public string GatewayOrderId { get; set; } = string.Empty;
    public string Status { get; set; } = "created";
    public string? PublicKey { get; set; }
    public string RawResponseJson { get; set; } = "{}";
}

public sealed class VerifyPaymentRequest
{
    public string? SecretReference { get; set; }
    public string GatewayOrderId { get; set; } = string.Empty;
    public string GatewayPaymentId { get; set; } = string.Empty;
    public string GatewaySignature { get; set; } = string.Empty;
}

public sealed class VerifyPaymentResult
{
    public bool IsVerified { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class VerifyWebhookRequest
{
    public string ProviderCode { get; set; } = string.Empty;
    public string RawPayload { get; set; } = string.Empty;
    public IReadOnlyDictionary<string, string> Headers { get; set; } = new Dictionary<string, string>();
    public string? WebhookSecretReference { get; set; }
    public string? SignatureHeader { get; set; }
}

public sealed class VerifyWebhookResult
{
    public bool IsVerified { get; set; }
    public bool IsDuplicate { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class CreateRefundRequest
{
    public string? ApiKeyReference { get; set; }
    public string? SecretReference { get; set; }
    public string GatewayPaymentId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public long AmountInSubUnits { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string? Reason { get; set; }
    public string? Receipt { get; set; }
    public Guid? BookingId { get; set; }
    public string? BookingNumber { get; set; }
    public Guid? HotelId { get; set; }
    public Guid? PaymentGatewayRefundId { get; set; }
}

public sealed class RefundResult
{
    public string? GatewayRefundId { get; set; }
    public string Status { get; set; } = "Requested";
    public string RawResponseJson { get; set; } = "{}";
}

public sealed class GatewayPaymentStatusResult
{
    public string GatewayPaymentId { get; set; } = string.Empty;
    public string Status { get; set; } = "unknown";
    public bool IsPaid { get; set; }
    public decimal? Amount { get; set; }
    public long? AmountInSubUnits { get; set; }
    public string? CurrencyCode { get; set; }
}

public sealed class PaymentGatewayWebhookResult
{
    public bool Accepted { get; set; }
    public bool Duplicate { get; set; }
    public string Message { get; set; } = string.Empty;
}

public sealed class GatewayWebhookPayload
{
    public string? EventId { get; set; }
    public string EventType { get; set; } = "unknown";
    public string? GatewayOrderId { get; set; }
    public string? GatewayPaymentId { get; set; }
    public string? GatewayRefundId { get; set; }
    public long? AmountInSubUnits { get; set; }
    public string? CurrencyCode { get; set; }
    public string? PaymentMethod { get; set; }
    public string? RefundStatus { get; set; }
    public bool IsRefund { get; set; }
    public bool IsPaid { get; set; }
    public bool IsFailed { get; set; }
    public string? FailureCode { get; set; }
    public string? FailureReason { get; set; }
}

public static class GatewayWebhookParser
{
    public static GatewayWebhookPayload Parse(string providerCode, string rawPayload)
    {
        using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(rawPayload) ? "{}" : rawPayload);
        var root = document.RootElement;
        var eventType = ReadString(root, "event") ?? ReadString(root, "type") ?? "unknown";
        var eventId = ReadString(root, "id") ?? ReadString(root, "event_id");
        var refund = TryGet(root, "payload", "refund", "entity");
        var payment = TryGet(root, "payload", "payment", "entity") ?? TryGet(root, "data", "object") ?? root;
        var moneyEntity = refund ?? payment;
        var orderId = ReadString(payment, "order_id") ?? ReadString(payment, "razorpay_order_id") ?? ReadString(root, "razorpay_order_id");
        var paymentId = ReadString(refund ?? default, "payment_id") ?? ReadString(payment, "id") ?? ReadString(payment, "payment_id") ?? ReadString(root, "razorpay_payment_id");
        var refundId = ReadString(refund ?? default, "id") ?? ReadString(root, "refund_id") ?? ReadString(root, "razorpay_refund_id");
        var status = ReadString(moneyEntity, "status") ?? eventType;
        var isRefund = refund.HasValue || eventType.StartsWith("refund.", StringComparison.OrdinalIgnoreCase);

        return new GatewayWebhookPayload
        {
            EventId = eventId,
            EventType = eventType,
            GatewayOrderId = orderId,
            GatewayPaymentId = paymentId,
            GatewayRefundId = refundId,
            AmountInSubUnits = ReadInt64(moneyEntity, "amount"),
            CurrencyCode = ReadString(moneyEntity, "currency"),
            PaymentMethod = ReadString(payment, "method"),
            RefundStatus = isRefund ? status : null,
            IsRefund = isRefund,
            IsPaid = !isRefund && (eventType.Contains("captured", StringComparison.OrdinalIgnoreCase) ||
                     eventType.Contains("paid", StringComparison.OrdinalIgnoreCase) ||
                     status.Equals("captured", StringComparison.OrdinalIgnoreCase) ||
                     status.Equals("paid", StringComparison.OrdinalIgnoreCase)),
            IsFailed = !isRefund && (eventType.Contains("failed", StringComparison.OrdinalIgnoreCase) ||
                       status.Equals("failed", StringComparison.OrdinalIgnoreCase)),
            FailureCode = ReadString(moneyEntity, "error_code"),
            FailureReason = ReadString(moneyEntity, "error_description") ?? ReadString(moneyEntity, "failure_reason") ?? ReadString(moneyEntity, "error_reason")
        };
    }

    private static JsonElement? TryGet(JsonElement element, params string[] path)
    {
        var current = element;
        foreach (var segment in path)
        {
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(segment, out current))
            {
                return null;
            }
        }

        return current;
    }

    private static string? ReadString(JsonElement element, string property) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out var value) && value.ValueKind != JsonValueKind.Null
            ? value.ToString()
            : null;

    private static long? ReadInt64(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetInt64(out var number) => number,
            JsonValueKind.String when long.TryParse(value.GetString(), out var number) => number,
            _ => null
        };
    }
}

public sealed class PaymentGatewayValidationException : Exception
{
    public PaymentGatewayValidationException(string message, IDictionary<string, string[]> errors) : base(message) => Errors = errors.ToDictionary(x => x.Key, x => x.Value);
    public Dictionary<string, string[]> Errors { get; }
}

public sealed class PaymentGatewayConflictException : Exception
{
    public PaymentGatewayConflictException(string message) : base(message) { }
}

public sealed class PaymentGatewayNotFoundException : Exception
{
    public PaymentGatewayNotFoundException(string message) : base(message) { }
}

public sealed class PaymentGatewayForbiddenException : UnauthorizedAccessException
{
    public PaymentGatewayForbiddenException(string message) : base(message) { }
}
