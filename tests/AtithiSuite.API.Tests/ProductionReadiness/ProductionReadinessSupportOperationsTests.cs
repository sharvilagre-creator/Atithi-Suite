using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessSupportOperationsTests
{
    [Fact]
    public async Task Failed_notifications_can_be_listed_and_retried_with_a_support_log()
    {
        var repository = new CapturingProductionReadinessRepository();
        var notifications = new CapturingNotificationRepository();
        var service = new ProductionReadinessService(repository, notifications);
        var actorId = Guid.NewGuid();
        var notificationId = notifications.FailedNotificationId;

        var list = await service.ListFailedNotificationsAsync(new FailedNotificationQuery { Page = 2, PageSize = 10 }, CancellationToken.None);
        var retry = await service.RetryFailedNotificationAsync(notificationId, actorId, new SupportOperationRequest { Reason = "Provider recovered" }, CancellationToken.None);

        Assert.Single(list.Items);
        Assert.Equal("Failed", list.Items[0].QueueStatus);
        Assert.Equal("Failed", notifications.LastQueueQuery?.QueueStatus);
        Assert.Equal(notificationId, notifications.RetriedNotificationId);
        Assert.Equal("Succeeded", retry.Status);
        Assert.Contains(repository.SupportOperations, entry => entry.OperationType == "retry-failed-notification" && entry.EntityId == notificationId.ToString());
    }

    [Fact]
    public async Task Failed_payments_are_hotel_scoped_and_retry_records_safe_operation()
    {
        var repository = new CapturingProductionReadinessRepository();
        var payments = new CapturingBookingPaymentRepository();
        var service = new ProductionReadinessService(repository, bookingPaymentRepository: payments);
        var hotelId = Guid.NewGuid();
        var actorId = Guid.NewGuid();

        var unscopedList = await service.ListFailedPaymentsAsync(new FailedPaymentQuery(), CancellationToken.None);
        Assert.Empty(unscopedList.Items);
        Assert.Null(payments.LastPaymentHistoryCommand);

        var list = await service.ListFailedPaymentsAsync(new FailedPaymentQuery { HotelId = hotelId, Page = 1, PageSize = 5 }, CancellationToken.None);
        var retry = await service.RetryFailedPaymentAsync(payments.PaymentId, actorId, new SupportOperationRequest { HotelId = hotelId, Reason = "Gateway timeout cleared" }, CancellationToken.None);

        Assert.Single(list.Items);
        Assert.Equal("Failed", payments.LastPaymentHistoryCommand?.PaymentStatus);
        Assert.Equal(hotelId, payments.LastPaymentHistoryCommand?.HotelId);
        Assert.Equal("Succeeded", retry.Status);
        Assert.Contains(repository.SupportOperations, entry => entry.OperationType == "retry-failed-payment" && entry.EntityId == payments.PaymentId.ToString());
    }

    [Fact]
    public async Task Support_operations_allow_production_recovery_tools_and_reject_unknown_operations()
    {
        var repository = new CapturingProductionReadinessRepository();
        var service = new ProductionReadinessService(repository);
        var actorId = Guid.NewGuid();

        var response = await service.RecordSupportOperationAsync("recalculate-inventory", actorId, new SupportOperationRequest
        {
            HotelId = Guid.NewGuid(),
            EntityName = "RoomInventories",
            Reason = "Inventory mismatch after import"
        }, CancellationToken.None);

        Assert.Equal("Requested", response.Status);
        await Assert.ThrowsAsync<ProductionReadinessValidationException>(() =>
            service.RecordSupportOperationAsync("drop-production-data", actorId, new SupportOperationRequest(), CancellationToken.None));
    }

    [Fact]
    public void System_administration_controller_exposes_support_operation_endpoints()
    {
        var source = File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.API", "Controllers", "SystemAdministrationController.cs"));

        Assert.Contains("failed-notifications", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("failed-payments", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("support-operations", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("readiness-checklists", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("GetSystemHealth", source, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class CapturingProductionReadinessRepository : IProductionReadinessRepository
    {
        public List<SupportOperationLogRecord> SupportOperations { get; } = [];

        public Task<Guid> InsertApiErrorLogAsync(ApiErrorLogRecord record, CancellationToken cancellationToken = default) => Task.FromResult(Guid.NewGuid());
        public Task<PagedResult<ApiErrorLogRecord>> ListApiErrorLogsAsync(ApiErrorLogQuery query, CancellationToken cancellationToken = default) => Task.FromResult(new PagedResult<ApiErrorLogRecord>());
        public Task<ApiErrorLogRecord?> GetApiErrorLogAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<ApiErrorLogRecord?>(null);

        public Task<Guid> InsertSupportOperationAsync(SupportOperationLogRecord record, CancellationToken cancellationToken = default)
        {
            record.Id = Guid.NewGuid();
            SupportOperations.Add(record);
            return Task.FromResult(record.Id);
        }

        public Task<PagedResult<SupportOperationLogRecord>> ListSupportOperationsAsync(PagedQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<SupportOperationLogRecord> { Items = SupportOperations, TotalCount = SupportOperations.Count, PageNumber = query.PageNumber, PageSize = query.PageSize });

        public Task<IdempotencyRecord?> TryCreateIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(record);
        public Task<IdempotencyRecord?> GetIdempotencyRecordAsync(string scope, string idempotencyKey, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);
        public Task<IdempotencyRecord?> CompleteIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);
        public Task<IdempotencyRecord?> FailIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);
        public Task<DatabaseCleanupResult> RunDatabaseCleanupAsync(DatabaseCleanupCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new DatabaseCleanupResult());
        public Task<PagedResult<FileAssetRecord>> ListFileAssetsAsync(FileAssetQuery query, CancellationToken cancellationToken = default) => Task.FromResult(new PagedResult<FileAssetRecord>());
        public Task<FileAssetRecord?> GetFileAssetAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<FileAssetRecord?>(null);
        public Task<IReadOnlyList<ReadinessChecklistRunRecord>> ListReadinessChecklistRunsAsync(ReadinessChecklistRunQuery query, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ReadinessChecklistRunRecord>>([]);
        public Task<IReadOnlyList<ReadinessChecklistItemRecord>> ListReadinessChecklistItemsAsync(Guid runId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ReadinessChecklistItemRecord>>([]);
        public Task<ReadinessChecklistRunRecord?> CreateReadinessChecklistRunAsync(ReadinessChecklistCreateCommand command, CancellationToken cancellationToken = default) => Task.FromResult<ReadinessChecklistRunRecord?>(null);
        public Task<ReadinessChecklistItemRecord?> UpdateReadinessChecklistItemAsync(ReadinessChecklistItemUpdateCommand command, CancellationToken cancellationToken = default) => Task.FromResult<ReadinessChecklistItemRecord?>(null);
        public Task<ReadinessChecklistRunRecord?> ApproveReadinessChecklistRunAsync(ReadinessChecklistApprovalCommand command, CancellationToken cancellationToken = default) => Task.FromResult<ReadinessChecklistRunRecord?>(null);
    }

    private sealed class CapturingNotificationRepository : INotificationRepository
    {
        public Guid FailedNotificationId { get; } = Guid.NewGuid();
        public Guid? RetriedNotificationId { get; private set; }
        public NotificationQueueListCommand? LastQueueQuery { get; private set; }

        public Task<NotificationQueueListResult> GetQueueAsync(NotificationQueueListCommand command, CancellationToken cancellationToken = default)
        {
            LastQueueQuery = command;
            return Task.FromResult(new NotificationQueueListResult
            {
                Items =
                [
                    new NotificationQueueRecord
                    {
                        Id = FailedNotificationId,
                        EventCode = "BOOKING_CONFIRMATION",
                        Channel = "Email",
                        RecipientAddress = "guest@example.test",
                        QueueStatus = "Failed",
                        AttemptCount = 3,
                        MaxAttempts = 3,
                        LastError = "Provider timeout",
                        ScheduledOnUtc = DateTime.UtcNow
                    }
                ],
                TotalCount = 1
            });
        }

        public Task<NotificationQueueRecord?> RetryAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default)
        {
            RetriedNotificationId = id;
            return Task.FromResult<NotificationQueueRecord?>(new NotificationQueueRecord
            {
                Id = id,
                HotelId = Guid.NewGuid(),
                EventCode = "BOOKING_CONFIRMATION",
                Channel = "Email",
                RecipientAddress = "guest@example.test",
                QueueStatus = "Pending"
            });
        }

        public Task<NotificationDashboardRecord> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationTemplateListResult> GetTemplatesAsync(NotificationTemplateListCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationTemplateRecord?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationTemplateRecord?> SaveTemplateAsync(NotificationTemplateSaveCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> DeleteTemplateAsync(Guid id, Guid? actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<NotificationTemplateVariableRecord>> GetTemplateVariablesAsync(string? templateType, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationQueueRecord?> EnqueueAsync(NotificationEnqueueCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationQueueRecord?> GetQueueItemAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<NotificationQueueRecord>> ClaimDueQueueAsync(NotificationClaimDueCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<NotificationQueueRecord>> RetryFailedDueAsync(NotificationRetryFailedDueCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task MarkSentAsync(NotificationMarkSentCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task MarkFailedAsync(NotificationMarkFailedCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationQueueRecord?> CancelAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationQueueRecord?> MarkSkippedAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationLogListResult> GetLogsAsync(NotificationLogListCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationLogRecord?> GetLogAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationLogRecord?> CreateLogAsync(NotificationCreateLogCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationQueueRecord?> ResendLogAsync(Guid logId, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<NotificationProviderSettingRecord>> GetProviderSettingsAsync(Guid? hotelId, string? channel, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationProviderSettingRecord?> SaveProviderSettingAsync(NotificationProviderSettingSaveCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<InAppNotificationListResult> GetInAppNotificationsAsync(InAppNotificationListCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<InAppNotificationRecord?> CreateInAppNotificationAsync(InAppNotificationCreateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<InAppNotificationRecord?> MarkInAppNotificationReadAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationReminderScheduleListResult> GetReminderSchedulesAsync(NotificationReminderScheduleListCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationReminderScheduleRecord?> SaveReminderScheduleAsync(NotificationReminderScheduleSaveCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ManagerSummaryScheduleListResult> GetManagerSummarySchedulesAsync(Guid? hotelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ManagerSummaryScheduleRecord?> SaveManagerSummaryScheduleAsync(ManagerSummaryScheduleSaveCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationRuleListResult> GetRulesAsync(NotificationRuleListCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NotificationRuleRecord?> SaveRuleAsync(NotificationRuleSaveCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class CapturingBookingPaymentRepository : IBookingPaymentRepository
    {
        public Guid PaymentId { get; } = Guid.NewGuid();
        public PaymentHistoryCommand? LastPaymentHistoryCommand { get; private set; }

        public Task<HotelPaymentHistoryResult> GetPaymentHistoryAsync(PaymentHistoryCommand command, CancellationToken cancellationToken = default)
        {
            LastPaymentHistoryCommand = command;
            return Task.FromResult(new HotelPaymentHistoryResult
            {
                Items =
                [
                    new HotelPaymentHistoryRecord
                    {
                        PaymentId = PaymentId,
                        BookingNumber = "BK-100",
                        GuestName = "Demo Guest",
                        PaymentType = "BookingPayment",
                        PaymentDirection = "In",
                        PaymentAmount = 100,
                        CurrencyCode = "INR",
                        PaymentStatus = "Failed",
                        TransactionReference = "gw-timeout"
                    }
                ],
                TotalCount = 1
            });
        }

        public Task<BookingPaymentSummaryRecord?> GetPaymentSummaryAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<BookingPaymentHistoryRecord>> GetBookingPaymentsAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CollectPaymentResult?> CollectPaymentAsync(CollectPaymentCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PaymentReceiptRecord?> GetReceiptAsync(Guid paymentId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPaymentDueResult> GetBookingsDueAsync(BookingPaymentDueCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RefundDueResult> GetRefundsDueAsync(RefundDueCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProcessRefundResult?> ProcessRefundAsync(ProcessRefundCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<BookingRefundHistoryRecord>> GetBookingRefundsAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
