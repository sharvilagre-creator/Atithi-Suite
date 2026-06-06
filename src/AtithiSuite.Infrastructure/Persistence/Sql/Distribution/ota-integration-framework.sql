SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.OtaChannels', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaChannels
    (
        OtaChannelId INT IDENTITY(1,1) NOT NULL,
        ChannelCode NVARCHAR(50) NOT NULL,
        ChannelName NVARCHAR(150) NOT NULL,
        ProviderType NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaChannels_ProviderType DEFAULT ('OTA'),
        SupportsAriSync BIT NOT NULL CONSTRAINT DF_OtaChannels_SupportsAriSync DEFAULT (0),
        SupportsReservationImport BIT NOT NULL CONSTRAINT DF_OtaChannels_SupportsReservationImport DEFAULT (0),
        SupportsWebhook BIT NOT NULL CONSTRAINT DF_OtaChannels_SupportsWebhook DEFAULT (0),
        SupportsContentSync BIT NOT NULL CONSTRAINT DF_OtaChannels_SupportsContentSync DEFAULT (0),
        CertificationStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaChannels_CertificationStatus DEFAULT ('Planned'),
        DisplayOrder INT NOT NULL CONSTRAINT DF_OtaChannels_DisplayOrder DEFAULT (0),
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_OtaChannels_Status DEFAULT ('Active'),
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaChannels_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        UpdatedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_OtaChannels PRIMARY KEY CLUSTERED (OtaChannelId),
        CONSTRAINT UX_OtaChannels_Code UNIQUE (ChannelCode),
        CONSTRAINT CK_OtaChannels_Status CHECK (Status IN ('Active','Inactive')),
        CONSTRAINT CK_OtaChannels_CertificationStatus CHECK (CertificationStatus IN ('Planned','Sandbox','Pilot','Certified','Disabled'))
    );
END;
GO

IF OBJECT_ID('dbo.OtaHotelConnections', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaHotelConnections
    (
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaHotelConnections_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaChannelId INT NOT NULL,
        ExternalHotelCode NVARCHAR(100) NOT NULL,
        Environment NVARCHAR(20) NOT NULL CONSTRAINT DF_OtaHotelConnections_Environment DEFAULT ('Sandbox'),
        ConnectionName NVARCHAR(150) NOT NULL,
        CredentialReference NVARCHAR(300) NULL,
        WebhookSecretReference NVARCHAR(300) NULL,
        CertificateReference NVARCHAR(300) NULL,
        AutoConfirmOtaBookings BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_AutoConfirm DEFAULT (1),
        AutoApplyOtaModifications BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_AutoModify DEFAULT (0),
        AutoCancelOnOtaCancellation BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_AutoCancel DEFAULT (1),
        IsAriSyncEnabled BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_AriEnabled DEFAULT (0),
        IsReservationImportEnabled BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_ImportEnabled DEFAULT (0),
        RetryMaxAttempts INT NOT NULL CONSTRAINT DF_OtaHotelConnections_RetryMax DEFAULT (3),
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_OtaHotelConnections_Status DEFAULT ('Draft'),
        LastSuccessfulSyncOnUtc DATETIME2(7) NULL,
        LastSuccessfulImportOnUtc DATETIME2(7) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaHotelConnections_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_OtaHotelConnections PRIMARY KEY CLUSTERED (OtaConnectionId),
        CONSTRAINT FK_OtaHotelConnections_Channels FOREIGN KEY (OtaChannelId) REFERENCES dbo.OtaChannels (OtaChannelId),
        CONSTRAINT CK_OtaHotelConnections_Environment CHECK (Environment IN ('Sandbox','Production')),
        CONSTRAINT CK_OtaHotelConnections_Status CHECK (Status IN ('Draft','Testing','Active','Paused','Disabled','Failed')),
        CONSTRAINT CK_OtaHotelConnections_RetryMax CHECK (RetryMaxAttempts BETWEEN 1 AND 10)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_OtaHotelConnections_Hotel_Channel_Code_Environment' AND object_id = OBJECT_ID('dbo.OtaHotelConnections'))
BEGIN
    CREATE UNIQUE INDEX UX_OtaHotelConnections_Hotel_Channel_Code_Environment
    ON dbo.OtaHotelConnections (HotelId, OtaChannelId, ExternalHotelCode, Environment);
END;
GO

IF OBJECT_ID('dbo.OtaRoomTypeMappings', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaRoomTypeMappings
    (
        OtaRoomTypeMappingId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaRoomTypeMappings_Id DEFAULT NEWSEQUENTIALID(),
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        ExternalRoomTypeCode NVARCHAR(150) NOT NULL,
        ExternalRoomTypeName NVARCHAR(250) NULL,
        RoomTypeId UNIQUEIDENTIFIER NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_OtaRoomTypeMappings_IsActive DEFAULT (1),
        LastVerifiedOnUtc DATETIME2(7) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaRoomTypeMappings_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_OtaRoomTypeMappings PRIMARY KEY CLUSTERED (OtaRoomTypeMappingId),
        CONSTRAINT FK_OtaRoomTypeMappings_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_OtaRoomTypeMappings_Connection_External_Active' AND object_id = OBJECT_ID('dbo.OtaRoomTypeMappings'))
BEGIN
    CREATE UNIQUE INDEX UX_OtaRoomTypeMappings_Connection_External_Active
    ON dbo.OtaRoomTypeMappings (OtaConnectionId, ExternalRoomTypeCode)
    WHERE IsActive = 1;
END;
GO

IF OBJECT_ID('dbo.OtaRatePlanMappings', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaRatePlanMappings
    (
        OtaRatePlanMappingId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaRatePlanMappings_Id DEFAULT NEWSEQUENTIALID(),
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        OtaRoomTypeMappingId UNIQUEIDENTIFIER NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        ExternalRoomTypeCode NVARCHAR(150) NULL,
        ExternalRatePlanCode NVARCHAR(150) NOT NULL,
        ExternalRatePlanName NVARCHAR(250) NULL,
        RatePlanId UNIQUEIDENTIFIER NOT NULL,
        OccupancyCode NVARCHAR(50) NULL,
        PricingMode NVARCHAR(40) NOT NULL CONSTRAINT DF_OtaRatePlanMappings_PricingMode DEFAULT ('SellRate'),
        IsActive BIT NOT NULL CONSTRAINT DF_OtaRatePlanMappings_IsActive DEFAULT (1),
        LastVerifiedOnUtc DATETIME2(7) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaRatePlanMappings_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_OtaRatePlanMappings PRIMARY KEY CLUSTERED (OtaRatePlanMappingId),
        CONSTRAINT FK_OtaRatePlanMappings_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT FK_OtaRatePlanMappings_RoomMappings FOREIGN KEY (OtaRoomTypeMappingId) REFERENCES dbo.OtaRoomTypeMappings (OtaRoomTypeMappingId),
        CONSTRAINT CK_OtaRatePlanMappings_PricingMode CHECK (PricingMode IN ('SellRate','NetRate','LowestAvailableRate','Unknown'))
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_OtaRatePlanMappings_Connection_Room_Rate_Active' AND object_id = OBJECT_ID('dbo.OtaRatePlanMappings'))
BEGIN
    CREATE UNIQUE INDEX UX_OtaRatePlanMappings_Connection_Room_Rate_Active
    ON dbo.OtaRatePlanMappings (OtaConnectionId, ExternalRoomTypeCode, ExternalRatePlanCode)
    WHERE IsActive = 1;
END;
GO

IF OBJECT_ID('dbo.OtaSyncQueue', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaSyncQueue
    (
        OtaSyncQueueId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaSyncQueue_Id DEFAULT NEWSEQUENTIALID(),
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaChannelId INT NOT NULL,
        SyncType NVARCHAR(30) NOT NULL,
        RoomTypeId UNIQUEIDENTIFIER NULL,
        RatePlanId UNIQUEIDENTIFIER NULL,
        FromDate DATE NULL,
        ToDate DATE NULL,
        PayloadHash NVARCHAR(128) NOT NULL,
        Priority INT NOT NULL CONSTRAINT DF_OtaSyncQueue_Priority DEFAULT (100),
        QueueStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_OtaSyncQueue_Status DEFAULT ('Pending'),
        AttemptCount INT NOT NULL CONSTRAINT DF_OtaSyncQueue_AttemptCount DEFAULT (0),
        MaxAttempts INT NOT NULL CONSTRAINT DF_OtaSyncQueue_MaxAttempts DEFAULT (3),
        ScheduledOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaSyncQueue_ScheduledOnUtc DEFAULT SYSUTCDATETIME(),
        ProcessingStartedOnUtc DATETIME2(7) NULL,
        CompletedOnUtc DATETIME2(7) NULL,
        LastErrorCode NVARCHAR(100) NULL,
        LastErrorMessage NVARCHAR(1000) NULL,
        RelatedEntityType NVARCHAR(80) NULL,
        RelatedEntityId UNIQUEIDENTIFIER NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaSyncQueue_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_OtaSyncQueue PRIMARY KEY CLUSTERED (OtaSyncQueueId),
        CONSTRAINT FK_OtaSyncQueue_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT FK_OtaSyncQueue_Channels FOREIGN KEY (OtaChannelId) REFERENCES dbo.OtaChannels (OtaChannelId),
        CONSTRAINT CK_OtaSyncQueue_SyncType CHECK (SyncType IN ('Availability','Rate','Restriction','FullAri','Content')),
        CONSTRAINT CK_OtaSyncQueue_Status CHECK (QueueStatus IN ('Pending','Processing','Success','PartialSuccess','Failed','Cancelled','Skipped'))
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_OtaSyncQueue_PendingEquivalent' AND object_id = OBJECT_ID('dbo.OtaSyncQueue'))
BEGIN
    CREATE UNIQUE INDEX UX_OtaSyncQueue_PendingEquivalent
    ON dbo.OtaSyncQueue (OtaConnectionId, SyncType, RoomTypeId, RatePlanId, FromDate, ToDate, PayloadHash)
    WHERE QueueStatus IN ('Pending','Processing');
END;
GO

IF OBJECT_ID('dbo.OtaSyncLogs', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaSyncLogs
    (
        OtaSyncLogId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaSyncLogs_Id DEFAULT NEWSEQUENTIALID(),
        OtaSyncQueueId UNIQUEIDENTIFIER NULL,
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaChannelId INT NOT NULL,
        AttemptNumber INT NOT NULL,
        RequestPayload NVARCHAR(MAX) NULL,
        ResponsePayload NVARCHAR(MAX) NULL,
        HttpStatusCode INT NULL,
        ProviderErrorCode NVARCHAR(100) NULL,
        ProviderErrorMessage NVARCHAR(1000) NULL,
        SyncStatus NVARCHAR(30) NOT NULL,
        StartedOnUtc DATETIME2(7) NOT NULL,
        CompletedOnUtc DATETIME2(7) NULL,
        DurationMs INT NULL,
        CorrelationId NVARCHAR(100) NULL,
        CONSTRAINT PK_OtaSyncLogs PRIMARY KEY CLUSTERED (OtaSyncLogId),
        CONSTRAINT FK_OtaSyncLogs_Queue FOREIGN KEY (OtaSyncQueueId) REFERENCES dbo.OtaSyncQueue (OtaSyncQueueId),
        CONSTRAINT CK_OtaSyncLogs_Status CHECK (SyncStatus IN ('Success','Failed','PartialSuccess','TimedOut','Skipped'))
    );
END;
GO

IF OBJECT_ID('dbo.OtaWebhookEvents', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaWebhookEvents
    (
        OtaWebhookEventId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaWebhookEvents_Id DEFAULT NEWSEQUENTIALID(),
        OtaConnectionId UNIQUEIDENTIFIER NULL,
        OtaChannelId INT NOT NULL,
        HotelId UNIQUEIDENTIFIER NULL,
        EventId NVARCHAR(150) NULL,
        EventType NVARCHAR(80) NOT NULL,
        ExternalReservationId NVARCHAR(150) NULL,
        RawPayload NVARCHAR(MAX) NOT NULL,
        HeadersJson NVARCHAR(MAX) NULL,
        SignatureHeader NVARCHAR(500) NULL,
        IsSignatureVerified BIT NOT NULL CONSTRAINT DF_OtaWebhookEvents_SignatureVerified DEFAULT (0),
        ProcessingStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaWebhookEvents_Status DEFAULT ('Received'),
        ReceivedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaWebhookEvents_ReceivedOnUtc DEFAULT SYSUTCDATETIME(),
        ProcessedOnUtc DATETIME2(7) NULL,
        ErrorCode NVARCHAR(100) NULL,
        ErrorMessage NVARCHAR(1000) NULL,
        PayloadHash NVARCHAR(128) NULL,
        CorrelationId NVARCHAR(100) NULL,
        CONSTRAINT PK_OtaWebhookEvents PRIMARY KEY CLUSTERED (OtaWebhookEventId),
        CONSTRAINT FK_OtaWebhookEvents_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT FK_OtaWebhookEvents_Channels FOREIGN KEY (OtaChannelId) REFERENCES dbo.OtaChannels (OtaChannelId),
        CONSTRAINT CK_OtaWebhookEvents_Status CHECK (ProcessingStatus IN ('Received','Parsed','Processed','Duplicate','Failed','NeedsReview','Ignored'))
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_OtaWebhookEvents_Channel_EventId' AND object_id = OBJECT_ID('dbo.OtaWebhookEvents'))
BEGIN
    CREATE UNIQUE INDEX UX_OtaWebhookEvents_Channel_EventId
    ON dbo.OtaWebhookEvents (OtaChannelId, EventId)
    WHERE EventId IS NOT NULL;
END;
GO

IF OBJECT_ID('dbo.OtaReservationImports', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaReservationImports
    (
        OtaReservationImportId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaReservationImports_Id DEFAULT NEWSEQUENTIALID(),
        OtaWebhookEventId UNIQUEIDENTIFIER NULL,
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaChannelId INT NOT NULL,
        ReservationAction NVARCHAR(20) NOT NULL,
        ExternalReservationId NVARCHAR(150) NOT NULL,
        ExternalReservationCode NVARCHAR(150) NULL,
        ExternalRoomTypeCode NVARCHAR(150) NULL,
        ExternalRatePlanCode NVARCHAR(150) NULL,
        CheckInDate DATE NULL,
        CheckoutDate DATE NULL,
        GuestName NVARCHAR(250) NULL,
        GuestEmail NVARCHAR(250) NULL,
        GuestMobile NVARCHAR(50) NULL,
        Adults INT NULL,
        Children INT NULL,
        TotalAmount DECIMAL(18,2) NULL,
        CommissionAmount DECIMAL(18,2) NULL,
        CurrencyCode NVARCHAR(3) NOT NULL CONSTRAINT DF_OtaReservationImports_Currency DEFAULT ('INR'),
        PaymentCollectType NVARCHAR(50) NULL,
        ImportStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaReservationImports_Status DEFAULT ('Received'),
        NeedsReviewReason NVARCHAR(500) NULL,
        LinkedBookingId UNIQUEIDENTIFIER NULL,
        ProcessedOnUtc DATETIME2(7) NULL,
        RawPayloadJson NVARCHAR(MAX) NULL,
        NormalizedPayloadJson NVARCHAR(MAX) NULL,
        ErrorMessage NVARCHAR(1000) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaReservationImports_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_OtaReservationImports PRIMARY KEY CLUSTERED (OtaReservationImportId),
        CONSTRAINT FK_OtaReservationImports_WebhookEvents FOREIGN KEY (OtaWebhookEventId) REFERENCES dbo.OtaWebhookEvents (OtaWebhookEventId),
        CONSTRAINT FK_OtaReservationImports_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT FK_OtaReservationImports_Channels FOREIGN KEY (OtaChannelId) REFERENCES dbo.OtaChannels (OtaChannelId),
        CONSTRAINT CK_OtaReservationImports_Action CHECK (ReservationAction IN ('Create','Modify','Cancel')),
        CONSTRAINT CK_OtaReservationImports_Status CHECK (ImportStatus IN ('Received','Processing','Processed','Duplicate','NeedsReview','Failed','Ignored'))
    );
END;
GO

IF EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = 'UX_OtaReservationImports_ExternalReservation_Action'
      AND object_id = OBJECT_ID('dbo.OtaReservationImports')
      AND (has_filter = 0 OR filter_definition NOT LIKE '%ReservationAction%Modify%')
)
BEGIN
    DROP INDEX UX_OtaReservationImports_ExternalReservation_Action ON dbo.OtaReservationImports;
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_OtaReservationImports_ExternalReservation_Action' AND object_id = OBJECT_ID('dbo.OtaReservationImports'))
BEGIN
    CREATE UNIQUE INDEX UX_OtaReservationImports_ExternalReservation_Action
    ON dbo.OtaReservationImports (OtaConnectionId, ExternalReservationId, ReservationAction)
    WHERE ReservationAction <> 'Modify';
END;
GO

IF OBJECT_ID('dbo.OtaBookingReferences', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaBookingReferences
    (
        OtaBookingReferenceId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaBookingReferences_Id DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        OtaChannelId INT NOT NULL,
        ExternalReservationId NVARCHAR(150) NOT NULL,
        ExternalReservationCode NVARCHAR(150) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaBookingReferences_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaBookingReferences PRIMARY KEY CLUSTERED (OtaBookingReferenceId),
        CONSTRAINT FK_OtaBookingReferences_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT FK_OtaBookingReferences_Channels FOREIGN KEY (OtaChannelId) REFERENCES dbo.OtaChannels (OtaChannelId)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_OtaBookingReferences_External' AND object_id = OBJECT_ID('dbo.OtaBookingReferences'))
BEGIN
    CREATE UNIQUE INDEX UX_OtaBookingReferences_External
    ON dbo.OtaBookingReferences (OtaConnectionId, ExternalReservationId);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_OtaBookingReferences_Booking' AND object_id = OBJECT_ID('dbo.OtaBookingReferences'))
BEGIN
    CREATE UNIQUE INDEX UX_OtaBookingReferences_Booking
    ON dbo.OtaBookingReferences (BookingId);
END;
GO

IF OBJECT_ID('dbo.OtaErrorLogs', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaErrorLogs
    (
        OtaErrorLogId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaErrorLogs_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NULL,
        OtaConnectionId UNIQUEIDENTIFIER NULL,
        OtaChannelId INT NULL,
        ErrorSource NVARCHAR(50) NOT NULL,
        Severity NVARCHAR(20) NOT NULL CONSTRAINT DF_OtaErrorLogs_Severity DEFAULT ('Error'),
        ErrorCode NVARCHAR(100) NULL,
        ErrorMessage NVARCHAR(1000) NOT NULL,
        RelatedEntityType NVARCHAR(80) NULL,
        RelatedEntityId UNIQUEIDENTIFIER NULL,
        IsResolved BIT NOT NULL CONSTRAINT DF_OtaErrorLogs_IsResolved DEFAULT (0),
        ResolvedBy UNIQUEIDENTIFIER NULL,
        ResolvedOnUtc DATETIME2(7) NULL,
        ResolutionNote NVARCHAR(1000) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaErrorLogs_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaErrorLogs PRIMARY KEY CLUSTERED (OtaErrorLogId),
        CONSTRAINT CK_OtaErrorLogs_Source CHECK (ErrorSource IN ('Connection','Mapping','Sync','Webhook','Import','Cancellation','Modification','Reconciliation','Unknown')),
        CONSTRAINT CK_OtaErrorLogs_Severity CHECK (Severity IN ('Info','Warning','Error','Critical'))
    );
END;
GO

IF OBJECT_ID('dbo.OtaNeedsReviewItems', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaNeedsReviewItems
    (
        NeedsReviewItemId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaNeedsReviewItems_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        OtaReservationImportId UNIQUEIDENTIFIER NOT NULL,
        ReviewReason NVARCHAR(500) NOT NULL,
        SuggestedAction NVARCHAR(100) NULL,
        ReviewStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaNeedsReviewItems_Status DEFAULT ('Open'),
        AssignedToUserId UNIQUEIDENTIFIER NULL,
        ResolutionAction NVARCHAR(50) NULL,
        ResolutionNote NVARCHAR(1000) NULL,
        ResolvedBy UNIQUEIDENTIFIER NULL,
        ResolvedOnUtc DATETIME2(7) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaNeedsReviewItems_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaNeedsReviewItems PRIMARY KEY CLUSTERED (NeedsReviewItemId),
        CONSTRAINT FK_OtaNeedsReviewItems_Imports FOREIGN KEY (OtaReservationImportId) REFERENCES dbo.OtaReservationImports (OtaReservationImportId),
        CONSTRAINT CK_OtaNeedsReviewItems_Status CHECK (ReviewStatus IN ('Open','InProgress','Resolved','Ignored')),
        CONSTRAINT CK_OtaNeedsReviewItems_Resolution CHECK (ResolutionAction IS NULL OR ResolutionAction IN ('MapAndRetry','Retry','LinkBooking','CreateManualBooking','Ignore','MarkResolved'))
    );
END;
GO

IF OBJECT_ID('dbo.OtaReconciliationRuns', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaReconciliationRuns
    (
        OtaReconciliationRunId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaReconciliationRuns_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        RunType NVARCHAR(40) NOT NULL,
        FromDate DATE NULL,
        ToDate DATE NULL,
        RunStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaReconciliationRuns_Status DEFAULT ('Queued'),
        StartedOnUtc DATETIME2(7) NULL,
        CompletedOnUtc DATETIME2(7) NULL,
        SummaryJson NVARCHAR(MAX) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaReconciliationRuns_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaReconciliationRuns PRIMARY KEY CLUSTERED (OtaReconciliationRunId),
        CONSTRAINT FK_OtaReconciliationRuns_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId)
    );
END;
GO

MERGE dbo.OtaChannels AS target
USING (VALUES
    (N'BOOKING_COM', N'Booking.com', 1, 1, 1, 0, N'Pilot', 10, N'Active'),
    (N'EXPEDIA', N'Expedia', 1, 1, 1, 0, N'Planned', 20, N'Inactive'),
    (N'AGODA', N'Agoda', 1, 1, 1, 0, N'Planned', 30, N'Inactive'),
    (N'MAKEMYTRIP', N'MakeMyTrip / Goibibo', 1, 1, 1, 0, N'Planned', 40, N'Inactive')
) AS source (ChannelCode, ChannelName, SupportsAriSync, SupportsReservationImport, SupportsWebhook, SupportsContentSync, CertificationStatus, DisplayOrder, Status)
ON target.ChannelCode = source.ChannelCode
WHEN MATCHED THEN
    UPDATE SET ChannelName = source.ChannelName,
               SupportsAriSync = source.SupportsAriSync,
               SupportsReservationImport = source.SupportsReservationImport,
               SupportsWebhook = source.SupportsWebhook,
               SupportsContentSync = source.SupportsContentSync,
               CertificationStatus = source.CertificationStatus,
               DisplayOrder = source.DisplayOrder,
               Status = source.Status,
               UpdatedOnUtc = SYSUTCDATETIME()
WHEN NOT MATCHED THEN
    INSERT (ChannelCode, ChannelName, SupportsAriSync, SupportsReservationImport, SupportsWebhook, SupportsContentSync, CertificationStatus, DisplayOrder, Status)
    VALUES (source.ChannelCode, source.ChannelName, source.SupportsAriSync, source.SupportsReservationImport, source.SupportsWebhook, source.SupportsContentSync, source.CertificationStatus, source.DisplayOrder, source.Status);
GO

IF OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL
BEGIN
    MERGE dbo.Permissions AS target
    USING (VALUES
        (N'ota.connection.view', N'View OTA connections', N'Distribution', N'View OTA hotel connections and credential references.', 1601),
        (N'ota.connection.manage', N'Manage OTA connections', N'Distribution', N'Create, update, test, pause, and disable OTA hotel connections.', 1602),
        (N'ota.mapping.view', N'View OTA mappings', N'Distribution', N'View OTA room type and rate plan mappings.', 1603),
        (N'ota.mapping.manage', N'Manage OTA mappings', N'Distribution', N'Create and update OTA room type and rate plan mappings.', 1604),
        (N'ota.sync.view', N'View OTA sync queue and logs', N'Distribution', N'View OTA ARI sync queue items, retries, and provider logs.', 1605),
        (N'ota.sync.manage', N'Manage OTA sync', N'Distribution', N'Queue manual ARI sync and retry failed OTA sync items.', 1606),
        (N'ota.import.view', N'View OTA reservation imports', N'Distribution', N'View OTA reservation imports, duplicates, and NeedsReview items.', 1607),
        (N'ota.import.manage', N'Manage OTA reservation imports', N'Distribution', N'Retry, resolve, ignore, or link OTA reservation imports.', 1608),
        (N'ota.error.view', N'View OTA Error Center', N'Distribution', N'View OTA dashboard, Error Center, and reconciliation runs.', 1609),
        (N'ota.error.manage', N'Manage OTA Error Center', N'Distribution', N'Resolve OTA errors and create reconciliation runs.', 1610),
        (N'ota.raw-payload.view', N'View OTA raw payloads', N'Distribution', N'View permission-gated raw OTA webhook and provider payloads.', 1611)
    ) AS source (PermissionCode, PermissionName, ModuleName, Description, DisplayOrder)
    ON target.PermissionCode = source.PermissionCode
    WHEN MATCHED THEN
        UPDATE SET PermissionName = source.PermissionName,
                   ModuleName = source.ModuleName,
                   Description = source.Description,
                   DisplayOrder = source.DisplayOrder,
                   Status = N'Active'
    WHEN NOT MATCHED THEN
        INSERT (PermissionCode, PermissionName, ModuleName, Description, DisplayOrder, Status)
        VALUES (source.PermissionCode, source.PermissionName, source.ModuleName, source.Description, source.DisplayOrder, N'Active');
END;
GO

IF OBJECT_ID('dbo.RolePermissions', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.Roles', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL
BEGIN
    DECLARE @OtaRolePermissions TABLE (RoleCode NVARCHAR(50), PermissionCode NVARCHAR(100));

    INSERT INTO @OtaRolePermissions (RoleCode, PermissionCode)
    VALUES
        (N'SUPER_ADMIN', N'ota.connection.view'),
        (N'SUPER_ADMIN', N'ota.connection.manage'),
        (N'SUPER_ADMIN', N'ota.mapping.view'),
        (N'SUPER_ADMIN', N'ota.mapping.manage'),
        (N'SUPER_ADMIN', N'ota.sync.view'),
        (N'SUPER_ADMIN', N'ota.sync.manage'),
        (N'SUPER_ADMIN', N'ota.import.view'),
        (N'SUPER_ADMIN', N'ota.import.manage'),
        (N'SUPER_ADMIN', N'ota.error.view'),
        (N'SUPER_ADMIN', N'ota.error.manage'),
        (N'SUPER_ADMIN', N'ota.raw-payload.view'),
        (N'OWNER', N'ota.connection.view'),
        (N'OWNER', N'ota.connection.manage'),
        (N'OWNER', N'ota.mapping.view'),
        (N'OWNER', N'ota.mapping.manage'),
        (N'OWNER', N'ota.sync.view'),
        (N'OWNER', N'ota.sync.manage'),
        (N'OWNER', N'ota.import.view'),
        (N'OWNER', N'ota.import.manage'),
        (N'OWNER', N'ota.error.view'),
        (N'OWNER', N'ota.error.manage'),
        (N'HOTEL_ADMIN', N'ota.connection.view'),
        (N'HOTEL_ADMIN', N'ota.connection.manage'),
        (N'HOTEL_ADMIN', N'ota.mapping.view'),
        (N'HOTEL_ADMIN', N'ota.mapping.manage'),
        (N'HOTEL_ADMIN', N'ota.sync.view'),
        (N'HOTEL_ADMIN', N'ota.sync.manage'),
        (N'HOTEL_ADMIN', N'ota.import.view'),
        (N'HOTEL_ADMIN', N'ota.import.manage'),
        (N'HOTEL_ADMIN', N'ota.error.view'),
        (N'HOTEL_ADMIN', N'ota.error.manage'),
        (N'GENERAL_MANAGER', N'ota.connection.view'),
        (N'GENERAL_MANAGER', N'ota.mapping.view'),
        (N'GENERAL_MANAGER', N'ota.sync.view'),
        (N'GENERAL_MANAGER', N'ota.sync.manage'),
        (N'GENERAL_MANAGER', N'ota.import.view'),
        (N'GENERAL_MANAGER', N'ota.import.manage'),
        (N'GENERAL_MANAGER', N'ota.error.view'),
        (N'GENERAL_MANAGER', N'ota.error.manage'),
        (N'RESERVATION_STAFF', N'ota.import.view'),
        (N'RESERVATION_STAFF', N'ota.import.manage'),
        (N'RESERVATION_STAFF', N'ota.error.view'),
        (N'FRONT_DESK', N'ota.import.view');

    INSERT INTO dbo.RolePermissions (RoleId, PermissionId, CanAccess, CreatedOnUtc)
    SELECT r.RoleId, p.PermissionId, 1, SYSUTCDATETIME()
    FROM @OtaRolePermissions seed
    JOIN dbo.Roles r ON r.RoleCode = seed.RoleCode
    JOIN dbo.Permissions p ON p.PermissionCode = seed.PermissionCode
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.RolePermissions rp
        WHERE rp.RoleId = r.RoleId
          AND rp.PermissionId = p.PermissionId
    );

    UPDATE rp
       SET CanAccess = 1
    FROM dbo.RolePermissions rp
    JOIN dbo.Roles r ON r.RoleId = rp.RoleId
    JOIN dbo.Permissions p ON p.PermissionId = rp.PermissionId
    JOIN @OtaRolePermissions seed ON seed.RoleCode = r.RoleCode AND seed.PermissionCode = p.PermissionCode
    WHERE rp.CanAccess = 0;
END;
GO

IF OBJECT_ID('dbo.Menus', 'U') IS NOT NULL
BEGIN
    DECLARE @OtaMenuSeed TABLE
    (
        MenuCode NVARCHAR(100) NOT NULL,
        ParentMenuCode NVARCHAR(100) NULL,
        MenuName NVARCHAR(150) NOT NULL,
        RoutePath NVARCHAR(250) NULL,
        Icon NVARCHAR(100) NULL,
        ModuleName NVARCHAR(100) NOT NULL,
        DisplayOrder INT NOT NULL
    );

    INSERT INTO @OtaMenuSeed (MenuCode, ParentMenuCode, MenuName, RoutePath, Icon, ModuleName, DisplayOrder)
    VALUES
        (N'ADMIN_DISTRIBUTION', NULL, N'Distribution', NULL, N'master-channel', N'AdminNavigation', 9),
        (N'ADMIN_OTA_DASHBOARD', N'ADMIN_DISTRIBUTION', N'OTA Dashboard', N'/admin/distribution/ota-dashboard', N'submenu-ota-dashboard', N'AdminNavigation', 1),
        (N'ADMIN_OTA_CONNECTIONS', N'ADMIN_DISTRIBUTION', N'OTA Connections', N'/admin/distribution/ota-connections', N'submenu-ota-connections', N'AdminNavigation', 2),
        (N'ADMIN_OTA_MAPPINGS', N'ADMIN_DISTRIBUTION', N'OTA Mappings', N'/admin/distribution/ota-mappings', N'submenu-ota-mappings', N'AdminNavigation', 3),
        (N'ADMIN_OTA_SYNC', N'ADMIN_DISTRIBUTION', N'ARI Sync', N'/admin/distribution/ota-sync', N'submenu-ota-sync', N'AdminNavigation', 4),
        (N'ADMIN_OTA_IMPORTS', N'ADMIN_DISTRIBUTION', N'OTA Imports', N'/admin/distribution/ota-imports', N'submenu-ota-imports', N'AdminNavigation', 5),
        (N'ADMIN_OTA_ERROR_CENTER', N'ADMIN_DISTRIBUTION', N'Error Center', N'/admin/distribution/ota-error-center', N'submenu-ota-error-center', N'AdminNavigation', 6),
        (N'OWNER_DISTRIBUTION', NULL, N'Distribution', NULL, N'master-channel', N'OwnerNavigation', 5),
        (N'OWNER_OTA_DASHBOARD', N'OWNER_DISTRIBUTION', N'OTA Dashboard', N'/owner/distribution/ota-dashboard', N'submenu-ota-dashboard', N'OwnerNavigation', 1),
        (N'OWNER_OTA_CONNECTIONS', N'OWNER_DISTRIBUTION', N'OTA Connections', N'/owner/distribution/ota-connections', N'submenu-ota-connections', N'OwnerNavigation', 2),
        (N'OWNER_OTA_MAPPINGS', N'OWNER_DISTRIBUTION', N'OTA Mappings', N'/owner/distribution/ota-mappings', N'submenu-ota-mappings', N'OwnerNavigation', 3),
        (N'OWNER_OTA_SYNC', N'OWNER_DISTRIBUTION', N'ARI Sync', N'/owner/distribution/ota-sync', N'submenu-ota-sync', N'OwnerNavigation', 4),
        (N'OWNER_OTA_IMPORTS', N'OWNER_DISTRIBUTION', N'OTA Imports', N'/owner/distribution/ota-imports', N'submenu-ota-imports', N'OwnerNavigation', 5),
        (N'OWNER_OTA_ERROR_CENTER', N'OWNER_DISTRIBUTION', N'Error Center', N'/owner/distribution/ota-error-center', N'submenu-ota-error-center', N'OwnerNavigation', 6);

    MERGE dbo.Menus AS target
    USING (SELECT * FROM @OtaMenuSeed WHERE ParentMenuCode IS NULL) AS source
    ON target.MenuCode = source.MenuCode
    WHEN MATCHED THEN
        UPDATE SET MenuName = source.MenuName,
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
        FROM @OtaMenuSeed seed
        JOIN dbo.Menus parent ON parent.MenuCode = seed.ParentMenuCode
        WHERE seed.ParentMenuCode IS NOT NULL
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
        DECLARE @OtaMenuPermissionSeed TABLE (MenuCode NVARCHAR(100) NOT NULL, PermissionCode NVARCHAR(100) NOT NULL);

        INSERT INTO @OtaMenuPermissionSeed (MenuCode, PermissionCode)
        VALUES
            (N'ADMIN_OTA_DASHBOARD', N'ota.error.view'),
            (N'ADMIN_OTA_CONNECTIONS', N'ota.connection.view'),
            (N'ADMIN_OTA_MAPPINGS', N'ota.mapping.view'),
            (N'ADMIN_OTA_SYNC', N'ota.sync.view'),
            (N'ADMIN_OTA_IMPORTS', N'ota.import.view'),
            (N'ADMIN_OTA_ERROR_CENTER', N'ota.error.view'),
            (N'OWNER_OTA_DASHBOARD', N'ota.error.view'),
            (N'OWNER_OTA_CONNECTIONS', N'ota.connection.view'),
            (N'OWNER_OTA_MAPPINGS', N'ota.mapping.view'),
            (N'OWNER_OTA_SYNC', N'ota.sync.view'),
            (N'OWNER_OTA_IMPORTS', N'ota.import.view'),
            (N'OWNER_OTA_ERROR_CENTER', N'ota.error.view');

        DECLARE @OtaGrantedRoleMenus TABLE
        (
            RoleId INT NOT NULL,
            MenuId UNIQUEIDENTIFIER NOT NULL,
            PRIMARY KEY (RoleId, MenuId)
        );

        INSERT INTO @OtaGrantedRoleMenus (RoleId, MenuId)
        SELECT DISTINCT r.RoleId, m.MenuId
        FROM dbo.RolePermissions rp
        JOIN dbo.Roles r ON r.RoleId = rp.RoleId
        JOIN dbo.Permissions p ON p.PermissionId = rp.PermissionId
        JOIN @OtaMenuPermissionSeed seed ON seed.PermissionCode = p.PermissionCode
        JOIN dbo.Menus m ON m.MenuCode = seed.MenuCode
        WHERE rp.CanAccess = 1
          AND COALESCE(r.Status, N'Active') = N'Active'
          AND COALESCE(r.IsDeleted, 0) = 0
          AND p.Status = N'Active'
          AND r.RoleCode <> N'CUSTOMER';

        ;WITH Ancestors AS
        (
            SELECT gr.RoleId, parent.MenuId, parent.ParentMenuId
            FROM @OtaGrantedRoleMenus gr
            JOIN dbo.Menus child ON child.MenuId = gr.MenuId
            JOIN dbo.Menus parent ON parent.MenuId = child.ParentMenuId
            UNION ALL
            SELECT a.RoleId, parent.MenuId, parent.ParentMenuId
            FROM Ancestors a
            JOIN dbo.Menus child ON child.MenuId = a.MenuId
            JOIN dbo.Menus parent ON parent.MenuId = child.ParentMenuId
        )
        INSERT INTO @OtaGrantedRoleMenus (RoleId, MenuId)
        SELECT DISTINCT RoleId, MenuId
        FROM Ancestors a
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM @OtaGrantedRoleMenus existing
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
        FROM @OtaGrantedRoleMenus gr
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
        JOIN @OtaGrantedRoleMenus gr ON gr.RoleId = rmp.RoleId AND gr.MenuId = rmp.MenuId
        WHERE rmp.CanView = 0;
    END;
END;
GO

IF OBJECT_ID('dbo.BackgroundJobDefinitions', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.BackgroundJobDefinitions', 'ScheduleExpression') IS NOT NULL
    BEGIN
        MERGE dbo.BackgroundJobDefinitions AS target
        USING (SELECT N'OtaAriSyncWorker' AS JobName, N'OTA ARI Sync Worker' AS DisplayName, N'Dispatches queued OTA availability, rate, and restriction sync items.' AS Description, N'*/5 * * * *' AS ScheduleExpression) AS source
        ON target.JobName = source.JobName
        WHEN MATCHED THEN
            UPDATE SET DisplayName = source.DisplayName, Description = source.Description, ScheduleExpression = source.ScheduleExpression, IsEnabled = 1, AllowManualRun = 1, AllowRetry = 1
        WHEN NOT MATCHED THEN
            INSERT (JobName, DisplayName, Description, ScheduleExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
            VALUES (source.JobName, source.DisplayName, source.Description, source.ScheduleExpression, 1, 1, 1, 'SkipIfRunning', 3);
    END;
END;
GO
