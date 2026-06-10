SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* Production Readiness + System Hardening additive migration for Atithi Suite.
   Deployment order is intentionally append-only: create/extend tables first,
   then indexes and constraints, then seeds, then stored procedures/triggers.
   Rollback policy: disable dependent application features/background jobs first
   and preserve additive audit/error/job/file/readiness data unless a reviewed
   production rollback script proves no business evidence will be lost. */

IF OBJECT_ID('dbo.AuditLogs', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditLogs
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_AuditLogs_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NULL,
        UserId UNIQUEIDENTIFIER NULL,
        CustomerAccountId UNIQUEIDENTIFIER NULL,
        EntityName NVARCHAR(100) NOT NULL,
        EntityId NVARCHAR(100) NULL,
        ActionType NVARCHAR(50) NOT NULL,
        OldValueJson NVARCHAR(MAX) NULL,
        NewValueJson NVARCHAR(MAX) NULL,
        IpAddress NVARCHAR(100) NULL,
        UserAgent NVARCHAR(500) NULL,
        TraceId NVARCHAR(100) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_AuditLogs_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_AuditLogs PRIMARY KEY CLUSTERED (Id)
    );
END
GO

IF COL_LENGTH('dbo.AuditLogs', 'Id') IS NULL AND COL_LENGTH('dbo.AuditLogs', 'AuditLogId') IS NOT NULL
    EXEC sp_rename 'dbo.AuditLogs.AuditLogId', 'Id', 'COLUMN';
GO
IF COL_LENGTH('dbo.AuditLogs', 'UserId') IS NULL AND COL_LENGTH('dbo.AuditLogs', 'ActorUserId') IS NOT NULL
    EXEC sp_rename 'dbo.AuditLogs.ActorUserId', 'UserId', 'COLUMN';
GO
IF COL_LENGTH('dbo.AuditLogs', 'ActionType') IS NULL AND COL_LENGTH('dbo.AuditLogs', 'Action') IS NOT NULL
    EXEC sp_rename 'dbo.AuditLogs.Action', 'ActionType', 'COLUMN';
GO
IF COL_LENGTH('dbo.AuditLogs', 'OldValueJson') IS NULL AND COL_LENGTH('dbo.AuditLogs', 'BeforeValue') IS NOT NULL
    EXEC sp_rename 'dbo.AuditLogs.BeforeValue', 'OldValueJson', 'COLUMN';
GO
IF COL_LENGTH('dbo.AuditLogs', 'NewValueJson') IS NULL AND COL_LENGTH('dbo.AuditLogs', 'AfterValue') IS NOT NULL
    EXEC sp_rename 'dbo.AuditLogs.AfterValue', 'NewValueJson', 'COLUMN';
GO
IF COL_LENGTH('dbo.AuditLogs', 'TraceId') IS NULL AND COL_LENGTH('dbo.AuditLogs', 'CorrelationId') IS NOT NULL
    EXEC sp_rename 'dbo.AuditLogs.CorrelationId', 'TraceId', 'COLUMN';
GO
IF COL_LENGTH('dbo.AuditLogs', 'CustomerAccountId') IS NULL
    ALTER TABLE dbo.AuditLogs ADD CustomerAccountId UNIQUEIDENTIFIER NULL;
GO
IF COL_LENGTH('dbo.AuditLogs', 'ActionType') IS NULL
    ALTER TABLE dbo.AuditLogs ADD ActionType NVARCHAR(50) NOT NULL CONSTRAINT DF_AuditLogs_ActionType DEFAULT ('Update');
GO
IF COL_LENGTH('dbo.AuditLogs', 'TraceId') IS NULL
    ALTER TABLE dbo.AuditLogs ADD TraceId NVARCHAR(100) NULL;
GO

IF OBJECT_ID('dbo.ApiErrorLogs', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ApiErrorLogs
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_ApiErrorLogs_Id DEFAULT NEWSEQUENTIALID(),
        TraceId NVARCHAR(100) NOT NULL,
        UserId UNIQUEIDENTIFIER NULL,
        CustomerAccountId UNIQUEIDENTIFIER NULL,
        HotelId UNIQUEIDENTIFIER NULL,
        RequestPath NVARCHAR(500) NOT NULL,
        HttpMethod NVARCHAR(20) NOT NULL,
        StatusCode INT NOT NULL,
        ElapsedMs INT NOT NULL,
        ErrorCode NVARCHAR(100) NULL,
        ErrorMessage NVARCHAR(2000) NOT NULL,
        ExceptionType NVARCHAR(300) NULL,
        Exception NVARCHAR(MAX) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_ApiErrorLogs_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_ApiErrorLogs PRIMARY KEY CLUSTERED (Id)
    );
END
GO

IF OBJECT_ID('dbo.BackgroundJobDefinitions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.BackgroundJobDefinitions
    (
        JobName NVARCHAR(100) NOT NULL,
        DisplayName NVARCHAR(150) NOT NULL,
        Description NVARCHAR(500) NULL,
        ScheduleExpression NVARCHAR(100) NULL,
        NextRunOnUtc DATETIME2(7) NULL,
        IsEnabled BIT NOT NULL CONSTRAINT DF_BackgroundJobDefinitions_IsEnabled DEFAULT (1),
        AllowManualRun BIT NOT NULL CONSTRAINT DF_BackgroundJobDefinitions_AllowManualRun DEFAULT (1),
        AllowRetry BIT NOT NULL CONSTRAINT DF_BackgroundJobDefinitions_AllowRetry DEFAULT (1),
        ConcurrencyPolicy NVARCHAR(30) NOT NULL CONSTRAINT DF_BackgroundJobDefinitions_ConcurrencyPolicy DEFAULT ('SkipIfRunning'),
        MaxRetryCount INT NOT NULL CONSTRAINT DF_BackgroundJobDefinitions_MaxRetryCount DEFAULT (3),
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BackgroundJobDefinitions_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_BackgroundJobDefinitions PRIMARY KEY CLUSTERED (JobName),
        CONSTRAINT CK_BackgroundJobDefinitions_ConcurrencyPolicy CHECK (ConcurrencyPolicy IN ('SkipIfRunning','Queue','Forbid'))
    );
END
GO

IF OBJECT_ID('dbo.BackgroundJobRuns', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.BackgroundJobRuns
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BackgroundJobRuns_Id DEFAULT NEWSEQUENTIALID(),
        JobName NVARCHAR(100) NOT NULL,
        TriggerType NVARCHAR(30) NOT NULL,
        TriggeredByUserId UNIQUEIDENTIFIER NULL,
        ScheduledForUtc DATETIME2(7) NULL,
        StartedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BackgroundJobRuns_StartedOnUtc DEFAULT SYSUTCDATETIME(),
        CompletedOnUtc DATETIME2(7) NULL,
        DurationMs INT NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_BackgroundJobRuns_Status DEFAULT ('Queued'),
        ErrorMessage NVARCHAR(2000) NULL,
        TraceId NVARCHAR(100) NULL,
        ParentRunId UNIQUEIDENTIFIER NULL,
        HeartbeatOnUtc DATETIME2(7) NULL,
        LeaseUntilUtc DATETIME2(7) NULL,
        WorkerId NVARCHAR(100) NULL,
        CONSTRAINT PK_BackgroundJobRuns PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_BackgroundJobRuns_Definitions FOREIGN KEY (JobName) REFERENCES dbo.BackgroundJobDefinitions (JobName),
        CONSTRAINT CK_BackgroundJobRuns_TriggerType CHECK (TriggerType IN ('Scheduled','Manual','Retry')),
        CONSTRAINT CK_BackgroundJobRuns_Status CHECK (Status IN ('Queued','Running','Succeeded','Failed','Cancelled','Disabled','Skipped','TimedOut'))
    );
END
GO

IF OBJECT_ID('dbo.BackgroundJobRuns', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.BackgroundJobRuns', 'ScheduledForUtc') IS NULL ALTER TABLE dbo.BackgroundJobRuns ADD ScheduledForUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.BackgroundJobRuns', 'HeartbeatOnUtc') IS NULL ALTER TABLE dbo.BackgroundJobRuns ADD HeartbeatOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.BackgroundJobRuns', 'LeaseUntilUtc') IS NULL ALTER TABLE dbo.BackgroundJobRuns ADD LeaseUntilUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.BackgroundJobRuns', 'WorkerId') IS NULL ALTER TABLE dbo.BackgroundJobRuns ADD WorkerId NVARCHAR(100) NULL;
END
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_BackgroundJobRuns_Status' AND parent_object_id = OBJECT_ID('dbo.BackgroundJobRuns'))
    ALTER TABLE dbo.BackgroundJobRuns DROP CONSTRAINT CK_BackgroundJobRuns_Status;
GO
IF OBJECT_ID('dbo.BackgroundJobRuns', 'U') IS NOT NULL
    ALTER TABLE dbo.BackgroundJobRuns ADD CONSTRAINT CK_BackgroundJobRuns_Status CHECK (Status IN ('Queued','Running','Succeeded','Failed','Cancelled','Disabled','Skipped','TimedOut'));
GO

IF OBJECT_ID('dbo.HealthCheckSnapshots', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.HealthCheckSnapshots
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HealthCheckSnapshots_Id DEFAULT NEWSEQUENTIALID(),
        ComponentName NVARCHAR(100) NOT NULL,
        ComponentType NVARCHAR(50) NOT NULL,
        Status NVARCHAR(30) NOT NULL,
        CheckedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HealthCheckSnapshots_CheckedOnUtc DEFAULT SYSUTCDATETIME(),
        ElapsedMs INT NULL,
        Message NVARCHAR(1000) NULL,
        TraceId NVARCHAR(100) NULL,
        CONSTRAINT PK_HealthCheckSnapshots PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_HealthCheckSnapshots_Status CHECK (Status IN ('Healthy','Degraded','Unhealthy','Unknown'))
    );
END
GO

IF OBJECT_ID('dbo.IdempotencyRecords', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.IdempotencyRecords
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_IdempotencyRecords_Id DEFAULT NEWSEQUENTIALID(),
        Scope NVARCHAR(100) NOT NULL,
        IdempotencyKey NVARCHAR(200) NOT NULL,
        HotelId UNIQUEIDENTIFIER NULL,
        RequestHash NVARCHAR(128) NULL,
        ResponseJson NVARCHAR(MAX) NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_IdempotencyRecords_Status DEFAULT ('Processing'),
        LockedUntilUtc DATETIME2(7) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_IdempotencyRecords_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CompletedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_IdempotencyRecords PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UQ_IdempotencyRecords_Scope_Key UNIQUE (Scope, IdempotencyKey),
        CONSTRAINT CK_IdempotencyRecords_Status CHECK (Status IN ('Processing','Succeeded','Failed','Expired'))
    );
END
GO

IF OBJECT_ID('dbo.IdempotencyRecords', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.IdempotencyRecords', 'RequestHash') IS NULL ALTER TABLE dbo.IdempotencyRecords ADD RequestHash NVARCHAR(128) NULL;
    IF COL_LENGTH('dbo.IdempotencyRecords', 'ResponseJson') IS NULL ALTER TABLE dbo.IdempotencyRecords ADD ResponseJson NVARCHAR(MAX) NULL;
    IF COL_LENGTH('dbo.IdempotencyRecords', 'LockedUntilUtc') IS NULL ALTER TABLE dbo.IdempotencyRecords ADD LockedUntilUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.IdempotencyRecords', 'CompletedOnUtc') IS NULL ALTER TABLE dbo.IdempotencyRecords ADD CompletedOnUtc DATETIME2(7) NULL;
END
GO

IF OBJECT_ID('dbo.FileAssets', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.FileAssets
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_FileAssets_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NULL,
        OwnerUserId UNIQUEIDENTIFIER NULL,
        CustomerAccountId UNIQUEIDENTIFIER NULL,
        RelatedEntityName NVARCHAR(100) NULL,
        RelatedEntityId NVARCHAR(100) NULL,
        FileCategory NVARCHAR(50) NOT NULL,
        Visibility NVARCHAR(20) NOT NULL,
        OriginalFileName NVARCHAR(255) NOT NULL,
        ContentType NVARCHAR(100) NOT NULL,
        Extension NVARCHAR(20) NOT NULL,
        FileSizeBytes BIGINT NOT NULL,
        StorageProvider NVARCHAR(50) NOT NULL,
        StoragePath NVARCHAR(1000) NOT NULL,
        Sha256Hash NVARCHAR(128) NULL,
        ScanStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_FileAssets_ScanStatus DEFAULT ('NotRequired'),
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_FileAssets_Status DEFAULT ('Active'),
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_FileAssets_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_FileAssets PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_FileAssets_Visibility CHECK (Visibility IN ('Public','Private')),
        CONSTRAINT CK_FileAssets_ScanStatus CHECK (ScanStatus IN ('NotRequired','Pending','Clean','Infected','Failed')),
        CONSTRAINT CK_FileAssets_Status CHECK (Status IN ('Active','Quarantined','Deleted'))
    );
END
GO

IF OBJECT_ID('dbo.FileAssetPolicies', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.FileAssetPolicies
    (
        FileCategory NVARCHAR(50) NOT NULL,
        Visibility NVARCHAR(20) NOT NULL,
        AllowedExtensions NVARCHAR(400) NOT NULL,
        AllowedContentTypes NVARCHAR(1000) NOT NULL,
        MaxFileSizeBytes BIGINT NOT NULL,
        RequiresAuthentication BIT NOT NULL,
        RequiresHotelAuthorization BIT NOT NULL,
        VirusScanRequired BIT NOT NULL CONSTRAINT DF_FileAssetPolicies_VirusScanRequired DEFAULT (0),
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_FileAssetPolicies_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_FileAssetPolicies PRIMARY KEY CLUSTERED (FileCategory),
        CONSTRAINT CK_FileAssetPolicies_Visibility CHECK (Visibility IN ('Public','Private')),
        CONSTRAINT CK_FileAssetPolicies_MaxFileSize CHECK (MaxFileSizeBytes > 0)
    );
END
GO

IF OBJECT_ID('dbo.SupportOperationLogs', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SupportOperationLogs
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_SupportOperationLogs_Id DEFAULT NEWSEQUENTIALID(),
        OperationType NVARCHAR(100) NOT NULL,
        HotelId UNIQUEIDENTIFIER NULL,
        EntityName NVARCHAR(100) NULL,
        EntityId NVARCHAR(100) NULL,
        RequestedByUserId UNIQUEIDENTIFIER NOT NULL,
        Reason NVARCHAR(1000) NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_SupportOperationLogs_Status DEFAULT ('Requested'),
        ResultJson NVARCHAR(MAX) NULL,
        TraceId NVARCHAR(100) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_SupportOperationLogs_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_SupportOperationLogs PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_SupportOperationLogs_Status CHECK (Status IN ('Requested','Succeeded','Failed'))
    );
END
GO

IF OBJECT_ID('dbo.ReadinessChecklistRuns', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReadinessChecklistRuns
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_ReadinessChecklistRuns_Id DEFAULT NEWSEQUENTIALID(),
        EnvironmentName NVARCHAR(50) NOT NULL,
        ChecklistType NVARCHAR(50) NOT NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_ReadinessChecklistRuns_Status DEFAULT ('Draft'),
        StartedByUserId UNIQUEIDENTIFIER NOT NULL,
        StartedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_ReadinessChecklistRuns_StartedOnUtc DEFAULT SYSUTCDATETIME(),
        CompletedOnUtc DATETIME2(7) NULL,
        ApprovedByUserId UNIQUEIDENTIFIER NULL,
        ApprovedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_ReadinessChecklistRuns PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_ReadinessChecklistRuns_Status CHECK (Status IN ('Draft','InProgress','Passed','Failed','Approved'))
    );
END
GO

IF OBJECT_ID('dbo.ReadinessChecklistItems', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReadinessChecklistItems
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_ReadinessChecklistItems_Id DEFAULT NEWSEQUENTIALID(),
        RunId UNIQUEIDENTIFIER NOT NULL,
        Code NVARCHAR(100) NOT NULL,
        Title NVARCHAR(200) NOT NULL,
        Category NVARCHAR(100) NOT NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_ReadinessChecklistItems_Status DEFAULT ('Pending'),
        EvidenceUrl NVARCHAR(1000) NULL,
        Notes NVARCHAR(MAX) NULL,
        UpdatedByUserId UNIQUEIDENTIFIER NULL,
        UpdatedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_ReadinessChecklistItems PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ReadinessChecklistItems_Runs FOREIGN KEY (RunId) REFERENCES dbo.ReadinessChecklistRuns (Id),
        CONSTRAINT UQ_ReadinessChecklistItems_Run_Code UNIQUE (RunId, Code),
        CONSTRAINT CK_ReadinessChecklistItems_Status CHECK (Status IN ('Pending','Passed','Failed','Waived'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditLogs_Hotel_Date' AND object_id = OBJECT_ID('dbo.AuditLogs'))
    CREATE INDEX IX_AuditLogs_Hotel_Date ON dbo.AuditLogs (HotelId, CreatedOnUtc DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditLogs_Entity' AND object_id = OBJECT_ID('dbo.AuditLogs'))
    CREATE INDEX IX_AuditLogs_Entity ON dbo.AuditLogs (EntityName, EntityId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ApiErrorLogs_Status_Date' AND object_id = OBJECT_ID('dbo.ApiErrorLogs'))
    CREATE INDEX IX_ApiErrorLogs_Status_Date ON dbo.ApiErrorLogs (StatusCode, CreatedOnUtc DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ApiErrorLogs_Cleanup' AND object_id = OBJECT_ID('dbo.ApiErrorLogs'))
    CREATE INDEX IX_ApiErrorLogs_Cleanup ON dbo.ApiErrorLogs (CreatedOnUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ApiErrorLogs_TraceId' AND object_id = OBJECT_ID('dbo.ApiErrorLogs'))
    CREATE INDEX IX_ApiErrorLogs_TraceId ON dbo.ApiErrorLogs (TraceId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_BackgroundJobRuns_Job_Date' AND object_id = OBJECT_ID('dbo.BackgroundJobRuns'))
    CREATE INDEX IX_BackgroundJobRuns_Job_Date ON dbo.BackgroundJobRuns (JobName, StartedOnUtc DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_BackgroundJobRuns_Queue' AND object_id = OBJECT_ID('dbo.BackgroundJobRuns'))
    CREATE INDEX IX_BackgroundJobRuns_Queue ON dbo.BackgroundJobRuns (Status, StartedOnUtc, JobName) INCLUDE (ScheduledForUtc, LeaseUntilUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_BackgroundJobRuns_RunningLease' AND object_id = OBJECT_ID('dbo.BackgroundJobRuns'))
    CREATE INDEX IX_BackgroundJobRuns_RunningLease ON dbo.BackgroundJobRuns (Status, LeaseUntilUtc, JobName);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_BackgroundJobRuns_ScheduledSlot' AND object_id = OBJECT_ID('dbo.BackgroundJobRuns'))
    CREATE INDEX IX_BackgroundJobRuns_ScheduledSlot ON dbo.BackgroundJobRuns (JobName, TriggerType, ScheduledForUtc) WHERE ScheduledForUtc IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_HealthCheckSnapshots_Component_Date' AND object_id = OBJECT_ID('dbo.HealthCheckSnapshots'))
    CREATE INDEX IX_HealthCheckSnapshots_Component_Date ON dbo.HealthCheckSnapshots (ComponentType, ComponentName, CheckedOnUtc DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_FileAssets_RelatedEntity' AND object_id = OBJECT_ID('dbo.FileAssets'))
    CREATE INDEX IX_FileAssets_RelatedEntity ON dbo.FileAssets (RelatedEntityName, RelatedEntityId, Visibility, Status);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_IdempotencyRecords_Cleanup' AND object_id = OBJECT_ID('dbo.IdempotencyRecords'))
    CREATE INDEX IX_IdempotencyRecords_Cleanup ON dbo.IdempotencyRecords (Status, CompletedOnUtc, CreatedOnUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SupportOperationLogs_Cleanup' AND object_id = OBJECT_ID('dbo.SupportOperationLogs'))
    CREATE INDEX IX_SupportOperationLogs_Cleanup ON dbo.SupportOperationLogs (Status, CreatedOnUtc);
GO

IF OBJECT_ID('dbo.BookingPayments', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.BookingPayments', 'IdempotencyKey') IS NULL ALTER TABLE dbo.BookingPayments ADD IdempotencyKey NVARCHAR(200) NULL;
END
GO

IF OBJECT_ID('dbo.BookingRoomAssignments', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.BookingRoomAssignments', 'RowVersion') IS NULL ALTER TABLE dbo.BookingRoomAssignments ADD RowVersion ROWVERSION NOT NULL;
END
GO

IF OBJECT_ID('dbo.Bookings', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'HotelId') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'BookingNumber') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_Bookings_Hotel_BookingNumber' AND object_id = OBJECT_ID('dbo.Bookings'))
    CREATE UNIQUE INDEX UQ_Bookings_Hotel_BookingNumber ON dbo.Bookings (HotelId, BookingNumber) WHERE BookingNumber IS NOT NULL;
GO

IF OBJECT_ID('dbo.Invoices', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.Invoices', 'HotelId') IS NOT NULL
   AND COL_LENGTH('dbo.Invoices', 'InvoiceNumber') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_Invoices_Hotel_InvoiceNumber' AND object_id = OBJECT_ID('dbo.Invoices'))
    CREATE UNIQUE INDEX UQ_Invoices_Hotel_InvoiceNumber ON dbo.Invoices (HotelId, InvoiceNumber) WHERE InvoiceNumber IS NOT NULL;
GO

IF OBJECT_ID('dbo.BookingPayments', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.BookingPayments', 'HotelId') IS NOT NULL
   AND COL_LENGTH('dbo.BookingPayments', 'ReceiptNumber') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_BookingPayments_Hotel_ReceiptNumber' AND object_id = OBJECT_ID('dbo.BookingPayments'))
    CREATE UNIQUE INDEX UQ_BookingPayments_Hotel_ReceiptNumber ON dbo.BookingPayments (HotelId, ReceiptNumber) WHERE ReceiptNumber IS NOT NULL;
GO

IF OBJECT_ID('dbo.BookingPayments', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.BookingPayments', 'HotelId') IS NOT NULL
   AND COL_LENGTH('dbo.BookingPayments', 'IdempotencyKey') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_BookingPayments_Hotel_IdempotencyKey' AND object_id = OBJECT_ID('dbo.BookingPayments'))
    CREATE UNIQUE INDEX UQ_BookingPayments_Hotel_IdempotencyKey ON dbo.BookingPayments (HotelId, IdempotencyKey) WHERE IdempotencyKey IS NOT NULL;
GO

IF OBJECT_ID('dbo.BookingPayments', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.BookingPayments', 'HotelId') IS NOT NULL
   AND COL_LENGTH('dbo.BookingPayments', 'GatewayTransactionId') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_BookingPayments_Hotel_GatewayTransaction' AND object_id = OBJECT_ID('dbo.BookingPayments'))
    CREATE UNIQUE INDEX UQ_BookingPayments_Hotel_GatewayTransaction ON dbo.BookingPayments (HotelId, GatewayTransactionId)
    WHERE GatewayTransactionId IS NOT NULL;
GO

IF OBJECT_ID('dbo.GuestFolios', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.GuestFolios', 'BookingId') IS NOT NULL
   AND COL_LENGTH('dbo.GuestFolios', 'FolioType') IS NOT NULL
   AND COL_LENGTH('dbo.GuestFolios', 'FolioStatus') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_GuestFolios_ActiveMain' AND object_id = OBJECT_ID('dbo.GuestFolios'))
    CREATE UNIQUE INDEX UQ_GuestFolios_ActiveMain ON dbo.GuestFolios (BookingId) WHERE FolioType = 'Main' AND FolioStatus = 'Open';
GO

IF OBJECT_ID('dbo.BookingRoomAssignments', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.BookingRoomAssignments', 'RoomId') IS NOT NULL
   AND COL_LENGTH('dbo.BookingRoomAssignments', 'AssignedFromDate') IS NOT NULL
   AND COL_LENGTH('dbo.BookingRoomAssignments', 'AssignedToDate') IS NOT NULL
   AND COL_LENGTH('dbo.BookingRoomAssignments', 'AssignmentStatus') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_BookingRoomAssignments_Room_Date_Active' AND object_id = OBJECT_ID('dbo.BookingRoomAssignments'))
    CREATE INDEX IX_BookingRoomAssignments_Room_Date_Active ON dbo.BookingRoomAssignments (RoomId, AssignedFromDate, AssignedToDate, AssignmentStatus);
GO

IF OBJECT_ID('dbo.BookingRoomAssignments', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.BookingRoomAssignments', 'RoomId') IS NOT NULL
   AND COL_LENGTH('dbo.BookingRoomAssignments', 'AssignedFromDate') IS NOT NULL
   AND COL_LENGTH('dbo.BookingRoomAssignments', 'AssignedToDate') IS NOT NULL
   AND COL_LENGTH('dbo.BookingRoomAssignments', 'AssignmentStatus') IS NOT NULL
BEGIN
    EXEC(N'
CREATE OR ALTER TRIGGER dbo.trg_BookingRoomAssignments_PreventOverlap
ON dbo.BookingRoomAssignments
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM inserted i
        JOIN dbo.BookingRoomAssignments a
          ON a.RoomId = i.RoomId
         AND a.AssignmentStatus IN (''Active'',''Assigned'',''CheckedIn'')
         AND i.AssignmentStatus IN (''Active'',''Assigned'',''CheckedIn'')
         AND a.AssignedFromDate < i.AssignedToDate
         AND i.AssignedFromDate < a.AssignedToDate
         AND a.Id <> i.Id)
    BEGIN
        THROW 51092, ''Room assignment overlaps an existing active assignment.'', 1;
    END
END');
END
GO

IF OBJECT_ID('dbo.RoomMaintenanceBlocks', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.RoomMaintenanceBlocks', 'RoomId') IS NOT NULL
   AND COL_LENGTH('dbo.RoomMaintenanceBlocks', 'FromDate') IS NOT NULL
   AND COL_LENGTH('dbo.RoomMaintenanceBlocks', 'ToDate') IS NOT NULL
   AND COL_LENGTH('dbo.RoomMaintenanceBlocks', 'BlockStatus') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RoomMaintenanceBlocks_Room_Date_Active' AND object_id = OBJECT_ID('dbo.RoomMaintenanceBlocks'))
    CREATE INDEX IX_RoomMaintenanceBlocks_Room_Date_Active ON dbo.RoomMaintenanceBlocks (RoomId, FromDate, ToDate, BlockStatus)
    WHERE BlockStatus = 'Active';
GO

IF OBJECT_ID('dbo.RoomMaintenanceBlocks', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.RoomMaintenanceBlocks', 'FromDate') IS NOT NULL
   AND COL_LENGTH('dbo.RoomMaintenanceBlocks', 'ToDate') IS NOT NULL
   AND COL_LENGTH('dbo.RoomMaintenanceBlocks', 'BlockStatus') IS NOT NULL
BEGIN
    EXEC(N'
CREATE OR ALTER TRIGGER dbo.trg_RoomMaintenanceBlocks_DateConsistency
ON dbo.RoomMaintenanceBlocks
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted WHERE BlockStatus = ''Active'' AND ToDate <= FromDate)
    BEGIN
        THROW 51093, ''Maintenance block release date must be after block start date.'', 1;
    END
END');
END
GO

IF OBJECT_ID('dbo.RoomInventories', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.RoomInventories', 'HotelId') IS NOT NULL
   AND COL_LENGTH('dbo.RoomInventories', 'RoomTypeId') IS NOT NULL
   AND COL_LENGTH('dbo.RoomInventories', 'InventoryDate') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RoomInventories_Hotel_RoomType_Date' AND object_id = OBJECT_ID('dbo.RoomInventories'))
    CREATE INDEX IX_RoomInventories_Hotel_RoomType_Date ON dbo.RoomInventories (HotelId, RoomTypeId, InventoryDate);
GO

IF OBJECT_ID('dbo.RoomInventories', 'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_RoomInventories_NonNegative' AND parent_object_id = OBJECT_ID('dbo.RoomInventories'))
       AND COL_LENGTH('dbo.RoomInventories', 'TotalRooms') IS NOT NULL
       AND COL_LENGTH('dbo.RoomInventories', 'BookedRooms') IS NOT NULL
       AND COL_LENGTH('dbo.RoomInventories', 'BlockedRooms') IS NOT NULL
        ALTER TABLE dbo.RoomInventories WITH NOCHECK ADD CONSTRAINT CK_RoomInventories_NonNegative CHECK (TotalRooms >= 0 AND BookedRooms >= 0 AND BlockedRooms >= 0);

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_RoomInventories_Capacity' AND parent_object_id = OBJECT_ID('dbo.RoomInventories'))
       AND COL_LENGTH('dbo.RoomInventories', 'TotalRooms') IS NOT NULL
       AND COL_LENGTH('dbo.RoomInventories', 'BookedRooms') IS NOT NULL
       AND COL_LENGTH('dbo.RoomInventories', 'BlockedRooms') IS NOT NULL
        ALTER TABLE dbo.RoomInventories WITH NOCHECK ADD CONSTRAINT CK_RoomInventories_Capacity CHECK (BookedRooms + BlockedRooms <= TotalRooms);
END
GO

IF OBJECT_ID('dbo.Bookings', 'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Bookings_CheckoutAfterCheckin' AND parent_object_id = OBJECT_ID('dbo.Bookings'))
       AND COL_LENGTH('dbo.Bookings', 'CheckInDate') IS NOT NULL
       AND COL_LENGTH('dbo.Bookings', 'CheckoutDate') IS NOT NULL
        ALTER TABLE dbo.Bookings WITH NOCHECK ADD CONSTRAINT CK_Bookings_CheckoutAfterCheckin CHECK (CheckoutDate > CheckInDate);

    IF COL_LENGTH('dbo.Bookings', 'HotelId') IS NOT NULL AND COL_LENGTH('dbo.Bookings', 'CheckInDate') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Bookings_Hotel_CheckInDate' AND object_id = OBJECT_ID('dbo.Bookings'))
        CREATE INDEX IX_Bookings_Hotel_CheckInDate ON dbo.Bookings (HotelId, CheckInDate);

    IF COL_LENGTH('dbo.Bookings', 'HotelId') IS NOT NULL AND COL_LENGTH('dbo.Bookings', 'CheckoutDate') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Bookings_Hotel_CheckoutDate' AND object_id = OBJECT_ID('dbo.Bookings'))
        CREATE INDEX IX_Bookings_Hotel_CheckoutDate ON dbo.Bookings (HotelId, CheckoutDate);

    IF COL_LENGTH('dbo.Bookings', 'HotelId') IS NOT NULL AND COL_LENGTH('dbo.Bookings', 'BookingStatus') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Bookings_Hotel_BookingStatus' AND object_id = OBJECT_ID('dbo.Bookings'))
        CREATE INDEX IX_Bookings_Hotel_BookingStatus ON dbo.Bookings (HotelId, BookingStatus);
END
GO

IF OBJECT_ID('dbo.BookingPayments', 'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_BookingPayments_AmountPositive' AND parent_object_id = OBJECT_ID('dbo.BookingPayments'))
       AND COL_LENGTH('dbo.BookingPayments', 'PaymentAmount') IS NOT NULL
        ALTER TABLE dbo.BookingPayments WITH NOCHECK ADD CONSTRAINT CK_BookingPayments_AmountPositive CHECK (PaymentAmount > 0);

    IF COL_LENGTH('dbo.BookingPayments', 'HotelId') IS NOT NULL AND COL_LENGTH('dbo.BookingPayments', 'PaidOnUtc') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_BookingPayments_Hotel_PaidOnUtc' AND object_id = OBJECT_ID('dbo.BookingPayments'))
        CREATE INDEX IX_BookingPayments_Hotel_PaidOnUtc ON dbo.BookingPayments (HotelId, PaidOnUtc);
END
GO

IF OBJECT_ID('dbo.BookingGuests', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.BookingGuests', 'BookingId') IS NOT NULL
   AND COL_LENGTH('dbo.BookingGuests', 'IsPrimaryGuest') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_BookingGuests_PrimaryGuest' AND object_id = OBJECT_ID('dbo.BookingGuests'))
    CREATE UNIQUE INDEX UQ_BookingGuests_PrimaryGuest ON dbo.BookingGuests (BookingId) WHERE IsPrimaryGuest = 1;
GO

IF OBJECT_ID('dbo.OwnerHotels', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.OwnerHotels', 'OwnerUserId') IS NOT NULL
   AND COL_LENGTH('dbo.OwnerHotels', 'IsDefault') IS NOT NULL
   AND COL_LENGTH('dbo.OwnerHotels', 'Status') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_OwnerHotels_ActiveDefault' AND object_id = OBJECT_ID('dbo.OwnerHotels'))
    CREATE UNIQUE INDEX UQ_OwnerHotels_ActiveDefault ON dbo.OwnerHotels (OwnerUserId) WHERE IsDefault = 1 AND Status = 'Active';
GO

IF OBJECT_ID('dbo.Invoices', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.Invoices', 'HotelId') IS NOT NULL AND COL_LENGTH('dbo.Invoices', 'InvoiceDateUtc') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Invoices_Hotel_InvoiceDateUtc' AND object_id = OBJECT_ID('dbo.Invoices'))
        CREATE INDEX IX_Invoices_Hotel_InvoiceDateUtc ON dbo.Invoices (HotelId, InvoiceDateUtc);
END
GO

IF OBJECT_ID('dbo.FolioCharges', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.FolioCharges', 'HotelId') IS NOT NULL AND COL_LENGTH('dbo.FolioCharges', 'ChargeDateUtc') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_FolioCharges_Hotel_ChargeDateUtc' AND object_id = OBJECT_ID('dbo.FolioCharges'))
        CREATE INDEX IX_FolioCharges_Hotel_ChargeDateUtc ON dbo.FolioCharges (HotelId, ChargeDateUtc);
END
GO

IF OBJECT_ID('dbo.NotificationQueue', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.NotificationQueue', 'QueueStatus') IS NOT NULL
   AND COL_LENGTH('dbo.NotificationQueue', 'ScheduledOnUtc') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_NotificationQueue_Status_ScheduledOnUtc' AND object_id = OBJECT_ID('dbo.NotificationQueue'))
    CREATE INDEX IX_NotificationQueue_Status_ScheduledOnUtc ON dbo.NotificationQueue (QueueStatus, ScheduledOnUtc);
GO
IF OBJECT_ID('dbo.NotificationQueue', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.NotificationQueue', 'QueueStatus') IS NOT NULL
   AND COL_LENGTH('dbo.NotificationQueue', 'CreatedOnUtc') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_NotificationQueue_Cleanup' AND object_id = OBJECT_ID('dbo.NotificationQueue'))
    CREATE INDEX IX_NotificationQueue_Cleanup ON dbo.NotificationQueue (QueueStatus, CreatedOnUtc) INCLUDE (Id);
GO
IF OBJECT_ID('dbo.NotificationLogs', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.NotificationLogs', 'CreatedOnUtc') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_NotificationLogs_Cleanup' AND object_id = OBJECT_ID('dbo.NotificationLogs'))
    CREATE INDEX IX_NotificationLogs_Cleanup ON dbo.NotificationLogs (CreatedOnUtc);
GO
IF OBJECT_ID('dbo.ReportExportHistories', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.ReportExportHistories', 'ExportStatus') IS NOT NULL
   AND COL_LENGTH('dbo.ReportExportHistories', 'RequestedOnUtc') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ReportExportHistories_Cleanup' AND object_id = OBJECT_ID('dbo.ReportExportHistories'))
    CREATE INDEX IX_ReportExportHistories_Cleanup ON dbo.ReportExportHistories (ExportStatus, RequestedOnUtc);
GO

MERGE dbo.FileAssetPolicies AS target
USING (VALUES
    ('HotelGallery', 'Public', '.jpg,.jpeg,.png,.webp', 'image/jpeg,image/png,image/webp', 10485760, 0, 0, 0),
    ('RoomPhoto', 'Public', '.jpg,.jpeg,.png,.webp', 'image/jpeg,image/png,image/webp', 10485760, 0, 0, 0),
    ('Logo', 'Public', '.jpg,.jpeg,.png,.webp,.svg', 'image/jpeg,image/png,image/webp,image/svg+xml', 2097152, 0, 0, 0),
    ('GuestIdProof', 'Private', '.pdf,.jpg,.jpeg,.png', 'application/pdf,image/jpeg,image/png', 5242880, 1, 1, 1),
    ('Invoice', 'Private', '.pdf', 'application/pdf', 5242880, 1, 1, 0),
    ('Receipt', 'Private', '.pdf', 'application/pdf', 5242880, 1, 1, 0),
    ('RegistrationCard', 'Private', '.pdf,.jpg,.jpeg,.png', 'application/pdf,image/jpeg,image/png', 5242880, 1, 1, 1),
    ('PaymentDocument', 'Private', '.pdf,.jpg,.jpeg,.png', 'application/pdf,image/jpeg,image/png', 5242880, 1, 1, 1)
) AS source (FileCategory, Visibility, AllowedExtensions, AllowedContentTypes, MaxFileSizeBytes, RequiresAuthentication, RequiresHotelAuthorization, VirusScanRequired)
ON target.FileCategory = source.FileCategory
WHEN MATCHED THEN
    UPDATE SET Visibility = source.Visibility,
               AllowedExtensions = source.AllowedExtensions,
               AllowedContentTypes = source.AllowedContentTypes,
               MaxFileSizeBytes = source.MaxFileSizeBytes,
               RequiresAuthentication = source.RequiresAuthentication,
               RequiresHotelAuthorization = source.RequiresHotelAuthorization,
               VirusScanRequired = source.VirusScanRequired
WHEN NOT MATCHED THEN
    INSERT (FileCategory, Visibility, AllowedExtensions, AllowedContentTypes, MaxFileSizeBytes, RequiresAuthentication, RequiresHotelAuthorization, VirusScanRequired)
    VALUES (source.FileCategory, source.Visibility, source.AllowedExtensions, source.AllowedContentTypes, source.MaxFileSizeBytes, source.RequiresAuthentication, source.RequiresHotelAuthorization, source.VirusScanRequired);
GO

MERGE dbo.BackgroundJobDefinitions AS target
USING (VALUES
    ('BookingHoldExpiryJob', 'Booking Hold Expiry', 'Every 5 minutes'),
    ('RoomBlockExpiryJob', 'Room Block Expiry', 'Every 60 minutes'),
    ('NotificationDispatchJob', 'Notification Dispatch', 'Every 60 seconds'),
    ('NotificationRetryJob', 'Notification Retry', 'Every 5 minutes'),
    ('PushNotificationJob', 'Push Notification Dispatch', 'Every 60 seconds'),
    ('CheckInReminderJob', 'Check-in Reminder', 'Every 15 minutes'),
    ('CheckoutReminderJob', 'Checkout Reminder', 'Every 15 minutes'),
    ('PaymentReminderJob', 'Payment Reminder', 'Every 30 minutes'),
    ('DailyManagerSummaryJob', 'Daily Manager Summary', 'Every 15 minutes'),
    ('HousekeepingOverdueTaskJob', 'Housekeeping Overdue Task', 'Every 30 minutes'),
    ('MaintenanceOverdueRequestJob', 'Maintenance Overdue Request', 'Every 30 minutes'),
    ('ReportAggregationJob', 'Report Aggregation', 'Daily at 2:00 AM IST'),
    ('DatabaseCleanupJob', 'Database Cleanup', 'Daily at 3:00 AM IST')
) AS source (JobName, DisplayName, ScheduleExpression)
ON target.JobName = source.JobName
WHEN MATCHED THEN
    UPDATE SET DisplayName = source.DisplayName,
               Description = CONCAT(source.DisplayName, ' production background job.'),
               ScheduleExpression = source.ScheduleExpression
WHEN NOT MATCHED THEN
    INSERT (JobName, DisplayName, Description, ScheduleExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
    VALUES (source.JobName, source.DisplayName, CONCAT(source.DisplayName, ' production background job.'), source.ScheduleExpression, 1, 1, 1, 'SkipIfRunning', 3);
GO

IF OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL
BEGIN
    MERGE dbo.Permissions AS target
    USING (VALUES
        ('booking.view', 'View bookings', 'Booking', 1),
        ('booking.create', 'Create bookings', 'Booking', 2),
        ('booking.edit', 'Edit bookings', 'Booking', 3),
        ('booking.cancel', 'Cancel bookings', 'Booking', 4),
        ('booking.no-show', 'Mark booking no-show', 'Booking', 5),
        ('payment.collect', 'Collect payment', 'Payment', 6),
        ('payment.refund', 'Process refund', 'Payment', 7),
        ('checkin.perform', 'Perform check-in', 'FrontOffice', 8),
        ('checkout.perform', 'Perform checkout', 'FrontOffice', 9),
        ('folio.post-charge', 'Post folio charge', 'Folio', 10),
        ('folio.void-charge', 'Void folio charge', 'Folio', 11),
        ('housekeeping.task.update', 'Update housekeeping task', 'Housekeeping', 12),
        ('maintenance.request.update', 'Update maintenance request', 'Maintenance', 13),
        ('report.view', 'View reports', 'Reports', 14),
        ('notification.manage', 'Manage notifications', 'Communication', 15),
        ('customer.api.access', 'Access customer APIs', 'Customer', 16),
        ('admin.manage', 'Manage system administration', 'SystemAdministration', 17),
        ('finance.coa.view', 'View chart of accounts', 'Finance', 201),
        ('finance.coa.manage', 'Manage chart of accounts', 'Finance', 202),
        ('finance.ledger-mapping.view', 'View ledger mappings', 'Finance', 203),
        ('finance.ledger-mapping.manage', 'Manage ledger mappings', 'Finance', 204),
        ('finance.period.view', 'View accounting periods', 'Finance', 205),
        ('finance.period.manage', 'Manage accounting periods', 'Finance', 206),
        ('finance.period.lock', 'Lock accounting periods', 'Finance', 207),
        ('finance.period.reopen', 'Reopen accounting periods', 'Finance', 208),
        ('finance.posting.view', 'View accounting postings', 'Finance', 209),
        ('finance.posting.retry', 'Retry accounting postings', 'Finance', 210),
        ('finance.posting.manual', 'Manage posting rules', 'Finance', 211),
        ('finance.journal.view', 'View journals', 'Finance', 212),
        ('finance.journal.create', 'Create journals', 'Finance', 213),
        ('finance.journal.post', 'Post journals', 'Finance', 214),
        ('finance.journal.reverse', 'Reverse journals', 'Finance', 215),
        ('finance.receivable.view', 'View receivables', 'Finance', 216),
        ('finance.receivable.adjust', 'Adjust receivables', 'Finance', 217),
        ('finance.cashier.open', 'Open cashier shifts', 'Finance', 218),
        ('finance.cashier.close', 'Close cashier shifts', 'Finance', 219),
        ('finance.cashier.approve', 'Approve cashier shifts', 'Finance', 220),
        ('finance.bank-recon.view', 'View bank reconciliation', 'Finance', 221),
        ('finance.bank-recon.manage', 'Manage bank reconciliation', 'Finance', 222),
        ('finance.tax.view', 'View tax reports', 'Finance', 223),
        ('finance.tax.export', 'Export tax reports', 'Finance', 224),
        ('finance.report.trial-balance', 'View trial balance', 'Finance', 225),
        ('finance.report.general-ledger', 'View general ledger', 'Finance', 226),
        ('finance.report.profit-loss', 'View profit and loss', 'Finance', 227),
        ('finance.report.balance-sheet', 'View balance sheet', 'Finance', 228),
        ('finance.report.receivables', 'View receivable reports', 'Finance', 229),
        ('finance.report.tax', 'View tax reports', 'Finance', 230),
        ('finance.export', 'Export finance data', 'Finance', 231)
    ) AS source (PermissionCode, PermissionName, ModuleName, DisplayOrder)
    ON target.PermissionCode = source.PermissionCode
    WHEN NOT MATCHED THEN
        INSERT (PermissionCode, PermissionName, ModuleName, Description, DisplayOrder, Status)
        VALUES (source.PermissionCode, source.PermissionName, source.ModuleName, source.PermissionName, source.DisplayOrder, 'Active');
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_Audit_Insert
    @HotelId UNIQUEIDENTIFIER = NULL,
    @UserId UNIQUEIDENTIFIER = NULL,
    @CustomerAccountId UNIQUEIDENTIFIER = NULL,
    @EntityName NVARCHAR(100),
    @EntityId NVARCHAR(100) = NULL,
    @ActionType NVARCHAR(50),
    @OldValueJson NVARCHAR(MAX) = NULL,
    @NewValueJson NVARCHAR(MAX) = NULL,
    @IpAddress NVARCHAR(100) = NULL,
    @UserAgent NVARCHAR(500) = NULL,
    @TraceId NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Id UNIQUEIDENTIFIER = NEWID();
    INSERT INTO dbo.AuditLogs (Id, HotelId, UserId, CustomerAccountId, EntityName, EntityId, ActionType, OldValueJson, NewValueJson, IpAddress, UserAgent, TraceId)
    VALUES (@Id, @HotelId, @UserId, @CustomerAccountId, @EntityName, @EntityId, @ActionType, @OldValueJson, @NewValueJson, @IpAddress, @UserAgent, @TraceId);
    SELECT @Id AS Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_Audit_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @UserId UNIQUEIDENTIFIER = NULL,
    @CustomerAccountId UNIQUEIDENTIFIER = NULL,
    @EntityName NVARCHAR(100) = NULL,
    @EntityId NVARCHAR(100) = NULL,
    @ActionType NVARCHAR(50) = NULL,
    @FromUtc DATETIME2(7) = NULL,
    @ToUtc DATETIME2(7) = NULL,
    @Search NVARCHAR(100) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SELECT a.Id, a.HotelId, h.HotelName, a.UserId, u.FullName AS ActorName, a.CustomerAccountId,
           a.EntityName, a.EntityId, a.ActionType, a.OldValueJson, a.NewValueJson,
           a.IpAddress, a.UserAgent, a.TraceId, a.CreatedOnUtc,
           COUNT(*) OVER () AS TotalCount
    FROM dbo.AuditLogs a
    LEFT JOIN dbo.Hotels h ON h.HotelId = a.HotelId
    LEFT JOIN dbo.Users u ON u.UserId = a.UserId
    WHERE (@HotelId IS NULL OR a.HotelId = @HotelId)
      AND (@UserId IS NULL OR a.UserId = @UserId)
      AND (@CustomerAccountId IS NULL OR a.CustomerAccountId = @CustomerAccountId)
      AND (@EntityName IS NULL OR a.EntityName = @EntityName)
      AND (@EntityId IS NULL OR a.EntityId = @EntityId)
      AND (@ActionType IS NULL OR a.ActionType = @ActionType)
      AND (@FromUtc IS NULL OR a.CreatedOnUtc >= @FromUtc)
      AND (@ToUtc IS NULL OR a.CreatedOnUtc < @ToUtc)
      AND (@Search IS NULL OR a.EntityName LIKE '%' + @Search + '%' OR a.EntityId LIKE '%' + @Search + '%')
    ORDER BY a.CreatedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_Audit_Get
    @Id UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1) a.Id, a.HotelId, h.HotelName, a.UserId, u.FullName AS ActorName, a.CustomerAccountId,
           a.EntityName, a.EntityId, a.ActionType, a.OldValueJson, a.NewValueJson,
           a.IpAddress, a.UserAgent, a.TraceId, a.CreatedOnUtc
    FROM dbo.AuditLogs a
    LEFT JOIN dbo.Hotels h ON h.HotelId = a.HotelId
    LEFT JOIN dbo.Users u ON u.UserId = a.UserId
    WHERE a.Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_Audit_Insert
    @ActorUserId UNIQUEIDENTIFIER = NULL,
    @Action NVARCHAR(100),
    @EntityName NVARCHAR(100),
    @EntityId SQL_VARIANT = NULL,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @CorrelationId NVARCHAR(100) = NULL,
    @IpAddress NVARCHAR(100) = NULL,
    @UserAgent NVARCHAR(500) = NULL,
    @BeforeValue NVARCHAR(MAX) = NULL,
    @AfterValue NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.AuditLogs (UserId, ActionType, EntityName, EntityId, HotelId, TraceId, IpAddress, UserAgent, OldValueJson, NewValueJson)
    VALUES (@ActorUserId, @Action, @EntityName, CONVERT(NVARCHAR(100), @EntityId), @HotelId, @CorrelationId, @IpAddress, @UserAgent, @BeforeValue, @AfterValue);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_Audit_List
    @Search NVARCHAR(100) = NULL,
    @Status NVARCHAR(20) = NULL,
    @Action NVARCHAR(100) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SELECT a.Id AS AuditLogId, a.UserId AS ActorUserId, u.FullName AS ActorName, a.ActionType AS Action, a.EntityName, a.EntityId,
           a.HotelId, h.HotelName, a.TraceId AS CorrelationId, a.IpAddress, a.UserAgent,
           a.OldValueJson AS BeforeValue, a.NewValueJson AS AfterValue, a.CreatedOnUtc,
           COUNT(*) OVER () AS TotalCount
    FROM dbo.AuditLogs a
    LEFT JOIN dbo.Users u ON u.UserId = a.UserId
    LEFT JOIN dbo.Hotels h ON h.HotelId = a.HotelId
    WHERE (@Search IS NULL OR a.EntityName LIKE '%' + @Search + '%' OR a.EntityId LIKE '%' + @Search + '%' OR u.FullName LIKE '%' + @Search + '%')
      AND (@Action IS NULL OR a.ActionType = @Action)
    ORDER BY a.CreatedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_ApiError_Insert
    @TraceId NVARCHAR(100),
    @UserId UNIQUEIDENTIFIER = NULL,
    @CustomerAccountId UNIQUEIDENTIFIER = NULL,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @RequestPath NVARCHAR(500),
    @HttpMethod NVARCHAR(20),
    @StatusCode INT,
    @ElapsedMs INT,
    @ErrorCode NVARCHAR(100) = NULL,
    @ErrorMessage NVARCHAR(2000),
    @ExceptionType NVARCHAR(300) = NULL,
    @Exception NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Id UNIQUEIDENTIFIER = NEWID();
    INSERT INTO dbo.ApiErrorLogs (Id, TraceId, UserId, CustomerAccountId, HotelId, RequestPath, HttpMethod, StatusCode, ElapsedMs, ErrorCode, ErrorMessage, ExceptionType, Exception)
    VALUES (@Id, @TraceId, @UserId, @CustomerAccountId, @HotelId, @RequestPath, @HttpMethod, @StatusCode, @ElapsedMs, @ErrorCode, @ErrorMessage, @ExceptionType, @Exception);
    SELECT @Id AS Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_ApiError_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @StatusCode INT = NULL,
    @ErrorCode NVARCHAR(100) = NULL,
    @TraceId NVARCHAR(100) = NULL,
    @FromUtc DATETIME2(7) = NULL,
    @ToUtc DATETIME2(7) = NULL,
    @Path NVARCHAR(500) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, TraceId, UserId, CustomerAccountId, HotelId, RequestPath, HttpMethod, StatusCode, ElapsedMs,
           ErrorCode, ErrorMessage, ExceptionType, NULL AS Exception, CreatedOnUtc,
           COUNT(*) OVER () AS TotalCount
    FROM dbo.ApiErrorLogs
    WHERE (@HotelId IS NULL OR HotelId = @HotelId)
      AND (@StatusCode IS NULL OR StatusCode = @StatusCode)
      AND (@ErrorCode IS NULL OR ErrorCode = @ErrorCode)
      AND (@TraceId IS NULL OR TraceId = @TraceId)
      AND (@FromUtc IS NULL OR CreatedOnUtc >= @FromUtc)
      AND (@ToUtc IS NULL OR CreatedOnUtc < @ToUtc)
      AND (@Path IS NULL OR RequestPath LIKE '%' + @Path + '%')
    ORDER BY CreatedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_ApiError_Get
    @Id UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1) Id, TraceId, UserId, CustomerAccountId, HotelId, RequestPath, HttpMethod, StatusCode, ElapsedMs,
           ErrorCode, ErrorMessage, ExceptionType, Exception, CreatedOnUtc
    FROM dbo.ApiErrorLogs
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_BackgroundJobs_List
AS
BEGIN
    SET NOCOUNT ON;
    SELECT d.JobName, d.DisplayName, d.Description, d.ScheduleExpression,
           lastRun.StartedOnUtc AS LastRunOnUtc, d.NextRunOnUtc,
           CASE
               WHEN d.IsEnabled = 0 THEN 'Disabled'
               WHEN lastRun.Status = 'Running' THEN 'Running'
               WHEN lastRun.Status IN ('Failed', 'Cancelled', 'TimedOut') THEN lastRun.Status
               WHEN heartbeat.Status IN ('Unhealthy', 'Failed') THEN 'Failed'
               WHEN heartbeat.Status = 'Degraded' THEN 'Degraded'
               WHEN lastRun.Status = 'Succeeded' THEN COALESCE(heartbeat.Status, 'Healthy')
               WHEN heartbeat.Status IS NOT NULL THEN heartbeat.Status
               ELSE COALESCE(lastRun.Status, 'Queued')
           END AS Status,
           lastRun.Status AS LastRunStatus,
           heartbeat.CheckedOnUtc AS LastHeartbeatOnUtc,
           heartbeat.Status AS HeartbeatStatus,
           heartbeat.Message AS HeartbeatMessage,
           lastRun.DurationMs,
           lastRun.ErrorMessage,
           d.IsEnabled, d.AllowManualRun, d.AllowRetry, d.ConcurrencyPolicy, d.MaxRetryCount, d.CreatedOnUtc, d.ModifiedOnUtc
    FROM dbo.BackgroundJobDefinitions d
    OUTER APPLY (
        SELECT TOP (1) r.StartedOnUtc, r.Status, r.DurationMs, r.ErrorMessage
        FROM dbo.BackgroundJobRuns r
        WHERE r.JobName = d.JobName
        ORDER BY r.StartedOnUtc DESC
    ) lastRun
    OUTER APPLY (
        SELECT TOP (1) h.CheckedOnUtc, h.Status, h.Message
        FROM dbo.HealthCheckSnapshots h
        WHERE h.ComponentType = 'Worker'
          AND h.ComponentName = d.JobName
        ORDER BY h.CheckedOnUtc DESC
    ) heartbeat
    ORDER BY d.DisplayName;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_BackgroundJobRuns_List
    @JobName NVARCHAR(100),
    @Status NVARCHAR(30) = NULL,
    @FromUtc DATETIME2(7) = NULL,
    @ToUtc DATETIME2(7) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, JobName, TriggerType, TriggeredByUserId, ScheduledForUtc, StartedOnUtc, CompletedOnUtc, DurationMs, Status, ErrorMessage, TraceId, ParentRunId,
           HeartbeatOnUtc, LeaseUntilUtc, WorkerId,
           COUNT(*) OVER () AS TotalCount
    FROM dbo.BackgroundJobRuns
    WHERE JobName = @JobName
      AND (@Status IS NULL OR Status = @Status)
      AND (@FromUtc IS NULL OR StartedOnUtc >= @FromUtc)
      AND (@ToUtc IS NULL OR StartedOnUtc < @ToUtc)
    ORDER BY StartedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_BackgroundJobRun_Create
    @JobName NVARCHAR(100),
    @TriggerType NVARCHAR(30),
    @TriggeredByUserId UNIQUEIDENTIFIER = NULL,
    @ScheduledForUtc DATETIME2(7) = NULL,
    @Status NVARCHAR(30) = 'Queued',
    @ErrorMessage NVARCHAR(2000) = NULL,
    @TraceId NVARCHAR(100) = NULL,
    @ParentRunId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Id UNIQUEIDENTIFIER = NEWID();
    INSERT INTO dbo.BackgroundJobRuns (Id, JobName, TriggerType, TriggeredByUserId, ScheduledForUtc, Status, ErrorMessage, TraceId, ParentRunId)
    VALUES (@Id, @JobName, @TriggerType, @TriggeredByUserId, @ScheduledForUtc, @Status, @ErrorMessage, @TraceId, @ParentRunId);
    SELECT TOP (1) Id, JobName, TriggerType, TriggeredByUserId, ScheduledForUtc, StartedOnUtc, CompletedOnUtc, DurationMs, Status, ErrorMessage, TraceId, ParentRunId,
           HeartbeatOnUtc, LeaseUntilUtc, WorkerId
    FROM dbo.BackgroundJobRuns
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_BackgroundJobRun_EnqueueScheduled
    @JobName NVARCHAR(100),
    @UtcNow DATETIME2(7),
    @ScheduledForUtc DATETIME2(7) = NULL,
    @NextRunOnUtc DATETIME2(7) = NULL,
    @MinimumIntervalSeconds INT = NULL,
    @TraceId NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Id UNIQUEIDENTIFIER = NEWID();
    DECLARE @Now DATETIME2(7) = COALESCE(@UtcNow, SYSUTCDATETIME());
    DECLARE @IsEnabled BIT;
    DECLARE @ConcurrencyPolicy NVARCHAR(30);
    DECLARE @Status NVARCHAR(30) = 'Queued';
    DECLARE @ErrorMessage NVARCHAR(2000) = NULL;
    DECLARE @LockResult INT;
    DECLARE @LockResource NVARCHAR(255) = CONCAT(N'BackgroundJob:', @JobName);

    BEGIN TRANSACTION;

    EXEC @LockResult = sys.sp_getapplock
        @Resource = @LockResource,
        @LockMode = 'Exclusive',
        @LockOwner = 'Transaction',
        @LockTimeout = 0;

    IF @LockResult < 0
    BEGIN
        ROLLBACK TRANSACTION;
        RETURN;
    END

    SELECT @IsEnabled = IsEnabled,
           @ConcurrencyPolicy = ConcurrencyPolicy
    FROM dbo.BackgroundJobDefinitions WITH (UPDLOCK, HOLDLOCK)
    WHERE JobName = @JobName;

    IF @IsEnabled IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        RETURN;
    END

    UPDATE dbo.BackgroundJobDefinitions
    SET NextRunOnUtc = @NextRunOnUtc,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE JobName = @JobName
      AND @NextRunOnUtc IS NOT NULL;

    IF @IsEnabled = 0
    BEGIN
        COMMIT TRANSACTION;
        RETURN;
    END

    IF @ScheduledForUtc IS NOT NULL
       AND EXISTS (
           SELECT 1
           FROM dbo.BackgroundJobRuns WITH (UPDLOCK, HOLDLOCK)
           WHERE JobName = @JobName
             AND TriggerType = 'Scheduled'
             AND ScheduledForUtc = @ScheduledForUtc
       )
    BEGIN
        COMMIT TRANSACTION;
        RETURN;
    END

    IF @MinimumIntervalSeconds IS NOT NULL
       AND EXISTS (
           SELECT 1
           FROM dbo.BackgroundJobRuns WITH (UPDLOCK, HOLDLOCK)
           WHERE JobName = @JobName
             AND TriggerType = 'Scheduled'
             AND StartedOnUtc >= DATEADD(SECOND, -@MinimumIntervalSeconds, @Now)
       )
    BEGIN
        COMMIT TRANSACTION;
        RETURN;
    END

    IF EXISTS (
        SELECT 1
        FROM dbo.BackgroundJobRuns WITH (UPDLOCK, HOLDLOCK)
        WHERE JobName = @JobName
          AND Status = 'Queued'
    )
    BEGIN
        COMMIT TRANSACTION;
        RETURN;
    END

    IF @ConcurrencyPolicy <> 'Queue'
       AND EXISTS (
           SELECT 1
           FROM dbo.BackgroundJobRuns WITH (UPDLOCK, HOLDLOCK)
           WHERE JobName = @JobName
             AND Status = 'Running'
             AND (LeaseUntilUtc IS NULL OR LeaseUntilUtc >= @Now)
       )
    BEGIN
        SET @Status = 'Skipped';
        SET @ErrorMessage = 'Skipped because another run is already active.';
    END

    INSERT INTO dbo.BackgroundJobRuns (Id, JobName, TriggerType, ScheduledForUtc, Status, ErrorMessage, TraceId)
    VALUES (@Id, @JobName, 'Scheduled', @ScheduledForUtc, @Status, @ErrorMessage, @TraceId);

    IF @Status IN ('Skipped')
    BEGIN
        UPDATE dbo.BackgroundJobRuns
        SET CompletedOnUtc = @Now,
            DurationMs = 0
        WHERE Id = @Id;
    END

    COMMIT TRANSACTION;

    SELECT TOP (1) Id, JobName, TriggerType, TriggeredByUserId, ScheduledForUtc, StartedOnUtc, CompletedOnUtc, DurationMs, Status, ErrorMessage, TraceId, ParentRunId,
           HeartbeatOnUtc, LeaseUntilUtc, WorkerId
    FROM dbo.BackgroundJobRuns
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_BackgroundJobRun_ClaimNext
    @WorkerId NVARCHAR(100),
    @UtcNow DATETIME2(7),
    @LeaseSeconds INT = 180
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    DECLARE @Id UNIQUEIDENTIFIER;
    DECLARE @JobName NVARCHAR(100);
    DECLARE @IsEnabled BIT;
    DECLARE @ConcurrencyPolicy NVARCHAR(30);
    DECLARE @Now DATETIME2(7) = COALESCE(@UtcNow, SYSUTCDATETIME());
    DECLARE @LockResult INT;
    DECLARE @LockResource NVARCHAR(255);

    BEGIN TRANSACTION;

    SELECT TOP (1) @Id = Id,
           @JobName = JobName
    FROM dbo.BackgroundJobRuns WITH (UPDLOCK, READPAST, ROWLOCK, READCOMMITTEDLOCK)
    WHERE Status = 'Queued'
    ORDER BY StartedOnUtc, Id;

    IF @Id IS NULL
    BEGIN
        COMMIT TRANSACTION;
        RETURN;
    END

    SET @LockResource = CONCAT(N'BackgroundJob:', @JobName);

    EXEC @LockResult = sys.sp_getapplock
        @Resource = @LockResource,
        @LockMode = 'Exclusive',
        @LockOwner = 'Transaction',
        @LockTimeout = 0;

    IF @LockResult < 0
    BEGIN
        COMMIT TRANSACTION;
        RETURN;
    END

    SELECT @IsEnabled = IsEnabled,
           @ConcurrencyPolicy = ConcurrencyPolicy
    FROM dbo.BackgroundJobDefinitions WITH (UPDLOCK, HOLDLOCK)
    WHERE JobName = @JobName;

    IF @IsEnabled = 0
    BEGIN
        UPDATE dbo.BackgroundJobRuns
        SET Status = 'Disabled',
            ErrorMessage = 'Background job is disabled in the registry.',
            CompletedOnUtc = @Now,
            DurationMs = 0
        WHERE Id = @Id;
    END
    ELSE IF @ConcurrencyPolicy <> 'Queue'
       AND EXISTS (
           SELECT 1
           FROM dbo.BackgroundJobRuns WITH (UPDLOCK, HOLDLOCK)
           WHERE JobName = @JobName
             AND Id <> @Id
             AND Status = 'Running'
             AND (LeaseUntilUtc IS NULL OR LeaseUntilUtc >= @Now)
       )
    BEGIN
        UPDATE dbo.BackgroundJobRuns
        SET Status = 'Skipped',
            ErrorMessage = 'Skipped because another run is already active.',
            CompletedOnUtc = @Now,
            DurationMs = 0
        WHERE Id = @Id;
    END
    ELSE
    BEGIN
        UPDATE dbo.BackgroundJobRuns
        SET Status = 'Running',
            StartedOnUtc = @Now,
            HeartbeatOnUtc = @Now,
            LeaseUntilUtc = DATEADD(SECOND, @LeaseSeconds, @Now),
            WorkerId = @WorkerId,
            ErrorMessage = NULL
        WHERE Id = @Id;
    END

    COMMIT TRANSACTION;

    SELECT TOP (1) Id, JobName, TriggerType, TriggeredByUserId, ScheduledForUtc, StartedOnUtc, CompletedOnUtc, DurationMs, Status, ErrorMessage, TraceId, ParentRunId,
           HeartbeatOnUtc, LeaseUntilUtc, WorkerId
    FROM dbo.BackgroundJobRuns
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_BackgroundJobRun_Heartbeat
    @RunId UNIQUEIDENTIFIER,
    @WorkerId NVARCHAR(100),
    @UtcNow DATETIME2(7),
    @LeaseSeconds INT = 180
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now DATETIME2(7) = COALESCE(@UtcNow, SYSUTCDATETIME());

    UPDATE dbo.BackgroundJobRuns
    SET HeartbeatOnUtc = @Now,
        LeaseUntilUtc = DATEADD(SECOND, @LeaseSeconds, @Now)
    WHERE Id = @RunId
      AND Status = 'Running'
      AND (WorkerId = @WorkerId OR WorkerId IS NULL);

    SELECT TOP (1) Id, JobName, TriggerType, TriggeredByUserId, ScheduledForUtc, StartedOnUtc, CompletedOnUtc, DurationMs, Status, ErrorMessage, TraceId, ParentRunId,
           HeartbeatOnUtc, LeaseUntilUtc, WorkerId
    FROM dbo.BackgroundJobRuns
    WHERE Id = @RunId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_BackgroundJobRuns_MarkStale
    @UtcNow DATETIME2(7),
    @StaleAfterSeconds INT = 900
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now DATETIME2(7) = COALESCE(@UtcNow, SYSUTCDATETIME());

    UPDATE dbo.BackgroundJobRuns
    SET Status = 'TimedOut',
        ErrorMessage = COALESCE(ErrorMessage, 'Background job run timed out after its worker lease expired.'),
        CompletedOnUtc = @Now,
        DurationMs = DATEDIFF(MILLISECOND, StartedOnUtc, @Now)
    WHERE Status = 'Running'
      AND (
          (LeaseUntilUtc IS NOT NULL AND LeaseUntilUtc < @Now)
          OR (LeaseUntilUtc IS NULL AND StartedOnUtc < DATEADD(SECOND, -@StaleAfterSeconds, @Now))
      );

    SELECT @@ROWCOUNT;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_BackgroundJobRun_Complete
    @Id UNIQUEIDENTIFIER,
    @Status NVARCHAR(30),
    @ErrorMessage NVARCHAR(2000) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.BackgroundJobRuns
    SET Status = @Status,
        ErrorMessage = @ErrorMessage,
        CompletedOnUtc = SYSUTCDATETIME(),
        DurationMs = DATEDIFF(MILLISECOND, StartedOnUtc, SYSUTCDATETIME()),
        LeaseUntilUtc = NULL
    WHERE Id = @Id
      AND Status = 'Running';

    SELECT TOP (1) Id, JobName, TriggerType, TriggeredByUserId, ScheduledForUtc, StartedOnUtc, CompletedOnUtc, DurationMs, Status, ErrorMessage, TraceId, ParentRunId,
           HeartbeatOnUtc, LeaseUntilUtc, WorkerId
    FROM dbo.BackgroundJobRuns
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_BackgroundJob_SetEnabled
    @JobName NVARCHAR(100),
    @IsEnabled BIT,
    @ActorUserId UNIQUEIDENTIFIER = NULL,
    @Reason NVARCHAR(1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.BackgroundJobDefinitions
    SET IsEnabled = @IsEnabled,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE JobName = @JobName;

    INSERT INTO dbo.SupportOperationLogs (OperationType, EntityName, EntityId, RequestedByUserId, Reason, Status)
    VALUES ('SetBackgroundJobEnabled', 'BackgroundJobDefinitions', @JobName, COALESCE(@ActorUserId, '00000000-0000-0000-0000-000000000000'), @Reason, 'Succeeded');

    SELECT d.JobName, d.DisplayName, d.Description, d.ScheduleExpression,
           lastRun.StartedOnUtc AS LastRunOnUtc, d.NextRunOnUtc,
           CASE
               WHEN d.IsEnabled = 0 THEN 'Disabled'
               WHEN lastRun.Status = 'Running' THEN 'Running'
               WHEN lastRun.Status IN ('Failed', 'Cancelled', 'TimedOut') THEN lastRun.Status
               WHEN heartbeat.Status IN ('Unhealthy', 'Failed') THEN 'Failed'
               WHEN heartbeat.Status = 'Degraded' THEN 'Degraded'
               WHEN lastRun.Status = 'Succeeded' THEN COALESCE(heartbeat.Status, 'Healthy')
               WHEN heartbeat.Status IS NOT NULL THEN heartbeat.Status
               ELSE COALESCE(lastRun.Status, 'Queued')
           END AS Status,
           lastRun.Status AS LastRunStatus,
           heartbeat.CheckedOnUtc AS LastHeartbeatOnUtc,
           heartbeat.Status AS HeartbeatStatus,
           heartbeat.Message AS HeartbeatMessage,
           lastRun.DurationMs,
           lastRun.ErrorMessage,
           d.IsEnabled, d.AllowManualRun, d.AllowRetry, d.ConcurrencyPolicy, d.MaxRetryCount, d.CreatedOnUtc, d.ModifiedOnUtc
    FROM dbo.BackgroundJobDefinitions d
    OUTER APPLY (
        SELECT TOP (1) r.StartedOnUtc, r.Status, r.DurationMs, r.ErrorMessage
        FROM dbo.BackgroundJobRuns r
        WHERE r.JobName = d.JobName
        ORDER BY r.StartedOnUtc DESC
    ) lastRun
    OUTER APPLY (
        SELECT TOP (1) h.CheckedOnUtc, h.Status, h.Message
        FROM dbo.HealthCheckSnapshots h
        WHERE h.ComponentType = 'Worker'
          AND h.ComponentName = d.JobName
        ORDER BY h.CheckedOnUtc DESC
    ) heartbeat
    WHERE d.JobName = @JobName;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_BackgroundJobHeartbeat_Upsert
    @JobName NVARCHAR(100),
    @Status NVARCHAR(30),
    @Message NVARCHAR(1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.HealthCheckSnapshots (ComponentName, ComponentType, Status, Message)
    VALUES (@JobName, 'Worker', CASE WHEN @Status IN ('Healthy','Degraded','Unhealthy','Unknown') THEN @Status ELSE 'Unknown' END, @Message);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_SupportOperation_Insert
    @OperationType NVARCHAR(100),
    @HotelId UNIQUEIDENTIFIER = NULL,
    @EntityName NVARCHAR(100) = NULL,
    @EntityId NVARCHAR(100) = NULL,
    @RequestedByUserId UNIQUEIDENTIFIER,
    @Reason NVARCHAR(1000) = NULL,
    @Status NVARCHAR(30) = 'Requested',
    @ResultJson NVARCHAR(MAX) = NULL,
    @TraceId NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Id UNIQUEIDENTIFIER = NEWID();
    INSERT INTO dbo.SupportOperationLogs (Id, OperationType, HotelId, EntityName, EntityId, RequestedByUserId, Reason, Status, ResultJson, TraceId)
    VALUES (@Id, @OperationType, @HotelId, @EntityName, @EntityId, @RequestedByUserId, @Reason, @Status, @ResultJson, @TraceId);
    SELECT @Id AS Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_SupportOperation_List
    @PageNumber INT = 1,
    @PageSize INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, OperationType, HotelId, EntityName, EntityId, RequestedByUserId, Reason, Status, ResultJson, TraceId, CreatedOnUtc,
           COUNT(*) OVER () AS TotalCount
    FROM dbo.SupportOperationLogs
    ORDER BY CreatedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_HealthSnapshots_List
    @ComponentName NVARCHAR(100) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, ComponentName, ComponentType, Status, CheckedOnUtc, ElapsedMs, Message, TraceId,
           COUNT(*) OVER () AS TotalCount
    FROM dbo.HealthCheckSnapshots
    WHERE (@ComponentName IS NULL OR ComponentName = @ComponentName)
    ORDER BY CheckedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_FileAssets_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @Visibility NVARCHAR(20) = NULL,
    @FileCategory NVARCHAR(50) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, HotelId, OwnerUserId, CustomerAccountId, RelatedEntityName, RelatedEntityId, FileCategory, Visibility,
           OriginalFileName, ContentType, Extension, FileSizeBytes, StorageProvider, StoragePath, Sha256Hash,
           ScanStatus, Status, CreatedOnUtc,
           COUNT(*) OVER () AS TotalCount
    FROM dbo.FileAssets
    WHERE (@HotelId IS NULL OR HotelId = @HotelId)
      AND (@Visibility IS NULL OR Visibility = @Visibility)
      AND (@FileCategory IS NULL OR FileCategory = @FileCategory)
    ORDER BY CreatedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_FileAsset_Get
    @Id UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1) Id, HotelId, OwnerUserId, CustomerAccountId, RelatedEntityName, RelatedEntityId, FileCategory, Visibility,
           OriginalFileName, ContentType, Extension, FileSizeBytes, StorageProvider, StoragePath, Sha256Hash,
           ScanStatus, Status, CreatedOnUtc
    FROM dbo.FileAssets
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_FileAsset_Create
    @HotelId UNIQUEIDENTIFIER = NULL,
    @OwnerUserId UNIQUEIDENTIFIER = NULL,
    @CustomerAccountId UNIQUEIDENTIFIER = NULL,
    @RelatedEntityName NVARCHAR(100) = NULL,
    @RelatedEntityId NVARCHAR(100) = NULL,
    @FileCategory NVARCHAR(50),
    @Visibility NVARCHAR(20),
    @OriginalFileName NVARCHAR(255),
    @ContentType NVARCHAR(100),
    @Extension NVARCHAR(20),
    @FileSizeBytes BIGINT,
    @StorageProvider NVARCHAR(50),
    @StoragePath NVARCHAR(1000),
    @Sha256Hash NVARCHAR(128) = NULL,
    @ScanStatus NVARCHAR(30) = 'NotRequired'
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Id UNIQUEIDENTIFIER = NEWID();

    IF EXISTS (
        SELECT 1
        FROM dbo.FileAssetPolicies p
        WHERE p.FileCategory = @FileCategory
          AND p.Visibility = @Visibility
          AND @FileSizeBytes <= p.MaxFileSizeBytes
          AND (',' + p.AllowedExtensions + ',') LIKE '%,' + @Extension + ',%'
          AND (',' + p.AllowedContentTypes + ',') LIKE '%,' + @ContentType + ',%')
    BEGIN
        INSERT INTO dbo.FileAssets (Id, HotelId, OwnerUserId, CustomerAccountId, RelatedEntityName, RelatedEntityId, FileCategory, Visibility,
                                    OriginalFileName, ContentType, Extension, FileSizeBytes, StorageProvider, StoragePath, Sha256Hash, ScanStatus)
        VALUES (@Id, @HotelId, @OwnerUserId, @CustomerAccountId, @RelatedEntityName, @RelatedEntityId, @FileCategory, @Visibility,
                @OriginalFileName, @ContentType, @Extension, @FileSizeBytes, @StorageProvider, @StoragePath, @Sha256Hash, @ScanStatus);
    END
    ELSE
    BEGIN
        THROW 51090, 'File asset does not match the configured storage policy.', 1;
    END

    EXEC dbo.sp_System_FileAsset_Get @Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_FileAsset_MarkDeleted
    @Id UNIQUEIDENTIFIER,
    @ActorUserId UNIQUEIDENTIFIER,
    @Reason NVARCHAR(1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.FileAssets
    SET Status = 'Deleted'
    WHERE Id = @Id;

    INSERT INTO dbo.SupportOperationLogs (OperationType, EntityName, EntityId, RequestedByUserId, Reason, Status)
    VALUES ('file-asset-mark-deleted', 'FileAssets', CONVERT(NVARCHAR(100), @Id), @ActorUserId, @Reason, 'Succeeded');
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_ReadinessChecklistRuns_List
    @EnvironmentName NVARCHAR(50) = NULL,
    @ChecklistType NVARCHAR(50) = NULL,
    @Status NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, EnvironmentName, ChecklistType, Status, StartedByUserId, StartedOnUtc, CompletedOnUtc, ApprovedByUserId, ApprovedOnUtc
    FROM dbo.ReadinessChecklistRuns
    WHERE (@EnvironmentName IS NULL OR EnvironmentName = @EnvironmentName)
      AND (@ChecklistType IS NULL OR ChecklistType = @ChecklistType)
      AND (@Status IS NULL OR Status = @Status)
    ORDER BY StartedOnUtc DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_ReadinessChecklistItems_List
    @RunId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, RunId, Code, Title, Category, Status, EvidenceUrl, Notes, UpdatedByUserId, UpdatedOnUtc
    FROM dbo.ReadinessChecklistItems
    WHERE RunId = @RunId
    ORDER BY Category, Code;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_ReadinessChecklistRun_Create
    @EnvironmentName NVARCHAR(50),
    @ChecklistType NVARCHAR(50),
    @StartedByUserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @RunId UNIQUEIDENTIFIER = NEWID();
    INSERT INTO dbo.ReadinessChecklistRuns (Id, EnvironmentName, ChecklistType, Status, StartedByUserId)
    VALUES (@RunId, @EnvironmentName, @ChecklistType, 'InProgress', @StartedByUserId);

    INSERT INTO dbo.ReadinessChecklistItems (RunId, Code, Title, Category)
    SELECT @RunId, Code, Title, Category
    FROM (VALUES
        ('SECURITY-PERMISSIONS', 'Security and permissions regression passed', 'Security'),
        ('OPENAPI-AUDIENCES', 'OpenAPI audience groups reviewed', 'API Documentation'),
        ('DB-CONSTRAINTS', 'Database constraints and required indexes validated', 'Database'),
        ('BACKUP-RESTORE', 'Database backup and restore validation completed', 'Deployment'),
        ('PROVIDER-LIVE-KEYS', 'Email/SMS/WhatsApp/payment live providers configured', 'Deployment'),
        ('PERFORMANCE-SMOKE', 'Performance smoke data and p95 timings reviewed', 'Performance'),
        ('E2E-FLOWS', 'Direct booking, walk-in, cancellation, no-show, and maintenance E2E flows passed', 'Testing'),
        ('UAT-SIGNOFF', 'Owner, front desk, accountant, housekeeping, maintenance, and customer UAT signoff recorded', 'UAT'),
        ('MONITORING-ALERTS', 'Monitoring, alert thresholds, and dashboards enabled', 'Monitoring'),
        ('ROLLBACK-PLAN', 'Rollback plan and smoke tests approved', 'Deployment')
    ) AS seed (Code, Title, Category);

    SELECT Id, EnvironmentName, ChecklistType, Status, StartedByUserId, StartedOnUtc, CompletedOnUtc, ApprovedByUserId, ApprovedOnUtc
    FROM dbo.ReadinessChecklistRuns
    WHERE Id = @RunId;

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_ReadinessChecklistItem_Update
    @RunId UNIQUEIDENTIFIER,
    @ItemId UNIQUEIDENTIFIER,
    @Status NVARCHAR(30),
    @EvidenceUrl NVARCHAR(1000) = NULL,
    @Notes NVARCHAR(MAX) = NULL,
    @UpdatedByUserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.ReadinessChecklistItems
    SET Status = @Status,
        EvidenceUrl = @EvidenceUrl,
        Notes = @Notes,
        UpdatedByUserId = @UpdatedByUserId,
        UpdatedOnUtc = SYSUTCDATETIME()
    WHERE RunId = @RunId
      AND Id = @ItemId
      AND @Status IN ('Pending','Passed','Failed','Waived');

    IF NOT EXISTS (SELECT 1 FROM dbo.ReadinessChecklistItems WHERE RunId = @RunId AND Status IN ('Pending','Failed'))
    BEGIN
        UPDATE dbo.ReadinessChecklistRuns
        SET Status = 'Passed',
            CompletedOnUtc = COALESCE(CompletedOnUtc, SYSUTCDATETIME())
        WHERE Id = @RunId
          AND Status <> 'Approved';
    END

    SELECT TOP (1) Id, RunId, Code, Title, Category, Status, EvidenceUrl, Notes, UpdatedByUserId, UpdatedOnUtc
    FROM dbo.ReadinessChecklistItems
    WHERE RunId = @RunId AND Id = @ItemId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_ReadinessChecklistRun_Approve
    @RunId UNIQUEIDENTIFIER,
    @ApprovedByUserId UNIQUEIDENTIFIER,
    @Notes NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.ReadinessChecklistItems WHERE RunId = @RunId AND Status NOT IN ('Passed','Waived'))
    BEGIN
        THROW 51091, 'All readiness checklist items must pass or be waived before approval.', 1;
    END

    UPDATE dbo.ReadinessChecklistRuns
    SET Status = 'Approved',
        CompletedOnUtc = COALESCE(CompletedOnUtc, SYSUTCDATETIME()),
        ApprovedByUserId = @ApprovedByUserId,
        ApprovedOnUtc = SYSUTCDATETIME()
    WHERE Id = @RunId;

    INSERT INTO dbo.SupportOperationLogs (OperationType, EntityName, EntityId, RequestedByUserId, Reason, Status)
    VALUES ('approve-readiness-checklist', 'ReadinessChecklistRuns', CONVERT(NVARCHAR(100), @RunId), @ApprovedByUserId, @Notes, 'Succeeded');

    SELECT Id, EnvironmentName, ChecklistType, Status, StartedByUserId, StartedOnUtc, CompletedOnUtc, ApprovedByUserId, ApprovedOnUtc
    FROM dbo.ReadinessChecklistRuns
    WHERE Id = @RunId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_Idempotency_TryCreate
    @Scope NVARCHAR(100),
    @IdempotencyKey NVARCHAR(200),
    @HotelId UNIQUEIDENTIFIER = NULL,
    @RequestHash NVARCHAR(128) = NULL,
    @LockedUntilUtc DATETIME2(7) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @ExistingRequestHash NVARCHAR(128);
    DECLARE @WasCreated BIT = 0;

    SELECT TOP (1)
        @ExistingRequestHash = RequestHash
    FROM dbo.IdempotencyRecords WITH (UPDLOCK, HOLDLOCK)
    WHERE Scope = @Scope AND IdempotencyKey = @IdempotencyKey;

    IF @ExistingRequestHash IS NULL AND NOT EXISTS (
        SELECT 1
        FROM dbo.IdempotencyRecords WITH (UPDLOCK, HOLDLOCK)
        WHERE Scope = @Scope AND IdempotencyKey = @IdempotencyKey)
    BEGIN
        INSERT INTO dbo.IdempotencyRecords (Scope, IdempotencyKey, HotelId, RequestHash, LockedUntilUtc)
        VALUES (@Scope, @IdempotencyKey, @HotelId, @RequestHash, @LockedUntilUtc);
        SET @WasCreated = 1;
    END
    ELSE IF @RequestHash IS NOT NULL
         AND @ExistingRequestHash IS NOT NULL
         AND @ExistingRequestHash <> @RequestHash
    BEGIN
        THROW 51080, 'Idempotency key was reused with a different request hash.', 1;
    END

    SELECT TOP (1) Id, Scope, IdempotencyKey, HotelId, RequestHash, ResponseJson, Status, LockedUntilUtc, CreatedOnUtc, CompletedOnUtc, @WasCreated AS WasCreated
    FROM dbo.IdempotencyRecords
    WHERE Scope = @Scope AND IdempotencyKey = @IdempotencyKey;

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_Idempotency_Get
    @Scope NVARCHAR(100),
    @IdempotencyKey NVARCHAR(200)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) Id, Scope, IdempotencyKey, HotelId, RequestHash, ResponseJson, Status, LockedUntilUtc, CreatedOnUtc, CompletedOnUtc
    FROM dbo.IdempotencyRecords
    WHERE Scope = @Scope AND IdempotencyKey = @IdempotencyKey;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_Idempotency_Complete
    @Scope NVARCHAR(100),
    @IdempotencyKey NVARCHAR(200),
    @ResponseJson NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE dbo.IdempotencyRecords WITH (UPDLOCK, HOLDLOCK)
    SET Status = 'Succeeded',
        ResponseJson = @ResponseJson,
        CompletedOnUtc = SYSUTCDATETIME(),
        LockedUntilUtc = NULL
    WHERE Scope = @Scope
      AND IdempotencyKey = @IdempotencyKey;

    SELECT TOP (1) Id, Scope, IdempotencyKey, HotelId, RequestHash, ResponseJson, Status, LockedUntilUtc, CreatedOnUtc, CompletedOnUtc
    FROM dbo.IdempotencyRecords
    WHERE Scope = @Scope AND IdempotencyKey = @IdempotencyKey;

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_Idempotency_Fail
    @Scope NVARCHAR(100),
    @IdempotencyKey NVARCHAR(200),
    @ResponseJson NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE dbo.IdempotencyRecords WITH (UPDLOCK, HOLDLOCK)
    SET Status = 'Failed',
        ResponseJson = @ResponseJson,
        CompletedOnUtc = SYSUTCDATETIME(),
        LockedUntilUtc = NULL
    WHERE Scope = @Scope
      AND IdempotencyKey = @IdempotencyKey;

    SELECT TOP (1) Id, Scope, IdempotencyKey, HotelId, RequestHash, ResponseJson, Status, LockedUntilUtc, CreatedOnUtc, CompletedOnUtc
    FROM dbo.IdempotencyRecords
    WHERE Scope = @Scope AND IdempotencyKey = @IdempotencyKey;

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_System_DatabaseCleanup_Run
    @NowUtc DATETIME2(7) = NULL,
    @ApiErrorRetentionDays INT = 90,
    @BackgroundJobRunRetentionDays INT = 30,
    @NotificationLogRetentionDays INT = 180,
    @NotificationQueueRetentionDays INT = 30,
    @IdempotencyRetentionDays INT = 7,
    @SupportOperationRetentionDays INT = 180,
    @ReportExportRetentionDays INT = 30,
    @BatchSize INT = 1000
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @NowUtc = ISNULL(@NowUtc, SYSUTCDATETIME());
    SET @ApiErrorRetentionDays = CASE WHEN @ApiErrorRetentionDays < 7 THEN 7 ELSE @ApiErrorRetentionDays END;
    SET @BackgroundJobRunRetentionDays = CASE WHEN @BackgroundJobRunRetentionDays < 7 THEN 7 ELSE @BackgroundJobRunRetentionDays END;
    SET @NotificationLogRetentionDays = CASE WHEN @NotificationLogRetentionDays < 30 THEN 30 ELSE @NotificationLogRetentionDays END;
    SET @NotificationQueueRetentionDays = CASE WHEN @NotificationQueueRetentionDays < 7 THEN 7 ELSE @NotificationQueueRetentionDays END;
    SET @IdempotencyRetentionDays = CASE WHEN @IdempotencyRetentionDays < 1 THEN 1 ELSE @IdempotencyRetentionDays END;
    SET @SupportOperationRetentionDays = CASE WHEN @SupportOperationRetentionDays < 30 THEN 30 ELSE @SupportOperationRetentionDays END;
    SET @ReportExportRetentionDays = CASE WHEN @ReportExportRetentionDays < 7 THEN 7 ELSE @ReportExportRetentionDays END;
    SET @BatchSize = CASE WHEN @BatchSize < 1 THEN 1 WHEN @BatchSize > 10000 THEN 10000 ELSE @BatchSize END;

    DECLARE @ApiErrorLogsDeleted INT = 0;
    DECLARE @BackgroundJobRunsDeleted INT = 0;
    DECLARE @NotificationLogsDeleted INT = 0;
    DECLARE @NotificationQueueDeleted INT = 0;
    DECLARE @IdempotencyRecordsDeleted INT = 0;
    DECLARE @SupportOperationLogsDeleted INT = 0;
    DECLARE @ReportExportHistoriesDeleted INT = 0;
    DECLARE @RowsDeleted INT = 1;

    IF OBJECT_ID(N'dbo.ApiErrorLogs', N'U') IS NOT NULL
    BEGIN
        SET @RowsDeleted = 1;
        WHILE @RowsDeleted > 0
        BEGIN
            DELETE TOP (@BatchSize)
            FROM dbo.ApiErrorLogs
            WHERE CreatedOnUtc < DATEADD(DAY, -@ApiErrorRetentionDays, @NowUtc);

            SET @RowsDeleted = @@ROWCOUNT;
            SET @ApiErrorLogsDeleted = @ApiErrorLogsDeleted + @RowsDeleted;
        END
    END

    IF OBJECT_ID(N'dbo.BackgroundJobRuns', N'U') IS NOT NULL
    BEGIN
        SET @RowsDeleted = 1;
        WHILE @RowsDeleted > 0
        BEGIN
            DELETE TOP (@BatchSize)
            FROM dbo.BackgroundJobRuns
            WHERE StartedOnUtc < DATEADD(DAY, -@BackgroundJobRunRetentionDays, @NowUtc)
              AND Status IN ('Succeeded','Failed','Cancelled','Disabled','Skipped');

            SET @RowsDeleted = @@ROWCOUNT;
            SET @BackgroundJobRunsDeleted = @BackgroundJobRunsDeleted + @RowsDeleted;
        END
    END

    IF OBJECT_ID(N'dbo.NotificationLogs', N'U') IS NOT NULL
    BEGIN
        SET @RowsDeleted = 1;
        WHILE @RowsDeleted > 0
        BEGIN
            DELETE TOP (@BatchSize)
            FROM dbo.NotificationLogs
            WHERE CreatedOnUtc < DATEADD(DAY, -@NotificationLogRetentionDays, @NowUtc);

            SET @RowsDeleted = @@ROWCOUNT;
            SET @NotificationLogsDeleted = @NotificationLogsDeleted + @RowsDeleted;
        END
    END

    IF OBJECT_ID(N'dbo.NotificationQueue', N'U') IS NOT NULL
    BEGIN
        SET @RowsDeleted = 1;
        WHILE @RowsDeleted > 0
        BEGIN
            DELETE TOP (@BatchSize) q
            FROM dbo.NotificationQueue q
            WHERE q.CreatedOnUtc < DATEADD(DAY, -@NotificationQueueRetentionDays, @NowUtc)
              AND q.QueueStatus IN ('Sent','Failed','Cancelled','Skipped')
              AND NOT EXISTS
              (
                  SELECT 1
                  FROM dbo.NotificationLogs l
                  WHERE l.QueueId = q.Id
              );

            SET @RowsDeleted = @@ROWCOUNT;
            SET @NotificationQueueDeleted = @NotificationQueueDeleted + @RowsDeleted;
        END
    END

    IF OBJECT_ID(N'dbo.IdempotencyRecords', N'U') IS NOT NULL
    BEGIN
        SET @RowsDeleted = 1;
        WHILE @RowsDeleted > 0
        BEGIN
            DELETE TOP (@BatchSize)
            FROM dbo.IdempotencyRecords
            WHERE Status IN ('Succeeded','Failed','Expired')
              AND ISNULL(CompletedOnUtc, CreatedOnUtc) < DATEADD(DAY, -@IdempotencyRetentionDays, @NowUtc);

            SET @RowsDeleted = @@ROWCOUNT;
            SET @IdempotencyRecordsDeleted = @IdempotencyRecordsDeleted + @RowsDeleted;
        END
    END

    IF OBJECT_ID(N'dbo.SupportOperationLogs', N'U') IS NOT NULL
    BEGIN
        SET @RowsDeleted = 1;
        WHILE @RowsDeleted > 0
        BEGIN
            DELETE TOP (@BatchSize)
            FROM dbo.SupportOperationLogs
            WHERE CreatedOnUtc < DATEADD(DAY, -@SupportOperationRetentionDays, @NowUtc)
              AND Status IN ('Succeeded','Failed');

            SET @RowsDeleted = @@ROWCOUNT;
            SET @SupportOperationLogsDeleted = @SupportOperationLogsDeleted + @RowsDeleted;
        END
    END

    IF OBJECT_ID(N'dbo.ReportExportHistories', N'U') IS NOT NULL
    BEGIN
        SET @RowsDeleted = 1;
        WHILE @RowsDeleted > 0
        BEGIN
            DELETE TOP (@BatchSize)
            FROM dbo.ReportExportHistories
            WHERE RequestedOnUtc < DATEADD(DAY, -@ReportExportRetentionDays, @NowUtc)
              AND ExportStatus IN ('Completed','Failed');

            SET @RowsDeleted = @@ROWCOUNT;
            SET @ReportExportHistoriesDeleted = @ReportExportHistoriesDeleted + @RowsDeleted;
        END
    END

    SELECT @ApiErrorLogsDeleted AS ApiErrorLogsDeleted,
           @BackgroundJobRunsDeleted AS BackgroundJobRunsDeleted,
           @NotificationLogsDeleted AS NotificationLogsDeleted,
           @NotificationQueueDeleted AS NotificationQueueDeleted,
           @IdempotencyRecordsDeleted AS IdempotencyRecordsDeleted,
           @SupportOperationLogsDeleted AS SupportOperationLogsDeleted,
           @ReportExportHistoriesDeleted AS ReportExportHistoriesDeleted,
           @ApiErrorLogsDeleted + @BackgroundJobRunsDeleted + @NotificationLogsDeleted + @NotificationQueueDeleted + @IdempotencyRecordsDeleted + @SupportOperationLogsDeleted + @ReportExportHistoriesDeleted AS TotalDeleted;
END
GO
