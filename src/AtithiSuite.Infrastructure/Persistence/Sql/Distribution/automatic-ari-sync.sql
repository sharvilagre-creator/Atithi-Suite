SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

-- Automatic ARI sync additions are applied after ota-integration-framework.sql.

IF OBJECT_ID('dbo.OtaHotelConnections', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.OtaHotelConnections', 'AutoSyncAvailability') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD AutoSyncAvailability BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_AutoSyncAvailability DEFAULT (1);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'AutoSyncRates') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD AutoSyncRates BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_AutoSyncRates DEFAULT (1);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'AutoSyncRestrictions') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD AutoSyncRestrictions BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_AutoSyncRestrictions DEFAULT (1);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'AriSyncDelaySeconds') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD AriSyncDelaySeconds INT NOT NULL CONSTRAINT DF_OtaHotelConnections_AriSyncDelaySeconds DEFAULT (30);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'AriSyncHorizonDays') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD AriSyncHorizonDays INT NOT NULL CONSTRAINT DF_OtaHotelConnections_AriSyncHorizonDays DEFAULT (365);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'FullRefreshSchedule') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD FullRefreshSchedule NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'AriRetryMaxAttempts') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD AriRetryMaxAttempts INT NOT NULL CONSTRAINT DF_OtaHotelConnections_AriRetryMaxAttempts DEFAULT (3);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'RateSyncMode') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD RateSyncMode NVARCHAR(40) NOT NULL CONSTRAINT DF_OtaHotelConnections_RateSyncMode DEFAULT ('SellRate');
    IF COL_LENGTH('dbo.OtaHotelConnections', 'RestrictionSyncMode') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD RestrictionSyncMode NVARCHAR(40) NOT NULL CONSTRAINT DF_OtaHotelConnections_RestrictionSyncMode DEFAULT ('ProviderSupportedOnly');
    IF COL_LENGTH('dbo.OtaHotelConnections', 'SkipSourceOtaAfterOtaBookingImport') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD SkipSourceOtaAfterOtaBookingImport BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_SkipSourceOta DEFAULT (0);
END;
GO

IF OBJECT_ID('dbo.OtaHotelConnections', 'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_OtaHotelConnections_AriSyncDelay' AND parent_object_id = OBJECT_ID('dbo.OtaHotelConnections'))
        ALTER TABLE dbo.OtaHotelConnections ADD CONSTRAINT CK_OtaHotelConnections_AriSyncDelay CHECK (AriSyncDelaySeconds BETWEEN 0 AND 300);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_OtaHotelConnections_AriSyncHorizon' AND parent_object_id = OBJECT_ID('dbo.OtaHotelConnections'))
        ALTER TABLE dbo.OtaHotelConnections ADD CONSTRAINT CK_OtaHotelConnections_AriSyncHorizon CHECK (AriSyncHorizonDays BETWEEN 1 AND 365);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_OtaHotelConnections_AriRetryMax' AND parent_object_id = OBJECT_ID('dbo.OtaHotelConnections'))
        ALTER TABLE dbo.OtaHotelConnections ADD CONSTRAINT CK_OtaHotelConnections_AriRetryMax CHECK (AriRetryMaxAttempts BETWEEN 1 AND 10);
END;
GO

IF OBJECT_ID('dbo.OtaSyncQueue', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.OtaSyncQueue', 'EntityType') IS NULL
        ALTER TABLE dbo.OtaSyncQueue ADD EntityType NVARCHAR(80) NULL;
    IF COL_LENGTH('dbo.OtaSyncQueue', 'EntityId') IS NULL
        ALTER TABLE dbo.OtaSyncQueue ADD EntityId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.OtaSyncQueue', 'IdempotencyKey') IS NULL
        ALTER TABLE dbo.OtaSyncQueue ADD IdempotencyKey NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.OtaSyncQueue', 'PayloadScope') IS NULL
        ALTER TABLE dbo.OtaSyncQueue ADD PayloadScope NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.OtaSyncQueue', 'DebounceUntilUtc') IS NULL
        ALTER TABLE dbo.OtaSyncQueue ADD DebounceUntilUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.OtaSyncQueue', 'LockedBy') IS NULL
        ALTER TABLE dbo.OtaSyncQueue ADD LockedBy NVARCHAR(150) NULL;
    IF COL_LENGTH('dbo.OtaSyncQueue', 'LockExpiresOnUtc') IS NULL
        ALTER TABLE dbo.OtaSyncQueue ADD LockExpiresOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.OtaSyncQueue', 'ProviderBatchKey') IS NULL
        ALTER TABLE dbo.OtaSyncQueue ADD ProviderBatchKey NVARCHAR(200) NULL;
    IF COL_LENGTH('dbo.OtaSyncQueue', 'LastProviderCorrelationId') IS NULL
        ALTER TABLE dbo.OtaSyncQueue ADD LastProviderCorrelationId NVARCHAR(100) NULL;
END;
GO

IF OBJECT_ID('dbo.OtaSyncQueue', 'U') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_OtaSyncQueue_Status' AND parent_object_id = OBJECT_ID('dbo.OtaSyncQueue'))
        ALTER TABLE dbo.OtaSyncQueue DROP CONSTRAINT CK_OtaSyncQueue_Status;

    ALTER TABLE dbo.OtaSyncQueue ADD CONSTRAINT CK_OtaSyncQueue_Status
        CHECK (QueueStatus IN ('Pending','Processing','Success','PartialSuccess','Failed','Cancelled','Skipped'));
END;
GO

IF OBJECT_ID('dbo.OtaAriSyncStates', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaAriSyncStates
    (
        OtaAriSyncStateId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaAriSyncStates_Id DEFAULT NEWSEQUENTIALID(),
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaChannelId INT NOT NULL,
        RoomTypeId UNIQUEIDENTIFIER NOT NULL,
        RatePlanId UNIQUEIDENTIFIER NULL,
        InventoryDate DATE NOT NULL,
        LastPushedRoomsToSell INT NULL,
        LastPushedRateAmount DECIMAL(18,2) NULL,
        LastPushedStopSell BIT NULL,
        LastPushedClosedToArrival BIT NULL,
        LastPushedClosedToDeparture BIT NULL,
        LastPushedMinimumStay INT NULL,
        LastPushedMaximumStay INT NULL,
        LastPayloadHash NVARCHAR(200) NULL,
        LastSuccessfulSyncOnUtc DATETIME2(7) NULL,
        LastFailedSyncOnUtc DATETIME2(7) NULL,
        LastError NVARCHAR(2000) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaAriSyncStates_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_OtaAriSyncStates PRIMARY KEY CLUSTERED (OtaAriSyncStateId),
        CONSTRAINT FK_OtaAriSyncStates_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT FK_OtaAriSyncStates_Channels FOREIGN KEY (OtaChannelId) REFERENCES dbo.OtaChannels (OtaChannelId)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_OtaAriSyncStates_Key' AND object_id = OBJECT_ID('dbo.OtaAriSyncStates'))
BEGIN
    CREATE UNIQUE INDEX UX_OtaAriSyncStates_Key
    ON dbo.OtaAriSyncStates (OtaConnectionId, RoomTypeId, RatePlanId, InventoryDate);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OtaAriSyncStates_Date' AND object_id = OBJECT_ID('dbo.OtaAriSyncStates'))
BEGIN
    CREATE INDEX IX_OtaAriSyncStates_Date
    ON dbo.OtaAriSyncStates (OtaConnectionId, InventoryDate);
END;
GO

IF OBJECT_ID('dbo.OtaAriValidationErrors', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaAriValidationErrors
    (
        OtaAriValidationErrorId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaAriValidationErrors_Id DEFAULT NEWSEQUENTIALID(),
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaChannelId INT NOT NULL,
        RoomTypeId UNIQUEIDENTIFIER NULL,
        RatePlanId UNIQUEIDENTIFIER NULL,
        FromDate DATE NULL,
        ToDate DATE NULL,
        ErrorCode NVARCHAR(100) NOT NULL,
        ErrorMessage NVARCHAR(2000) NOT NULL,
        ResolutionStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaAriValidationErrors_Status DEFAULT ('Open'),
        ResolvedBy UNIQUEIDENTIFIER NULL,
        ResolvedOnUtc DATETIME2(7) NULL,
        ResolutionRemarks NVARCHAR(1000) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaAriValidationErrors_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaAriValidationErrors PRIMARY KEY CLUSTERED (OtaAriValidationErrorId),
        CONSTRAINT FK_OtaAriValidationErrors_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT FK_OtaAriValidationErrors_Channels FOREIGN KEY (OtaChannelId) REFERENCES dbo.OtaChannels (OtaChannelId),
        CONSTRAINT CK_OtaAriValidationErrors_Status CHECK (ResolutionStatus IN ('Open','Resolved','Ignored'))
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OtaAriValidationErrors_Open' AND object_id = OBJECT_ID('dbo.OtaAriValidationErrors'))
BEGIN
    CREATE INDEX IX_OtaAriValidationErrors_Open
    ON dbo.OtaAriValidationErrors (HotelId, OtaChannelId, ResolutionStatus, CreatedOnUtc);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OtaSyncQueue_AriIdempotency' AND object_id = OBJECT_ID('dbo.OtaSyncQueue'))
BEGIN
    CREATE INDEX IX_OtaSyncQueue_AriIdempotency
    ON dbo.OtaSyncQueue (OtaConnectionId, SyncType, RoomTypeId, RatePlanId, FromDate, ToDate, PayloadScope, QueueStatus)
    INCLUDE (IdempotencyKey, DebounceUntilUtc, Priority)
    WHERE QueueStatus IN ('Pending','Processing');
END;
GO

IF OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL
BEGIN
    MERGE dbo.Permissions AS target
    USING (VALUES
        (N'ota.ari.settings.manage', N'Manage OTA ARI settings', N'Distribution', N'Configure automatic OTA ARI sync settings.', 1612),
        (N'ota.ari.monitor.view', N'View OTA ARI monitor', N'Distribution', N'View automatic ARI sync monitor, validation errors, and matrix.', 1613),
        (N'ota.ari.monitor.manage', N'Manage OTA ARI monitor', N'Distribution', N'Retry, cancel, full refresh, and resolve ARI sync issues.', 1614),
        (N'ota.ari.matrix.view', N'View OTA ARI matrix', N'Distribution', N'Compare PMS ARI state with last-pushed OTA state.', 1615),
        (N'ota.ari.validation.view', N'View OTA ARI validation errors', N'Distribution', N'View ARI pre-send validation failures.', 1616),
        (N'ota.ari.full-refresh.manage', N'Manage OTA ARI full refresh', N'Distribution', N'Queue manual full ARI refresh batches.', 1617),
        (N'ota.ari.raw-payload.view', N'View OTA ARI raw payloads', N'Distribution', N'View provider ARI request and response payloads.', 1618)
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

IF OBJECT_ID('dbo.BackgroundJobDefinitions', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.BackgroundJobDefinitions', 'ScheduleExpression') IS NOT NULL
BEGIN
    MERGE dbo.BackgroundJobDefinitions AS target
    USING (VALUES
        (N'OtaAriSyncWorker', N'OTA ARI Sync Worker', N'Dispatches due OTA ARI queue items by priority and schedule.', N'*/1 * * * *'),
        (N'OtaAriRetryJob', N'OTA ARI Retry Job', N'Requeues failed retryable OTA ARI sync items.', N'*/5 * * * *'),
        (N'OtaAriReconciliationJob', N'OTA ARI Reconciliation Job', N'Compares PMS ARI state with last-pushed OTA state.', N'0 * * * *')
    ) AS source (JobName, DisplayName, Description, ScheduleExpression)
    ON target.JobName = source.JobName
    WHEN MATCHED THEN
        UPDATE SET DisplayName = source.DisplayName, Description = source.Description,
                   ScheduleExpression = source.ScheduleExpression, IsEnabled = 1,
                   AllowManualRun = 1, AllowRetry = 1
    WHEN NOT MATCHED THEN
        INSERT (JobName, DisplayName, Description, ScheduleExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
        VALUES (source.JobName, source.DisplayName, source.Description, source.ScheduleExpression, 1, 1, 1, 'SkipIfRunning', 3);

    UPDATE dbo.BackgroundJobDefinitions
    SET IsEnabled = 0,
        Description = N'Disabled because ARI sync uses the priority-ordered OtaAriSyncWorker.'
    WHERE JobName = N'OtaAriNormalPrioritySyncWorker';
END;
GO
