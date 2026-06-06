/*
    OTA Settlement and Finance Automation
    Additive settlement tables, indexes, permission seeds, and background jobs.
*/

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.OtaSettlementBatches', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaSettlementBatches
    (
        BatchId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaSettlementBatches_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        OtaChannelId INT NOT NULL,
        BatchNumber NVARCHAR(80) NOT NULL,
        ExternalSettlementId NVARCHAR(120) NULL,
        SettlementPeriodFrom DATE NOT NULL,
        SettlementPeriodTo DATE NOT NULL,
        SettlementDate DATE NULL,
        CurrencyCode CHAR(3) NOT NULL CONSTRAINT DF_OtaSettlementBatches_Currency DEFAULT 'INR',
        GrossAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtaSettlementBatches_Gross DEFAULT 0,
        CommissionAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtaSettlementBatches_Commission DEFAULT 0,
        TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtaSettlementBatches_Tax DEFAULT 0,
        TdsAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtaSettlementBatches_Tds DEFAULT 0,
        NetAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtaSettlementBatches_Net DEFAULT 0,
        BankMatchedAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtaSettlementBatches_BankMatched DEFAULT 0,
        DifferenceAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtaSettlementBatches_Difference DEFAULT 0,
        LineCount INT NOT NULL CONSTRAINT DF_OtaSettlementBatches_LineCount DEFAULT 0,
        MatchedLineCount INT NOT NULL CONSTRAINT DF_OtaSettlementBatches_MatchedLineCount DEFAULT 0,
        UnmatchedLineCount INT NOT NULL CONSTRAINT DF_OtaSettlementBatches_UnmatchedLineCount DEFAULT 0,
        DisputedLineCount INT NOT NULL CONSTRAINT DF_OtaSettlementBatches_DisputedLineCount DEFAULT 0,
        BatchStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaSettlementBatches_Status DEFAULT 'Draft',
        PostingStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaSettlementBatches_PostingStatus DEFAULT 'NotReady',
        AccountingPostingQueueId UNIQUEIDENTIFIER NULL,
        JournalEntryId UNIQUEIDENTIFIER NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaSettlementBatches_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        UpdatedBy UNIQUEIDENTIFIER NULL,
        UpdatedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_OtaSettlementBatches PRIMARY KEY CLUSTERED (BatchId),
        CONSTRAINT FK_OtaSettlementBatches_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_OtaSettlementBatches_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT FK_OtaSettlementBatches_Channels FOREIGN KEY (OtaChannelId) REFERENCES dbo.OtaChannels (OtaChannelId),
        CONSTRAINT FK_OtaSettlementBatches_PostingQueue FOREIGN KEY (AccountingPostingQueueId) REFERENCES dbo.AccountingPostingQueue (AccountingPostingQueueId),
        CONSTRAINT FK_OtaSettlementBatches_Journals FOREIGN KEY (JournalEntryId) REFERENCES dbo.JournalEntries (JournalEntryId),
        CONSTRAINT CK_OtaSettlementBatches_Period CHECK (SettlementPeriodTo >= SettlementPeriodFrom),
        CONSTRAINT CK_OtaSettlementBatches_Status CHECK (BatchStatus IN ('Draft','Imported','Validated','Matched','Disputed','ReadyForPosting','Posted','Closed','Failed','Cancelled')),
        CONSTRAINT CK_OtaSettlementBatches_PostingStatus CHECK (PostingStatus IN ('NotReady','Ready','Queued','Posted','Failed','Skipped'))
    );
END;
GO

IF OBJECT_ID('dbo.OtaSettlementImportFiles', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaSettlementImportFiles
    (
        ImportFileId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaSettlementImportFiles_Id DEFAULT NEWSEQUENTIALID(),
        BatchId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        FileName NVARCHAR(260) NOT NULL,
        ContentType NVARCHAR(120) NOT NULL,
        FileSizeBytes BIGINT NOT NULL,
        FileHash NVARCHAR(128) NOT NULL,
        ImportStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaSettlementImportFiles_Status DEFAULT 'Received',
        ParsedLineCount INT NOT NULL CONSTRAINT DF_OtaSettlementImportFiles_Parsed DEFAULT 0,
        FailedLineCount INT NOT NULL CONSTRAINT DF_OtaSettlementImportFiles_Failed DEFAULT 0,
        ErrorMessage NVARCHAR(1000) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaSettlementImportFiles_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaSettlementImportFiles PRIMARY KEY CLUSTERED (ImportFileId),
        CONSTRAINT FK_OtaSettlementImportFiles_Batches FOREIGN KEY (BatchId) REFERENCES dbo.OtaSettlementBatches (BatchId),
        CONSTRAINT FK_OtaSettlementImportFiles_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT CK_OtaSettlementImportFiles_Status CHECK (ImportStatus IN ('Received','Imported','Failed','Duplicate','Ignored'))
    );
END;
GO

IF OBJECT_ID('dbo.OtaSettlementBatchLines', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaSettlementBatchLines
    (
        LineId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaSettlementBatchLines_Id DEFAULT NEWSEQUENTIALID(),
        BatchId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        LineNumber INT NOT NULL,
        ExternalReservationId NVARCHAR(120) NULL,
        ExternalBookingNumber NVARCHAR(120) NULL,
        BookingNumber NVARCHAR(80) NULL,
        BookingId UNIQUEIDENTIFIER NULL,
        GuestName NVARCHAR(200) NULL,
        CheckInDate DATE NULL,
        CheckOutDate DATE NULL,
        PaymentCollectType NVARCHAR(40) NULL,
        GrossAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtaSettlementBatchLines_Gross DEFAULT 0,
        CommissionAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtaSettlementBatchLines_Commission DEFAULT 0,
        TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtaSettlementBatchLines_Tax DEFAULT 0,
        TdsAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtaSettlementBatchLines_Tds DEFAULT 0,
        NetAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtaSettlementBatchLines_Net DEFAULT 0,
        PmsExpectedAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtaSettlementBatchLines_PmsExpected DEFAULT 0,
        DifferenceAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtaSettlementBatchLines_Difference DEFAULT 0,
        MatchStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaSettlementBatchLines_MatchStatus DEFAULT 'Imported',
        SuggestedAction NVARCHAR(80) NULL,
        MatchConfidence NVARCHAR(30) NULL,
        MatchMethod NVARCHAR(80) NULL,
        RawSourceJson NVARCHAR(MAX) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaSettlementBatchLines_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        UpdatedBy UNIQUEIDENTIFIER NULL,
        UpdatedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_OtaSettlementBatchLines PRIMARY KEY CLUSTERED (LineId),
        CONSTRAINT FK_OtaSettlementBatchLines_Batches FOREIGN KEY (BatchId) REFERENCES dbo.OtaSettlementBatches (BatchId),
        CONSTRAINT FK_OtaSettlementBatchLines_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_OtaSettlementBatchLines_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT FK_OtaSettlementBatchLines_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings (BookingId),
        CONSTRAINT CK_OtaSettlementBatchLines_Status CHECK (MatchStatus IN ('Imported','Matched','Mismatched','Unmatched','Duplicate','DifferenceAccepted','Disputed','Ignored'))
    );
END;
GO

IF OBJECT_ID('dbo.OtaSettlementDeductions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaSettlementDeductions
    (
        DeductionId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaSettlementDeductions_Id DEFAULT NEWSEQUENTIALID(),
        LineId UNIQUEIDENTIFIER NOT NULL,
        BatchId UNIQUEIDENTIFIER NOT NULL,
        DeductionType NVARCHAR(60) NOT NULL,
        DeductionLabel NVARCHAR(150) NOT NULL,
        Amount DECIMAL(18,2) NOT NULL,
        TaxTreatment NVARCHAR(60) NULL,
        AccountMappingKey NVARCHAR(120) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaSettlementDeductions_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaSettlementDeductions PRIMARY KEY CLUSTERED (DeductionId),
        CONSTRAINT FK_OtaSettlementDeductions_Lines FOREIGN KEY (LineId) REFERENCES dbo.OtaSettlementBatchLines (LineId),
        CONSTRAINT FK_OtaSettlementDeductions_Batches FOREIGN KEY (BatchId) REFERENCES dbo.OtaSettlementBatches (BatchId),
        CONSTRAINT CK_OtaSettlementDeductions_Amount CHECK (Amount >= 0)
    );
END;
GO

IF OBJECT_ID('dbo.OtaSettlementDisputes', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaSettlementDisputes
    (
        DisputeId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaSettlementDisputes_Id DEFAULT NEWSEQUENTIALID(),
        LineId UNIQUEIDENTIFIER NOT NULL,
        BatchId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        DisputeType NVARCHAR(60) NOT NULL,
        DisputeAmount DECIMAL(18,2) NOT NULL,
        DisputeStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaSettlementDisputes_Status DEFAULT 'Open',
        Reason NVARCHAR(1000) NOT NULL,
        OtaTicketReference NVARCHAR(150) NULL,
        ResolutionNote NVARCHAR(1000) NULL,
        CreatedBy UNIQUEIDENTIFIER NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaSettlementDisputes_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ResolvedBy UNIQUEIDENTIFIER NULL,
        ResolvedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_OtaSettlementDisputes PRIMARY KEY CLUSTERED (DisputeId),
        CONSTRAINT FK_OtaSettlementDisputes_Lines FOREIGN KEY (LineId) REFERENCES dbo.OtaSettlementBatchLines (LineId),
        CONSTRAINT FK_OtaSettlementDisputes_Batches FOREIGN KEY (BatchId) REFERENCES dbo.OtaSettlementBatches (BatchId),
        CONSTRAINT FK_OtaSettlementDisputes_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT CK_OtaSettlementDisputes_Status CHECK (DisputeStatus IN ('Open','Submitted','InProgress','Resolved','Rejected','Cancelled')),
        CONSTRAINT CK_OtaSettlementDisputes_Amount CHECK (DisputeAmount > 0)
    );
END;
GO

IF OBJECT_ID('dbo.OtaSettlementBankMatches', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaSettlementBankMatches
    (
        BankMatchId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaSettlementBankMatches_Id DEFAULT NEWSEQUENTIALID(),
        BatchId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        CashBankLedgerEntryId UNIQUEIDENTIFIER NULL,
        BankDate DATE NOT NULL,
        BankAmount DECIMAL(18,2) NOT NULL,
        DifferenceAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_OtaSettlementBankMatches_Difference DEFAULT 0,
        BankReferenceNumber NVARCHAR(150) NOT NULL,
        MatchStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaSettlementBankMatches_Status DEFAULT 'Matched',
        Reason NVARCHAR(1000) NULL,
        CreatedBy UNIQUEIDENTIFIER NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaSettlementBankMatches_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaSettlementBankMatches PRIMARY KEY CLUSTERED (BankMatchId),
        CONSTRAINT FK_OtaSettlementBankMatches_Batches FOREIGN KEY (BatchId) REFERENCES dbo.OtaSettlementBatches (BatchId),
        CONSTRAINT FK_OtaSettlementBankMatches_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_OtaSettlementBankMatches_CashBank FOREIGN KEY (CashBankLedgerEntryId) REFERENCES dbo.CashBankLedgerEntries (CashBankLedgerEntryId),
        CONSTRAINT CK_OtaSettlementBankMatches_Status CHECK (MatchStatus IN ('Suggested','Matched','ManualDifference','Rejected')),
        CONSTRAINT CK_OtaSettlementBankMatches_Amount CHECK (BankAmount >= 0)
    );
END;
GO

IF OBJECT_ID('dbo.OtaSettlementAccountingPostings', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaSettlementAccountingPostings
    (
        AccountingPostingId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaSettlementAccountingPostings_Id DEFAULT NEWSEQUENTIALID(),
        BatchId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        AccountingPostingQueueId UNIQUEIDENTIFIER NULL,
        JournalEntryId UNIQUEIDENTIFIER NULL,
        PostingDate DATE NOT NULL,
        PostingStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaSettlementAccountingPostings_Status DEFAULT 'Queued',
        ErrorMessage NVARCHAR(1000) NULL,
        CreatedBy UNIQUEIDENTIFIER NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaSettlementAccountingPostings_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaSettlementAccountingPostings PRIMARY KEY CLUSTERED (AccountingPostingId),
        CONSTRAINT FK_OtaSettlementAccountingPostings_Batches FOREIGN KEY (BatchId) REFERENCES dbo.OtaSettlementBatches (BatchId),
        CONSTRAINT FK_OtaSettlementAccountingPostings_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_OtaSettlementAccountingPostings_Queue FOREIGN KEY (AccountingPostingQueueId) REFERENCES dbo.AccountingPostingQueue (AccountingPostingQueueId),
        CONSTRAINT FK_OtaSettlementAccountingPostings_Journals FOREIGN KEY (JournalEntryId) REFERENCES dbo.JournalEntries (JournalEntryId),
        CONSTRAINT CK_OtaSettlementAccountingPostings_Status CHECK (PostingStatus IN ('NotReady','Ready','Queued','Posted','Failed','Skipped'))
    );
END;
GO

IF OBJECT_ID('dbo.OtaSettlementStatusHistories', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaSettlementStatusHistories
    (
        StatusHistoryId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaSettlementStatusHistories_Id DEFAULT NEWSEQUENTIALID(),
        BatchId UNIQUEIDENTIFIER NULL,
        LineId UNIQUEIDENTIFIER NULL,
        DisputeId UNIQUEIDENTIFIER NULL,
        EntityType NVARCHAR(40) NOT NULL,
        FromStatus NVARCHAR(30) NULL,
        ToStatus NVARCHAR(30) NOT NULL,
        Action NVARCHAR(80) NOT NULL,
        Note NVARCHAR(1000) NULL,
        CreatedBy UNIQUEIDENTIFIER NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaSettlementStatusHistories_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaSettlementStatusHistories PRIMARY KEY CLUSTERED (StatusHistoryId),
        CONSTRAINT FK_OtaSettlementStatusHistories_Batches FOREIGN KEY (BatchId) REFERENCES dbo.OtaSettlementBatches (BatchId),
        CONSTRAINT FK_OtaSettlementStatusHistories_Lines FOREIGN KEY (LineId) REFERENCES dbo.OtaSettlementBatchLines (LineId),
        CONSTRAINT FK_OtaSettlementStatusHistories_Disputes FOREIGN KEY (DisputeId) REFERENCES dbo.OtaSettlementDisputes (DisputeId)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_OtaSettlementBatches_NaturalKey' AND object_id = OBJECT_ID(N'dbo.OtaSettlementBatches'))
    CREATE UNIQUE INDEX UX_OtaSettlementBatches_NaturalKey ON dbo.OtaSettlementBatches (HotelId, OtaConnectionId, BatchNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_OtaSettlementBatches_ExternalSettlement' AND object_id = OBJECT_ID(N'dbo.OtaSettlementBatches'))
    CREATE UNIQUE INDEX UX_OtaSettlementBatches_ExternalSettlement ON dbo.OtaSettlementBatches (HotelId, OtaConnectionId, ExternalSettlementId) WHERE ExternalSettlementId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OtaSettlementBatches_Status' AND object_id = OBJECT_ID(N'dbo.OtaSettlementBatches'))
    CREATE INDEX IX_OtaSettlementBatches_Status ON dbo.OtaSettlementBatches (HotelId, BatchStatus, SettlementPeriodTo);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_OtaSettlementImportFiles_FileHash' AND object_id = OBJECT_ID(N'dbo.OtaSettlementImportFiles'))
    CREATE UNIQUE INDEX UX_OtaSettlementImportFiles_FileHash ON dbo.OtaSettlementImportFiles (HotelId, FileHash);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OtaSettlementBatchLines_Match' AND object_id = OBJECT_ID(N'dbo.OtaSettlementBatchLines'))
    CREATE INDEX IX_OtaSettlementBatchLines_Match ON dbo.OtaSettlementBatchLines (HotelId, MatchStatus, OtaConnectionId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OtaSettlementBatchLines_External' AND object_id = OBJECT_ID(N'dbo.OtaSettlementBatchLines'))
    CREATE INDEX IX_OtaSettlementBatchLines_External ON dbo.OtaSettlementBatchLines (OtaConnectionId, ExternalReservationId, ExternalBookingNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OtaSettlementDisputes_Status' AND object_id = OBJECT_ID(N'dbo.OtaSettlementDisputes'))
    CREATE INDEX IX_OtaSettlementDisputes_Status ON dbo.OtaSettlementDisputes (HotelId, DisputeStatus, CreatedOnUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_OtaSettlementBankMatches_Reference' AND object_id = OBJECT_ID(N'dbo.OtaSettlementBankMatches'))
    CREATE UNIQUE INDEX UX_OtaSettlementBankMatches_Reference ON dbo.OtaSettlementBankMatches (HotelId, BankReferenceNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_OtaSettlementAccountingPostings_BatchPosted' AND object_id = OBJECT_ID(N'dbo.OtaSettlementAccountingPostings'))
    CREATE UNIQUE INDEX UX_OtaSettlementAccountingPostings_BatchPosted ON dbo.OtaSettlementAccountingPostings (BatchId) WHERE PostingStatus IN ('Queued','Posted');
GO

IF OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL
BEGIN
    MERGE dbo.Permissions AS target
    USING (VALUES
        ('ota-settlement.dashboard.view', 'View OTA settlement dashboard', 'View OTA settlement KPIs and OTA-wise summaries', 1810),
        ('ota-settlement.batch.view', 'View OTA settlement batches', 'View settlement batches, lines, deductions, status history, and details', 1811),
        ('ota-settlement.batch.create', 'Create OTA settlement batches', 'Create manual OTA settlement batches', 1812),
        ('ota-settlement.batch.edit', 'Edit OTA settlement batches', 'Edit editable settlement batch metadata before posting', 1813),
        ('ota-settlement.import', 'Import OTA settlement files', 'Import OTA settlement files and validate statement totals', 1814),
        ('ota-settlement.auto-match', 'Auto-match OTA settlement lines', 'Run automated booking matching for settlement lines', 1815),
        ('ota-settlement.manual-match', 'Manually match OTA settlement lines', 'Manually match or unmatch settlement lines to PMS bookings', 1816),
        ('ota-settlement.accept-difference', 'Accept OTA settlement differences', 'Accept permitted commission or amount differences with a reason', 1817),
        ('ota-settlement.create-dispute', 'Create OTA settlement disputes', 'Create disputes for OTA settlement mismatches', 1818),
        ('ota-settlement.resolve-dispute', 'Resolve OTA settlement disputes', 'Update and resolve OTA settlement disputes', 1819),
        ('ota-settlement.bank-match', 'Bank-match OTA settlements', 'Match OTA settlement net amounts to cash/bank ledger entries', 1820),
        ('ota-settlement.post-accounting', 'Post OTA settlement accounting', 'Mark ready and post OTA settlement accounting through finance posting', 1821),
        ('ota-settlement.close', 'Close OTA settlement batches', 'Close posted OTA settlement batches', 1822),
        ('ota-settlement.report.view', 'View OTA settlement reports', 'View OTA settlement summary and unmatched reports', 1823),
        ('ota-settlement.raw-payload.view', 'View OTA settlement raw payloads', 'View masked settlement import source payloads', 1824)
    ) AS source (PermissionCode, PermissionName, Description, DisplayOrder)
    ON target.PermissionCode = source.PermissionCode
    WHEN MATCHED THEN
        UPDATE SET PermissionName = source.PermissionName,
                   ModuleName = 'Distribution',
                   Description = source.Description,
                   DisplayOrder = source.DisplayOrder,
                   Status = 'Active'
    WHEN NOT MATCHED THEN
        INSERT (PermissionCode, PermissionName, ModuleName, Description, DisplayOrder, Status)
        VALUES (source.PermissionCode, source.PermissionName, 'Distribution', source.Description, source.DisplayOrder, 'Active');
END;
GO

IF OBJECT_ID('dbo.BackgroundJobDefinitions', 'U') IS NOT NULL
BEGIN
    MERGE dbo.BackgroundJobDefinitions AS target
    USING (VALUES
        ('OtaSettlementImportCleanupJob', 'OTA Settlement Import Cleanup', 'Scans failed or stale settlement imports and records monitoring signals.', '*/30 * * * *'),
        ('OtaSettlementAutoMatchJob', 'OTA Settlement Auto Match', 'Runs automatic matching for imported settlement batches that are enabled for auto-match.', '*/15 * * * *'),
        ('OtaSettlementBankMatchSuggestionJob', 'OTA Settlement Bank Match Suggestions', 'Finds likely bank ledger entries for imported settlement batches.', '0 * * * *'),
        ('OtaSettlementPostingMonitorJob', 'OTA Settlement Posting Monitor', 'Monitors failed or delayed settlement accounting postings.', '*/20 * * * *')
    ) AS source (JobName, DisplayName, Description, ScheduleExpression)
    ON target.JobName = source.JobName
    WHEN MATCHED THEN
        UPDATE SET DisplayName = source.DisplayName,
                   Description = source.Description,
                   ScheduleExpression = source.ScheduleExpression,
                   ModifiedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN
        INSERT (JobName, DisplayName, Description, ScheduleExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount, CreatedOnUtc)
        VALUES (source.JobName, source.DisplayName, source.Description, source.ScheduleExpression, 0, 1, 1, 'SkipIfRunning', 3, SYSUTCDATETIME());
END;
GO

IF OBJECT_ID('dbo.RolePermissions', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.Roles', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL
BEGIN
    DECLARE @OtaSettlementRolePermissions TABLE (RoleCode NVARCHAR(50), PermissionCode NVARCHAR(100));

    INSERT INTO @OtaSettlementRolePermissions (RoleCode, PermissionCode)
    VALUES
        ('SuperAdmin', 'ota-settlement.dashboard.view'),
        ('SuperAdmin', 'ota-settlement.batch.view'),
        ('SuperAdmin', 'ota-settlement.batch.create'),
        ('SuperAdmin', 'ota-settlement.batch.edit'),
        ('SuperAdmin', 'ota-settlement.import'),
        ('SuperAdmin', 'ota-settlement.auto-match'),
        ('SuperAdmin', 'ota-settlement.manual-match'),
        ('SuperAdmin', 'ota-settlement.accept-difference'),
        ('SuperAdmin', 'ota-settlement.create-dispute'),
        ('SuperAdmin', 'ota-settlement.resolve-dispute'),
        ('SuperAdmin', 'ota-settlement.bank-match'),
        ('SuperAdmin', 'ota-settlement.post-accounting'),
        ('SuperAdmin', 'ota-settlement.close'),
        ('SuperAdmin', 'ota-settlement.report.view'),
        ('Accountant', 'ota-settlement.dashboard.view'),
        ('Accountant', 'ota-settlement.batch.view'),
        ('Accountant', 'ota-settlement.batch.create'),
        ('Accountant', 'ota-settlement.import'),
        ('Accountant', 'ota-settlement.auto-match'),
        ('Accountant', 'ota-settlement.manual-match'),
        ('Accountant', 'ota-settlement.create-dispute'),
        ('Accountant', 'ota-settlement.bank-match'),
        ('Accountant', 'ota-settlement.post-accounting'),
        ('Accountant', 'ota-settlement.report.view'),
        ('FinanceManager', 'ota-settlement.dashboard.view'),
        ('FinanceManager', 'ota-settlement.batch.view'),
        ('FinanceManager', 'ota-settlement.batch.edit'),
        ('FinanceManager', 'ota-settlement.accept-difference'),
        ('FinanceManager', 'ota-settlement.resolve-dispute'),
        ('FinanceManager', 'ota-settlement.bank-match'),
        ('FinanceManager', 'ota-settlement.post-accounting'),
        ('FinanceManager', 'ota-settlement.close'),
        ('FinanceManager', 'ota-settlement.report.view'),
        ('ReservationManager', 'ota-settlement.dashboard.view'),
        ('ReservationManager', 'ota-settlement.batch.view'),
        ('ReservationManager', 'ota-settlement.auto-match'),
        ('ReservationManager', 'ota-settlement.manual-match'),
        ('ReservationManager', 'ota-settlement.create-dispute'),
        ('ReservationManager', 'ota-settlement.report.view');

    INSERT INTO dbo.RolePermissions (RoleId, PermissionId, CanAccess, CreatedOnUtc)
    SELECT r.RoleId, p.PermissionId, 1, SYSUTCDATETIME()
    FROM @OtaSettlementRolePermissions seed
    JOIN dbo.Roles r ON r.RoleCode = seed.RoleCode
    JOIN dbo.Permissions p ON p.PermissionCode = seed.PermissionCode
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.RolePermissions existing
        WHERE existing.RoleId = r.RoleId AND existing.PermissionId = p.PermissionId
    );
END;
GO
