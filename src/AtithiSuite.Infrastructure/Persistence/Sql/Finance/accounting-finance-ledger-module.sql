/* Accounting / Finance / Ledger Module - repeatable MVP schema.
   Operational modules remain source systems; accounting posts from source snapshots. */

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
GO

IF OBJECT_ID(N'dbo.AccountGroups', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AccountGroups
    (
        AccountGroupId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_AccountGroups_Id DEFAULT NEWSEQUENTIALID(),
        GroupCode NVARCHAR(30) NOT NULL,
        GroupName NVARCHAR(150) NOT NULL,
        ParentGroupId UNIQUEIDENTIFIER NULL,
        AccountClass NVARCHAR(30) NOT NULL,
        DisplayOrder INT NOT NULL CONSTRAINT DF_AccountGroups_DisplayOrder DEFAULT 0,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_AccountGroups_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_AccountGroups_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_AccountGroups PRIMARY KEY CLUSTERED (AccountGroupId),
        CONSTRAINT FK_AccountGroups_Parent FOREIGN KEY (ParentGroupId) REFERENCES dbo.AccountGroups (AccountGroupId),
        CONSTRAINT UQ_AccountGroups_Code UNIQUE (GroupCode),
        CONSTRAINT CK_AccountGroups_AccountClass CHECK (AccountClass IN ('Asset', 'Liability', 'Equity', 'Income', 'Expense')),
        CONSTRAINT CK_AccountGroups_Status CHECK (Status IN ('Active', 'Inactive'))
    );
END
GO

IF OBJECT_ID(N'dbo.ChartOfAccounts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChartOfAccounts
    (
        AccountId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_ChartOfAccounts_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NULL,
        AccountGroupId UNIQUEIDENTIFIER NOT NULL,
        AccountCode NVARCHAR(50) NOT NULL,
        AccountName NVARCHAR(200) NOT NULL,
        AccountType NVARCHAR(30) NOT NULL,
        NormalBalance NVARCHAR(10) NOT NULL,
        IsControlAccount BIT NOT NULL CONSTRAINT DF_ChartOfAccounts_IsControlAccount DEFAULT 0,
        AllowManualPosting BIT NOT NULL CONSTRAINT DF_ChartOfAccounts_AllowManualPosting DEFAULT 1,
        IsSystemAccount BIT NOT NULL CONSTRAINT DF_ChartOfAccounts_IsSystemAccount DEFAULT 0,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_ChartOfAccounts_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_ChartOfAccounts_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        IsDeleted BIT NOT NULL CONSTRAINT DF_ChartOfAccounts_IsDeleted DEFAULT 0,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_ChartOfAccounts PRIMARY KEY CLUSTERED (AccountId),
        CONSTRAINT FK_ChartOfAccounts_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_ChartOfAccounts_Groups FOREIGN KEY (AccountGroupId) REFERENCES dbo.AccountGroups (AccountGroupId),
        CONSTRAINT CK_ChartOfAccounts_AccountType CHECK (AccountType IN ('Cash','Bank','AccountsReceivable','AccountsPayable','Revenue','TaxPayable','TaxReceivable','AdvanceLiability','DepositLiability','Expense','Asset','Liability','Equity','Clearing','Suspense')),
        CONSTRAINT CK_ChartOfAccounts_NormalBalance CHECK (NormalBalance IN ('Debit', 'Credit')),
        CONSTRAINT CK_ChartOfAccounts_Status CHECK (Status IN ('Active', 'Inactive'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ChartOfAccounts_Hotel_AccountCode' AND object_id = OBJECT_ID(N'dbo.ChartOfAccounts'))
    CREATE UNIQUE INDEX UX_ChartOfAccounts_Hotel_AccountCode ON dbo.ChartOfAccounts (HotelId, AccountCode) WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ChartOfAccounts_Type' AND object_id = OBJECT_ID(N'dbo.ChartOfAccounts'))
    CREATE INDEX IX_ChartOfAccounts_Type ON dbo.ChartOfAccounts (HotelId, AccountType, Status);
GO

IF OBJECT_ID(N'dbo.LedgerMappings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LedgerMappings
    (
        LedgerMappingId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LedgerMappings_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        MappingType NVARCHAR(40) NOT NULL,
        SourceKey NVARCHAR(100) NOT NULL,
        SourceName NVARCHAR(150) NULL,
        AccountId UNIQUEIDENTIFIER NOT NULL,
        EffectiveFrom DATE NULL,
        EffectiveTo DATE NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_LedgerMappings_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_LedgerMappings_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_LedgerMappings PRIMARY KEY CLUSTERED (LedgerMappingId),
        CONSTRAINT FK_LedgerMappings_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_LedgerMappings_Accounts FOREIGN KEY (AccountId) REFERENCES dbo.ChartOfAccounts (AccountId),
        CONSTRAINT CK_LedgerMappings_Type CHECK (MappingType IN ('Revenue','Tax','Payment','Receivable','Discount','Refund','Advance','Deposit','Clearing')),
        CONSTRAINT CK_LedgerMappings_Status CHECK (Status IN ('Active', 'Inactive')),
        CONSTRAINT CK_LedgerMappings_EffectiveDates CHECK (EffectiveTo IS NULL OR EffectiveFrom IS NULL OR EffectiveTo >= EffectiveFrom)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LedgerMappings_Hotel_Type' AND object_id = OBJECT_ID(N'dbo.LedgerMappings'))
    CREATE INDEX IX_LedgerMappings_Hotel_Type ON dbo.LedgerMappings (HotelId, MappingType, Status);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LedgerMappings_Hotel_Type_Key_Active' AND object_id = OBJECT_ID(N'dbo.LedgerMappings'))
    CREATE UNIQUE INDEX UX_LedgerMappings_Hotel_Type_Key_Active ON dbo.LedgerMappings (HotelId, MappingType, SourceKey) WHERE Status = 'Active';
GO

IF OBJECT_ID(N'dbo.FiscalYears', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FiscalYears
    (
        FiscalYearId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_FiscalYears_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        FiscalYearCode NVARCHAR(30) NOT NULL,
        FiscalYearName NVARCHAR(100) NOT NULL,
        StartDate DATE NOT NULL,
        EndDate DATE NOT NULL,
        IsCurrent BIT NOT NULL CONSTRAINT DF_FiscalYears_IsCurrent DEFAULT 0,
        FiscalYearStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_FiscalYears_Status DEFAULT 'Open',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_FiscalYears_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ClosedBy UNIQUEIDENTIFIER NULL,
        ClosedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_FiscalYears PRIMARY KEY CLUSTERED (FiscalYearId),
        CONSTRAINT FK_FiscalYears_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT CK_FiscalYears_Dates CHECK (EndDate >= StartDate),
        CONSTRAINT CK_FiscalYears_Status CHECK (FiscalYearStatus IN ('Open', 'Closed', 'Locked'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_FiscalYears_Hotel_Code' AND object_id = OBJECT_ID(N'dbo.FiscalYears'))
    CREATE UNIQUE INDEX UX_FiscalYears_Hotel_Code ON dbo.FiscalYears (HotelId, FiscalYearCode);
GO

IF OBJECT_ID(N'dbo.AccountingPeriods', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AccountingPeriods
    (
        AccountingPeriodId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_AccountingPeriods_Id DEFAULT NEWSEQUENTIALID(),
        FiscalYearId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        PeriodCode NVARCHAR(30) NOT NULL,
        PeriodName NVARCHAR(100) NOT NULL,
        StartDate DATE NOT NULL,
        EndDate DATE NOT NULL,
        PeriodStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_AccountingPeriods_Status DEFAULT 'Open',
        LockedBy UNIQUEIDENTIFIER NULL,
        LockedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_AccountingPeriods PRIMARY KEY CLUSTERED (AccountingPeriodId),
        CONSTRAINT FK_AccountingPeriods_FiscalYears FOREIGN KEY (FiscalYearId) REFERENCES dbo.FiscalYears (FiscalYearId),
        CONSTRAINT FK_AccountingPeriods_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT CK_AccountingPeriods_Dates CHECK (EndDate >= StartDate),
        CONSTRAINT CK_AccountingPeriods_Status CHECK (PeriodStatus IN ('Open', 'Closed', 'Locked'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_AccountingPeriods_Fiscal_Period' AND object_id = OBJECT_ID(N'dbo.AccountingPeriods'))
    CREATE UNIQUE INDEX UX_AccountingPeriods_Fiscal_Period ON dbo.AccountingPeriods (FiscalYearId, PeriodCode);
GO

IF OBJECT_ID(N'dbo.PostingRules', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PostingRules
    (
        PostingRuleId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_PostingRules_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NULL,
        EventCode NVARCHAR(100) NOT NULL,
        RuleName NVARCHAR(200) NOT NULL,
        SourceType NVARCHAR(100) NOT NULL,
        PostingTiming NVARCHAR(50) NOT NULL CONSTRAINT DF_PostingRules_PostingTiming DEFAULT 'OnEvent',
        IsDefault BIT NOT NULL CONSTRAINT DF_PostingRules_IsDefault DEFAULT 0,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PostingRules_Status DEFAULT 'Draft',
        EffectiveFrom DATE NULL,
        EffectiveTo DATE NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_PostingRules_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_PostingRules PRIMARY KEY CLUSTERED (PostingRuleId),
        CONSTRAINT FK_PostingRules_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT CK_PostingRules_Status CHECK (Status IN ('Draft', 'Active', 'Inactive')),
        CONSTRAINT CK_PostingRules_EffectiveDates CHECK (EffectiveTo IS NULL OR EffectiveFrom IS NULL OR EffectiveTo >= EffectiveFrom)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PostingRules_Hotel_Event' AND object_id = OBJECT_ID(N'dbo.PostingRules'))
    CREATE INDEX IX_PostingRules_Hotel_Event ON dbo.PostingRules (HotelId, EventCode, Status);
GO

IF OBJECT_ID(N'dbo.PostingRuleLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PostingRuleLines
    (
        PostingRuleLineId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_PostingRuleLines_Id DEFAULT NEWSEQUENTIALID(),
        PostingRuleId UNIQUEIDENTIFIER NOT NULL,
        LineNumber INT NOT NULL,
        DebitCredit NVARCHAR(10) NOT NULL,
        AccountId UNIQUEIDENTIFIER NOT NULL,
        AmountSource NVARCHAR(100) NOT NULL,
        DescriptionTemplate NVARCHAR(500) NULL,
        DimensionSource NVARCHAR(100) NULL,
        IsTaxLine BIT NOT NULL CONSTRAINT DF_PostingRuleLines_IsTaxLine DEFAULT 0,
        IsReceivableLine BIT NOT NULL CONSTRAINT DF_PostingRuleLines_IsReceivableLine DEFAULT 0,
        IsCashBankLine BIT NOT NULL CONSTRAINT DF_PostingRuleLines_IsCashBankLine DEFAULT 0,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PostingRuleLines_Status DEFAULT 'Active',
        CONSTRAINT PK_PostingRuleLines PRIMARY KEY CLUSTERED (PostingRuleLineId),
        CONSTRAINT FK_PostingRuleLines_Rules FOREIGN KEY (PostingRuleId) REFERENCES dbo.PostingRules (PostingRuleId),
        CONSTRAINT FK_PostingRuleLines_Accounts FOREIGN KEY (AccountId) REFERENCES dbo.ChartOfAccounts (AccountId),
        CONSTRAINT CK_PostingRuleLines_DebitCredit CHECK (DebitCredit IN ('Debit', 'Credit')),
        CONSTRAINT CK_PostingRuleLines_Status CHECK (Status IN ('Active', 'Inactive'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PostingRuleLines_Rule' AND object_id = OBJECT_ID(N'dbo.PostingRuleLines'))
    CREATE INDEX IX_PostingRuleLines_Rule ON dbo.PostingRuleLines (PostingRuleId, LineNumber);
GO

IF OBJECT_ID(N'dbo.AccountingPostingQueue', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AccountingPostingQueue
    (
        AccountingPostingQueueId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_AccountingPostingQueue_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        EventCode NVARCHAR(100) NOT NULL,
        SourceType NVARCHAR(100) NOT NULL,
        SourceId UNIQUEIDENTIFIER NOT NULL,
        SourceDocumentNumber NVARCHAR(100) NULL,
        PostingDate DATE NOT NULL,
        PayloadJson NVARCHAR(MAX) NULL,
        PayloadHash VARBINARY(32) NULL,
        QueueStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_AccountingPostingQueue_Status DEFAULT 'Pending',
        AttemptCount INT NOT NULL CONSTRAINT DF_AccountingPostingQueue_AttemptCount DEFAULT 0,
        LastAttemptOnUtc DATETIME2(7) NULL,
        LastErrorCode NVARCHAR(100) NULL,
        LastErrorMessage NVARCHAR(2000) NULL,
        JournalEntryId UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_AccountingPostingQueue_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CreatedBy UNIQUEIDENTIFIER NULL,
        LockedByWorkerId NVARCHAR(100) NULL,
        LockedUntilUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_AccountingPostingQueue PRIMARY KEY CLUSTERED (AccountingPostingQueueId),
        CONSTRAINT FK_AccountingPostingQueue_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT CK_AccountingPostingQueue_Status CHECK (QueueStatus IN ('Pending','Processing','Posted','Failed','Duplicate','Skipped','Cancelled'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_AccountingPostingQueue_SourceEvent' AND object_id = OBJECT_ID(N'dbo.AccountingPostingQueue'))
    CREATE UNIQUE INDEX UX_AccountingPostingQueue_SourceEvent ON dbo.AccountingPostingQueue (HotelId, EventCode, SourceType, SourceId) WHERE QueueStatus <> 'Cancelled';
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AccountingPostingQueue_Status' AND object_id = OBJECT_ID(N'dbo.AccountingPostingQueue'))
    CREATE INDEX IX_AccountingPostingQueue_Status ON dbo.AccountingPostingQueue (QueueStatus, PostingDate, CreatedOnUtc);
GO

IF OBJECT_ID(N'dbo.AccountingPostingLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AccountingPostingLogs
    (
        AccountingPostingLogId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_AccountingPostingLogs_Id DEFAULT NEWSEQUENTIALID(),
        AccountingPostingQueueId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        AttemptNumber INT NOT NULL,
        LogStatus NVARCHAR(30) NOT NULL,
        Message NVARCHAR(2000) NULL,
        ErrorCode NVARCHAR(100) NULL,
        ErrorDetailsJson NVARCHAR(MAX) NULL,
        StartedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_AccountingPostingLogs_StartedOnUtc DEFAULT SYSUTCDATETIME(),
        FinishedOnUtc DATETIME2(7) NULL,
        WorkerId NVARCHAR(100) NULL,
        JournalEntryId UNIQUEIDENTIFIER NULL,
        CONSTRAINT PK_AccountingPostingLogs PRIMARY KEY CLUSTERED (AccountingPostingLogId),
        CONSTRAINT FK_AccountingPostingLogs_Queue FOREIGN KEY (AccountingPostingQueueId) REFERENCES dbo.AccountingPostingQueue (AccountingPostingQueueId),
        CONSTRAINT CK_AccountingPostingLogs_Status CHECK (LogStatus IN ('Started','Succeeded','Failed','Duplicate','Skipped'))
    );
END
GO

IF OBJECT_ID(N'dbo.JournalEntries', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.JournalEntries
    (
        JournalEntryId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_JournalEntries_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        JournalNumber NVARCHAR(50) NOT NULL,
        JournalType NVARCHAR(30) NOT NULL,
        PostingDate DATE NOT NULL,
        AccountingPeriodId UNIQUEIDENTIFIER NOT NULL,
        SourceType NVARCHAR(100) NULL,
        SourceId UNIQUEIDENTIFIER NULL,
        SourceDocumentNumber NVARCHAR(100) NULL,
        Description NVARCHAR(1000) NULL,
        TotalDebit DECIMAL(18,2) NOT NULL CONSTRAINT DF_JournalEntries_TotalDebit DEFAULT 0,
        TotalCredit DECIMAL(18,2) NOT NULL CONSTRAINT DF_JournalEntries_TotalCredit DEFAULT 0,
        JournalStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_JournalEntries_Status DEFAULT 'Draft',
        ReversalOfJournalEntryId UNIQUEIDENTIFIER NULL,
        PostedBy UNIQUEIDENTIFIER NULL,
        PostedOnUtc DATETIME2(7) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_JournalEntries_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_JournalEntries PRIMARY KEY CLUSTERED (JournalEntryId),
        CONSTRAINT FK_JournalEntries_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_JournalEntries_Periods FOREIGN KEY (AccountingPeriodId) REFERENCES dbo.AccountingPeriods (AccountingPeriodId),
        CONSTRAINT FK_JournalEntries_Reversal FOREIGN KEY (ReversalOfJournalEntryId) REFERENCES dbo.JournalEntries (JournalEntryId),
        CONSTRAINT CK_JournalEntries_Type CHECK (JournalType IN ('System','Manual','Reversal','Adjustment')),
        CONSTRAINT CK_JournalEntries_Status CHECK (JournalStatus IN ('Draft','Posted','Reversed','Voided')),
        CONSTRAINT CK_JournalEntries_Balanced CHECK (JournalStatus <> 'Posted' OR TotalDebit = TotalCredit)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_JournalEntries_Hotel_Number' AND object_id = OBJECT_ID(N'dbo.JournalEntries'))
    CREATE UNIQUE INDEX UX_JournalEntries_Hotel_Number ON dbo.JournalEntries (HotelId, JournalNumber);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_JournalEntries_Source' AND object_id = OBJECT_ID(N'dbo.JournalEntries'))
    CREATE INDEX IX_JournalEntries_Source ON dbo.JournalEntries (HotelId, SourceType, SourceId) WHERE SourceType IS NOT NULL AND SourceId IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.JournalEntryLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.JournalEntryLines
    (
        JournalEntryLineId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_JournalEntryLines_Id DEFAULT NEWSEQUENTIALID(),
        JournalEntryId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        LineNumber INT NOT NULL,
        AccountId UNIQUEIDENTIFIER NOT NULL,
        DebitAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_JournalEntryLines_Debit DEFAULT 0,
        CreditAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_JournalEntryLines_Credit DEFAULT 0,
        Description NVARCHAR(500) NULL,
        PartyType NVARCHAR(30) NULL,
        PartyId UNIQUEIDENTIFIER NULL,
        DimensionJson NVARCHAR(MAX) NULL,
        SourceLineType NVARCHAR(100) NULL,
        SourceLineId UNIQUEIDENTIFIER NULL,
        IsReceivableLine BIT NOT NULL CONSTRAINT DF_JournalEntryLines_IsReceivableLine DEFAULT 0,
        IsTaxLine BIT NOT NULL CONSTRAINT DF_JournalEntryLines_IsTaxLine DEFAULT 0,
        IsCashBankLine BIT NOT NULL CONSTRAINT DF_JournalEntryLines_IsCashBankLine DEFAULT 0,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_JournalEntryLines_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_JournalEntryLines PRIMARY KEY CLUSTERED (JournalEntryLineId),
        CONSTRAINT FK_JournalEntryLines_Journals FOREIGN KEY (JournalEntryId) REFERENCES dbo.JournalEntries (JournalEntryId),
        CONSTRAINT FK_JournalEntryLines_Accounts FOREIGN KEY (AccountId) REFERENCES dbo.ChartOfAccounts (AccountId),
        CONSTRAINT CK_JournalEntryLines_DebitCredit CHECK ((DebitAmount > 0 AND CreditAmount = 0) OR (CreditAmount > 0 AND DebitAmount = 0))
    );
END
GO

IF COL_LENGTH('dbo.JournalEntryLines', 'IsReceivableLine') IS NULL
    ALTER TABLE dbo.JournalEntryLines ADD IsReceivableLine BIT NOT NULL CONSTRAINT DF_JournalEntryLines_IsReceivableLine DEFAULT 0;
GO

IF COL_LENGTH('dbo.JournalEntryLines', 'IsTaxLine') IS NULL
    ALTER TABLE dbo.JournalEntryLines ADD IsTaxLine BIT NOT NULL CONSTRAINT DF_JournalEntryLines_IsTaxLine DEFAULT 0;
GO

IF COL_LENGTH('dbo.JournalEntryLines', 'IsCashBankLine') IS NULL
    ALTER TABLE dbo.JournalEntryLines ADD IsCashBankLine BIT NOT NULL CONSTRAINT DF_JournalEntryLines_IsCashBankLine DEFAULT 0;
GO

IF OBJECT_ID(N'dbo.GeneralLedgerEntries', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GeneralLedgerEntries
    (
        GeneralLedgerEntryId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_GeneralLedgerEntries_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        JournalEntryId UNIQUEIDENTIFIER NOT NULL,
        JournalEntryLineId UNIQUEIDENTIFIER NOT NULL,
        AccountId UNIQUEIDENTIFIER NOT NULL,
        PostingDate DATE NOT NULL,
        AccountingPeriodId UNIQUEIDENTIFIER NOT NULL,
        DebitAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GeneralLedgerEntries_Debit DEFAULT 0,
        CreditAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GeneralLedgerEntries_Credit DEFAULT 0,
        BalanceImpact DECIMAL(18,2) NOT NULL CONSTRAINT DF_GeneralLedgerEntries_BalanceImpact DEFAULT 0,
        Description NVARCHAR(500) NULL,
        SourceType NVARCHAR(100) NULL,
        SourceId UNIQUEIDENTIFIER NULL,
        SourceDocumentNumber NVARCHAR(100) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_GeneralLedgerEntries_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_GeneralLedgerEntries PRIMARY KEY CLUSTERED (GeneralLedgerEntryId),
        CONSTRAINT FK_GeneralLedgerEntries_Journals FOREIGN KEY (JournalEntryId) REFERENCES dbo.JournalEntries (JournalEntryId),
        CONSTRAINT FK_GeneralLedgerEntries_JournalLines FOREIGN KEY (JournalEntryLineId) REFERENCES dbo.JournalEntryLines (JournalEntryLineId),
        CONSTRAINT FK_GeneralLedgerEntries_Accounts FOREIGN KEY (AccountId) REFERENCES dbo.ChartOfAccounts (AccountId),
        CONSTRAINT FK_GeneralLedgerEntries_Periods FOREIGN KEY (AccountingPeriodId) REFERENCES dbo.AccountingPeriods (AccountingPeriodId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GeneralLedgerEntries_Account_Date' AND object_id = OBJECT_ID(N'dbo.GeneralLedgerEntries'))
    CREATE INDEX IX_GeneralLedgerEntries_Account_Date ON dbo.GeneralLedgerEntries (AccountId, PostingDate);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GeneralLedgerEntries_Report' AND object_id = OBJECT_ID(N'dbo.GeneralLedgerEntries'))
    CREATE INDEX IX_GeneralLedgerEntries_Report ON dbo.GeneralLedgerEntries (HotelId, PostingDate, AccountId);
GO

IF OBJECT_ID(N'dbo.ReceivableEntries', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReceivableEntries
    (
        ReceivableEntryId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_ReceivableEntries_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        PartyType NVARCHAR(30) NOT NULL,
        PartyId UNIQUEIDENTIFIER NULL,
        PartyNameSnapshot NVARCHAR(200) NULL,
        BookingId UNIQUEIDENTIFIER NULL,
        InvoiceId UNIQUEIDENTIFIER NULL,
        JournalEntryId UNIQUEIDENTIFIER NOT NULL,
        AccountId UNIQUEIDENTIFIER NOT NULL,
        DocumentType NVARCHAR(50) NOT NULL,
        DocumentNumber NVARCHAR(100) NULL,
        DocumentDate DATE NOT NULL,
        DueDate DATE NULL,
        DebitAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_ReceivableEntries_Debit DEFAULT 0,
        CreditAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_ReceivableEntries_Credit DEFAULT 0,
        BalanceAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_ReceivableEntries_Balance DEFAULT 0,
        ReceivableStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_ReceivableEntries_Status DEFAULT 'Open',
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_ReceivableEntries_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_ReceivableEntries PRIMARY KEY CLUSTERED (ReceivableEntryId),
        CONSTRAINT FK_ReceivableEntries_Journals FOREIGN KEY (JournalEntryId) REFERENCES dbo.JournalEntries (JournalEntryId),
        CONSTRAINT FK_ReceivableEntries_Accounts FOREIGN KEY (AccountId) REFERENCES dbo.ChartOfAccounts (AccountId),
        CONSTRAINT CK_ReceivableEntries_PartyType CHECK (PartyType IN ('Guest','Corporate','OTA','TravelAgent')),
        CONSTRAINT CK_ReceivableEntries_Status CHECK (ReceivableStatus IN ('Open','PartiallySettled','Settled','WrittenOff','Reversed'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ReceivableEntries_Ageing' AND object_id = OBJECT_ID(N'dbo.ReceivableEntries'))
    CREATE INDEX IX_ReceivableEntries_Ageing ON dbo.ReceivableEntries (HotelId, ReceivableStatus, DueDate, PartyType);
GO

IF OBJECT_ID(N'dbo.TaxLedgerEntries', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TaxLedgerEntries
    (
        TaxLedgerEntryId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_TaxLedgerEntries_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        JournalEntryId UNIQUEIDENTIFIER NOT NULL,
        InvoiceId UNIQUEIDENTIFIER NULL,
        SourceType NVARCHAR(100) NULL,
        SourceId UNIQUEIDENTIFIER NULL,
        TaxType NVARCHAR(30) NOT NULL,
        TaxName NVARCHAR(100) NULL,
        GstinSnapshot NVARCHAR(30) NULL,
        PlaceOfSupply NVARCHAR(100) NULL,
        HsnSacCode NVARCHAR(30) NULL,
        TaxableAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_TaxLedgerEntries_Taxable DEFAULT 0,
        TaxRate DECIMAL(9,4) NOT NULL CONSTRAINT DF_TaxLedgerEntries_Rate DEFAULT 0,
        CgstAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_TaxLedgerEntries_Cgst DEFAULT 0,
        SgstAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_TaxLedgerEntries_Sgst DEFAULT 0,
        IgstAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_TaxLedgerEntries_Igst DEFAULT 0,
        CessAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_TaxLedgerEntries_Cess DEFAULT 0,
        TotalTaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_TaxLedgerEntries_Total DEFAULT 0,
        Irn NVARCHAR(100) NULL,
        AckNumber NVARCHAR(100) NULL,
        AckDateUtc DATETIME2(7) NULL,
        EInvoiceStatus NVARCHAR(30) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_TaxLedgerEntries_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_TaxLedgerEntries PRIMARY KEY CLUSTERED (TaxLedgerEntryId),
        CONSTRAINT FK_TaxLedgerEntries_Journals FOREIGN KEY (JournalEntryId) REFERENCES dbo.JournalEntries (JournalEntryId),
        CONSTRAINT CK_TaxLedgerEntries_EInvoiceStatus CHECK (EInvoiceStatus IS NULL OR EInvoiceStatus IN ('NotApplicable','Pending','Generated','Failed','Cancelled'))
    );
END
GO

IF OBJECT_ID(N'dbo.CashBankLedgerEntries', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CashBankLedgerEntries
    (
        CashBankLedgerEntryId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CashBankLedgerEntries_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        AccountId UNIQUEIDENTIFIER NOT NULL,
        BankAccountId UNIQUEIDENTIFIER NULL,
        JournalEntryId UNIQUEIDENTIFIER NOT NULL,
        PaymentId UNIQUEIDENTIFIER NULL,
        PaymentMethod NVARCHAR(50) NULL,
        TransactionDate DATE NOT NULL,
        ReferenceNumber NVARCHAR(150) NULL,
        Description NVARCHAR(500) NULL,
        DebitAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_CashBankLedgerEntries_Debit DEFAULT 0,
        CreditAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_CashBankLedgerEntries_Credit DEFAULT 0,
        ReconciliationStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_CashBankLedgerEntries_ReconStatus DEFAULT 'Unreconciled',
        ReconciledOnUtc DATETIME2(7) NULL,
        ReconciledBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CashBankLedgerEntries_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_CashBankLedgerEntries PRIMARY KEY CLUSTERED (CashBankLedgerEntryId),
        CONSTRAINT FK_CashBankLedgerEntries_Accounts FOREIGN KEY (AccountId) REFERENCES dbo.ChartOfAccounts (AccountId),
        CONSTRAINT FK_CashBankLedgerEntries_Journals FOREIGN KEY (JournalEntryId) REFERENCES dbo.JournalEntries (JournalEntryId),
        CONSTRAINT CK_CashBankLedgerEntries_ReconStatus CHECK (ReconciliationStatus IN ('Unreconciled','Matched','ManuallyMatched','Ignored','Reversed'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CashBankLedgerEntries_Reconciliation' AND object_id = OBJECT_ID(N'dbo.CashBankLedgerEntries'))
    CREATE INDEX IX_CashBankLedgerEntries_Reconciliation ON dbo.CashBankLedgerEntries (HotelId, ReconciliationStatus, BankAccountId, TransactionDate);
GO

IF OBJECT_ID(N'dbo.CashierShiftSessions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CashierShiftSessions
    (
        CashierShiftSessionId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CashierShiftSessions_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        UserId UNIQUEIDENTIFIER NOT NULL,
        OutletId UNIQUEIDENTIFIER NULL,
        ShiftNumber NVARCHAR(50) NOT NULL,
        OpeningCashAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_CashierShiftSessions_OpeningCash DEFAULT 0,
        ExpectedCashAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_CashierShiftSessions_ExpectedCash DEFAULT 0,
        CountedCashAmount DECIMAL(18,2) NULL,
        VarianceAmount DECIMAL(18,2) NULL,
        PlannedStartLocalTime TIME(0) NULL,
        PlannedEndLocalTime TIME(0) NULL,
        PlannedEndOnUtc DATETIME2(7) NULL,
        GraceMinutesAfterEnd INT NOT NULL CONSTRAINT DF_CashierShiftSessions_GraceMinutes DEFAULT 30,
        StartedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CashierShiftSessions_StartedOnUtc DEFAULT SYSUTCDATETIME(),
        ClosedOnUtc DATETIME2(7) NULL,
        ShiftStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_CashierShiftSessions_Status DEFAULT 'Open',
        IsOverdue BIT NOT NULL CONSTRAINT DF_CashierShiftSessions_IsOverdue DEFAULT 0,
        OverdueOnUtc DATETIME2(7) NULL,
        OverdueReason NVARCHAR(500) NULL,
        ApprovedBy UNIQUEIDENTIFIER NULL,
        ApprovedOnUtc DATETIME2(7) NULL,
        Remarks NVARCHAR(1000) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_CashierShiftSessions PRIMARY KEY CLUSTERED (CashierShiftSessionId),
        CONSTRAINT FK_CashierShiftSessions_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_CashierShiftSessions_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_CashierShiftSessions_Status CHECK (ShiftStatus IN ('Open','Overdue','Closed','Approved','Cancelled')),
        CONSTRAINT CK_CashierShiftSessions_GraceMinutes CHECK (GraceMinutesAfterEnd BETWEEN 0 AND 1440)
    );
END
GO

IF COL_LENGTH('dbo.CashierShiftSessions', 'PlannedStartLocalTime') IS NULL
    ALTER TABLE dbo.CashierShiftSessions ADD PlannedStartLocalTime TIME(0) NULL;
GO

IF COL_LENGTH('dbo.CashierShiftSessions', 'PlannedEndLocalTime') IS NULL
    ALTER TABLE dbo.CashierShiftSessions ADD PlannedEndLocalTime TIME(0) NULL;
GO

IF COL_LENGTH('dbo.CashierShiftSessions', 'PlannedEndOnUtc') IS NULL
    ALTER TABLE dbo.CashierShiftSessions ADD PlannedEndOnUtc DATETIME2(7) NULL;
GO

IF COL_LENGTH('dbo.CashierShiftSessions', 'GraceMinutesAfterEnd') IS NULL
    ALTER TABLE dbo.CashierShiftSessions ADD GraceMinutesAfterEnd INT NOT NULL CONSTRAINT DF_CashierShiftSessions_GraceMinutes DEFAULT 30 WITH VALUES;
GO

IF COL_LENGTH('dbo.CashierShiftSessions', 'IsOverdue') IS NULL
    ALTER TABLE dbo.CashierShiftSessions ADD IsOverdue BIT NOT NULL CONSTRAINT DF_CashierShiftSessions_IsOverdue DEFAULT 0 WITH VALUES;
GO

IF COL_LENGTH('dbo.CashierShiftSessions', 'OverdueOnUtc') IS NULL
    ALTER TABLE dbo.CashierShiftSessions ADD OverdueOnUtc DATETIME2(7) NULL;
GO

IF COL_LENGTH('dbo.CashierShiftSessions', 'OverdueReason') IS NULL
    ALTER TABLE dbo.CashierShiftSessions ADD OverdueReason NVARCHAR(500) NULL;
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CashierShiftSessions_Status' AND parent_object_id = OBJECT_ID(N'dbo.CashierShiftSessions'))
    ALTER TABLE dbo.CashierShiftSessions DROP CONSTRAINT CK_CashierShiftSessions_Status;
GO

ALTER TABLE dbo.CashierShiftSessions ADD CONSTRAINT CK_CashierShiftSessions_Status CHECK (ShiftStatus IN ('Open','Overdue','Closed','Approved','Cancelled'));
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CashierShiftSessions_GraceMinutes' AND parent_object_id = OBJECT_ID(N'dbo.CashierShiftSessions'))
    ALTER TABLE dbo.CashierShiftSessions ADD CONSTRAINT CK_CashierShiftSessions_GraceMinutes CHECK (GraceMinutesAfterEnd BETWEEN 0 AND 1440);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CashierShiftSessions_Overdue' AND object_id = OBJECT_ID(N'dbo.CashierShiftSessions'))
    CREATE INDEX IX_CashierShiftSessions_Overdue ON dbo.CashierShiftSessions (ShiftStatus, PlannedEndOnUtc, IsOverdue) WHERE ShiftStatus IN ('Open','Overdue');
GO

IF OBJECT_ID(N'dbo.CashierShiftCollections', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CashierShiftCollections
    (
        CashierShiftCollectionId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CashierShiftCollections_Id DEFAULT NEWSEQUENTIALID(),
        CashierShiftSessionId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        PaymentMethod NVARCHAR(50) NOT NULL,
        ExpectedAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_CashierShiftCollections_Expected DEFAULT 0,
        CountedAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_CashierShiftCollections_Counted DEFAULT 0,
        VarianceAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_CashierShiftCollections_Variance DEFAULT 0,
        SourceCount INT NOT NULL CONSTRAINT DF_CashierShiftCollections_SourceCount DEFAULT 0,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CashierShiftCollections_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_CashierShiftCollections PRIMARY KEY CLUSTERED (CashierShiftCollectionId),
        CONSTRAINT FK_CashierShiftCollections_Sessions FOREIGN KEY (CashierShiftSessionId) REFERENCES dbo.CashierShiftSessions (CashierShiftSessionId)
    );
END
GO

IF OBJECT_ID(N'dbo.BankAccounts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BankAccounts
    (
        BankAccountId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BankAccounts_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        AccountId UNIQUEIDENTIFIER NOT NULL,
        BankName NVARCHAR(150) NOT NULL,
        AccountNumberMasked NVARCHAR(50) NULL,
        IfscCode NVARCHAR(20) NULL,
        AccountDisplayName NVARCHAR(150) NOT NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_BankAccounts_Status DEFAULT 'Active',
        CONSTRAINT PK_BankAccounts PRIMARY KEY CLUSTERED (BankAccountId),
        CONSTRAINT FK_BankAccounts_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_BankAccounts_ChartOfAccounts FOREIGN KEY (AccountId) REFERENCES dbo.ChartOfAccounts (AccountId),
        CONSTRAINT CK_BankAccounts_Status CHECK (Status IN ('Active','Inactive'))
    );
END
GO

IF OBJECT_ID(N'dbo.BankReconciliationLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BankReconciliationLines
    (
        BankReconciliationLineId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BankReconciliationLines_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        BankAccountId UNIQUEIDENTIFIER NOT NULL,
        StatementDate DATE NOT NULL,
        BankReferenceNumber NVARCHAR(150) NULL,
        Description NVARCHAR(500) NULL,
        DebitAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BankReconciliationLines_Debit DEFAULT 0,
        CreditAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BankReconciliationLines_Credit DEFAULT 0,
        MatchedCashBankLedgerEntryId UNIQUEIDENTIFIER NULL,
        MatchStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_BankReconciliationLines_Status DEFAULT 'Unmatched',
        MatchReason NVARCHAR(1000) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BankReconciliationLines_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        MatchedBy UNIQUEIDENTIFIER NULL,
        MatchedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_BankReconciliationLines PRIMARY KEY CLUSTERED (BankReconciliationLineId),
        CONSTRAINT FK_BankReconciliationLines_BankAccounts FOREIGN KEY (BankAccountId) REFERENCES dbo.BankAccounts (BankAccountId),
        CONSTRAINT FK_BankReconciliationLines_LedgerEntry FOREIGN KEY (MatchedCashBankLedgerEntryId) REFERENCES dbo.CashBankLedgerEntries (CashBankLedgerEntryId),
        CONSTRAINT CK_BankReconciliationLines_Status CHECK (MatchStatus IN ('Unmatched','Matched','ManuallyMatched','Ignored'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_BankReconciliationLines_ActiveMatch' AND object_id = OBJECT_ID(N'dbo.BankReconciliationLines'))
    CREATE UNIQUE INDEX UX_BankReconciliationLines_ActiveMatch ON dbo.BankReconciliationLines (MatchedCashBankLedgerEntryId)
    WHERE MatchedCashBankLedgerEntryId IS NOT NULL AND MatchStatus IN ('Matched','ManuallyMatched');
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BankReconciliationLines_Bank_Status' AND object_id = OBJECT_ID(N'dbo.BankReconciliationLines'))
    CREATE INDEX IX_BankReconciliationLines_Bank_Status ON dbo.BankReconciliationLines (HotelId, BankAccountId, MatchStatus, StatementDate);
GO

IF OBJECT_ID(N'dbo.SettlementBatches', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SettlementBatches
    (
        SettlementBatchId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_SettlementBatches_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        SettlementType NVARCHAR(30) NOT NULL,
        BatchNumber NVARCHAR(50) NOT NULL,
        BatchStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_SettlementBatches_Status DEFAULT 'Draft',
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_SettlementBatches_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_SettlementBatches PRIMARY KEY CLUSTERED (SettlementBatchId)
    );
END
GO

IF OBJECT_ID(N'dbo.AccountingExports', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AccountingExports
    (
        AccountingExportId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_AccountingExports_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        ExportType NVARCHAR(50) NOT NULL,
        ExportStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_AccountingExports_Status DEFAULT 'Pending',
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_AccountingExports_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_AccountingExports PRIMARY KEY CLUSTERED (AccountingExportId)
    );
END
GO

DECLARE @PostingStatusColumns TABLE (TableName SYSNAME);
INSERT INTO @PostingStatusColumns (TableName)
VALUES (N'Invoices'), (N'BookingPayments'), (N'PaymentGatewayRefunds'), (N'OutletBills'), (N'BookingCancellations'), (N'BookingNoShows');

DECLARE @SourceTable SYSNAME;
DECLARE @QualifiedSourceTable NVARCHAR(300);
DECLARE @Sql NVARCHAR(MAX);
DECLARE source_cursor CURSOR LOCAL FAST_FORWARD FOR SELECT TableName FROM @PostingStatusColumns;
OPEN source_cursor;
FETCH NEXT FROM source_cursor INTO @SourceTable;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @QualifiedSourceTable = QUOTENAME(N'dbo') + N'.' + QUOTENAME(@SourceTable);

    IF OBJECT_ID(@QualifiedSourceTable, N'U') IS NOT NULL
    BEGIN
        IF COL_LENGTH(N'dbo.' + @SourceTable, 'AccountingPosted') IS NULL
        BEGIN
            SET @Sql = N'ALTER TABLE ' + @QualifiedSourceTable + N' ADD AccountingPosted BIT NOT NULL CONSTRAINT ' + QUOTENAME(N'DF_' + @SourceTable + N'_AccountingPosted') + N' DEFAULT 0;';
            EXEC sys.sp_executesql @Sql;
        END
        IF COL_LENGTH(N'dbo.' + @SourceTable, 'AccountingPostedOnUtc') IS NULL
        BEGIN
            SET @Sql = N'ALTER TABLE ' + @QualifiedSourceTable + N' ADD AccountingPostedOnUtc DATETIME2(7) NULL;';
            EXEC sys.sp_executesql @Sql;
        END
        IF COL_LENGTH(N'dbo.' + @SourceTable, 'AccountingJournalEntryId') IS NULL
        BEGIN
            SET @Sql = N'ALTER TABLE ' + @QualifiedSourceTable + N' ADD AccountingJournalEntryId UNIQUEIDENTIFIER NULL;';
            EXEC sys.sp_executesql @Sql;
        END
        IF COL_LENGTH(N'dbo.' + @SourceTable, 'AccountingPostingQueueId') IS NULL
        BEGIN
            SET @Sql = N'ALTER TABLE ' + @QualifiedSourceTable + N' ADD AccountingPostingQueueId UNIQUEIDENTIFIER NULL;';
            EXEC sys.sp_executesql @Sql;
        END
    END
    FETCH NEXT FROM source_cursor INTO @SourceTable;
END
CLOSE source_cursor;
DEALLOCATE source_cursor;
GO

IF OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL
BEGIN
    MERGE dbo.Permissions AS target
    USING (VALUES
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
    WHEN MATCHED THEN
        UPDATE SET PermissionName = source.PermissionName, ModuleName = source.ModuleName, DisplayOrder = source.DisplayOrder, Status = 'Active'
    WHEN NOT MATCHED THEN
        INSERT (PermissionCode, PermissionName, ModuleName, DisplayOrder, Status)
        VALUES (source.PermissionCode, source.PermissionName, source.ModuleName, source.DisplayOrder, 'Active');
END
GO

IF OBJECT_ID('dbo.RolePermissions', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.Roles', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL
BEGIN
    DECLARE @FinancePermissionCodes TABLE (PermissionCode NVARCHAR(100) NOT NULL PRIMARY KEY);

    INSERT INTO @FinancePermissionCodes (PermissionCode)
    VALUES
        ('finance.coa.view'),
        ('finance.coa.manage'),
        ('finance.ledger-mapping.view'),
        ('finance.ledger-mapping.manage'),
        ('finance.period.view'),
        ('finance.period.manage'),
        ('finance.period.lock'),
        ('finance.period.reopen'),
        ('finance.posting.view'),
        ('finance.posting.retry'),
        ('finance.posting.manual'),
        ('finance.journal.view'),
        ('finance.journal.create'),
        ('finance.journal.post'),
        ('finance.journal.reverse'),
        ('finance.receivable.view'),
        ('finance.receivable.adjust'),
        ('finance.cashier.open'),
        ('finance.cashier.close'),
        ('finance.cashier.approve'),
        ('finance.bank-recon.view'),
        ('finance.bank-recon.manage'),
        ('finance.tax.view'),
        ('finance.tax.export'),
        ('finance.report.trial-balance'),
        ('finance.report.general-ledger'),
        ('finance.report.profit-loss'),
        ('finance.report.balance-sheet'),
        ('finance.report.receivables'),
        ('finance.report.tax'),
        ('finance.export');

    DECLARE @FinanceFullAccessRoles TABLE (RoleCode NVARCHAR(50) NOT NULL PRIMARY KEY);

    INSERT INTO @FinanceFullAccessRoles (RoleCode)
    VALUES
        ('SUPER_ADMIN'),
        ('OWNER'),
        ('HOTEL_ADMIN'),
        ('GENERAL_MANAGER'),
        ('ACCOUNTANT');

    DECLARE @FinanceRolePermissions TABLE
    (
        RoleCode NVARCHAR(50) NOT NULL,
        PermissionCode NVARCHAR(100) NOT NULL,
        PRIMARY KEY (RoleCode, PermissionCode)
    );

    INSERT INTO @FinanceRolePermissions (RoleCode, PermissionCode)
    SELECT roleSeed.RoleCode, permissionSeed.PermissionCode
    FROM @FinanceFullAccessRoles roleSeed
    CROSS JOIN @FinancePermissionCodes permissionSeed;

    INSERT INTO @FinanceRolePermissions (RoleCode, PermissionCode)
    VALUES
        ('STAFF', 'finance.cashier.open'),
        ('STAFF', 'finance.cashier.close'),
        ('FRONT_DESK', 'finance.cashier.open'),
        ('FRONT_DESK', 'finance.cashier.close');

    INSERT INTO dbo.RolePermissions (RoleId, PermissionId, CanAccess, CreatedOnUtc)
    SELECT r.RoleId, p.PermissionId, 1, SYSUTCDATETIME()
    FROM @FinanceRolePermissions seed
    JOIN dbo.Roles r ON r.RoleCode = seed.RoleCode
    JOIN dbo.Permissions p ON p.PermissionCode = seed.PermissionCode
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.RolePermissions rp
        WHERE rp.RoleId = r.RoleId
          AND rp.PermissionId = p.PermissionId
    );
END
GO

IF OBJECT_ID('dbo.Menus', 'U') IS NOT NULL
BEGIN
    DECLARE @FinanceMenuSeed TABLE
    (
        MenuCode NVARCHAR(100) NOT NULL PRIMARY KEY,
        ParentMenuCode NVARCHAR(100) NULL,
        MenuName NVARCHAR(150) NOT NULL,
        RoutePath NVARCHAR(250) NULL,
        Icon NVARCHAR(100) NULL,
        ModuleName NVARCHAR(100) NOT NULL,
        DisplayOrder INT NOT NULL
    );

    INSERT INTO @FinanceMenuSeed (MenuCode, ParentMenuCode, MenuName, RoutePath, Icon, ModuleName, DisplayOrder)
    VALUES
        ('ADMIN_FINANCE_ACCOUNTING', NULL, 'Finance & Accounting', NULL, 'billing', 'AdminNavigation', 9),
        ('ADMIN_FINANCE_ACCOUNT_GROUPS', 'ADMIN_FINANCE_ACCOUNTING', 'Account Groups', '/admin/finance-accounting/account-groups', 'submenu-finance-account-groups', 'AdminNavigation', 1),
        ('ADMIN_FINANCE_CHART_OF_ACCOUNTS', 'ADMIN_FINANCE_ACCOUNTING', 'Chart of Accounts', '/admin/finance-accounting/chart-of-accounts', 'submenu-finance-chart-of-accounts', 'AdminNavigation', 2),
        ('ADMIN_FINANCE_LEDGER_MAPPINGS', 'ADMIN_FINANCE_ACCOUNTING', 'Ledger Mappings', '/admin/finance-accounting/ledger-mappings', 'submenu-finance-ledger-mappings', 'AdminNavigation', 3),
        ('ADMIN_FINANCE_FISCAL_PERIODS', 'ADMIN_FINANCE_ACCOUNTING', 'Fiscal Years / Periods', '/admin/finance-accounting/fiscal-periods', 'submenu-finance-fiscal-periods', 'AdminNavigation', 4),
        ('ADMIN_FINANCE_POSTING_RULES', 'ADMIN_FINANCE_ACCOUNTING', 'Posting Rules', '/admin/finance-accounting/posting-rules', 'submenu-finance-posting-rules', 'AdminNavigation', 5),
        ('ADMIN_FINANCE_POSTING_QUEUE', 'ADMIN_FINANCE_ACCOUNTING', 'Posting Queue', '/admin/finance-accounting/posting-queue', 'submenu-finance-posting-queue', 'AdminNavigation', 6),
        ('ADMIN_FINANCE_JOURNALS', 'ADMIN_FINANCE_ACCOUNTING', 'Journals', '/admin/finance-accounting/journals', 'submenu-finance-journals', 'AdminNavigation', 7),
        ('ADMIN_FINANCE_RECEIVABLES', 'ADMIN_FINANCE_ACCOUNTING', 'Receivables', '/admin/finance-accounting/receivables', 'submenu-finance-receivables', 'AdminNavigation', 8),
        ('ADMIN_FINANCE_CASH_BANK', 'ADMIN_FINANCE_ACCOUNTING', 'Cash & Bank', '/admin/finance-accounting/cash-bank', 'submenu-finance-cash-bank', 'AdminNavigation', 9),
        ('ADMIN_FINANCE_CASHIER_CLOSING', 'ADMIN_FINANCE_ACCOUNTING', 'Cashier Closing', '/admin/finance-accounting/cashier-closing', 'submenu-finance-cashier-closing', 'AdminNavigation', 10),
        ('ADMIN_FINANCE_BANK_ACCOUNTS', 'ADMIN_FINANCE_ACCOUNTING', 'Bank Accounts', '/admin/finance-accounting/bank-accounts', 'submenu-finance-bank-accounts', 'AdminNavigation', 11),
        ('ADMIN_FINANCE_BANK_RECONCILIATION', 'ADMIN_FINANCE_ACCOUNTING', 'Bank Reconciliation', '/admin/finance-accounting/bank-reconciliation', 'submenu-finance-bank-reconciliation', 'AdminNavigation', 12),
        ('ADMIN_FINANCE_REPORTS', 'ADMIN_FINANCE_ACCOUNTING', 'Finance Reports', '/admin/finance-accounting/reports', 'submenu-finance-reports', 'AdminNavigation', 13),
        ('ADMIN_FINANCE_GST_OUTPUT_REGISTER', 'ADMIN_FINANCE_ACCOUNTING', 'GST Output Register', '/admin/finance-accounting/gst-output-register', 'submenu-finance-gst-output-register', 'AdminNavigation', 14),
        ('OWNER_FINANCE_ACCOUNTING', NULL, 'Finance & Accounting', NULL, 'billing', 'OwnerNavigation', 5),
        ('OWNER_FINANCE_ACCOUNT_GROUPS', 'OWNER_FINANCE_ACCOUNTING', 'Account Groups', '/owner/finance-accounting/account-groups', 'submenu-finance-account-groups', 'OwnerNavigation', 1),
        ('OWNER_FINANCE_CHART_OF_ACCOUNTS', 'OWNER_FINANCE_ACCOUNTING', 'Chart of Accounts', '/owner/finance-accounting/chart-of-accounts', 'submenu-finance-chart-of-accounts', 'OwnerNavigation', 2),
        ('OWNER_FINANCE_LEDGER_MAPPINGS', 'OWNER_FINANCE_ACCOUNTING', 'Ledger Mappings', '/owner/finance-accounting/ledger-mappings', 'submenu-finance-ledger-mappings', 'OwnerNavigation', 3),
        ('OWNER_FINANCE_FISCAL_PERIODS', 'OWNER_FINANCE_ACCOUNTING', 'Fiscal Years / Periods', '/owner/finance-accounting/fiscal-periods', 'submenu-finance-fiscal-periods', 'OwnerNavigation', 4),
        ('OWNER_FINANCE_POSTING_RULES', 'OWNER_FINANCE_ACCOUNTING', 'Posting Rules', '/owner/finance-accounting/posting-rules', 'submenu-finance-posting-rules', 'OwnerNavigation', 5),
        ('OWNER_FINANCE_POSTING_QUEUE', 'OWNER_FINANCE_ACCOUNTING', 'Posting Queue', '/owner/finance-accounting/posting-queue', 'submenu-finance-posting-queue', 'OwnerNavigation', 6),
        ('OWNER_FINANCE_JOURNALS', 'OWNER_FINANCE_ACCOUNTING', 'Journals', '/owner/finance-accounting/journals', 'submenu-finance-journals', 'OwnerNavigation', 7),
        ('OWNER_FINANCE_RECEIVABLES', 'OWNER_FINANCE_ACCOUNTING', 'Receivables', '/owner/finance-accounting/receivables', 'submenu-finance-receivables', 'OwnerNavigation', 8),
        ('OWNER_FINANCE_CASH_BANK', 'OWNER_FINANCE_ACCOUNTING', 'Cash & Bank', '/owner/finance-accounting/cash-bank', 'submenu-finance-cash-bank', 'OwnerNavigation', 9),
        ('OWNER_FINANCE_CASHIER_CLOSING', 'OWNER_FINANCE_ACCOUNTING', 'Cashier Closing', '/owner/finance-accounting/cashier-closing', 'submenu-finance-cashier-closing', 'OwnerNavigation', 10),
        ('OWNER_FINANCE_BANK_ACCOUNTS', 'OWNER_FINANCE_ACCOUNTING', 'Bank Accounts', '/owner/finance-accounting/bank-accounts', 'submenu-finance-bank-accounts', 'OwnerNavigation', 11),
        ('OWNER_FINANCE_BANK_RECONCILIATION', 'OWNER_FINANCE_ACCOUNTING', 'Bank Reconciliation', '/owner/finance-accounting/bank-reconciliation', 'submenu-finance-bank-reconciliation', 'OwnerNavigation', 12),
        ('OWNER_FINANCE_REPORTS', 'OWNER_FINANCE_ACCOUNTING', 'Finance Reports', '/owner/finance-accounting/reports', 'submenu-finance-reports', 'OwnerNavigation', 13),
        ('OWNER_FINANCE_GST_OUTPUT_REGISTER', 'OWNER_FINANCE_ACCOUNTING', 'GST Output Register', '/owner/finance-accounting/gst-output-register', 'submenu-finance-gst-output-register', 'OwnerNavigation', 14);

    MERGE dbo.Menus AS target
    USING
    (
        SELECT seed.MenuCode, CAST(NULL AS UNIQUEIDENTIFIER) AS ParentMenuId, seed.MenuName, seed.RoutePath, seed.Icon, seed.ModuleName, seed.DisplayOrder
        FROM @FinanceMenuSeed seed
        WHERE seed.ParentMenuCode IS NULL
    ) AS source
    ON target.MenuCode = source.MenuCode
    WHEN MATCHED THEN
        UPDATE SET
            ParentMenuId = source.ParentMenuId,
            MenuName = source.MenuName,
            RoutePath = source.RoutePath,
            Icon = source.Icon,
            ModuleName = source.ModuleName,
            DisplayOrder = source.DisplayOrder,
            IsVisible = 1,
            Status = 'Active'
    WHEN NOT MATCHED THEN
        INSERT (ParentMenuId, MenuCode, MenuName, RoutePath, Icon, ModuleName, DisplayOrder, IsVisible, Status)
        VALUES (source.ParentMenuId, source.MenuCode, source.MenuName, source.RoutePath, source.Icon, source.ModuleName, source.DisplayOrder, 1, 'Active');

    MERGE dbo.Menus AS target
    USING
    (
        SELECT seed.MenuCode, parent.MenuId AS ParentMenuId, seed.MenuName, seed.RoutePath, seed.Icon, seed.ModuleName, seed.DisplayOrder
        FROM @FinanceMenuSeed seed
        JOIN dbo.Menus parent ON parent.MenuCode = seed.ParentMenuCode
        WHERE seed.ParentMenuCode IS NOT NULL
    ) AS source
    ON target.MenuCode = source.MenuCode
    WHEN MATCHED THEN
        UPDATE SET
            ParentMenuId = source.ParentMenuId,
            MenuName = source.MenuName,
            RoutePath = source.RoutePath,
            Icon = source.Icon,
            ModuleName = source.ModuleName,
            DisplayOrder = source.DisplayOrder,
            IsVisible = 1,
            Status = 'Active'
    WHEN NOT MATCHED THEN
        INSERT (ParentMenuId, MenuCode, MenuName, RoutePath, Icon, ModuleName, DisplayOrder, IsVisible, Status)
        VALUES (source.ParentMenuId, source.MenuCode, source.MenuName, source.RoutePath, source.Icon, source.ModuleName, source.DisplayOrder, 1, 'Active');

    IF OBJECT_ID('dbo.RoleMenuPermissions', 'U') IS NOT NULL
       AND OBJECT_ID('dbo.RolePermissions', 'U') IS NOT NULL
       AND OBJECT_ID('dbo.Roles', 'U') IS NOT NULL
       AND OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL
    BEGIN
        DECLARE @FinanceMenuPermissionSeed TABLE
        (
            MenuCode NVARCHAR(100) NOT NULL,
            PermissionCode NVARCHAR(100) NOT NULL,
            PRIMARY KEY (MenuCode, PermissionCode)
        );

        INSERT INTO @FinanceMenuPermissionSeed (MenuCode, PermissionCode)
        VALUES
            ('ADMIN_FINANCE_ACCOUNT_GROUPS', 'finance.coa.view'),
            ('ADMIN_FINANCE_CHART_OF_ACCOUNTS', 'finance.coa.view'),
            ('ADMIN_FINANCE_LEDGER_MAPPINGS', 'finance.ledger-mapping.view'),
            ('ADMIN_FINANCE_FISCAL_PERIODS', 'finance.period.view'),
            ('ADMIN_FINANCE_POSTING_RULES', 'finance.posting.view'),
            ('ADMIN_FINANCE_POSTING_QUEUE', 'finance.posting.view'),
            ('ADMIN_FINANCE_JOURNALS', 'finance.journal.view'),
            ('ADMIN_FINANCE_RECEIVABLES', 'finance.receivable.view'),
            ('ADMIN_FINANCE_CASH_BANK', 'finance.bank-recon.view'),
            ('ADMIN_FINANCE_CASHIER_CLOSING', 'finance.cashier.open'),
            ('ADMIN_FINANCE_BANK_ACCOUNTS', 'finance.bank-recon.view'),
            ('ADMIN_FINANCE_BANK_RECONCILIATION', 'finance.bank-recon.view'),
            ('ADMIN_FINANCE_REPORTS', 'finance.report.trial-balance'),
            ('ADMIN_FINANCE_GST_OUTPUT_REGISTER', 'finance.tax.view'),
            ('OWNER_FINANCE_ACCOUNT_GROUPS', 'finance.coa.view'),
            ('OWNER_FINANCE_CHART_OF_ACCOUNTS', 'finance.coa.view'),
            ('OWNER_FINANCE_LEDGER_MAPPINGS', 'finance.ledger-mapping.view'),
            ('OWNER_FINANCE_FISCAL_PERIODS', 'finance.period.view'),
            ('OWNER_FINANCE_POSTING_RULES', 'finance.posting.view'),
            ('OWNER_FINANCE_POSTING_QUEUE', 'finance.posting.view'),
            ('OWNER_FINANCE_JOURNALS', 'finance.journal.view'),
            ('OWNER_FINANCE_RECEIVABLES', 'finance.receivable.view'),
            ('OWNER_FINANCE_CASH_BANK', 'finance.bank-recon.view'),
            ('OWNER_FINANCE_CASHIER_CLOSING', 'finance.cashier.open'),
            ('OWNER_FINANCE_BANK_ACCOUNTS', 'finance.bank-recon.view'),
            ('OWNER_FINANCE_BANK_RECONCILIATION', 'finance.bank-recon.view'),
            ('OWNER_FINANCE_REPORTS', 'finance.report.trial-balance'),
            ('OWNER_FINANCE_GST_OUTPUT_REGISTER', 'finance.tax.view');

        DECLARE @FinanceGrantedRoleMenus TABLE
        (
            RoleId INT NOT NULL,
            MenuId UNIQUEIDENTIFIER NOT NULL,
            PRIMARY KEY (RoleId, MenuId)
        );

        INSERT INTO @FinanceGrantedRoleMenus (RoleId, MenuId)
        SELECT DISTINCT r.RoleId, m.MenuId
        FROM dbo.RolePermissions rp
        JOIN dbo.Roles r ON r.RoleId = rp.RoleId
        JOIN dbo.Permissions p ON p.PermissionId = rp.PermissionId
        JOIN @FinanceMenuPermissionSeed seed ON seed.PermissionCode = p.PermissionCode
        JOIN dbo.Menus m ON m.MenuCode = seed.MenuCode
        WHERE rp.CanAccess = 1
          AND COALESCE(r.Status, 'Active') = 'Active'
          AND COALESCE(r.IsDeleted, 0) = 0
          AND p.Status = 'Active'
          AND r.RoleCode <> 'CUSTOMER';

        ;WITH Ancestors AS
        (
            SELECT gr.RoleId, parent.MenuId, parent.ParentMenuId
            FROM @FinanceGrantedRoleMenus gr
            JOIN dbo.Menus child ON child.MenuId = gr.MenuId
            JOIN dbo.Menus parent ON parent.MenuId = child.ParentMenuId
            UNION ALL
            SELECT a.RoleId, parent.MenuId, parent.ParentMenuId
            FROM Ancestors a
            JOIN dbo.Menus child ON child.MenuId = a.MenuId
            JOIN dbo.Menus parent ON parent.MenuId = child.ParentMenuId
        )
        INSERT INTO @FinanceGrantedRoleMenus (RoleId, MenuId)
        SELECT DISTINCT RoleId, MenuId
        FROM Ancestors a
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM @FinanceGrantedRoleMenus existing
            WHERE existing.RoleId = a.RoleId
              AND existing.MenuId = a.MenuId
        );

        INSERT INTO dbo.RoleMenuPermissions (RoleId, MenuId, CanView, CanAdd, CanEdit, CanDelete, CanApprove, CanExport, CreatedOnUtc)
        SELECT gr.RoleId, gr.MenuId, 1,
               CASE WHEN r.RoleCode IN ('SUPER_ADMIN', 'OWNER', 'HOTEL_ADMIN') THEN 1 ELSE 0 END,
               CASE WHEN r.RoleCode IN ('SUPER_ADMIN', 'OWNER', 'HOTEL_ADMIN') THEN 1 ELSE 0 END,
               CASE WHEN r.RoleCode IN ('SUPER_ADMIN', 'OWNER', 'HOTEL_ADMIN') THEN 1 ELSE 0 END,
               CASE WHEN r.RoleCode IN ('SUPER_ADMIN', 'OWNER', 'HOTEL_ADMIN') THEN 1 ELSE 0 END,
               CASE WHEN r.RoleCode IN ('SUPER_ADMIN', 'OWNER', 'HOTEL_ADMIN') THEN 1 ELSE 0 END,
               SYSUTCDATETIME()
        FROM @FinanceGrantedRoleMenus gr
        JOIN dbo.Roles r ON r.RoleId = gr.RoleId
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM dbo.RoleMenuPermissions existing
            WHERE existing.RoleId = gr.RoleId
              AND existing.MenuId = gr.MenuId
        );
    END
END
GO

IF OBJECT_ID('dbo.BackgroundJobDefinitions', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.BackgroundJobDefinitions', 'CronExpression') IS NOT NULL
    BEGIN
        EXEC sp_executesql N'
            MERGE dbo.BackgroundJobDefinitions AS target
            USING (VALUES (N''AccountingPostingWorker'', N''Accounting posting worker'', N''Posts queued PMS financial events into accounting journals and ledgers.'', NULL, 1, 1, 1, N''SkipIfRunning'', 3))
                AS source (JobName, DisplayName, Description, CronExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
            ON target.JobName = source.JobName
            WHEN MATCHED THEN UPDATE SET DisplayName = source.DisplayName, Description = source.Description, IsEnabled = source.IsEnabled, AllowManualRun = source.AllowManualRun, AllowRetry = source.AllowRetry, ConcurrencyPolicy = source.ConcurrencyPolicy, MaxRetryCount = source.MaxRetryCount
            WHEN NOT MATCHED THEN INSERT (JobName, DisplayName, Description, CronExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
            VALUES (source.JobName, source.DisplayName, source.Description, source.CronExpression, source.IsEnabled, source.AllowManualRun, source.AllowRetry, source.ConcurrencyPolicy, source.MaxRetryCount);';
    END
    ELSE IF COL_LENGTH('dbo.BackgroundJobDefinitions', 'ScheduleExpression') IS NOT NULL
    BEGIN
        EXEC sp_executesql N'
            MERGE dbo.BackgroundJobDefinitions AS target
            USING (VALUES (N''AccountingPostingWorker'', N''Accounting posting worker'', N''Posts queued PMS financial events into accounting journals and ledgers.'', N''Every 1 minute'', 1, 1, 1, N''SkipIfRunning'', 3))
                AS source (JobName, DisplayName, Description, ScheduleExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
            ON target.JobName = source.JobName
            WHEN MATCHED THEN UPDATE SET DisplayName = source.DisplayName, Description = source.Description, ScheduleExpression = source.ScheduleExpression, IsEnabled = source.IsEnabled, AllowManualRun = source.AllowManualRun, AllowRetry = source.AllowRetry, ConcurrencyPolicy = source.ConcurrencyPolicy, MaxRetryCount = source.MaxRetryCount
            WHEN NOT MATCHED THEN INSERT (JobName, DisplayName, Description, ScheduleExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
            VALUES (source.JobName, source.DisplayName, source.Description, source.ScheduleExpression, source.IsEnabled, source.AllowManualRun, source.AllowRetry, source.ConcurrencyPolicy, source.MaxRetryCount);';
    END
END
GO

IF OBJECT_ID('dbo.BackgroundJobDefinitions', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.BackgroundJobDefinitions', 'CronExpression') IS NOT NULL
    BEGIN
        EXEC sp_executesql N'
            MERGE dbo.BackgroundJobDefinitions AS target
            USING (VALUES (N''CashierShiftOverdueJob'', N''Cashier shift overdue job'', N''Flags open cashier shifts that were not closed after their planned end time.'', NULL, 1, 1, 1, N''SkipIfRunning'', 3))
                AS source (JobName, DisplayName, Description, CronExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
            ON target.JobName = source.JobName
            WHEN MATCHED THEN UPDATE SET DisplayName = source.DisplayName, Description = source.Description, IsEnabled = source.IsEnabled, AllowManualRun = source.AllowManualRun, AllowRetry = source.AllowRetry, ConcurrencyPolicy = source.ConcurrencyPolicy, MaxRetryCount = source.MaxRetryCount
            WHEN NOT MATCHED THEN INSERT (JobName, DisplayName, Description, CronExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
            VALUES (source.JobName, source.DisplayName, source.Description, source.CronExpression, source.IsEnabled, source.AllowManualRun, source.AllowRetry, source.ConcurrencyPolicy, source.MaxRetryCount);';
    END
    ELSE IF COL_LENGTH('dbo.BackgroundJobDefinitions', 'ScheduleExpression') IS NOT NULL
    BEGIN
        EXEC sp_executesql N'
            MERGE dbo.BackgroundJobDefinitions AS target
            USING (VALUES (N''CashierShiftOverdueJob'', N''Cashier shift overdue job'', N''Flags open cashier shifts that were not closed after their planned end time.'', N''Every 30 minutes'', 1, 1, 1, N''SkipIfRunning'', 3))
                AS source (JobName, DisplayName, Description, ScheduleExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
            ON target.JobName = source.JobName
            WHEN MATCHED THEN UPDATE SET DisplayName = source.DisplayName, Description = source.Description, ScheduleExpression = source.ScheduleExpression, IsEnabled = source.IsEnabled, AllowManualRun = source.AllowManualRun, AllowRetry = source.AllowRetry, ConcurrencyPolicy = source.ConcurrencyPolicy, MaxRetryCount = source.MaxRetryCount
            WHEN NOT MATCHED THEN INSERT (JobName, DisplayName, Description, ScheduleExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
            VALUES (source.JobName, source.DisplayName, source.Description, source.ScheduleExpression, source.IsEnabled, source.AllowManualRun, source.AllowRetry, source.ConcurrencyPolicy, source.MaxRetryCount);';
    END
END
GO
