SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.OtaChannels WHERE ChannelCode = 'GO_MMT')
BEGIN
    INSERT INTO dbo.OtaChannels
    (
        ChannelCode, ChannelName, ProviderType, SupportsAriSync,
        SupportsReservationImport, SupportsWebhook, SupportsContentSync,
        CertificationStatus, DisplayOrder, Status
    )
    VALUES
    (
        'GO_MMT', 'MakeMyTrip / Goibibo', 'OTA', 1,
        1, 1, 0,
        'Pilot', 4, 'Active'
    );
END;
GO

IF OBJECT_ID('dbo.OtaBookingBrands', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaBookingBrands
    (
        OtaBookingBrandId INT IDENTITY(1,1) NOT NULL,
        OtaChannelId INT NOT NULL,
        BrandCode NVARCHAR(50) NOT NULL,
        BrandName NVARCHAR(100) NOT NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_OtaBookingBrands_Status DEFAULT 'Active',
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaBookingBrands_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaBookingBrands PRIMARY KEY CLUSTERED (OtaBookingBrandId),
        CONSTRAINT FK_OtaBookingBrands_OtaChannels FOREIGN KEY (OtaChannelId) REFERENCES dbo.OtaChannels (OtaChannelId),
        CONSTRAINT UQ_OtaBookingBrands_Channel_BrandCode UNIQUE (OtaChannelId, BrandCode),
        CONSTRAINT CK_OtaBookingBrands_Status CHECK (Status IN ('Active', 'Inactive'))
    );
END;
GO

DECLARE @GoMmtChannelId INT;
SELECT @GoMmtChannelId = OtaChannelId FROM dbo.OtaChannels WHERE ChannelCode = 'GO_MMT';

IF @GoMmtChannelId IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.OtaBookingBrands WHERE OtaChannelId = @GoMmtChannelId AND BrandCode = 'MAKEMYTRIP')
        INSERT INTO dbo.OtaBookingBrands (OtaChannelId, BrandCode, BrandName) VALUES (@GoMmtChannelId, 'MAKEMYTRIP', 'MakeMyTrip');

    IF NOT EXISTS (SELECT 1 FROM dbo.OtaBookingBrands WHERE OtaChannelId = @GoMmtChannelId AND BrandCode = 'GOIBIBO')
        INSERT INTO dbo.OtaBookingBrands (OtaChannelId, BrandCode, BrandName) VALUES (@GoMmtChannelId, 'GOIBIBO', 'Goibibo');
END;
GO

IF OBJECT_ID('dbo.OtaHotelConnections', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.OtaHotelConnections', 'GoMmtBrandMappingMode') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD GoMmtBrandMappingMode NVARCHAR(40) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'GoMmtExternalHotelName') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD GoMmtExternalHotelName NVARCHAR(200) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'GoMmtApprovedApiContractVersion') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD GoMmtApprovedApiContractVersion NVARCHAR(80) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'GoMmtEnableMakeMyTrip') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD GoMmtEnableMakeMyTrip BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_GoMmtMakeMyTrip DEFAULT (1);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'GoMmtEnableGoibibo') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD GoMmtEnableGoibibo BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_GoMmtGoibibo DEFAULT (1);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'GoMmtPaymentStatusImportEnabled') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD GoMmtPaymentStatusImportEnabled BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_GoMmtPaymentStatus DEFAULT (0);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'GoMmtSettlementImportEnabled') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD GoMmtSettlementImportEnabled BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_GoMmtSettlement DEFAULT (0);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'GoMmtGstInvoiceUploadEnabled') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD GoMmtGstInvoiceUploadEnabled BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_GoMmtGstInvoice DEFAULT (0);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'GoMmtManualGstTrackingEnabled') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD GoMmtManualGstTrackingEnabled BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_GoMmtManualGst DEFAULT (1);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'GoMmtLastPaymentStatusPullOnUtc') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD GoMmtLastPaymentStatusPullOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'GoMmtLastInvoiceUploadOnUtc') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD GoMmtLastInvoiceUploadOnUtc DATETIME2(7) NULL;
END;
GO

IF COL_LENGTH('dbo.OtaBookingReferences', 'OtaBookingBrandId') IS NULL
    ALTER TABLE dbo.OtaBookingReferences ADD OtaBookingBrandId INT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_OtaBookingReferences_Brands')
BEGIN
    ALTER TABLE dbo.OtaBookingReferences
    ADD CONSTRAINT FK_OtaBookingReferences_Brands
        FOREIGN KEY (OtaBookingBrandId) REFERENCES dbo.OtaBookingBrands (OtaBookingBrandId);
END;
GO

IF COL_LENGTH('dbo.OtaRatePlanMappings', 'ExternalPackageCode') IS NULL
    ALTER TABLE dbo.OtaRatePlanMappings ADD ExternalPackageCode NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.OtaRatePlanMappings', 'ExternalPackageName') IS NULL
    ALTER TABLE dbo.OtaRatePlanMappings ADD ExternalPackageName NVARCHAR(200) NULL;
IF COL_LENGTH('dbo.OtaRatePlanMappings', 'ExternalMealPlanCode') IS NULL
    ALTER TABLE dbo.OtaRatePlanMappings ADD ExternalMealPlanCode NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.OtaRatePlanMappings', 'ExternalInclusionCode') IS NULL
    ALTER TABLE dbo.OtaRatePlanMappings ADD ExternalInclusionCode NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.OtaRatePlanMappings', 'IsLinkedRate') IS NULL
    ALTER TABLE dbo.OtaRatePlanMappings ADD IsLinkedRate BIT NOT NULL CONSTRAINT DF_OtaRatePlanMappings_IsLinkedRate DEFAULT 0;
IF COL_LENGTH('dbo.OtaRatePlanMappings', 'LinkedRateRuleJson') IS NULL
    ALTER TABLE dbo.OtaRatePlanMappings ADD LinkedRateRuleJson NVARCHAR(MAX) NULL;
GO

IF COL_LENGTH('dbo.OtaReservationImports', 'OtaBookingBrandId') IS NULL
    ALTER TABLE dbo.OtaReservationImports ADD OtaBookingBrandId INT NULL;
IF COL_LENGTH('dbo.OtaReservationImports', 'GoMmtBookingVoucherUrl') IS NULL
    ALTER TABLE dbo.OtaReservationImports ADD GoMmtBookingVoucherUrl NVARCHAR(1000) NULL;
IF COL_LENGTH('dbo.OtaReservationImports', 'GoMmtPaymentStatus') IS NULL
    ALTER TABLE dbo.OtaReservationImports ADD GoMmtPaymentStatus NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.OtaReservationImports', 'GoMmtCustomerPaymentStatus') IS NULL
    ALTER TABLE dbo.OtaReservationImports ADD GoMmtCustomerPaymentStatus NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.OtaReservationImports', 'GoMmtInvoiceStatus') IS NULL
    ALTER TABLE dbo.OtaReservationImports ADD GoMmtInvoiceStatus NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.OtaReservationImports', 'IsMyBizBooking') IS NULL
    ALTER TABLE dbo.OtaReservationImports ADD IsMyBizBooking BIT NOT NULL CONSTRAINT DF_OtaReservationImports_IsMyBiz DEFAULT 0;
IF COL_LENGTH('dbo.OtaReservationImports', 'IsMyPartnerBooking') IS NULL
    ALTER TABLE dbo.OtaReservationImports ADD IsMyPartnerBooking BIT NOT NULL CONSTRAINT DF_OtaReservationImports_IsMyPartner DEFAULT 0;
IF COL_LENGTH('dbo.OtaReservationImports', 'GoMmtRawPaymentJson') IS NULL
    ALTER TABLE dbo.OtaReservationImports ADD GoMmtRawPaymentJson NVARCHAR(MAX) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_OtaReservationImports_Brand')
BEGIN
    ALTER TABLE dbo.OtaReservationImports
    ADD CONSTRAINT FK_OtaReservationImports_Brand
        FOREIGN KEY (OtaBookingBrandId) REFERENCES dbo.OtaBookingBrands (OtaBookingBrandId);
END;
GO

IF OBJECT_ID('dbo.OtaSettlementRecords', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaSettlementRecords
    (
        OtaSettlementRecordId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaSettlementRecords_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        OtaChannelId INT NOT NULL,
        OtaBookingBrandId INT NULL,
        BookingId UNIQUEIDENTIFIER NULL,
        ExternalReservationId NVARCHAR(150) NOT NULL,
        PaymentCollectType NVARCHAR(50) NULL,
        GrossAmount DECIMAL(18,2) NULL,
        CommissionAmount DECIMAL(18,2) NULL,
        TdsAmount DECIMAL(18,2) NULL,
        GstOnCommissionAmount DECIMAL(18,2) NULL,
        NetSettlementAmount DECIMAL(18,2) NULL,
        SettlementStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaSettlementRecords_Status DEFAULT 'Pending',
        BankReferenceNumber NVARCHAR(150) NULL,
        SettlementDate DATE NULL,
        RawSettlementJson NVARCHAR(MAX) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaSettlementRecords_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_OtaSettlementRecords PRIMARY KEY CLUSTERED (OtaSettlementRecordId),
        CONSTRAINT FK_OtaSettlementRecords_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_OtaSettlementRecords_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT FK_OtaSettlementRecords_Channels FOREIGN KEY (OtaChannelId) REFERENCES dbo.OtaChannels (OtaChannelId),
        CONSTRAINT FK_OtaSettlementRecords_Brands FOREIGN KEY (OtaBookingBrandId) REFERENCES dbo.OtaBookingBrands (OtaBookingBrandId),
        CONSTRAINT CK_OtaSettlementRecords_Status CHECK (SettlementStatus IN ('Pending', 'Processed', 'Failed', 'PartiallyProcessed', 'Reconciled', 'Disputed'))
    );

    CREATE INDEX IX_OtaSettlementRecords_Booking ON dbo.OtaSettlementRecords (BookingId);
    CREATE INDEX IX_OtaSettlementRecords_Status ON dbo.OtaSettlementRecords (HotelId, SettlementStatus, SettlementDate);
    CREATE UNIQUE INDEX UX_OtaSettlementRecords_External ON dbo.OtaSettlementRecords (OtaConnectionId, ExternalReservationId);
END;
GO

IF OBJECT_ID('dbo.OtaInvoiceUploadRecords', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaInvoiceUploadRecords
    (
        OtaInvoiceUploadRecordId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaInvoiceUploadRecords_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        OtaChannelId INT NOT NULL,
        OtaBookingBrandId INT NULL,
        BookingId UNIQUEIDENTIFIER NOT NULL,
        InvoiceId UNIQUEIDENTIFIER NULL,
        ExternalReservationId NVARCHAR(150) NOT NULL,
        UploadStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaInvoiceUploadRecords_Status DEFAULT 'Pending',
        UploadedOnUtc DATETIME2(7) NULL,
        UploadedBy UNIQUEIDENTIFIER NULL,
        ProviderReferenceNumber NVARCHAR(150) NULL,
        ErrorMessage NVARCHAR(2000) NULL,
        RawRequestJson NVARCHAR(MAX) NULL,
        RawResponseJson NVARCHAR(MAX) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaInvoiceUploadRecords_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaInvoiceUploadRecords PRIMARY KEY CLUSTERED (OtaInvoiceUploadRecordId),
        CONSTRAINT FK_OtaInvoiceUploadRecords_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_OtaInvoiceUploadRecords_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT FK_OtaInvoiceUploadRecords_Channels FOREIGN KEY (OtaChannelId) REFERENCES dbo.OtaChannels (OtaChannelId),
        CONSTRAINT FK_OtaInvoiceUploadRecords_Brands FOREIGN KEY (OtaBookingBrandId) REFERENCES dbo.OtaBookingBrands (OtaBookingBrandId),
        CONSTRAINT CK_OtaInvoiceUploadRecords_Status CHECK (UploadStatus IN ('Pending', 'Uploaded', 'Failed', 'Rejected', 'NotRequired', 'Manual'))
    );

    CREATE INDEX IX_OtaInvoiceUploadRecords_Status ON dbo.OtaInvoiceUploadRecords (HotelId, UploadStatus, CreatedOnUtc);
    CREATE UNIQUE INDEX UX_OtaInvoiceUploadRecords_Booking ON dbo.OtaInvoiceUploadRecords (BookingId, ExternalReservationId);
END;
GO

IF OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL
BEGIN
    MERGE dbo.Permissions AS target
    USING (VALUES
        ('ota.go-mmt.connection.manage', 'Manage Go-MMT connection settings', 'Manage Go-MMT hotel, brand, credential-reference, and mode settings', 1701),
        ('ota.go-mmt.token.validate', 'Validate Go-MMT access token references', 'Validate Go-MMT access-token references without exposing token values', 1702),
        ('ota.go-mmt.product.view', 'Fetch Go-MMT room rate package candidates', 'View Go-MMT product, package, and mapping candidates', 1703),
        ('ota.go-mmt.booking.pull', 'Pull Go-MMT bookings', 'Run Go-MMT booking pull and import fallback operations', 1704),
        ('ota.go-mmt.payment.pull', 'Pull Go-MMT payment status', 'Run Go-MMT payment status pull operations', 1705),
        ('ota.go-mmt.settlement.manage', 'Manage Go-MMT settlements', 'Review and reconcile Go-MMT settlement records', 1706),
        ('ota.go-mmt.invoice.manage', 'Manage Go-MMT GST invoice uploads', 'Manage Go-MMT GST invoice tracking and upload retries', 1707),
        ('ota.go-mmt.health.view', 'View Go-MMT health', 'View Go-MMT operational health and dashboard metrics', 1708),
        ('ota.go-mmt.raw-payload.view', 'View Go-MMT raw payloads', 'View Go-MMT webhook, payment, settlement, and invoice raw payloads', 1709)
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
        ('GoMmtBookingPullJob', 'Go-MMT Booking Pull', 'Pulls approved Go-MMT booking updates and routes unsupported live traffic to provider-waiting status.', '*/5 * * * *'),
        ('GoMmtPaymentStatusSyncJob', 'Go-MMT Payment Status Sync', 'Pulls approved Go-MMT payment status updates and settlement metadata.', '*/15 * * * *'),
        ('GoMmtSettlementSyncJob', 'Go-MMT Settlement Sync', 'Refreshes Go-MMT settlement records for accounts reconciliation.', '0 * * * *'),
        ('GoMmtInvoiceUploadRetryJob', 'Go-MMT Invoice Upload Retry', 'Retries pending or failed Go-MMT GST invoice upload records.', '*/30 * * * *'),
        ('GoMmtReconciliationJob', 'Go-MMT Operational Reconciliation', 'Queues Go-MMT operational reconciliation runs for ARI, import, settlement, and invoice mismatches.', '0 2 * * *')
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
