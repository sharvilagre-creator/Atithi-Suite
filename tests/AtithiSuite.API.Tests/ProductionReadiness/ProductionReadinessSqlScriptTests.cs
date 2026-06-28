using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessSqlScriptTests
{
    [Fact]
    public void Migration_creates_required_system_administration_tables()
    {
        var sql = ReadSql();

        string[] requiredTables =
        [
            "dbo.AuditLogs",
            "dbo.ApiErrorLogs",
            "dbo.BackgroundJobDefinitions",
            "dbo.BackgroundJobRuns",
            "dbo.HealthCheckSnapshots",
            "dbo.IdempotencyRecords",
            "dbo.FileAssets",
            "dbo.FileAssetPolicies",
            "dbo.SupportOperationLogs",
            "dbo.ReadinessChecklistRuns",
            "dbo.ReadinessChecklistItems"
        ];

        foreach (var table in requiredTables)
        {
            Assert.Contains(table, sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Migration_exposes_foundational_system_administration_stored_procedures()
    {
        var sql = ReadSql();

        string[] requiredProcedures =
        [
            "sp_System_Audit_Insert",
            "sp_System_Audit_List",
            "sp_System_Audit_Get",
            "sp_System_ApiError_Insert",
            "sp_System_ApiError_List",
            "sp_System_ApiError_Get",
            "sp_System_BackgroundJobs_List",
            "sp_System_BackgroundJobRuns_List",
            "sp_System_BackgroundJobRun_Create",
            "sp_System_BackgroundJobRun_EnqueueScheduled",
            "sp_System_BackgroundJobRun_ClaimNext",
            "sp_System_BackgroundJobRun_Heartbeat",
            "sp_System_BackgroundJobRuns_MarkStale",
            "sp_System_BackgroundJobRun_Complete",
            "sp_System_BackgroundJob_SetEnabled",
            "sp_System_BackgroundJobHeartbeat_Upsert",
            "sp_System_SupportOperation_Insert",
            "sp_System_SupportOperation_List",
            "sp_System_HealthSnapshots_List",
            "sp_System_FileAssets_List",
            "sp_System_FileAsset_Get",
            "sp_System_FileAsset_Create",
            "sp_System_FileAsset_MarkDeleted",
            "sp_System_ReadinessChecklistRuns_List",
            "sp_System_ReadinessChecklistItems_List",
            "sp_System_ReadinessChecklistRun_Create",
            "sp_System_ReadinessChecklistItem_Update",
            "sp_System_ReadinessChecklistRun_Approve",
            "sp_System_Idempotency_TryCreate",
            "sp_System_Idempotency_Get",
            "sp_System_Idempotency_Complete",
            "sp_System_Idempotency_Fail",
            "sp_System_DatabaseCleanup_Run"
        ];

        foreach (var procedure in requiredProcedures)
        {
            Assert.Contains($"PROCEDURE dbo.{procedure}", sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Migration_keeps_identity_audit_helpers_compatible_with_normalized_audit_table()
    {
        var sql = ReadSql();

        Assert.Contains("PROCEDURE dbo.sp_IdentityAccess_Audit_Insert", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PROCEDURE dbo.sp_IdentityAccess_Audit_List", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("INSERT INTO dbo.AuditLogs (UserId, ActionType, EntityName, EntityId, HotelId, TraceId, IpAddress, UserAgent, OldValueJson, NewValueJson)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("a.Id AS AuditLogId", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("a.ActionType AS Action", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Migration_seeds_required_permission_catalog_when_permissions_table_exists()
    {
        var sql = ReadSql();

        Assert.Contains("IF OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL", sql, StringComparison.OrdinalIgnoreCase);

        string[] requiredPermissions =
        [
            "booking.view",
            "booking.create",
            "booking.edit",
            "booking.cancel",
            "booking.no-show",
            "payment.collect",
            "payment.refund",
            "checkin.perform",
            "checkout.perform",
            "folio.post-charge",
            "folio.void-charge",
            "housekeeping.task.update",
            "maintenance.request.update",
            "report.view",
            "notification.manage",
            "customer.api.access",
            "admin.manage",
            "finance.coa.view",
            "finance.coa.manage",
            "finance.ledger-mapping.view",
            "finance.ledger-mapping.manage",
            "finance.period.view",
            "finance.period.manage",
            "finance.period.lock",
            "finance.period.reopen",
            "finance.posting.view",
            "finance.posting.retry",
            "finance.posting.manual",
            "finance.journal.view",
            "finance.journal.create",
            "finance.journal.post",
            "finance.journal.reverse",
            "finance.receivable.view",
            "finance.receivable.adjust",
            "finance.cashier.open",
            "finance.cashier.close",
            "finance.cashier.approve",
            "finance.bank-recon.view",
            "finance.bank-recon.manage",
            "finance.tax.view",
            "finance.tax.export",
            "finance.report.trial-balance",
            "finance.report.general-ledger",
            "finance.report.profit-loss",
            "finance.report.balance-sheet",
            "finance.report.receivables",
            "finance.report.tax",
            "finance.export"
        ];

        foreach (var permission in requiredPermissions)
        {
            Assert.Contains(permission, sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Migration_adds_foundational_indexes_for_operational_queries()
    {
        var sql = ReadSql();

        string[] requiredIndexes =
        [
            "IX_AuditLogs_Hotel_Date",
            "IX_AuditLogs_Entity",
            "IX_ApiErrorLogs_Status_Date",
            "IX_ApiErrorLogs_Cleanup",
            "IX_ApiErrorLogs_TraceId",
            "IX_BackgroundJobRuns_Job_Date",
            "IX_HealthCheckSnapshots_Component_Date",
            "IX_FileAssets_RelatedEntity",
            "IX_IdempotencyRecords_Cleanup",
            "IX_SupportOperationLogs_Cleanup",
            "UQ_IdempotencyRecords_Scope_Key",
            "UQ_Bookings_Hotel_BookingNumber",
            "UQ_Invoices_Hotel_InvoiceNumber",
            "UQ_BookingPayments_Hotel_ReceiptNumber",
            "UQ_BookingPayments_Hotel_IdempotencyKey",
            "UQ_BookingPayments_Hotel_GatewayTransaction",
            "UQ_GuestFolios_ActiveMain",
            "IX_BookingRoomAssignments_Room_Date_Active",
            "IX_RoomMaintenanceBlocks_Room_Date_Active",
            "IX_RoomInventories_Hotel_RoomType_Date",
            "IX_Bookings_Hotel_CheckInDate",
            "IX_Bookings_Hotel_CheckoutDate",
            "IX_Bookings_Hotel_BookingStatus",
            "IX_BookingPayments_Hotel_PaidOnUtc",
            "IX_Invoices_Hotel_InvoiceDateUtc",
            "IX_FolioCharges_Hotel_ChargeDateUtc",
            "IX_NotificationQueue_Status_ScheduledOnUtc",
            "IX_NotificationQueue_Cleanup",
            "IX_NotificationLogs_Cleanup",
            "IX_ReportExportHistories_Cleanup"
        ];

        foreach (var index in requiredIndexes)
        {
            Assert.Contains(index, sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Database_cleanup_batches_deletes_and_caps_batch_size()
    {
        var sql = ReadSql();

        string[] requiredCleanupGuards =
        [
            "@BatchSize INT = 1000",
            "WHEN @BatchSize > 10000 THEN 10000",
            "DECLARE @RowsDeleted INT = 1",
            "WHILE @RowsDeleted > 0",
            "DELETE TOP (@BatchSize)",
            "SET @ApiErrorLogsDeleted = @ApiErrorLogsDeleted + @RowsDeleted",
            "SET @ReportExportHistoriesDeleted = @ReportExportHistoriesDeleted + @RowsDeleted"
        ];

        foreach (var guard in requiredCleanupGuards)
        {
            Assert.Contains(guard, sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Migration_adds_required_concurrency_constraints_and_replay_guards()
    {
        var sql = ReadSql();

        string[] requiredGuards =
        [
            "CK_RoomInventories_NonNegative",
            "CK_RoomInventories_Capacity",
            "ALTER TABLE dbo.BookingPayments ADD IdempotencyKey",
            "ALTER TABLE dbo.BookingRoomAssignments ADD RowVersion",
            "WITH (UPDLOCK, HOLDLOCK)",
            "@ExistingRequestHash <> @RequestHash",
            "THROW 51080",
            "lastRun.Status IN ('Failed', 'Cancelled', 'TimedOut') THEN lastRun.Status",
            "sys.sp_getapplock",
            "LeaseUntilUtc",
            "HeartbeatOnUtc"
        ];

        foreach (var guard in requiredGuards)
        {
            Assert.Contains(guard, sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Roomavailability_removal_migration_is_discoverable_and_guarded()
    {
        var sql = ReadRoomAvailabilityRemovalSql();

        Assert.Contains("RoomAvailabilityRemovalAudit", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@CanDropRoomAvailability", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@UnresolvedBookedRows", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DROP TABLE dbo.RoomAvailability", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoomInventories", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoomMaintenanceBlocks", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Migration_seeds_required_background_jobs_and_run_state_guards()
    {
        var sql = ReadSql();

        string[] requiredJobs =
        [
            "BookingHoldExpiryJob",
            "RoomBlockExpiryJob",
            "NotificationDispatchJob",
            "NotificationRetryJob",
            "CheckInReminderJob",
            "CheckoutReminderJob",
            "PaymentReminderJob",
            "DailyManagerSummaryJob",
            "HousekeepingOverdueTaskJob",
            "MaintenanceOverdueRequestJob",
            "ReportAggregationJob",
            "DatabaseCleanupJob"
        ];

        foreach (var job in requiredJobs)
        {
            Assert.Contains(job, sql, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("CK_BackgroundJobDefinitions_ConcurrencyPolicy", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("SkipIfRunning", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CK_BackgroundJobRuns_Status", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("'Queued','Running','Succeeded','Failed','Cancelled','Disabled','Skipped','TimedOut'", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DurationMs = DATEDIFF(MILLISECOND, StartedOnUtc, SYSUTCDATETIME())", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_System_BackgroundJobHeartbeat_Upsert", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("LastHeartbeatOnUtc", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("HeartbeatMessage", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("IX_BackgroundJobRuns_Queue", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("IX_BackgroundJobRuns_RunningLease", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Migration_adds_go_live_constraints_file_policies_and_checklist_seeds()
    {
        var sql = ReadSql();

        string[] requiredConstraintsAndPolicies =
        [
            "CK_Bookings_CheckoutAfterCheckin",
            "CK_BookingPayments_AmountPositive",
            "UQ_BookingGuests_PrimaryGuest",
            "UQ_GuestFolios_ActiveMain",
            "trg_BookingRoomAssignments_PreventOverlap",
            "UQ_OwnerHotels_ActiveDefault",
            "trg_RoomMaintenanceBlocks_DateConsistency",
            "FileAssetPolicies",
            "HotelGallery",
            "RoomPhoto",
            "Logo",
            "GuestIdProof",
            "Invoice",
            "Receipt",
            "RegistrationCard",
            "PaymentDocument",
            "BACKUP-RESTORE",
            "PERFORMANCE-SMOKE",
            "UAT-SIGNOFF",
            "MONITORING-ALERTS",
            "ROLLBACK-PLAN"
        ];

        foreach (var item in requiredConstraintsAndPolicies)
        {
            Assert.Contains(item, sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static string ReadSql() =>
        File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "SystemAdministration", "production-readiness-hardening.sql"));

    private static string ReadRoomAvailabilityRemovalSql() =>
        File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "RoomSetup", "remove-roomavailability-migration.sql"));
}
