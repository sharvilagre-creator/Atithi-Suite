using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.PaymentGateway;

internal sealed class RecordingPaymentGatewayRepository : IPaymentGatewayRepository
{
    public static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid BookingId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid SessionId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid SettingId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private readonly HashSet<string> _receivedEventIds = new(StringComparer.OrdinalIgnoreCase);

    public PaymentGatewayProviderRecord Provider { get; set; } = new()
    {
        Id = 1,
        ProviderCode = "RAZORPAY",
        ProviderName = "Razorpay",
        SupportsRefund = true,
        SupportsWebhook = true,
        SupportsPartialPayment = true,
        DisplayOrder = 1,
        Status = "Active"
    };

    public PaymentGatewaySettingRecord Setting { get; set; } = new()
    {
        Id = SettingId,
        HotelId = HotelId,
        ProviderId = 1,
        ProviderCode = "RAZORPAY",
        ProviderName = "Razorpay",
        Environment = "Sandbox",
        ApiKeyReference = "KeyVault:RazorpayKeyId",
        SecretReference = "KeyVault:RazorpayKeySecret",
        WebhookSecretReference = "KeyVault:RazorpayWebhookSecret",
        IsDefault = true,
        IsEnabled = true,
        Status = "Active",
        CreatedOnUtc = DateTime.UtcNow
    };

    public PaymentSessionRecord? Session { get; set; } = DefaultSession();
    public PaymentSessionRecord? LatestSession { get; set; }
    public PaymentGatewayEventRecord? GatewayEvent { get; set; }
    public GatewayRefundCandidateRecord? RefundCandidate { get; set; }
    public PaymentGatewayRefundRecord? GatewayRefund { get; set; }
    public int ExpireResult { get; set; }
    public Exception? ExpireException { get; set; }
    public DateTime? LastExpireUtcNow { get; private set; }
    public Guid? LastExpireActorId { get; private set; }
    public PaymentSessionListQuery? LastSessionQuery { get; private set; }
    public PaymentGatewayEventListQuery? LastEventQuery { get; private set; }
    public SavePaymentGatewaySettingCommand? SavedSetting { get; private set; }
    public CreatePaymentSessionCommand? CreatedSessionCommand { get; private set; }
    public UpdatePaymentSessionProviderCommand? UpdatedSessionProvider { get; private set; }
    public List<RecordPaymentGatewayEventCommand> InsertedEvents { get; } = [];
    public List<ProcessGatewayPaymentSuccessCommand> SuccessCommands { get; } = [];
    public List<MarkGatewayPaymentFailedCommand> FailedCommands { get; } = [];
    public List<CreateGatewayRefundCommand> CreatedRefunds { get; } = [];
    public List<CompleteGatewayRefundCommand> CompletedRefunds { get; } = [];

    public Task<IReadOnlyList<PaymentGatewayProviderRecord>> ListProvidersAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PaymentGatewayProviderRecord>>([Provider]);

    public Task<PaymentGatewayProviderRecord?> GetProviderAsync(string providerCode, CancellationToken cancellationToken = default) =>
        Task.FromResult<PaymentGatewayProviderRecord?>(Provider.ProviderCode.Equals(providerCode, StringComparison.OrdinalIgnoreCase) ? Provider : null);

    public Task<IReadOnlyList<PaymentGatewaySettingRecord>> ListSettingsAsync(Guid? hotelId, CancellationToken cancellationToken = default)
    {
        var settings = !hotelId.HasValue || hotelId == Setting.HotelId
            ? new[] { Setting }
            : Array.Empty<PaymentGatewaySettingRecord>();
        return Task.FromResult<IReadOnlyList<PaymentGatewaySettingRecord>>(settings);
    }

    public Task<PaymentGatewaySettingRecord?> GetDefaultSettingAsync(Guid hotelId, string? providerCode, CancellationToken cancellationToken = default)
    {
        var matches = Setting.HotelId == hotelId &&
            (string.IsNullOrWhiteSpace(providerCode) || Setting.ProviderCode.Equals(providerCode, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult<PaymentGatewaySettingRecord?>(matches ? Setting : null);
    }

    public Task<PaymentGatewaySettingRecord> SaveSettingAsync(SavePaymentGatewaySettingCommand command, CancellationToken cancellationToken = default)
    {
        SavedSetting = command;
        Setting = new PaymentGatewaySettingRecord
        {
            Id = command.Id ?? SettingId,
            HotelId = command.HotelId,
            ProviderId = Provider.Id,
            ProviderCode = command.ProviderCode,
            ProviderName = Provider.ProviderName,
            Environment = command.Environment,
            MerchantId = command.MerchantId,
            ApiKeyReference = command.ApiKeyReference,
            SecretReference = command.SecretReference,
            WebhookSecretReference = command.WebhookSecretReference,
            WebhookUrl = command.WebhookUrl,
            SuccessRedirectUrl = command.SuccessRedirectUrl,
            FailureRedirectUrl = command.FailureRedirectUrl,
            IsDefault = command.IsDefault,
            IsEnabled = command.IsEnabled,
            Status = command.Status,
            CreatedOnUtc = DateTime.UtcNow,
            ModifiedOnUtc = DateTime.UtcNow
        };
        return Task.FromResult(Setting);
    }

    public Task<PaymentSessionRecord> CreatePaymentSessionAsync(CreatePaymentSessionCommand command, CancellationToken cancellationToken = default)
    {
        CreatedSessionCommand = command;
        Session = new PaymentSessionRecord
        {
            PaymentSessionId = SessionId,
            HotelId = command.HotelId,
            BookingId = command.BookingId,
            BookingNumber = "BK-1001",
            PaymentGatewaySettingId = command.PaymentGatewaySettingId,
            ProviderId = command.ProviderId,
            ProviderCode = Setting.ProviderCode,
            ProviderName = Setting.ProviderName,
            SessionNumber = command.SessionNumber,
            Amount = command.Amount,
            AmountInSubUnits = command.AmountInSubUnits,
            CurrencyCode = command.CurrencyCode,
            PaymentPurpose = command.PaymentPurpose,
            PaymentSessionStatus = "Created",
            CustomerName = command.CustomerName,
            CustomerEmail = command.CustomerEmail,
            CustomerMobile = command.CustomerMobile,
            ReturnUrl = command.ReturnUrl,
            CancelUrl = command.CancelUrl,
            ExpiresOnUtc = command.ExpiresOnUtc,
            InitiatedOnUtc = DateTime.UtcNow,
            CreatedOnUtc = DateTime.UtcNow,
            ApiKeyReference = Setting.ApiKeyReference,
            SecretReference = Setting.SecretReference,
            WebhookSecretReference = Setting.WebhookSecretReference
        };
        return Task.FromResult(Session);
    }

    public Task UpdatePaymentSessionProviderAsync(UpdatePaymentSessionProviderCommand command, CancellationToken cancellationToken = default)
    {
        UpdatedSessionProvider = command;
        if (Session is not null)
        {
            Session.GatewayOrderId = command.GatewayOrderId;
            Session.GatewayPaymentId = command.GatewayPaymentId ?? Session.GatewayPaymentId;
            Session.GatewaySignature = command.GatewaySignature ?? Session.GatewaySignature;
            Session.PaymentSessionStatus = command.PaymentSessionStatus;
            Session.FailureCode = command.FailureCode;
            Session.FailureReason = command.FailureReason;
        }

        return Task.CompletedTask;
    }

    public Task<PaymentSessionRecord?> GetPaymentSessionAsync(Guid paymentSessionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<PaymentSessionRecord?>(Session?.PaymentSessionId == paymentSessionId ? Session : null);

    public Task<PaymentSessionRecord?> GetLatestPaymentSessionForBookingAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
        Task.FromResult<PaymentSessionRecord?>((LatestSession ?? Session)?.BookingId == bookingId ? LatestSession ?? Session : null);

    public Task<PaymentSessionRecord?> GetPaymentSessionByGatewayOrderAsync(int providerId, string gatewayOrderId, CancellationToken cancellationToken = default) =>
        Task.FromResult<PaymentSessionRecord?>(Session is not null && Session.ProviderId == providerId && Session.GatewayOrderId == gatewayOrderId ? Session : null);

    public Task<PaymentSessionRecord?> GetPaymentSessionByGatewayPaymentAsync(int providerId, string gatewayPaymentId, CancellationToken cancellationToken = default) =>
        Task.FromResult<PaymentSessionRecord?>(Session is not null && Session.ProviderId == providerId && Session.GatewayPaymentId == gatewayPaymentId ? Session : null);

    public Task<PagedResult<PaymentSessionListRecord>> ListPaymentSessionsAsync(PaymentSessionListQuery query, CancellationToken cancellationToken = default)
    {
        LastSessionQuery = query;
        var items = Session is null ? Array.Empty<PaymentSessionListRecord>() : new[] { ToListRecord(Session) };
        return Task.FromResult(new PagedResult<PaymentSessionListRecord>
        {
            Items = items,
            TotalCount = items.Length,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize
        });
    }

    public Task<PaymentGatewayEventRecord> InsertGatewayEventAsync(RecordPaymentGatewayEventCommand command, CancellationToken cancellationToken = default)
    {
        InsertedEvents.Add(command);
        var duplicate = !string.IsNullOrWhiteSpace(command.EventId) && !_receivedEventIds.Add(command.EventId);
        var record = new PaymentGatewayEventRecord
        {
            PaymentGatewayEventId = Guid.NewGuid(),
            HotelId = command.HotelId,
            ProviderId = command.ProviderId,
            ProviderCode = Provider.ProviderCode,
            ProviderName = Provider.ProviderName,
            EventId = command.EventId,
            EventType = command.EventType,
            GatewayOrderId = command.GatewayOrderId,
            GatewayPaymentId = command.GatewayPaymentId,
            PaymentSessionId = command.PaymentSessionId,
            BookingId = command.BookingId,
            BookingNumber = Session?.BookingNumber,
            RawPayload = command.RawPayload,
            HeadersJson = command.HeadersJson,
            SignatureHeader = command.SignatureHeader,
            IsSignatureVerified = command.IsSignatureVerified,
            ProcessingStatus = duplicate ? "Duplicate" : command.ProcessingStatus,
            ErrorMessage = command.ErrorMessage,
            ReceivedOnUtc = DateTime.UtcNow
        };
        GatewayEvent = record;
        return Task.FromResult(record);
    }

    public Task<PagedResult<PaymentGatewayEventRecord>> ListGatewayEventsAsync(PaymentGatewayEventListQuery query, CancellationToken cancellationToken = default)
    {
        LastEventQuery = query;
        var items = GatewayEvent is null ? Array.Empty<PaymentGatewayEventRecord>() : new[] { GatewayEvent };
        return Task.FromResult(new PagedResult<PaymentGatewayEventRecord>
        {
            Items = items,
            TotalCount = items.Length,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize
        });
    }

    public Task<PaymentGatewayEventRecord?> GetGatewayEventAsync(Guid eventId, CancellationToken cancellationToken = default) =>
        Task.FromResult<PaymentGatewayEventRecord?>(GatewayEvent?.PaymentGatewayEventId == eventId ? GatewayEvent : null);

    public Task MarkGatewayEventAsync(Guid eventId, string processingStatus, string? errorMessage, CancellationToken cancellationToken = default)
    {
        if (GatewayEvent?.PaymentGatewayEventId == eventId)
        {
            GatewayEvent.ProcessingStatus = processingStatus;
            GatewayEvent.ErrorMessage = errorMessage;
            GatewayEvent.ProcessedOnUtc = DateTime.UtcNow;
        }

        return Task.CompletedTask;
    }

    public Task<PaymentSuccessProcessingResult> ProcessSuccessfulPaymentAsync(ProcessGatewayPaymentSuccessCommand command, CancellationToken cancellationToken = default)
    {
        SuccessCommands.Add(command);
        if (Session is not null)
        {
            Session.PaymentSessionStatus = "Paid";
            Session.GatewayPaymentId = command.GatewayPaymentId;
        }

        return Task.FromResult(new PaymentSuccessProcessingResult
        {
            PaymentSessionId = command.PaymentSessionId,
            BookingId = Session?.BookingId ?? BookingId,
            BookingNumber = Session?.BookingNumber ?? "BK-1001",
            BookingPaymentId = Guid.NewGuid(),
            ReceiptNumber = "RCT-1001",
            BookingStatus = "Confirmed",
            PaymentStatus = "Paid"
        });
    }

    public Task MarkPaymentFailedAsync(MarkGatewayPaymentFailedCommand command, CancellationToken cancellationToken = default)
    {
        FailedCommands.Add(command);
        if (Session is not null)
        {
            Session.PaymentSessionStatus = "Failed";
            Session.GatewayPaymentId = command.GatewayPaymentId;
            Session.FailureCode = command.FailureCode;
            Session.FailureReason = command.FailureReason;
        }

        return Task.CompletedTask;
    }

    public Task<int> ExpirePaymentHoldsAsync(DateTime utcNow, Guid actorId, CancellationToken cancellationToken = default)
    {
        LastExpireUtcNow = utcNow;
        LastExpireActorId = actorId;
        return ExpireException is not null
            ? Task.FromException<int>(ExpireException)
            : Task.FromResult(ExpireResult);
    }

    public Task<GatewayRefundCandidateRecord?> GetRefundCandidateAsync(Guid bookingId, Guid? paymentSessionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<GatewayRefundCandidateRecord?>(RefundCandidate?.BookingId == bookingId ? RefundCandidate : null);

    public Task<PaymentGatewayRefundRecord> CreateGatewayRefundAsync(CreateGatewayRefundCommand command, CancellationToken cancellationToken = default)
    {
        CreatedRefunds.Add(command);
        GatewayRefund = new PaymentGatewayRefundRecord
        {
            PaymentGatewayRefundId = command.PaymentGatewayRefundId,
            HotelId = command.HotelId,
            BookingId = command.BookingId,
            BookingNumber = "BK-1001",
            PaymentSessionId = command.PaymentSessionId,
            ProviderId = command.ProviderId,
            ProviderCode = Provider.ProviderCode,
            ProviderName = Provider.ProviderName,
            GatewayPaymentId = command.GatewayPaymentId,
            RefundAmount = command.RefundAmount,
            RefundAmountInSubUnits = command.RefundAmountInSubUnits,
            CurrencyCode = command.CurrencyCode,
            RefundReason = command.RefundReason,
            RefundStatus = "Requested",
            RequestedOnUtc = DateTime.UtcNow
        };
        return Task.FromResult(GatewayRefund);
    }

    public Task<PaymentGatewayRefundRecord> CompleteGatewayRefundAsync(CompleteGatewayRefundCommand command, CancellationToken cancellationToken = default)
    {
        CompletedRefunds.Add(command);
        GatewayRefund ??= new PaymentGatewayRefundRecord { PaymentGatewayRefundId = command.PaymentGatewayRefundId };
        GatewayRefund.GatewayRefundId = command.GatewayRefundId;
        GatewayRefund.RefundStatus = command.RefundStatus;
        GatewayRefund.FailureReason = command.FailureReason;
        if (command.PaymentGatewayEventId.HasValue && GatewayEvent?.PaymentGatewayEventId == command.PaymentGatewayEventId.Value)
        {
            GatewayEvent.ProcessingStatus = "Processed";
            GatewayEvent.ErrorMessage = command.FailureReason;
            GatewayEvent.ProcessedOnUtc = DateTime.UtcNow;
        }
        return Task.FromResult(GatewayRefund);
    }

    public Task<PaymentGatewayRefundRecord?> GetGatewayRefundAsync(Guid paymentGatewayRefundId, CancellationToken cancellationToken = default) =>
        Task.FromResult<PaymentGatewayRefundRecord?>(GatewayRefund?.PaymentGatewayRefundId == paymentGatewayRefundId ? GatewayRefund : null);

    public Task<PaymentGatewayRefundRecord?> GetGatewayRefundByGatewayRefundIdAsync(int providerId, string gatewayRefundId, CancellationToken cancellationToken = default) =>
        Task.FromResult<PaymentGatewayRefundRecord?>(GatewayRefund is not null && GatewayRefund.ProviderId == providerId && GatewayRefund.GatewayRefundId == gatewayRefundId ? GatewayRefund : null);

    public static PaymentSessionRecord DefaultSession() => new()
    {
        PaymentSessionId = SessionId,
        HotelId = HotelId,
        BookingId = BookingId,
        BookingNumber = "BK-1001",
        PaymentGatewaySettingId = SettingId,
        ProviderId = 1,
        ProviderCode = "RAZORPAY",
        ProviderName = "Razorpay",
        SessionNumber = "PS-1001",
        GatewayOrderId = "order_test_1",
        Amount = 2000m,
        AmountInSubUnits = 200000,
        CurrencyCode = "INR",
        PaymentPurpose = "BookingPayment",
        PaymentSessionStatus = "Created",
        CustomerName = "Raj Patel",
        CustomerEmail = "raj@example.com",
        CustomerMobile = "+919876543210",
        ExpiresOnUtc = DateTime.UtcNow.AddMinutes(15),
        InitiatedOnUtc = DateTime.UtcNow,
        CreatedOnUtc = DateTime.UtcNow,
        ApiKeyReference = "KeyVault:RazorpayKeyId",
        SecretReference = "KeyVault:RazorpayKeySecret",
        WebhookSecretReference = "KeyVault:RazorpayWebhookSecret"
    };

    private static PaymentSessionListRecord ToListRecord(PaymentSessionRecord session) => new()
    {
        PaymentSessionId = session.PaymentSessionId,
        HotelId = session.HotelId,
        BookingId = session.BookingId,
        BookingNumber = session.BookingNumber,
        PaymentGatewaySettingId = session.PaymentGatewaySettingId,
        ProviderId = session.ProviderId,
        ProviderCode = session.ProviderCode,
        ProviderName = session.ProviderName,
        SessionNumber = session.SessionNumber,
        GatewayOrderId = session.GatewayOrderId,
        GatewayPaymentId = session.GatewayPaymentId,
        GatewaySignature = session.GatewaySignature,
        Amount = session.Amount,
        AmountInSubUnits = session.AmountInSubUnits,
        CurrencyCode = session.CurrencyCode,
        PaymentPurpose = session.PaymentPurpose,
        PaymentSessionStatus = session.PaymentSessionStatus,
        CustomerName = session.CustomerName,
        CustomerEmail = session.CustomerEmail,
        CustomerMobile = session.CustomerMobile,
        ReturnUrl = session.ReturnUrl,
        CancelUrl = session.CancelUrl,
        ExpiresOnUtc = session.ExpiresOnUtc,
        InitiatedOnUtc = session.InitiatedOnUtc,
        CreatedOnUtc = session.CreatedOnUtc,
        ApiKeyReference = session.ApiKeyReference,
        SecretReference = session.SecretReference,
        WebhookSecretReference = session.WebhookSecretReference,
        FailureCode = session.FailureCode,
        FailureReason = session.FailureReason
    };
}

internal sealed class RecordingPaymentGatewayService : IPaymentGatewayService
{
    public CreateGatewayOrderResult OrderResult { get; set; } = new()
    {
        GatewayOrderId = "order_test_1",
        PublicKey = "rzp_test_public",
        RawResponseJson = """{"id":"order_test_1","status":"created"}"""
    };

    public VerifyWebhookResult WebhookResult { get; set; } = new() { IsVerified = true };
    public GatewayPaymentStatusResult PaymentStatusResult { get; set; } = new()
    {
        GatewayPaymentId = "pay_test_1",
        Status = "captured",
        IsPaid = true,
        Amount = 2000m,
        AmountInSubUnits = 200000,
        CurrencyCode = "INR"
    };

    public List<CreateGatewayOrderRequest> OrderRequests { get; } = [];
    public List<VerifyWebhookRequest> WebhookRequests { get; } = [];
    public List<CreateRefundRequest> RefundRequests { get; } = [];

    public Task<CreateGatewayOrderResult> CreateOrderAsync(CreateGatewayOrderRequest request, CancellationToken cancellationToken = default)
    {
        OrderRequests.Add(request);
        return Task.FromResult(OrderResult);
    }

    public Task<VerifyPaymentResult> VerifyPaymentAsync(VerifyPaymentRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new VerifyPaymentResult { IsVerified = true });

    public Task<VerifyWebhookResult> VerifyWebhookAsync(VerifyWebhookRequest request, CancellationToken cancellationToken = default)
    {
        WebhookRequests.Add(request);
        return Task.FromResult(WebhookResult);
    }

    public Task<RefundResult> CreateRefundAsync(CreateRefundRequest request, CancellationToken cancellationToken = default)
    {
        RefundRequests.Add(request);
        return Task.FromResult(new RefundResult { GatewayRefundId = "rfnd_test_1", Status = "Processing" });
    }

    public Task<GatewayPaymentStatusResult> GetPaymentStatusAsync(string gatewayPaymentId, CancellationToken cancellationToken = default) =>
        Task.FromResult(PaymentStatusResult);
}

internal sealed class RecordingPaymentGatewayFactory(IPaymentGatewayService gateway) : IPaymentGatewayFactory
{
    public IPaymentGatewayService GetService(string providerCode) => gateway;
}

internal sealed class RecordingNotifications : INotificationEventPublisher
{
    public List<NotificationEventPayload> Published { get; } = [];

    public Task PublishAsync(NotificationEventPayload payload, CancellationToken cancellationToken = default)
    {
        Published.Add(payload);
        return Task.CompletedTask;
    }
}
