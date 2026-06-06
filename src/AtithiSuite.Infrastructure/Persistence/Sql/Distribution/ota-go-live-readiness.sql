SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.OtaGoLiveChecklists', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaGoLiveChecklists
    (
        ChecklistId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaGoLiveChecklists_Id DEFAULT NEWSEQUENTIALID(),
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaChannelId INT NOT NULL,
        ChecklistStatus NVARCHAR(40) NOT NULL CONSTRAINT DF_OtaGoLiveChecklists_Status DEFAULT ('Draft'),
        ReadinessScore INT NOT NULL CONSTRAINT DF_OtaGoLiveChecklists_ReadinessScore DEFAULT (0),
        LastValidatedOnUtc DATETIME2(7) NULL,
        ApprovedBy UNIQUEIDENTIFIER NULL,
        ApprovedOnUtc DATETIME2(7) NULL,
        LiveOnUtc DATETIME2(7) NULL,
        SuspendedOnUtc DATETIME2(7) NULL,
        DisabledOnUtc DATETIME2(7) NULL,
        Notes NVARCHAR(1000) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaGoLiveChecklists_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_OtaGoLiveChecklists PRIMARY KEY CLUSTERED (ChecklistId),
        CONSTRAINT FK_OtaGoLiveChecklists_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT FK_OtaGoLiveChecklists_Channels FOREIGN KEY (OtaChannelId) REFERENCES dbo.OtaChannels (OtaChannelId),
        CONSTRAINT CK_OtaGoLiveChecklists_Status CHECK (ChecklistStatus IN ('Draft','ValidationFailed','ReadyForApproval','Approved','Live','Suspended','Disabled'))
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_OtaGoLiveChecklists_Connection' AND object_id = OBJECT_ID('dbo.OtaGoLiveChecklists'))
BEGIN
    CREATE UNIQUE INDEX UX_OtaGoLiveChecklists_Connection ON dbo.OtaGoLiveChecklists (OtaConnectionId);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OtaGoLiveChecklists_Hotel_Status' AND object_id = OBJECT_ID('dbo.OtaGoLiveChecklists'))
BEGIN
    CREATE INDEX IX_OtaGoLiveChecklists_Hotel_Status ON dbo.OtaGoLiveChecklists (HotelId, ChecklistStatus, ModifiedOnUtc);
END;
GO

IF OBJECT_ID('dbo.OtaGoLiveChecklistItems', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaGoLiveChecklistItems
    (
        ChecklistItemId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaGoLiveChecklistItems_Id DEFAULT NEWSEQUENTIALID(),
        ChecklistId UNIQUEIDENTIFIER NOT NULL,
        ItemCode NVARCHAR(80) NOT NULL,
        Category NVARCHAR(80) NOT NULL,
        Requirement NVARCHAR(500) NOT NULL,
        IsRequired BIT NOT NULL CONSTRAINT DF_OtaGoLiveChecklistItems_Required DEFAULT (1),
        ItemStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaGoLiveChecklistItems_Status DEFAULT ('Pending'),
        Evidence NVARCHAR(2000) NULL,
        LastCheckedOnUtc DATETIME2(7) NULL,
        FailureReason NVARCHAR(1000) NULL,
        SortOrder INT NOT NULL CONSTRAINT DF_OtaGoLiveChecklistItems_Sort DEFAULT (100),
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaGoLiveChecklistItems_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_OtaGoLiveChecklistItems PRIMARY KEY CLUSTERED (ChecklistItemId),
        CONSTRAINT FK_OtaGoLiveChecklistItems_Checklists FOREIGN KEY (ChecklistId) REFERENCES dbo.OtaGoLiveChecklists (ChecklistId) ON DELETE CASCADE,
        CONSTRAINT CK_OtaGoLiveChecklistItems_Status CHECK (ItemStatus IN ('Pending','Passed','Failed','Blocked','NotApplicable'))
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_OtaGoLiveChecklistItems_Code' AND object_id = OBJECT_ID('dbo.OtaGoLiveChecklistItems'))
BEGIN
    CREATE UNIQUE INDEX UX_OtaGoLiveChecklistItems_Code ON dbo.OtaGoLiveChecklistItems (ChecklistId, ItemCode);
END;
GO

IF OBJECT_ID('dbo.OtaGoLiveHistory', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaGoLiveHistory
    (
        OtaGoLiveHistoryId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaGoLiveHistory_Id DEFAULT NEWSEQUENTIALID(),
        ChecklistId UNIQUEIDENTIFIER NOT NULL,
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        Action NVARCHAR(80) NOT NULL,
        FromStatus NVARCHAR(40) NULL,
        ToStatus NVARCHAR(40) NULL,
        Note NVARCHAR(1000) NULL,
        ActorId UNIQUEIDENTIFIER NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaGoLiveHistory_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaGoLiveHistory PRIMARY KEY CLUSTERED (OtaGoLiveHistoryId),
        CONSTRAINT FK_OtaGoLiveHistory_Checklists FOREIGN KEY (ChecklistId) REFERENCES dbo.OtaGoLiveChecklists (ChecklistId) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OtaGoLiveHistory_Checklist' AND object_id = OBJECT_ID('dbo.OtaGoLiveHistory'))
BEGIN
    CREATE INDEX IX_OtaGoLiveHistory_Checklist ON dbo.OtaGoLiveHistory (ChecklistId, CreatedOnUtc DESC);
END;
GO

IF OBJECT_ID('dbo.OtaTestScenarios', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaTestScenarios
    (
        OtaTestScenarioId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaTestScenarios_Id DEFAULT NEWSEQUENTIALID(),
        ScenarioCode NVARCHAR(80) NOT NULL,
        ScenarioName NVARCHAR(200) NOT NULL,
        ChannelCode NVARCHAR(40) NULL,
        Category NVARCHAR(80) NOT NULL,
        IsRequired BIT NOT NULL CONSTRAINT DF_OtaTestScenarios_Required DEFAULT (1),
        ExpectedResult NVARCHAR(1000) NOT NULL,
        SortOrder INT NOT NULL CONSTRAINT DF_OtaTestScenarios_Sort DEFAULT (100),
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaTestScenarios_Status DEFAULT ('Active'),
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaTestScenarios_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaTestScenarios PRIMARY KEY CLUSTERED (OtaTestScenarioId),
        CONSTRAINT UQ_OtaTestScenarios_Code UNIQUE (ScenarioCode),
        CONSTRAINT CK_OtaTestScenarios_Status CHECK (Status IN ('Active','Inactive'))
    );
END;
GO

IF OBJECT_ID('dbo.OtaTestScenarioRuns', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaTestScenarioRuns
    (
        OtaTestScenarioRunId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaTestScenarioRuns_Id DEFAULT NEWSEQUENTIALID(),
        OtaTestScenarioId UNIQUEIDENTIFIER NOT NULL,
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        RunStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaTestScenarioRuns_Status DEFAULT ('Queued'),
        StartedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaTestScenarioRuns_StartedOnUtc DEFAULT SYSUTCDATETIME(),
        CompletedOnUtc DATETIME2(7) NULL,
        DurationMs INT NULL,
        RequestPayload NVARCHAR(MAX) NULL,
        ResponsePayload NVARCHAR(MAX) NULL,
        ErrorMessage NVARCHAR(2000) NULL,
        ProviderCorrelationId NVARCHAR(120) NULL,
        ExecutedBy UNIQUEIDENTIFIER NOT NULL,
        CONSTRAINT PK_OtaTestScenarioRuns PRIMARY KEY CLUSTERED (OtaTestScenarioRunId),
        CONSTRAINT FK_OtaTestScenarioRuns_Scenarios FOREIGN KEY (OtaTestScenarioId) REFERENCES dbo.OtaTestScenarios (OtaTestScenarioId),
        CONSTRAINT FK_OtaTestScenarioRuns_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT CK_OtaTestScenarioRuns_Status CHECK (RunStatus IN ('Queued','Running','Passed','Failed','Skipped'))
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OtaTestScenarioRuns_Connection' AND object_id = OBJECT_ID('dbo.OtaTestScenarioRuns'))
BEGIN
    CREATE INDEX IX_OtaTestScenarioRuns_Connection ON dbo.OtaTestScenarioRuns (OtaConnectionId, StartedOnUtc DESC);
END;
GO

IF OBJECT_ID('dbo.OtaConnectionHealthSnapshots', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaConnectionHealthSnapshots
    (
        OtaConnectionHealthSnapshotId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaConnectionHealthSnapshots_Id DEFAULT NEWSEQUENTIALID(),
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaChannelId INT NOT NULL,
        HealthStatus NVARCHAR(30) NOT NULL,
        CredentialStatus NVARCHAR(30) NOT NULL,
        MappingStatus NVARCHAR(30) NOT NULL,
        AriStatus NVARCHAR(30) NOT NULL,
        BookingImportStatus NVARCHAR(30) NOT NULL,
        AlertCount INT NOT NULL CONSTRAINT DF_OtaConnectionHealthSnapshots_AlertCount DEFAULT (0),
        FailedSyncCount INT NOT NULL CONSTRAINT DF_OtaConnectionHealthSnapshots_FailedSyncCount DEFAULT (0),
        PendingSyncCount INT NOT NULL CONSTRAINT DF_OtaConnectionHealthSnapshots_PendingSyncCount DEFAULT (0),
        NeedsReviewCount INT NOT NULL CONSTRAINT DF_OtaConnectionHealthSnapshots_NeedsReviewCount DEFAULT (0),
        LastSuccessfulSyncOnUtc DATETIME2(7) NULL,
        LastSuccessfulImportOnUtc DATETIME2(7) NULL,
        LastFailureOnUtc DATETIME2(7) NULL,
        LatestErrorCode NVARCHAR(100) NULL,
        LatestErrorMessage NVARCHAR(1000) NULL,
        CapturedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaConnectionHealthSnapshots_CapturedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaConnectionHealthSnapshots PRIMARY KEY CLUSTERED (OtaConnectionHealthSnapshotId),
        CONSTRAINT FK_OtaConnectionHealthSnapshots_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT FK_OtaConnectionHealthSnapshots_Channels FOREIGN KEY (OtaChannelId) REFERENCES dbo.OtaChannels (OtaChannelId),
        CONSTRAINT CK_OtaConnectionHealthSnapshots_Status CHECK (HealthStatus IN ('Healthy','Degraded','Down','Warning','Error','Suspended','Disabled','NotConfigured','Unknown'))
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OtaConnectionHealthSnapshots_Latest' AND object_id = OBJECT_ID('dbo.OtaConnectionHealthSnapshots'))
BEGIN
    CREATE INDEX IX_OtaConnectionHealthSnapshots_Latest ON dbo.OtaConnectionHealthSnapshots (OtaConnectionId, CapturedOnUtc DESC);
END;
GO

IF OBJECT_ID('dbo.OtaOperationalAlerts', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaOperationalAlerts
    (
        OtaOperationalAlertId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaOperationalAlerts_Id DEFAULT NEWSEQUENTIALID(),
        OtaConnectionId UNIQUEIDENTIFIER NULL,
        HotelId UNIQUEIDENTIFIER NULL,
        OtaChannelId INT NULL,
        AlertType NVARCHAR(80) NOT NULL,
        Severity NVARCHAR(30) NOT NULL,
        AlertStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaOperationalAlerts_Status DEFAULT ('Open'),
        Title NVARCHAR(200) NOT NULL,
        Message NVARCHAR(2000) NOT NULL,
        RelatedEntityType NVARCHAR(80) NULL,
        RelatedEntityId UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaOperationalAlerts_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        AcknowledgedBy UNIQUEIDENTIFIER NULL,
        AcknowledgedOnUtc DATETIME2(7) NULL,
        ResolvedBy UNIQUEIDENTIFIER NULL,
        ResolvedOnUtc DATETIME2(7) NULL,
        ResolutionNote NVARCHAR(1000) NULL,
        CONSTRAINT PK_OtaOperationalAlerts PRIMARY KEY CLUSTERED (OtaOperationalAlertId),
        CONSTRAINT FK_OtaOperationalAlerts_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT CK_OtaOperationalAlerts_Status CHECK (AlertStatus IN ('Open','Acknowledged','Resolved','Dismissed','Escalated')),
        CONSTRAINT CK_OtaOperationalAlerts_Severity CHECK (Severity IN ('Info','Warning','Critical'))
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OtaOperationalAlerts_Open' AND object_id = OBJECT_ID('dbo.OtaOperationalAlerts'))
BEGIN
    CREATE INDEX IX_OtaOperationalAlerts_Open ON dbo.OtaOperationalAlerts (HotelId, AlertStatus, Severity, CreatedOnUtc DESC);
END;
GO

IF OBJECT_ID('dbo.OtaOperationalAlertRecipients', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaOperationalAlertRecipients
    (
        OtaOperationalAlertRecipientId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaOperationalAlertRecipients_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaConnectionId UNIQUEIDENTIFIER NULL,
        RecipientType NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaOperationalAlertRecipients_Type DEFAULT ('User'),
        UserId UNIQUEIDENTIFIER NULL,
        RecipientAddress NVARCHAR(320) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_OtaOperationalAlertRecipients_IsActive DEFAULT (1),
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaOperationalAlertRecipients_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_OtaOperationalAlertRecipients PRIMARY KEY CLUSTERED (OtaOperationalAlertRecipientId),
        CONSTRAINT FK_OtaOperationalAlertRecipients_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT CK_OtaOperationalAlertRecipients_Type CHECK (RecipientType IN ('User','Group','Email'))
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OtaOperationalAlertRecipients_Active' AND object_id = OBJECT_ID('dbo.OtaOperationalAlertRecipients'))
BEGIN
    CREATE INDEX IX_OtaOperationalAlertRecipients_Active ON dbo.OtaOperationalAlertRecipients (HotelId, OtaConnectionId, IsActive);
END;
GO

IF OBJECT_ID('dbo.OtaSupportActionAudit', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaSupportActionAudit
    (
        OtaSupportActionId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaSupportActionAudit_Id DEFAULT NEWSEQUENTIALID(),
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        ActionType NVARCHAR(80) NOT NULL,
        ActionStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaSupportActionAudit_Status DEFAULT ('Queued'),
        RequestJson NVARCHAR(MAX) NULL,
        ResultJson NVARCHAR(MAX) NULL,
        ErrorMessage NVARCHAR(2000) NULL,
        CreatedBy UNIQUEIDENTIFIER NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaSupportActionAudit_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CompletedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_OtaSupportActionAudit PRIMARY KEY CLUSTERED (OtaSupportActionId),
        CONSTRAINT FK_OtaSupportActionAudit_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT CK_OtaSupportActionAudit_Status CHECK (ActionStatus IN ('Queued','Running','Completed','Failed'))
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OtaSupportActionAudit_Connection' AND object_id = OBJECT_ID('dbo.OtaSupportActionAudit'))
BEGIN
    CREATE INDEX IX_OtaSupportActionAudit_Connection ON dbo.OtaSupportActionAudit (OtaConnectionId, CreatedOnUtc DESC);
END;
GO

IF OBJECT_ID('dbo.OtaTestScenarios', 'U') IS NOT NULL
BEGIN
    MERGE dbo.OtaTestScenarios AS target
    USING (VALUES
        (N'CONFIG_CONNECTION_TEST', N'Provider connection test', NULL, N'Configuration', 1, N'Provider credential and endpoint test succeeds.', 10),
        (N'CREDENTIAL_REFERENCE', N'Credential reference check', NULL, N'Configuration', 1, N'Credential, token, or secret reference is configured without exposing raw secrets.', 15),
        (N'ROOM_MAPPING', N'Room mapping check', NULL, N'Mapping', 1, N'At least one active room mapping exists.', 20),
        (N'RATE_MAPPING', N'Rate mapping check', NULL, N'Mapping', 1, N'At least one active rate mapping exists.', 25),
        (N'ARI_AVAILABILITY_PUSH', N'Availability push', NULL, N'ARI', 1, N'Availability payload is accepted or queued without validation failure.', 30),
        (N'ARI_RATE_PUSH', N'Rate push', NULL, N'ARI', 1, N'Rate payload is accepted or queued without validation failure.', 35),
        (N'ARI_RESTRICTION_PUSH', N'Restriction push', NULL, N'ARI', 1, N'Restriction payload is accepted or queued without validation failure.', 40),
        (N'BOOKING_IMPORT', N'Reservation import', NULL, N'Reservation', 1, N'Reservation import flow can accept a provider booking notification.', 50),
        (N'DUPLICATE_BOOKING_IMPORT', N'Duplicate booking import', NULL, N'Reservation', 1, N'Duplicate provider booking notification is identified and not double-posted.', 55),
        (N'CANCELLATION_IMPORT', N'Cancellation import', NULL, N'Reservation', 1, N'Cancellation event is imported or placed into review with a traceable reason.', 60),
        (N'MODIFICATION_REVIEW', N'Modification review', NULL, N'Reservation', 1, N'Modification review policy classifies risk and required approval.', 65),
        (N'RECONCILIATION_RUN', N'Reconciliation run', NULL, N'Reconciliation', 1, N'Reconciliation run completes without open mismatches.', 70),
        (N'MONITORING_HEALTH_CAPTURE', N'Monitoring health capture', NULL, N'Monitoring', 1, N'Latest health capture is not error, disabled, suspended, or not configured.', 75),
        (N'SUPPORT_TEST_CONNECTION', N'Support test connection', NULL, N'Support', 1, N'Support test connection can run without exposing raw payloads.', 80),
        (N'PAYMENT_STATUS_IMPORT', N'Go-MMT payment status import', N'GO_MMT', N'Payment', 0, N'Go-MMT payment status import is available for enabled properties.', 90),
        (N'GST_INVOICE_UPLOAD', N'Go-MMT GST invoice upload', N'GO_MMT', N'Invoice', 0, N'Go-MMT GST invoice upload is available for enabled properties.', 95)
    ) AS source (ScenarioCode, ScenarioName, ChannelCode, Category, IsRequired, ExpectedResult, SortOrder)
    ON target.ScenarioCode = source.ScenarioCode
    WHEN MATCHED THEN
        UPDATE SET ScenarioName = source.ScenarioName,
                   ChannelCode = source.ChannelCode,
                   Category = source.Category,
                   IsRequired = source.IsRequired,
                   ExpectedResult = source.ExpectedResult,
                   SortOrder = source.SortOrder,
                   Status = N'Active'
    WHEN NOT MATCHED THEN
        INSERT (ScenarioCode, ScenarioName, ChannelCode, Category, IsRequired, ExpectedResult, SortOrder, Status)
        VALUES (source.ScenarioCode, source.ScenarioName, source.ChannelCode, source.Category, source.IsRequired, source.ExpectedResult, source.SortOrder, N'Active');
END;
GO

IF OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL
BEGIN
    MERGE dbo.Permissions AS target
    USING (VALUES
        (N'ota.go-live.view', N'View OTA go-live readiness', N'Distribution', N'View OTA certification and go-live readiness checklists.', 1640),
        (N'ota.go-live.validate', N'Validate OTA go-live readiness', N'Distribution', N'Run OTA certification and go-live readiness validation.', 1641),
        (N'ota.go-live.approve', N'Approve OTA go-live', N'Distribution', N'Approve OTA connection go-live after readiness checks.', 1642),
        (N'ota.go-live.mark-live', N'Mark OTA connection live', N'Distribution', N'Mark an approved OTA connection as live.', 1643),
        (N'ota.go-live.suspend', N'Suspend OTA go-live', N'Distribution', N'Suspend or disable OTA go-live state.', 1644),
        (N'ota.test-scenario.view', N'View OTA test scenarios', N'Distribution', N'View OTA certification test scenarios and scenario runs.', 1645),
        (N'ota.test-scenario.run', N'Run OTA test scenarios', N'Distribution', N'Run OTA certification scenarios for a connection.', 1646),
        (N'ota.health.view', N'View OTA connection health', N'Distribution', N'View OTA connection health snapshots.', 1647),
        (N'ota.monitoring.view', N'View OTA monitoring dashboard', N'Distribution', N'View OTA operational monitoring dashboard.', 1648),
        (N'ota.alert.view', N'View OTA operational alerts', N'Distribution', N'View OTA operational alerts.', 1649),
        (N'ota.alert.acknowledge', N'Acknowledge OTA alerts', N'Distribution', N'Acknowledge OTA operational alerts.', 1650),
        (N'ota.alert.resolve', N'Resolve OTA alerts', N'Distribution', N'Resolve OTA operational alerts.', 1651),
        (N'ota.support.test-connection', N'Test OTA support connection', N'Distribution', N'Run support connection tests for OTA integrations.', 1652),
        (N'ota.support.retry-sync', N'Retry OTA support syncs', N'Distribution', N'Retry failed OTA sync work from support tools.', 1653),
        (N'ota.support.full-refresh', N'Queue OTA full refresh', N'Distribution', N'Queue a full ARI refresh from support tools.', 1654),
        (N'ota.support.reconciliation', N'Run OTA reconciliation', N'Distribution', N'Run OTA reconciliation from support tools.', 1655),
        (N'ota.support.refresh-token', N'Refresh OTA token', N'Distribution', N'Refresh or validate OTA provider tokens from support tools.', 1656),
        (N'ota.support.raw-payload.view', N'View OTA support payloads', N'Distribution', N'View support action payloads for OTA troubleshooting.', 1657)
    ) AS source (PermissionCode, PermissionName, ModuleName, Description, DisplayOrder)
    ON target.PermissionCode = source.PermissionCode
    WHEN MATCHED THEN
        UPDATE SET PermissionName = source.PermissionName, ModuleName = source.ModuleName,
                   Description = source.Description, DisplayOrder = source.DisplayOrder, Status = N'Active'
    WHEN NOT MATCHED THEN
        INSERT (PermissionCode, PermissionName, ModuleName, Description, DisplayOrder, Status)
        VALUES (source.PermissionCode, source.PermissionName, source.ModuleName, source.Description, source.DisplayOrder, N'Active');
END;
GO

IF OBJECT_ID('dbo.RolePermissions', 'U') IS NOT NULL
BEGIN
    DECLARE @OtaReadinessRolePermissions TABLE (RoleCode NVARCHAR(50), PermissionCode NVARCHAR(100));

    INSERT INTO @OtaReadinessRolePermissions (RoleCode, PermissionCode)
    VALUES
        (N'SUPER_ADMIN', N'ota.go-live.view'),
        (N'SUPER_ADMIN', N'ota.go-live.validate'),
        (N'SUPER_ADMIN', N'ota.go-live.approve'),
        (N'SUPER_ADMIN', N'ota.go-live.mark-live'),
        (N'SUPER_ADMIN', N'ota.go-live.suspend'),
        (N'SUPER_ADMIN', N'ota.test-scenario.view'),
        (N'SUPER_ADMIN', N'ota.test-scenario.run'),
        (N'SUPER_ADMIN', N'ota.health.view'),
        (N'SUPER_ADMIN', N'ota.monitoring.view'),
        (N'SUPER_ADMIN', N'ota.alert.view'),
        (N'SUPER_ADMIN', N'ota.alert.acknowledge'),
        (N'SUPER_ADMIN', N'ota.alert.resolve'),
        (N'SUPER_ADMIN', N'ota.support.test-connection'),
        (N'SUPER_ADMIN', N'ota.support.retry-sync'),
        (N'SUPER_ADMIN', N'ota.support.full-refresh'),
        (N'SUPER_ADMIN', N'ota.support.reconciliation'),
        (N'SUPER_ADMIN', N'ota.support.refresh-token'),
        (N'SUPER_ADMIN', N'ota.support.raw-payload.view'),
        (N'OWNER', N'ota.go-live.view'),
        (N'OWNER', N'ota.go-live.validate'),
        (N'OWNER', N'ota.go-live.approve'),
        (N'OWNER', N'ota.go-live.mark-live'),
        (N'OWNER', N'ota.go-live.suspend'),
        (N'OWNER', N'ota.test-scenario.view'),
        (N'OWNER', N'ota.test-scenario.run'),
        (N'OWNER', N'ota.health.view'),
        (N'OWNER', N'ota.monitoring.view'),
        (N'OWNER', N'ota.alert.view'),
        (N'OWNER', N'ota.alert.acknowledge'),
        (N'OWNER', N'ota.alert.resolve'),
        (N'OWNER', N'ota.support.test-connection'),
        (N'OWNER', N'ota.support.retry-sync'),
        (N'OWNER', N'ota.support.full-refresh'),
        (N'OWNER', N'ota.support.reconciliation'),
        (N'OWNER', N'ota.support.refresh-token'),
        (N'HOTEL_ADMIN', N'ota.go-live.view'),
        (N'HOTEL_ADMIN', N'ota.go-live.validate'),
        (N'HOTEL_ADMIN', N'ota.go-live.approve'),
        (N'HOTEL_ADMIN', N'ota.test-scenario.view'),
        (N'HOTEL_ADMIN', N'ota.test-scenario.run'),
        (N'HOTEL_ADMIN', N'ota.health.view'),
        (N'HOTEL_ADMIN', N'ota.monitoring.view'),
        (N'HOTEL_ADMIN', N'ota.alert.view'),
        (N'HOTEL_ADMIN', N'ota.alert.acknowledge'),
        (N'HOTEL_ADMIN', N'ota.alert.resolve'),
        (N'GENERAL_MANAGER', N'ota.go-live.view'),
        (N'GENERAL_MANAGER', N'ota.go-live.validate'),
        (N'GENERAL_MANAGER', N'ota.test-scenario.view'),
        (N'GENERAL_MANAGER', N'ota.health.view'),
        (N'GENERAL_MANAGER', N'ota.monitoring.view'),
        (N'GENERAL_MANAGER', N'ota.alert.view'),
        (N'GENERAL_MANAGER', N'ota.alert.acknowledge');

    INSERT INTO dbo.RolePermissions (RoleId, PermissionId, CanAccess, CreatedOnUtc)
    SELECT r.RoleId, p.PermissionId, 1, SYSUTCDATETIME()
    FROM @OtaReadinessRolePermissions seed
    JOIN dbo.Roles r ON r.RoleCode = seed.RoleCode
    JOIN dbo.Permissions p ON p.PermissionCode = seed.PermissionCode
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.RolePermissions rp
        WHERE rp.RoleId = r.RoleId AND rp.PermissionId = p.PermissionId
    );
END;
GO

IF OBJECT_ID('dbo.Menus', 'U') IS NOT NULL
BEGIN
    DECLARE @OtaReadinessMenuSeed TABLE
    (
        MenuCode NVARCHAR(100) NOT NULL,
        ParentMenuCode NVARCHAR(100) NULL,
        MenuName NVARCHAR(150) NOT NULL,
        RoutePath NVARCHAR(250) NULL,
        Icon NVARCHAR(100) NULL,
        ModuleName NVARCHAR(100) NOT NULL,
        DisplayOrder INT NOT NULL
    );

    INSERT INTO @OtaReadinessMenuSeed (MenuCode, ParentMenuCode, MenuName, RoutePath, Icon, ModuleName, DisplayOrder)
    VALUES
        (N'ADMIN_DISTRIBUTION', NULL, N'Distribution', NULL, N'master-channel', N'AdminNavigation', 9),
        (N'ADMIN_OTA_GO_LIVE_MONITORING', N'ADMIN_DISTRIBUTION', N'OTA Go-Live Monitoring', NULL, N'submenu-ota-go-live-monitoring', N'AdminNavigation', 7),
        (N'ADMIN_OTA_GO_LIVE_READINESS', N'ADMIN_OTA_GO_LIVE_MONITORING', N'OTA Go-Live Readiness', N'/admin/distribution/ota-go-live-readiness', N'submenu-ota-go-live-readiness', N'AdminNavigation', 1),
        (N'ADMIN_OTA_CERTIFICATION_CHECKLIST', N'ADMIN_OTA_GO_LIVE_MONITORING', N'OTA Certification Checklist', N'/admin/distribution/ota-certification-checklist', N'submenu-ota-certification-checklist', N'AdminNavigation', 2),
        (N'ADMIN_OTA_TEST_SCENARIOS', N'ADMIN_OTA_GO_LIVE_MONITORING', N'OTA Test Scenarios', N'/admin/distribution/ota-test-scenarios', N'submenu-ota-test-scenarios', N'AdminNavigation', 3),
        (N'ADMIN_OTA_CONNECTION_HEALTH', N'ADMIN_OTA_GO_LIVE_MONITORING', N'OTA Connection Health', N'/admin/distribution/ota-connection-health', N'submenu-ota-connection-health', N'AdminNavigation', 4),
        (N'ADMIN_OTA_MONITORING_DASHBOARD', N'ADMIN_OTA_GO_LIVE_MONITORING', N'OTA Monitoring Dashboard', N'/admin/distribution/ota-monitoring-dashboard', N'submenu-ota-monitoring-dashboard', N'AdminNavigation', 5),
        (N'OWNER_DISTRIBUTION', NULL, N'Distribution', NULL, N'master-channel', N'OwnerNavigation', 5),
        (N'OWNER_OTA_GO_LIVE_MONITORING', N'OWNER_DISTRIBUTION', N'OTA Go-Live Monitoring', NULL, N'submenu-ota-go-live-monitoring', N'OwnerNavigation', 7),
        (N'OWNER_OTA_GO_LIVE_READINESS', N'OWNER_OTA_GO_LIVE_MONITORING', N'OTA Go-Live Readiness', N'/owner/distribution/ota-go-live-readiness', N'submenu-ota-go-live-readiness', N'OwnerNavigation', 1),
        (N'OWNER_OTA_CERTIFICATION_CHECKLIST', N'OWNER_OTA_GO_LIVE_MONITORING', N'OTA Certification Checklist', N'/owner/distribution/ota-certification-checklist', N'submenu-ota-certification-checklist', N'OwnerNavigation', 2),
        (N'OWNER_OTA_TEST_SCENARIOS', N'OWNER_OTA_GO_LIVE_MONITORING', N'OTA Test Scenarios', N'/owner/distribution/ota-test-scenarios', N'submenu-ota-test-scenarios', N'OwnerNavigation', 3),
        (N'OWNER_OTA_CONNECTION_HEALTH', N'OWNER_OTA_GO_LIVE_MONITORING', N'OTA Connection Health', N'/owner/distribution/ota-connection-health', N'submenu-ota-connection-health', N'OwnerNavigation', 4),
        (N'OWNER_OTA_MONITORING_DASHBOARD', N'OWNER_OTA_GO_LIVE_MONITORING', N'OTA Monitoring Dashboard', N'/owner/distribution/ota-monitoring-dashboard', N'submenu-ota-monitoring-dashboard', N'OwnerNavigation', 5);

    MERGE dbo.Menus AS target
    USING (SELECT * FROM @OtaReadinessMenuSeed WHERE ParentMenuCode IS NULL) AS source
    ON target.MenuCode = source.MenuCode
    WHEN MATCHED THEN
        UPDATE SET ParentMenuId = NULL,
                   MenuName = source.MenuName,
                   RoutePath = source.RoutePath,
                   Icon = source.Icon,
                   ModuleName = source.ModuleName,
                   DisplayOrder = source.DisplayOrder,
                   IsVisible = 1,
                   Status = N'Active'
    WHEN NOT MATCHED THEN
        INSERT (MenuCode, ParentMenuId, MenuName, RoutePath, Icon, ModuleName, DisplayOrder, IsVisible, Status)
        VALUES (source.MenuCode, NULL, source.MenuName, source.RoutePath, source.Icon, source.ModuleName, source.DisplayOrder, 1, N'Active');

    MERGE dbo.Menus AS target
    USING (
        SELECT seed.MenuCode,
               parent.MenuId AS ParentMenuId,
               seed.MenuName,
               seed.RoutePath,
               seed.Icon,
               seed.ModuleName,
               seed.DisplayOrder
        FROM @OtaReadinessMenuSeed seed
        JOIN dbo.Menus parent ON parent.MenuCode = seed.ParentMenuCode
        WHERE seed.ParentMenuCode IN (N'ADMIN_DISTRIBUTION', N'OWNER_DISTRIBUTION')
    ) AS source
    ON target.MenuCode = source.MenuCode
    WHEN MATCHED THEN
        UPDATE SET ParentMenuId = source.ParentMenuId,
                   MenuName = source.MenuName,
                   RoutePath = source.RoutePath,
                   Icon = source.Icon,
                   ModuleName = source.ModuleName,
                   DisplayOrder = source.DisplayOrder,
                   IsVisible = 1,
                   Status = N'Active'
    WHEN NOT MATCHED THEN
        INSERT (MenuCode, ParentMenuId, MenuName, RoutePath, Icon, ModuleName, DisplayOrder, IsVisible, Status)
        VALUES (source.MenuCode, source.ParentMenuId, source.MenuName, source.RoutePath, source.Icon, source.ModuleName, source.DisplayOrder, 1, N'Active');

    MERGE dbo.Menus AS target
    USING (
        SELECT seed.MenuCode,
               parent.MenuId AS ParentMenuId,
               seed.MenuName,
               seed.RoutePath,
               seed.Icon,
               seed.ModuleName,
               seed.DisplayOrder
        FROM @OtaReadinessMenuSeed seed
        JOIN dbo.Menus parent ON parent.MenuCode = seed.ParentMenuCode
        WHERE seed.ParentMenuCode NOT IN (N'ADMIN_DISTRIBUTION', N'OWNER_DISTRIBUTION')
    ) AS source
    ON target.MenuCode = source.MenuCode
    WHEN MATCHED THEN
        UPDATE SET ParentMenuId = source.ParentMenuId,
                   MenuName = source.MenuName,
                   RoutePath = source.RoutePath,
                   Icon = source.Icon,
                   ModuleName = source.ModuleName,
                   DisplayOrder = source.DisplayOrder,
                   IsVisible = 1,
                   Status = N'Active'
    WHEN NOT MATCHED THEN
        INSERT (MenuCode, ParentMenuId, MenuName, RoutePath, Icon, ModuleName, DisplayOrder, IsVisible, Status)
        VALUES (source.MenuCode, source.ParentMenuId, source.MenuName, source.RoutePath, source.Icon, source.ModuleName, source.DisplayOrder, 1, N'Active');

    IF OBJECT_ID('dbo.RoleMenuPermissions', 'U') IS NOT NULL
       AND OBJECT_ID('dbo.RolePermissions', 'U') IS NOT NULL
       AND OBJECT_ID('dbo.Roles', 'U') IS NOT NULL
       AND OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL
    BEGIN
        DECLARE @OtaReadinessMenuPermissionSeed TABLE (MenuCode NVARCHAR(100) NOT NULL, PermissionCode NVARCHAR(100) NOT NULL);

        INSERT INTO @OtaReadinessMenuPermissionSeed (MenuCode, PermissionCode)
        VALUES
            (N'ADMIN_OTA_GO_LIVE_READINESS', N'ota.go-live.view'),
            (N'ADMIN_OTA_CERTIFICATION_CHECKLIST', N'ota.go-live.view'),
            (N'ADMIN_OTA_TEST_SCENARIOS', N'ota.test-scenario.view'),
            (N'ADMIN_OTA_CONNECTION_HEALTH', N'ota.health.view'),
            (N'ADMIN_OTA_MONITORING_DASHBOARD', N'ota.monitoring.view'),
            (N'OWNER_OTA_GO_LIVE_READINESS', N'ota.go-live.view'),
            (N'OWNER_OTA_CERTIFICATION_CHECKLIST', N'ota.go-live.view'),
            (N'OWNER_OTA_TEST_SCENARIOS', N'ota.test-scenario.view'),
            (N'OWNER_OTA_CONNECTION_HEALTH', N'ota.health.view'),
            (N'OWNER_OTA_MONITORING_DASHBOARD', N'ota.monitoring.view');

        DECLARE @OtaReadinessGrantedRoleMenus TABLE
        (
            RoleId INT NOT NULL,
            MenuId UNIQUEIDENTIFIER NOT NULL,
            PRIMARY KEY (RoleId, MenuId)
        );

        INSERT INTO @OtaReadinessGrantedRoleMenus (RoleId, MenuId)
        SELECT DISTINCT r.RoleId, m.MenuId
        FROM dbo.RolePermissions rp
        JOIN dbo.Roles r ON r.RoleId = rp.RoleId
        JOIN dbo.Permissions p ON p.PermissionId = rp.PermissionId
        JOIN @OtaReadinessMenuPermissionSeed seed ON seed.PermissionCode = p.PermissionCode
        JOIN dbo.Menus m ON m.MenuCode = seed.MenuCode
        WHERE rp.CanAccess = 1
          AND COALESCE(r.Status, N'Active') = N'Active'
          AND COALESCE(r.IsDeleted, 0) = 0
          AND p.Status = N'Active'
          AND r.RoleCode <> N'CUSTOMER';

        ;WITH Ancestors AS
        (
            SELECT gr.RoleId, parent.MenuId, parent.ParentMenuId
            FROM @OtaReadinessGrantedRoleMenus gr
            JOIN dbo.Menus child ON child.MenuId = gr.MenuId
            JOIN dbo.Menus parent ON parent.MenuId = child.ParentMenuId
            UNION ALL
            SELECT a.RoleId, parent.MenuId, parent.ParentMenuId
            FROM Ancestors a
            JOIN dbo.Menus child ON child.MenuId = a.MenuId
            JOIN dbo.Menus parent ON parent.MenuId = child.ParentMenuId
        )
        INSERT INTO @OtaReadinessGrantedRoleMenus (RoleId, MenuId)
        SELECT DISTINCT RoleId, MenuId
        FROM Ancestors a
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM @OtaReadinessGrantedRoleMenus existing
            WHERE existing.RoleId = a.RoleId
              AND existing.MenuId = a.MenuId
        );

        INSERT INTO dbo.RoleMenuPermissions (RoleId, MenuId, CanView, CanAdd, CanEdit, CanDelete, CanApprove, CanExport, CreatedOnUtc)
        SELECT gr.RoleId,
               gr.MenuId,
               1,
               CASE WHEN r.RoleCode IN (N'SUPER_ADMIN', N'OWNER', N'HOTEL_ADMIN') THEN 1 ELSE 0 END,
               CASE WHEN r.RoleCode IN (N'SUPER_ADMIN', N'OWNER', N'HOTEL_ADMIN') THEN 1 ELSE 0 END,
               CASE WHEN r.RoleCode IN (N'SUPER_ADMIN', N'OWNER', N'HOTEL_ADMIN') THEN 1 ELSE 0 END,
               CASE WHEN r.RoleCode IN (N'SUPER_ADMIN', N'OWNER', N'HOTEL_ADMIN') THEN 1 ELSE 0 END,
               CASE WHEN r.RoleCode IN (N'SUPER_ADMIN', N'OWNER', N'HOTEL_ADMIN') THEN 1 ELSE 0 END,
               SYSUTCDATETIME()
        FROM @OtaReadinessGrantedRoleMenus gr
        JOIN dbo.Roles r ON r.RoleId = gr.RoleId
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM dbo.RoleMenuPermissions existing
            WHERE existing.RoleId = gr.RoleId
              AND existing.MenuId = gr.MenuId
        );

        UPDATE rmp
           SET CanView = 1
        FROM dbo.RoleMenuPermissions rmp
        JOIN @OtaReadinessGrantedRoleMenus gr ON gr.RoleId = rmp.RoleId AND gr.MenuId = rmp.MenuId
        WHERE rmp.CanView = 0;
    END;
END;
GO
