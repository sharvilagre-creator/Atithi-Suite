SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

IF OBJECT_ID(N'dbo.NotificationTemplates', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.NotificationTemplates', N'SubjectTemplate') IS NULL
        ALTER TABLE dbo.NotificationTemplates ADD SubjectTemplate NVARCHAR(300) NULL;
    IF COL_LENGTH(N'dbo.NotificationTemplates', N'BodyTemplate') IS NULL
        ALTER TABLE dbo.NotificationTemplates ADD BodyTemplate NVARCHAR(MAX) NULL;
    IF COL_LENGTH(N'dbo.NotificationTemplates', N'IsHtml') IS NULL
        ALTER TABLE dbo.NotificationTemplates ADD IsHtml BIT NOT NULL CONSTRAINT DF_NotificationTemplates_IsHtml_Compat DEFAULT 0;
    IF COL_LENGTH(N'dbo.NotificationTemplates', N'IsDeleted') IS NULL
        ALTER TABLE dbo.NotificationTemplates ADD IsDeleted BIT NOT NULL CONSTRAINT DF_NotificationTemplates_IsDeleted_Compat DEFAULT 0;

    EXEC(N'UPDATE dbo.NotificationTemplates
           SET SubjectTemplate = COALESCE(SubjectTemplate, Subject),
               BodyTemplate = COALESCE(BodyTemplate, Body)
           WHERE SubjectTemplate IS NULL OR BodyTemplate IS NULL;');
END
ELSE
BEGIN
    CREATE TABLE dbo.NotificationTemplates
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_NotificationTemplates_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NULL,
        TemplateCode NVARCHAR(50) NOT NULL,
        TemplateName NVARCHAR(150) NOT NULL,
        TemplateType NVARCHAR(50) NOT NULL,
        Channel NVARCHAR(20) NOT NULL,
        LanguageCode NVARCHAR(10) NOT NULL CONSTRAINT DF_NotificationTemplates_LanguageCode DEFAULT 'en-IN',
        SubjectTemplate NVARCHAR(300) NULL,
        BodyTemplate NVARCHAR(MAX) NOT NULL,
        Subject NVARCHAR(300) NULL,
        Body NVARCHAR(MAX) NULL,
        VariablesJson NVARCHAR(MAX) NULL,
        IsHtml BIT NOT NULL CONSTRAINT DF_NotificationTemplates_IsHtml DEFAULT 0,
        IsDefault BIT NOT NULL CONSTRAINT DF_NotificationTemplates_IsDefault DEFAULT 0,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_NotificationTemplates_Status DEFAULT 'Active',
        IsDeleted BIT NOT NULL CONSTRAINT DF_NotificationTemplates_IsDeleted DEFAULT 0,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_NotificationTemplates_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_NotificationTemplates PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_NotificationTemplates_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT CK_NotificationTemplates_Channel CHECK (Channel IN ('Email','SMS','WhatsApp','Push','InApp')),
        CONSTRAINT CK_NotificationTemplates_Status CHECK (Status IN ('Active','Inactive'))
    );
END
GO

IF OBJECT_ID(N'dbo.UserNotificationDevices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserNotificationDevices
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_UserNotificationDevices_Id DEFAULT NEWSEQUENTIALID(),
        UserId UNIQUEIDENTIFIER NULL,
        CustomerAccountId UNIQUEIDENTIFIER NULL,
        CustomerId UNIQUEIDENTIFIER NULL,
        GuestId UNIQUEIDENTIFIER NULL,
        HotelId UNIQUEIDENTIFIER NULL,
        DeviceToken NVARCHAR(1000) NOT NULL,
        DeviceTokenHash NVARCHAR(200) NOT NULL,
        Platform NVARCHAR(30) NOT NULL,
        PushProvider NVARCHAR(50) NOT NULL,
        DeviceName NVARCHAR(150) NULL,
        BrowserName NVARCHAR(100) NULL,
        AppVersion NVARCHAR(50) NULL,
        OsVersion NVARCHAR(100) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_UserNotificationDevices_IsActive DEFAULT 1,
        LastSeenOnUtc DATETIME2(7) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_UserNotificationDevices_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_UserNotificationDevices PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_UserNotificationDevices_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_UserNotificationDevices_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT CK_UserNotificationDevices_Platform CHECK (Platform IN ('Android','iOS','Web','Desktop')),
        CONSTRAINT CK_UserNotificationDevices_Provider CHECK (PushProvider IN ('FCM','APNS','WebPush','Other'))
    );
END
GO

IF OBJECT_ID(N'dbo.UserNotificationDevices', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.UserNotificationDevices', N'CustomerAccountId') IS NULL
        ALTER TABLE dbo.UserNotificationDevices ADD CustomerAccountId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH(N'dbo.UserNotificationDevices', N'DeviceTokenHash') IS NULL
        ALTER TABLE dbo.UserNotificationDevices ADD DeviceTokenHash NVARCHAR(200) NULL;
    IF COL_LENGTH(N'dbo.UserNotificationDevices', N'BrowserName') IS NULL
        ALTER TABLE dbo.UserNotificationDevices ADD BrowserName NVARCHAR(100) NULL;
    IF COL_LENGTH(N'dbo.UserNotificationDevices', N'OsVersion') IS NOT NULL
        ALTER TABLE dbo.UserNotificationDevices ALTER COLUMN OsVersion NVARCHAR(100) NULL;

    EXEC(N'UPDATE dbo.UserNotificationDevices
           SET DeviceTokenHash = COALESCE(DeviceTokenHash, CONVERT(NVARCHAR(200), HASHBYTES(''SHA2_256'', CONVERT(VARBINARY(MAX), DeviceToken)), 2))
           WHERE DeviceTokenHash IS NULL;');

    ALTER TABLE dbo.UserNotificationDevices ALTER COLUMN DeviceTokenHash NVARCHAR(200) NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.InAppNotifications', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InAppNotifications
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_InAppNotifications_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NULL,
        UserId UNIQUEIDENTIFIER NOT NULL,
        EventCode NVARCHAR(50) NOT NULL,
        Title NVARCHAR(200) NOT NULL,
        Message NVARCHAR(1000) NOT NULL,
        Priority NVARCHAR(20) NOT NULL CONSTRAINT DF_InAppNotifications_Priority DEFAULT 'Normal',
        Severity NVARCHAR(20) NULL,
        RelatedEntityType NVARCHAR(50) NULL,
        RelatedEntityId UNIQUEIDENTIFIER NULL,
        DeepLink NVARCHAR(500) NULL,
        IdempotencyKey NVARCHAR(200) NULL,
        IsRead BIT NOT NULL CONSTRAINT DF_InAppNotifications_IsRead DEFAULT 0,
        ReadOnUtc DATETIME2(7) NULL,
        IsArchived BIT NOT NULL CONSTRAINT DF_InAppNotifications_IsArchived DEFAULT 0,
        ArchivedOnUtc DATETIME2(7) NULL,
        DeliveredInAppOnUtc DATETIME2(7) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_InAppNotifications_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_InAppNotifications PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_InAppNotifications_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_InAppNotifications_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT CK_InAppNotifications_Priority CHECK (Priority IN ('Low','Normal','High','Urgent'))
    );
END
GO

IF OBJECT_ID(N'dbo.InAppNotifications', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.InAppNotifications', N'Severity') IS NULL
        ALTER TABLE dbo.InAppNotifications ADD Severity NVARCHAR(20) NULL;
    IF COL_LENGTH(N'dbo.InAppNotifications', N'IdempotencyKey') IS NULL
        ALTER TABLE dbo.InAppNotifications ADD IdempotencyKey NVARCHAR(200) NULL;
    IF COL_LENGTH(N'dbo.InAppNotifications', N'IsArchived') IS NULL
        ALTER TABLE dbo.InAppNotifications ADD IsArchived BIT NOT NULL CONSTRAINT DF_InAppNotifications_IsArchived_Compat DEFAULT 0;
    IF COL_LENGTH(N'dbo.InAppNotifications', N'ArchivedOnUtc') IS NULL
        ALTER TABLE dbo.InAppNotifications ADD ArchivedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH(N'dbo.InAppNotifications', N'DeliveredInAppOnUtc') IS NULL
        ALTER TABLE dbo.InAppNotifications ADD DeliveredInAppOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH(N'dbo.InAppNotifications', N'CreatedBy') IS NULL
        ALTER TABLE dbo.InAppNotifications ADD CreatedBy UNIQUEIDENTIFIER NULL;
END
GO

IF OBJECT_ID(N'dbo.NotificationPreferences', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NotificationPreferences
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_NotificationPreferences_Id DEFAULT NEWSEQUENTIALID(),
        UserId UNIQUEIDENTIFIER NULL,
        CustomerAccountId UNIQUEIDENTIFIER NULL,
        HotelId UNIQUEIDENTIFIER NULL,
        EventCode NVARCHAR(50) NOT NULL,
        AllowInApp BIT NOT NULL CONSTRAINT DF_NotificationPreferences_AllowInApp DEFAULT 1,
        AllowPush BIT NOT NULL CONSTRAINT DF_NotificationPreferences_AllowPush DEFAULT 1,
        AllowEmail BIT NOT NULL CONSTRAINT DF_NotificationPreferences_AllowEmail DEFAULT 1,
        AllowSms BIT NOT NULL CONSTRAINT DF_NotificationPreferences_AllowSms DEFAULT 1,
        AllowWhatsApp BIT NOT NULL CONSTRAINT DF_NotificationPreferences_AllowWhatsApp DEFAULT 1,
        IsMuted BIT NOT NULL CONSTRAINT DF_NotificationPreferences_IsMuted DEFAULT 0,
        MutedUntilUtc DATETIME2(7) NULL,
        PreferredLanguageCode NVARCHAR(10) NOT NULL CONSTRAINT DF_NotificationPreferences_PreferredLanguageCode DEFAULT 'en-IN',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_NotificationPreferences_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_NotificationPreferences PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_NotificationPreferences_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_NotificationPreferences_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId)
    );
END
GO

IF OBJECT_ID(N'dbo.NotificationReminderSchedules', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NotificationReminderSchedules
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_NotificationReminderSchedules_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        ReminderCode NVARCHAR(50) NOT NULL,
        ReminderName NVARCHAR(150) NOT NULL,
        EventCode NVARCHAR(50) NOT NULL,
        Channel NVARCHAR(20) NOT NULL,
        RecipientType NVARCHAR(30) NOT NULL,
        TriggerType NVARCHAR(30) NOT NULL,
        OffsetMinutes INT NOT NULL,
        IsEnabled BIT NOT NULL CONSTRAINT DF_NotificationReminderSchedules_IsEnabled DEFAULT 1,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_NotificationReminderSchedules_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_NotificationReminderSchedules_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_NotificationReminderSchedules PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_NotificationReminderSchedules_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT CK_NotificationReminderSchedules_Channel CHECK (Channel IN ('Email','SMS','WhatsApp','Push','InApp')),
        CONSTRAINT CK_NotificationReminderSchedules_RecipientType CHECK (RecipientType IN ('Guest','Customer','Staff','Manager','Department','User')),
        CONSTRAINT CK_NotificationReminderSchedules_TriggerType CHECK (TriggerType IN ('BeforeCheckIn','OnCheckInDate','BeforeCheckout','OnCheckoutDate','BeforeHoldExpiry','AfterTaskAssigned','BeforeTaskDue','DailyTime')),
        CONSTRAINT CK_NotificationReminderSchedules_Status CHECK (Status IN ('Active','Inactive'))
    );
END
GO

IF OBJECT_ID(N'dbo.ManagerSummarySchedules', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ManagerSummarySchedules
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_ManagerSummarySchedules_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        ScheduleName NVARCHAR(150) NOT NULL,
        SendTimeLocal TIME(7) NOT NULL,
        SummaryPeriod NVARCHAR(30) NOT NULL,
        Channel NVARCHAR(20) NOT NULL,
        RecipientUserId UNIQUEIDENTIFIER NULL,
        RecipientEmail NVARCHAR(254) NULL,
        RecipientMobile NVARCHAR(30) NULL,
        IsEnabled BIT NOT NULL CONSTRAINT DF_ManagerSummarySchedules_IsEnabled DEFAULT 1,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_ManagerSummarySchedules_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_ManagerSummarySchedules_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_ManagerSummarySchedules PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ManagerSummarySchedules_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_ManagerSummarySchedules_Users FOREIGN KEY (RecipientUserId) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_ManagerSummarySchedules_Period CHECK (SummaryPeriod IN ('PreviousDay','CurrentDay','CurrentMonth')),
        CONSTRAINT CK_ManagerSummarySchedules_Channel CHECK (Channel IN ('Email','SMS','WhatsApp','Push','InApp')),
        CONSTRAINT CK_ManagerSummarySchedules_Status CHECK (Status IN ('Active','Inactive'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserNotificationDevices_User' AND object_id = OBJECT_ID(N'dbo.UserNotificationDevices'))
    CREATE INDEX IX_UserNotificationDevices_User ON dbo.UserNotificationDevices (UserId, IsActive);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserNotificationDevices_Customer' AND object_id = OBJECT_ID(N'dbo.UserNotificationDevices'))
    CREATE INDEX IX_UserNotificationDevices_Customer ON dbo.UserNotificationDevices (CustomerId, IsActive);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserNotificationDevices_Token' AND object_id = OBJECT_ID(N'dbo.UserNotificationDevices'))
    CREATE INDEX IX_UserNotificationDevices_Token ON dbo.UserNotificationDevices (DeviceToken);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserNotificationDevices_TokenHash' AND object_id = OBJECT_ID(N'dbo.UserNotificationDevices'))
    CREATE INDEX IX_UserNotificationDevices_TokenHash ON dbo.UserNotificationDevices (DeviceTokenHash, IsActive);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InAppNotifications_User_Read' AND object_id = OBJECT_ID(N'dbo.InAppNotifications'))
    CREATE INDEX IX_InAppNotifications_User_Read ON dbo.InAppNotifications (UserId, IsRead, IsArchived, CreatedOnUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InAppNotifications_RelatedEntity' AND object_id = OBJECT_ID(N'dbo.InAppNotifications'))
    CREATE INDEX IX_InAppNotifications_RelatedEntity ON dbo.InAppNotifications (RelatedEntityType, RelatedEntityId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_InAppNotifications_IdempotencyKey' AND object_id = OBJECT_ID(N'dbo.InAppNotifications'))
    CREATE UNIQUE INDEX UX_InAppNotifications_IdempotencyKey ON dbo.InAppNotifications (IdempotencyKey) WHERE IdempotencyKey IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_NotificationPreferences_User_Event' AND object_id = OBJECT_ID(N'dbo.NotificationPreferences'))
    CREATE UNIQUE INDEX UX_NotificationPreferences_User_Event ON dbo.NotificationPreferences (UserId, HotelId, EventCode) WHERE UserId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_NotificationPreferences_Customer_Event' AND object_id = OBJECT_ID(N'dbo.NotificationPreferences'))
    CREATE UNIQUE INDEX UX_NotificationPreferences_Customer_Event ON dbo.NotificationPreferences (CustomerAccountId, HotelId, EventCode) WHERE CustomerAccountId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_NotificationReminderSchedules_Hotel_Code_Channel' AND object_id = OBJECT_ID(N'dbo.NotificationReminderSchedules'))
    CREATE UNIQUE INDEX UX_NotificationReminderSchedules_Hotel_Code_Channel ON dbo.NotificationReminderSchedules (HotelId, ReminderCode, Channel);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ManagerSummarySchedules_Hotel' AND object_id = OBJECT_ID(N'dbo.ManagerSummarySchedules'))
    CREATE INDEX IX_ManagerSummarySchedules_Hotel ON dbo.ManagerSummarySchedules (HotelId, IsEnabled, Status);
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationDashboard_Get
    @HotelId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @TodayUtc DATE = CONVERT(DATE, SYSUTCDATETIME());

    SELECT
        PendingCount = (SELECT COUNT(1) FROM dbo.NotificationQueue WHERE QueueStatus = 'Pending' AND (@HotelId IS NULL OR HotelId = @HotelId)),
        FailedCount = (SELECT COUNT(1) FROM dbo.NotificationQueue WHERE QueueStatus = 'Failed' AND (@HotelId IS NULL OR HotelId = @HotelId)),
        SentTodayCount = (SELECT COUNT(1) FROM dbo.NotificationLogs WHERE DeliveryStatus IN ('Sent','Delivered') AND CreatedOnUtc >= @TodayUtc AND (@HotelId IS NULL OR HotelId = @HotelId)),
        SkippedTodayCount = (SELECT COUNT(1) FROM dbo.NotificationLogs WHERE DeliveryStatus = 'Skipped' AND CreatedOnUtc >= @TodayUtc AND (@HotelId IS NULL OR HotelId = @HotelId)),
        UnreadInAppCount = (SELECT COUNT(1) FROM dbo.InAppNotifications WHERE IsRead = 0 AND (@HotelId IS NULL OR HotelId = @HotelId)),
        ActiveTemplateCount = (SELECT COUNT(1) FROM dbo.NotificationTemplates WHERE Status = 'Active' AND ISNULL(IsDeleted, 0) = 0 AND (@HotelId IS NULL OR HotelId = @HotelId OR HotelId IS NULL)),
        ActiveRuleCount = (SELECT COUNT(1) FROM dbo.NotificationRules WHERE Status = 'Active' AND (@HotelId IS NULL OR HotelId = @HotelId)),
        EnabledReminderCount = (SELECT COUNT(1) FROM dbo.NotificationReminderSchedules WHERE IsEnabled = 1 AND Status = 'Active' AND (@HotelId IS NULL OR HotelId = @HotelId));
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_InAppNotifications_List
    @Page INT = 1,
    @PageSize INT = 20,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @UserId UNIQUEIDENTIFIER = NULL,
    @IsRead BIT = NULL,
    @Priority NVARCHAR(20) = NULL,
    @EventCode NVARCHAR(50) = NULL,
    @FromUtc DATETIME2(7) = NULL,
    @ToUtc DATETIME2(7) = NULL,
    @IncludeArchived BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 20 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;

    WITH Rows AS
    (
        SELECT *, COUNT(1) OVER() AS TotalCount
        FROM dbo.InAppNotifications
        WHERE (@HotelId IS NULL OR HotelId = @HotelId)
          AND (@UserId IS NULL OR UserId = @UserId)
          AND (@IsRead IS NULL OR IsRead = @IsRead)
          AND (@Priority IS NULL OR Priority = @Priority)
          AND (@EventCode IS NULL OR EventCode = @EventCode)
          AND (@FromUtc IS NULL OR CreatedOnUtc >= @FromUtc)
          AND (@ToUtc IS NULL OR CreatedOnUtc <= @ToUtc)
          AND (@IncludeArchived = 1 OR IsArchived = 0)
    )
    SELECT *
    FROM Rows
    ORDER BY CreatedOnUtc DESC
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_InAppNotifications_UnreadCount
    @UserId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(1)
    FROM dbo.InAppNotifications
    WHERE UserId = @UserId
      AND IsRead = 0
      AND IsArchived = 0
      AND (@HotelId IS NULL OR HotelId = @HotelId);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_InAppNotifications_Get
    @Id UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER = NULL,
    @HotelId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 1 *, CAST(1 AS INT) AS TotalCount
    FROM dbo.InAppNotifications
    WHERE Id = @Id
      AND (@UserId IS NULL OR UserId = @UserId)
      AND (@HotelId IS NULL OR HotelId = @HotelId);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_InAppNotifications_Create
    @HotelId UNIQUEIDENTIFIER = NULL,
    @UserId UNIQUEIDENTIFIER,
    @EventCode NVARCHAR(50),
    @Title NVARCHAR(200),
    @Message NVARCHAR(1000),
    @Priority NVARCHAR(20) = 'Normal',
    @Severity NVARCHAR(20) = NULL,
    @RelatedEntityType NVARCHAR(50) = NULL,
    @RelatedEntityId UNIQUEIDENTIFIER = NULL,
    @DeepLink NVARCHAR(500) = NULL,
    @IdempotencyKey NVARCHAR(200) = NULL,
    @CreatedBy UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Id UNIQUEIDENTIFIER = NEWID();

    SELECT TOP 1 @Id = Id
    FROM dbo.InAppNotifications
    WHERE @IdempotencyKey IS NOT NULL AND IdempotencyKey = @IdempotencyKey;

    IF NOT EXISTS (SELECT 1 FROM dbo.InAppNotifications WHERE Id = @Id)
    BEGIN
    INSERT INTO dbo.InAppNotifications
        (Id, HotelId, UserId, EventCode, Title, Message, Priority, Severity, RelatedEntityType, RelatedEntityId, DeepLink, IdempotencyKey, CreatedBy)
    VALUES
        (@Id, @HotelId, @UserId, UPPER(@EventCode), @Title, @Message, @Priority, @Severity, @RelatedEntityType, @RelatedEntityId, @DeepLink, @IdempotencyKey, @CreatedBy);
    END

    EXEC dbo.sp_InAppNotifications_Get @Id = @Id, @UserId = @UserId, @HotelId = @HotelId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_InAppNotifications_MarkRead
    @Id UNIQUEIDENTIFIER,
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.InAppNotifications
    SET IsRead = 1,
        ReadOnUtc = COALESCE(ReadOnUtc, SYSUTCDATETIME())
    WHERE Id = @Id
      AND (@ActorId IS NULL OR @ActorId = '00000000-0000-0000-0000-000000000000' OR UserId = @ActorId);

    DECLARE @LookupUserId UNIQUEIDENTIFIER = CASE WHEN @ActorId = '00000000-0000-0000-0000-000000000000' THEN NULL ELSE @ActorId END;
    EXEC dbo.sp_InAppNotifications_Get @Id = @Id, @UserId = @LookupUserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_InAppNotifications_MarkUnread
    @Id UNIQUEIDENTIFIER,
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.InAppNotifications
    SET IsRead = 0,
        ReadOnUtc = NULL
    WHERE Id = @Id
      AND (@ActorId IS NULL OR @ActorId = '00000000-0000-0000-0000-000000000000' OR UserId = @ActorId);

    DECLARE @LookupUserId UNIQUEIDENTIFIER = CASE WHEN @ActorId = '00000000-0000-0000-0000-000000000000' THEN NULL ELSE @ActorId END;
    EXEC dbo.sp_InAppNotifications_Get @Id = @Id, @UserId = @LookupUserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_InAppNotifications_MarkAllRead
    @UserId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @EventCode NVARCHAR(50) = NULL,
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.InAppNotifications
    SET IsRead = 1,
        ReadOnUtc = COALESCE(ReadOnUtc, SYSUTCDATETIME())
    WHERE UserId = @UserId
      AND IsRead = 0
      AND IsArchived = 0
      AND (@HotelId IS NULL OR HotelId = @HotelId)
      AND (@EventCode IS NULL OR EventCode = @EventCode);

    SELECT UpdatedCount = @@ROWCOUNT,
           UnreadCount = (SELECT COUNT(1) FROM dbo.InAppNotifications WHERE UserId = @UserId AND IsRead = 0 AND IsArchived = 0 AND (@HotelId IS NULL OR HotelId = @HotelId));
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_InAppNotifications_Archive
    @Id UNIQUEIDENTIFIER,
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.InAppNotifications
    SET IsArchived = 1,
        ArchivedOnUtc = COALESCE(ArchivedOnUtc, SYSUTCDATETIME())
    WHERE Id = @Id
      AND (@ActorId IS NULL OR @ActorId = '00000000-0000-0000-0000-000000000000' OR UserId = @ActorId);

    DECLARE @LookupUserId UNIQUEIDENTIFIER = CASE WHEN @ActorId = '00000000-0000-0000-0000-000000000000' THEN NULL ELSE @ActorId END;
    EXEC dbo.sp_InAppNotifications_Get @Id = @Id, @UserId = @LookupUserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_InAppNotifications_ArchiveAll
    @UserId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @EventCode NVARCHAR(50) = NULL,
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.InAppNotifications
    SET IsArchived = 1,
        ArchivedOnUtc = COALESCE(ArchivedOnUtc, SYSUTCDATETIME())
    WHERE UserId = @UserId
      AND IsArchived = 0
      AND IsRead = 1
      AND (@HotelId IS NULL OR HotelId = @HotelId)
      AND (@EventCode IS NULL OR EventCode = @EventCode);

    SELECT UpdatedCount = @@ROWCOUNT,
           UnreadCount = (SELECT COUNT(1) FROM dbo.InAppNotifications WHERE UserId = @UserId AND IsRead = 0 AND IsArchived = 0 AND (@HotelId IS NULL OR HotelId = @HotelId));
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserNotificationDevices_List
    @Page INT = 1,
    @PageSize INT = 50,
    @UserId UNIQUEIDENTIFIER = NULL,
    @CustomerAccountId UNIQUEIDENTIFIER = NULL,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @IsActive BIT = NULL,
    @PushProvider NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 50 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;

    WITH Rows AS
    (
        SELECT *, COUNT(1) OVER() AS TotalCount
        FROM dbo.UserNotificationDevices
        WHERE (@UserId IS NULL OR UserId = @UserId)
          AND (@CustomerAccountId IS NULL OR CustomerAccountId = @CustomerAccountId)
          AND (@HotelId IS NULL OR HotelId = @HotelId)
          AND (@IsActive IS NULL OR IsActive = @IsActive)
          AND (@PushProvider IS NULL OR PushProvider = @PushProvider)
    )
    SELECT *
    FROM Rows
    ORDER BY IsActive DESC, COALESCE(LastSeenOnUtc, ModifiedOnUtc, CreatedOnUtc) DESC
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserNotificationDevices_Upsert
    @UserId UNIQUEIDENTIFIER = NULL,
    @CustomerAccountId UNIQUEIDENTIFIER = NULL,
    @CustomerId UNIQUEIDENTIFIER = NULL,
    @GuestId UNIQUEIDENTIFIER = NULL,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @DeviceToken NVARCHAR(1000),
    @DeviceTokenHash NVARCHAR(200),
    @Platform NVARCHAR(30) = 'Web',
    @PushProvider NVARCHAR(50) = 'FCM',
    @DeviceName NVARCHAR(150) = NULL,
    @BrowserName NVARCHAR(100) = NULL,
    @AppVersion NVARCHAR(50) = NULL,
    @OsVersion NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Id UNIQUEIDENTIFIER;

    SELECT TOP 1 @Id = Id
    FROM dbo.UserNotificationDevices
    WHERE DeviceTokenHash = @DeviceTokenHash
      AND ISNULL(UserId, '00000000-0000-0000-0000-000000000000') = ISNULL(@UserId, '00000000-0000-0000-0000-000000000000')
      AND ISNULL(CustomerAccountId, '00000000-0000-0000-0000-000000000000') = ISNULL(@CustomerAccountId, '00000000-0000-0000-0000-000000000000')
      AND ISNULL(HotelId, '00000000-0000-0000-0000-000000000000') = ISNULL(@HotelId, '00000000-0000-0000-0000-000000000000');

    IF @Id IS NULL
    BEGIN
        SET @Id = NEWID();
        INSERT INTO dbo.UserNotificationDevices
            (Id, UserId, CustomerAccountId, CustomerId, GuestId, HotelId, DeviceToken, DeviceTokenHash, Platform, PushProvider, DeviceName, BrowserName, AppVersion, OsVersion, IsActive, LastSeenOnUtc)
        VALUES
            (@Id, @UserId, @CustomerAccountId, @CustomerId, @GuestId, @HotelId, @DeviceToken, @DeviceTokenHash, @Platform, @PushProvider, @DeviceName, @BrowserName, @AppVersion, @OsVersion, 1, SYSUTCDATETIME());
    END
    ELSE
    BEGIN
        UPDATE dbo.UserNotificationDevices
        SET DeviceToken = @DeviceToken,
            Platform = @Platform,
            PushProvider = @PushProvider,
            DeviceName = @DeviceName,
            BrowserName = @BrowserName,
            AppVersion = @AppVersion,
            OsVersion = @OsVersion,
            IsActive = 1,
            LastSeenOnUtc = SYSUTCDATETIME(),
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @Id;
    END

    SELECT TOP 1 *, CAST(1 AS INT) AS TotalCount
    FROM dbo.UserNotificationDevices
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserNotificationDevices_Unregister
    @UserId UNIQUEIDENTIFIER = NULL,
    @CustomerAccountId UNIQUEIDENTIFIER = NULL,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @DeviceId UNIQUEIDENTIFIER = NULL,
    @DeviceTokenHash NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.UserNotificationDevices
    SET IsActive = 0,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE (@DeviceId IS NULL OR Id = @DeviceId)
      AND (@DeviceTokenHash IS NULL OR DeviceTokenHash = @DeviceTokenHash)
      AND (@UserId IS NULL OR UserId = @UserId)
      AND (@CustomerAccountId IS NULL OR CustomerAccountId = @CustomerAccountId)
      AND (@HotelId IS NULL OR HotelId = @HotelId);

    SELECT @@ROWCOUNT;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserNotificationDevices_MarkInvalid
    @DeviceId UNIQUEIDENTIFIER,
    @Reason NVARCHAR(2000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.UserNotificationDevices
    SET IsActive = 0,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE Id = @DeviceId;

    SELECT TOP 1 *, CAST(1 AS INT) AS TotalCount
    FROM dbo.UserNotificationDevices
    WHERE Id = @DeviceId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationPreferences_Get
    @UserId UNIQUEIDENTIFIER = NULL,
    @CustomerAccountId UNIQUEIDENTIFIER = NULL,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @EventCode NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT *, COUNT(1) OVER() AS TotalCount
    FROM dbo.NotificationPreferences
    WHERE (@UserId IS NULL OR UserId = @UserId)
      AND (@CustomerAccountId IS NULL OR CustomerAccountId = @CustomerAccountId)
      AND (@HotelId IS NULL OR HotelId = @HotelId OR HotelId IS NULL)
      AND (@EventCode IS NULL OR EventCode = @EventCode)
    ORDER BY EventCode, HotelId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationPreferences_Save
    @Id UNIQUEIDENTIFIER = NULL,
    @UserId UNIQUEIDENTIFIER = NULL,
    @CustomerAccountId UNIQUEIDENTIFIER = NULL,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @EventCode NVARCHAR(50),
    @AllowInApp BIT = 1,
    @AllowPush BIT = 1,
    @AllowEmail BIT = 1,
    @AllowSms BIT = 1,
    @AllowWhatsApp BIT = 1,
    @IsMuted BIT = 0,
    @MutedUntilUtc DATETIME2(7) = NULL,
    @PreferredLanguageCode NVARCHAR(10) = 'en-IN',
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @Id IS NULL
    BEGIN
        SELECT TOP 1 @Id = Id
        FROM dbo.NotificationPreferences
        WHERE EventCode = @EventCode
          AND ISNULL(UserId, '00000000-0000-0000-0000-000000000000') = ISNULL(@UserId, '00000000-0000-0000-0000-000000000000')
          AND ISNULL(CustomerAccountId, '00000000-0000-0000-0000-000000000000') = ISNULL(@CustomerAccountId, '00000000-0000-0000-0000-000000000000')
          AND ISNULL(HotelId, '00000000-0000-0000-0000-000000000000') = ISNULL(@HotelId, '00000000-0000-0000-0000-000000000000');
    END

    IF @Id IS NULL
    BEGIN
        SET @Id = NEWID();
        INSERT INTO dbo.NotificationPreferences
            (Id, UserId, CustomerAccountId, HotelId, EventCode, AllowInApp, AllowPush, AllowEmail, AllowSms, AllowWhatsApp, IsMuted, MutedUntilUtc, PreferredLanguageCode, CreatedBy)
        VALUES
            (@Id, @UserId, @CustomerAccountId, @HotelId, UPPER(@EventCode), @AllowInApp, @AllowPush, @AllowEmail, @AllowSms, @AllowWhatsApp, @IsMuted, @MutedUntilUtc, @PreferredLanguageCode, @ActorId);
    END
    ELSE
    BEGIN
        UPDATE dbo.NotificationPreferences
        SET AllowInApp = @AllowInApp,
            AllowPush = @AllowPush,
            AllowEmail = @AllowEmail,
            AllowSms = @AllowSms,
            AllowWhatsApp = @AllowWhatsApp,
            IsMuted = @IsMuted,
            MutedUntilUtc = @MutedUntilUtc,
            PreferredLanguageCode = @PreferredLanguageCode,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @Id;
    END

    SELECT TOP 1 *, CAST(1 AS INT) AS TotalCount
    FROM dbo.NotificationPreferences
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationReminderSchedules_List
    @Page INT = 1,
    @PageSize INT = 50,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @ReminderCode NVARCHAR(50) = NULL,
    @Channel NVARCHAR(20) = NULL,
    @Status NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 50 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;

    WITH Rows AS
    (
        SELECT *, COUNT(1) OVER() AS TotalCount
        FROM dbo.NotificationReminderSchedules
        WHERE (@HotelId IS NULL OR HotelId = @HotelId)
          AND (@ReminderCode IS NULL OR ReminderCode = @ReminderCode)
          AND (@Channel IS NULL OR Channel = @Channel)
          AND (@Status IS NULL OR Status = @Status)
    )
    SELECT *
    FROM Rows
    ORDER BY ReminderCode, Channel
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationReminderSchedules_Get
    @Id UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 1 *, CAST(1 AS INT) AS TotalCount
    FROM dbo.NotificationReminderSchedules
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationReminderSchedules_Save
    @Id UNIQUEIDENTIFIER = NULL,
    @HotelId UNIQUEIDENTIFIER,
    @ReminderCode NVARCHAR(50),
    @ReminderName NVARCHAR(150),
    @EventCode NVARCHAR(50),
    @Channel NVARCHAR(20),
    @RecipientType NVARCHAR(30),
    @TriggerType NVARCHAR(30),
    @OffsetMinutes INT,
    @IsEnabled BIT = 1,
    @Status NVARCHAR(20) = 'Active',
    @ActorId UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2(7) = NULL,
    @ModifiedOnUtc DATETIME2(7) = NULL,
    @TotalCount INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @Id IS NULL OR @Id = '00000000-0000-0000-0000-000000000000'
    BEGIN
        SELECT @Id = Id
        FROM dbo.NotificationReminderSchedules
        WHERE HotelId = @HotelId AND ReminderCode = UPPER(@ReminderCode) AND Channel = @Channel;
    END

    IF @Id IS NULL OR @Id = '00000000-0000-0000-0000-000000000000'
    BEGIN
        SET @Id = NEWID();
        INSERT INTO dbo.NotificationReminderSchedules
            (Id, HotelId, ReminderCode, ReminderName, EventCode, Channel, RecipientType, TriggerType, OffsetMinutes, IsEnabled, Status, CreatedBy)
        VALUES
            (@Id, @HotelId, UPPER(@ReminderCode), @ReminderName, UPPER(@EventCode), @Channel, @RecipientType, @TriggerType, @OffsetMinutes, @IsEnabled, @Status, @ActorId);
    END
    ELSE
    BEGIN
        UPDATE dbo.NotificationReminderSchedules
        SET ReminderCode = UPPER(@ReminderCode),
            ReminderName = @ReminderName,
            EventCode = UPPER(@EventCode),
            Channel = @Channel,
            RecipientType = @RecipientType,
            TriggerType = @TriggerType,
            OffsetMinutes = @OffsetMinutes,
            IsEnabled = @IsEnabled,
            Status = @Status,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @Id;
    END

    EXEC dbo.sp_NotificationReminderSchedules_Get @Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_ManagerSummarySchedules_List
    @HotelId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT *, COUNT(1) OVER() AS TotalCount
    FROM dbo.ManagerSummarySchedules
    WHERE (@HotelId IS NULL OR HotelId = @HotelId)
    ORDER BY SendTimeLocal, ScheduleName;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_ManagerSummarySchedules_Get
    @Id UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 1 *, CAST(1 AS INT) AS TotalCount
    FROM dbo.ManagerSummarySchedules
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_ManagerSummarySchedules_Save
    @Id UNIQUEIDENTIFIER = NULL,
    @HotelId UNIQUEIDENTIFIER,
    @ScheduleName NVARCHAR(150),
    @SendTimeLocal TIME(7),
    @SummaryPeriod NVARCHAR(30),
    @Channel NVARCHAR(20),
    @RecipientUserId UNIQUEIDENTIFIER = NULL,
    @RecipientEmail NVARCHAR(254) = NULL,
    @RecipientMobile NVARCHAR(30) = NULL,
    @IsEnabled BIT = 1,
    @Status NVARCHAR(20) = 'Active',
    @ActorId UNIQUEIDENTIFIER = NULL,
    @TotalCount INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @Id IS NULL OR @Id = '00000000-0000-0000-0000-000000000000'
    BEGIN
        SET @Id = NEWID();
        INSERT INTO dbo.ManagerSummarySchedules
            (Id, HotelId, ScheduleName, SendTimeLocal, SummaryPeriod, Channel, RecipientUserId, RecipientEmail, RecipientMobile, IsEnabled, Status, CreatedBy)
        VALUES
            (@Id, @HotelId, @ScheduleName, @SendTimeLocal, @SummaryPeriod, @Channel, @RecipientUserId, @RecipientEmail, @RecipientMobile, @IsEnabled, @Status, @ActorId);
    END
    ELSE
    BEGIN
        UPDATE dbo.ManagerSummarySchedules
        SET ScheduleName = @ScheduleName,
            SendTimeLocal = @SendTimeLocal,
            SummaryPeriod = @SummaryPeriod,
            Channel = @Channel,
            RecipientUserId = @RecipientUserId,
            RecipientEmail = @RecipientEmail,
            RecipientMobile = @RecipientMobile,
            IsEnabled = @IsEnabled,
            Status = @Status,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @Id;
    END

    EXEC dbo.sp_ManagerSummarySchedules_Get @Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationRules_List
    @Page INT = 1,
    @PageSize INT = 50,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @EventCode NVARCHAR(50) = NULL,
    @Channel NVARCHAR(20) = NULL,
    @RecipientType NVARCHAR(30) = NULL,
    @Status NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 50 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;

    WITH Rows AS
    (
        SELECT *, COUNT(1) OVER() AS TotalCount
        FROM dbo.NotificationRules
        WHERE (@HotelId IS NULL OR HotelId = @HotelId)
          AND (@EventCode IS NULL OR EventCode = @EventCode)
          AND (@Channel IS NULL OR Channel = @Channel)
          AND (@RecipientType IS NULL OR RecipientType = @RecipientType)
          AND (@Status IS NULL OR Status = @Status)
    )
    SELECT *
    FROM Rows
    ORDER BY EventCode, Channel, RecipientType
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationRules_Get
    @Id UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 1 *, CAST(1 AS INT) AS TotalCount
    FROM dbo.NotificationRules
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationRules_Save
    @Id UNIQUEIDENTIFIER = NULL,
    @HotelId UNIQUEIDENTIFIER,
    @EventCode NVARCHAR(50),
    @Channel NVARCHAR(20),
    @RecipientType NVARCHAR(30),
    @TemplateId UNIQUEIDENTIFIER = NULL,
    @IsEnabled BIT = 1,
    @SendImmediately BIT = 1,
    @DelayMinutes INT = NULL,
    @Status NVARCHAR(20) = 'Active',
    @ActorId UNIQUEIDENTIFIER = NULL,
    @TotalCount INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @Id IS NULL OR @Id = '00000000-0000-0000-0000-000000000000'
    BEGIN
        SELECT @Id = Id
        FROM dbo.NotificationRules
        WHERE HotelId = @HotelId AND EventCode = UPPER(@EventCode) AND Channel = @Channel AND RecipientType = @RecipientType;
    END

    IF @Id IS NULL OR @Id = '00000000-0000-0000-0000-000000000000'
    BEGIN
        SET @Id = NEWID();
        INSERT INTO dbo.NotificationRules
            (Id, HotelId, EventCode, Channel, RecipientType, TemplateId, IsEnabled, SendImmediately, DelayMinutes, Status, CreatedBy)
        VALUES
            (@Id, @HotelId, UPPER(@EventCode), @Channel, @RecipientType, @TemplateId, @IsEnabled, @SendImmediately, @DelayMinutes, @Status, @ActorId);
    END
    ELSE
    BEGIN
        UPDATE dbo.NotificationRules
        SET EventCode = UPPER(@EventCode),
            Channel = @Channel,
            RecipientType = @RecipientType,
            TemplateId = @TemplateId,
            IsEnabled = @IsEnabled,
            SendImmediately = @SendImmediately,
            DelayMinutes = @DelayMinutes,
            Status = @Status,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @Id;
    END

    EXEC dbo.sp_NotificationRules_Get @Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationProviderSettings_Get
    @Id UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 1
        Id, HotelId, Channel, ProviderName, ApiBaseUrl, ApiKeyReference, SecretReference,
        SenderName, SenderEmail, SenderPhone, Environment, IsEnabled, Status
    FROM dbo.NotificationProviderSettings
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationProviderSettings_Save
    @Id UNIQUEIDENTIFIER = NULL,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @Channel NVARCHAR(20),
    @ProviderName NVARCHAR(100),
    @ApiBaseUrl NVARCHAR(1000) = NULL,
    @ApiKeyReference NVARCHAR(250) = NULL,
    @SecretReference NVARCHAR(250) = NULL,
    @SenderName NVARCHAR(150) = NULL,
    @SenderEmail NVARCHAR(254) = NULL,
    @SenderPhone NVARCHAR(30) = NULL,
    @Environment NVARCHAR(20) = 'Sandbox',
    @IsDefault BIT = 0,
    @IsEnabled BIT = 1,
    @Status NVARCHAR(20) = 'Active',
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @Id IS NULL OR @Id = '00000000-0000-0000-0000-000000000000'
    BEGIN
        SELECT @Id = Id
        FROM dbo.NotificationProviderSettings
        WHERE ISNULL(HotelId, '00000000-0000-0000-0000-000000000000') = ISNULL(@HotelId, '00000000-0000-0000-0000-000000000000')
          AND Channel = @Channel
          AND ProviderName = @ProviderName;
    END

    IF @Id IS NULL OR @Id = '00000000-0000-0000-0000-000000000000'
    BEGIN
        SET @Id = NEWID();
        INSERT INTO dbo.NotificationProviderSettings
            (Id, HotelId, Channel, ProviderName, ApiBaseUrl, ApiKeyReference, SecretReference, SenderName, SenderEmail, SenderPhone, Environment, IsDefault, IsEnabled, Status, CreatedBy)
        VALUES
            (@Id, @HotelId, @Channel, @ProviderName, @ApiBaseUrl, @ApiKeyReference, @SecretReference, @SenderName, @SenderEmail, @SenderPhone, @Environment, @IsDefault, @IsEnabled, @Status, @ActorId);
    END
    ELSE
    BEGIN
        UPDATE dbo.NotificationProviderSettings
        SET Channel = @Channel,
            ProviderName = @ProviderName,
            ApiBaseUrl = @ApiBaseUrl,
            ApiKeyReference = @ApiKeyReference,
            SecretReference = @SecretReference,
            SenderName = @SenderName,
            SenderEmail = @SenderEmail,
            SenderPhone = @SenderPhone,
            Environment = @Environment,
            IsDefault = @IsDefault,
            IsEnabled = @IsEnabled,
            Status = @Status,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @Id;
    END

    EXEC dbo.sp_NotificationProviderSettings_Get @Id = @Id;
END
GO

IF OBJECT_ID(N'dbo.NotificationTemplateVariables', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NotificationTemplateVariables
    (
        Id INT IDENTITY(1,1) NOT NULL,
        TemplateType NVARCHAR(50) NOT NULL,
        VariableName NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        ExampleValue NVARCHAR(500) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_NotificationTemplateVariables_Status DEFAULT 'Active',
        CONSTRAINT PK_NotificationTemplateVariables PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UQ_NotificationTemplateVariables_Type_Name UNIQUE (TemplateType, VariableName),
        CONSTRAINT CK_NotificationTemplateVariables_Status CHECK (Status IN ('Active','Inactive'))
    );
END
GO

IF OBJECT_ID(N'dbo.NotificationRules', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NotificationRules
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_NotificationRules_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        EventCode NVARCHAR(50) NOT NULL,
        Channel NVARCHAR(20) NOT NULL,
        RecipientType NVARCHAR(30) NOT NULL,
        TemplateId UNIQUEIDENTIFIER NULL,
        IsEnabled BIT NOT NULL CONSTRAINT DF_NotificationRules_IsEnabled DEFAULT 1,
        SendImmediately BIT NOT NULL CONSTRAINT DF_NotificationRules_SendImmediately DEFAULT 1,
        DelayMinutes INT NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_NotificationRules_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_NotificationRules_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_NotificationRules PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_NotificationRules_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_NotificationRules_Templates FOREIGN KEY (TemplateId) REFERENCES dbo.NotificationTemplates (Id),
        CONSTRAINT CK_NotificationRules_Channel CHECK (Channel IN ('Email','SMS','WhatsApp','Push','InApp')),
        CONSTRAINT CK_NotificationRules_RecipientType CHECK (RecipientType IN ('Guest','Customer','Staff','Manager','Department','User')),
        CONSTRAINT CK_NotificationRules_Status CHECK (Status IN ('Active','Inactive'))
    );
END
GO

IF OBJECT_ID(N'dbo.NotificationQueue', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NotificationQueue
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_NotificationQueue_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NULL,
        EventCode NVARCHAR(50) NOT NULL,
        Channel NVARCHAR(20) NOT NULL,
        RecipientType NVARCHAR(30) NOT NULL,
        RecipientName NVARCHAR(150) NULL,
        RecipientAddress NVARCHAR(300) NOT NULL,
        Subject NVARCHAR(300) NULL,
        Body NVARCHAR(MAX) NOT NULL,
        TemplateId UNIQUEIDENTIFIER NULL,
        LanguageCode NVARCHAR(10) NOT NULL CONSTRAINT DF_NotificationQueue_LanguageCode DEFAULT 'en-IN',
        RelatedEntityType NVARCHAR(50) NULL,
        RelatedEntityId UNIQUEIDENTIFIER NULL,
        Priority NVARCHAR(20) NOT NULL CONSTRAINT DF_NotificationQueue_Priority DEFAULT 'Normal',
        QueueStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_NotificationQueue_QueueStatus DEFAULT 'Pending',
        ScheduledOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_NotificationQueue_ScheduledOnUtc DEFAULT SYSUTCDATETIME(),
        SentOnUtc DATETIME2(7) NULL,
        AttemptCount INT NOT NULL CONSTRAINT DF_NotificationQueue_AttemptCount DEFAULT 0,
        MaxAttempts INT NOT NULL CONSTRAINT DF_NotificationQueue_MaxAttempts DEFAULT 3,
        LastAttemptOnUtc DATETIME2(7) NULL,
        LastError NVARCHAR(2000) NULL,
        ProviderName NVARCHAR(100) NULL,
        ProviderMessageId NVARCHAR(200) NULL,
        IdempotencyKey NVARCHAR(450) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_NotificationQueue_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_NotificationQueue PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_NotificationQueue_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_NotificationQueue_Templates FOREIGN KEY (TemplateId) REFERENCES dbo.NotificationTemplates (Id),
        CONSTRAINT CK_NotificationQueue_Channel CHECK (Channel IN ('Email','SMS','WhatsApp','Push','InApp')),
        CONSTRAINT CK_NotificationQueue_RecipientType CHECK (RecipientType IN ('Guest','Customer','Staff','Manager','Department','User')),
        CONSTRAINT CK_NotificationQueue_Priority CHECK (Priority IN ('Low','Normal','High','Urgent')),
        CONSTRAINT CK_NotificationQueue_Status CHECK (QueueStatus IN ('Pending','Processing','Sent','Failed','Cancelled','Skipped'))
    );
END
GO

IF OBJECT_ID(N'dbo.NotificationLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NotificationLogs
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_NotificationLogs_Id DEFAULT NEWSEQUENTIALID(),
        QueueId UNIQUEIDENTIFIER NULL,
        HotelId UNIQUEIDENTIFIER NULL,
        EventCode NVARCHAR(50) NOT NULL,
        Channel NVARCHAR(20) NOT NULL,
        RecipientType NVARCHAR(30) NOT NULL,
        RecipientName NVARCHAR(150) NULL,
        RecipientAddress NVARCHAR(300) NOT NULL,
        Subject NVARCHAR(300) NULL,
        Body NVARCHAR(MAX) NULL,
        TemplateId UNIQUEIDENTIFIER NULL,
        LanguageCode NVARCHAR(10) NOT NULL CONSTRAINT DF_NotificationLogs_LanguageCode DEFAULT 'en-IN',
        RelatedEntityType NVARCHAR(50) NULL,
        RelatedEntityId UNIQUEIDENTIFIER NULL,
        DeliveryStatus NVARCHAR(30) NOT NULL,
        ProviderName NVARCHAR(100) NULL,
        ProviderMessageId NVARCHAR(200) NULL,
        ErrorMessage NVARCHAR(2000) NULL,
        SentOnUtc DATETIME2(7) NULL,
        DeliveredOnUtc DATETIME2(7) NULL,
        FailedOnUtc DATETIME2(7) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_NotificationLogs_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_NotificationLogs PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_NotificationLogs_Queue FOREIGN KEY (QueueId) REFERENCES dbo.NotificationQueue (Id),
        CONSTRAINT FK_NotificationLogs_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT CK_NotificationLogs_Channel CHECK (Channel IN ('Email','SMS','WhatsApp','Push','InApp')),
        CONSTRAINT CK_NotificationLogs_Status CHECK (DeliveryStatus IN ('Sent','Delivered','Failed','Skipped','Cancelled','InvalidToken'))
    );
END
GO

IF OBJECT_ID(N'dbo.NotificationLogs', N'U') IS NOT NULL
   AND EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_NotificationLogs_Status' AND parent_object_id = OBJECT_ID(N'dbo.NotificationLogs'))
BEGIN
    ALTER TABLE dbo.NotificationLogs DROP CONSTRAINT CK_NotificationLogs_Status;
    ALTER TABLE dbo.NotificationLogs ADD CONSTRAINT CK_NotificationLogs_Status CHECK (DeliveryStatus IN ('Sent','Delivered','Failed','Skipped','Cancelled','InvalidToken'));
END
GO

IF OBJECT_ID(N'dbo.NotificationQueue', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.NotificationQueue', N'LanguageCode') IS NULL
    ALTER TABLE dbo.NotificationQueue ADD LanguageCode NVARCHAR(10) NOT NULL CONSTRAINT DF_NotificationQueue_LanguageCode_Compat DEFAULT 'en-IN';
GO
IF OBJECT_ID(N'dbo.NotificationLogs', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.NotificationLogs', N'TemplateId') IS NULL
    ALTER TABLE dbo.NotificationLogs ADD TemplateId UNIQUEIDENTIFIER NULL;
GO
IF OBJECT_ID(N'dbo.NotificationLogs', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.NotificationLogs', N'LanguageCode') IS NULL
    ALTER TABLE dbo.NotificationLogs ADD LanguageCode NVARCHAR(10) NOT NULL CONSTRAINT DF_NotificationLogs_LanguageCode_Compat DEFAULT 'en-IN';
GO

IF OBJECT_ID(N'dbo.NotificationAttachments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NotificationAttachments
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_NotificationAttachments_Id DEFAULT NEWSEQUENTIALID(),
        QueueId UNIQUEIDENTIFIER NOT NULL,
        FileName NVARCHAR(255) NOT NULL,
        FileUrl NVARCHAR(1000) NULL,
        FileStoragePath NVARCHAR(1000) NULL,
        ContentType NVARCHAR(100) NULL,
        FileSizeInBytes BIGINT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_NotificationAttachments_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_NotificationAttachments PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_NotificationAttachments_Queue FOREIGN KEY (QueueId) REFERENCES dbo.NotificationQueue (Id) ON DELETE CASCADE
    );
END
GO

IF OBJECT_ID(N'dbo.NotificationProviderSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NotificationProviderSettings
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_NotificationProviderSettings_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NULL,
        Channel NVARCHAR(20) NOT NULL,
        ProviderName NVARCHAR(100) NOT NULL,
        ApiBaseUrl NVARCHAR(1000) NULL,
        ApiKeyReference NVARCHAR(250) NULL,
        SecretReference NVARCHAR(250) NULL,
        SenderName NVARCHAR(150) NULL,
        SenderEmail NVARCHAR(254) NULL,
        SenderPhone NVARCHAR(30) NULL,
        Environment NVARCHAR(20) NOT NULL CONSTRAINT DF_NotificationProviderSettings_Environment DEFAULT 'Sandbox',
        IsDefault BIT NOT NULL CONSTRAINT DF_NotificationProviderSettings_IsDefault DEFAULT 0,
        IsEnabled BIT NOT NULL CONSTRAINT DF_NotificationProviderSettings_IsEnabled DEFAULT 1,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_NotificationProviderSettings_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_NotificationProviderSettings_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_NotificationProviderSettings PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_NotificationProviderSettings_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT CK_NotificationProviderSettings_Channel CHECK (Channel IN ('Email','SMS','WhatsApp','Push','InApp')),
        CONSTRAINT CK_NotificationProviderSettings_Environment CHECK (Environment IN ('Sandbox','Production')),
        CONSTRAINT CK_NotificationProviderSettings_Status CHECK (Status IN ('Active','Inactive'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NotificationQueue_Status_Scheduled' AND object_id = OBJECT_ID(N'dbo.NotificationQueue'))
    CREATE INDEX IX_NotificationQueue_Status_Scheduled ON dbo.NotificationQueue (QueueStatus, ScheduledOnUtc, Priority);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NotificationQueue_Cleanup' AND object_id = OBJECT_ID(N'dbo.NotificationQueue'))
    CREATE INDEX IX_NotificationQueue_Cleanup ON dbo.NotificationQueue (QueueStatus, CreatedOnUtc) INCLUDE (Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_NotificationTemplates_Global_Code_Channel_Language' AND object_id = OBJECT_ID(N'dbo.NotificationTemplates'))
    CREATE UNIQUE INDEX UX_NotificationTemplates_Global_Code_Channel_Language
    ON dbo.NotificationTemplates (TemplateCode, Channel, LanguageCode)
    WHERE HotelId IS NULL AND Status = 'Active' AND IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_NotificationTemplates_Hotel_Code_Channel_Language' AND object_id = OBJECT_ID(N'dbo.NotificationTemplates'))
    CREATE UNIQUE INDEX UX_NotificationTemplates_Hotel_Code_Channel_Language
    ON dbo.NotificationTemplates (HotelId, TemplateCode, Channel, LanguageCode)
    WHERE HotelId IS NOT NULL AND Status = 'Active' AND IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NotificationTemplates_Type_Channel' AND object_id = OBJECT_ID(N'dbo.NotificationTemplates'))
    CREATE INDEX IX_NotificationTemplates_Type_Channel ON dbo.NotificationTemplates (TemplateType, Channel, Status);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_NotificationRules_Hotel_Event_Channel_Recipient' AND object_id = OBJECT_ID(N'dbo.NotificationRules'))
    CREATE UNIQUE INDEX UX_NotificationRules_Hotel_Event_Channel_Recipient
    ON dbo.NotificationRules (HotelId, EventCode, Channel, RecipientType)
    WHERE Status = 'Active';
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NotificationQueue_RelatedEntity' AND object_id = OBJECT_ID(N'dbo.NotificationQueue'))
    CREATE INDEX IX_NotificationQueue_RelatedEntity ON dbo.NotificationQueue (RelatedEntityType, RelatedEntityId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NotificationQueue_Hotel_Event' AND object_id = OBJECT_ID(N'dbo.NotificationQueue'))
    CREATE INDEX IX_NotificationQueue_Hotel_Event ON dbo.NotificationQueue (HotelId, EventCode, Channel);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_NotificationQueue_IdempotencyKey' AND object_id = OBJECT_ID(N'dbo.NotificationQueue'))
    CREATE UNIQUE INDEX UX_NotificationQueue_IdempotencyKey ON dbo.NotificationQueue (IdempotencyKey) WHERE IdempotencyKey IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NotificationLogs_Hotel_Date' AND object_id = OBJECT_ID(N'dbo.NotificationLogs'))
    CREATE INDEX IX_NotificationLogs_Hotel_Date ON dbo.NotificationLogs (HotelId, CreatedOnUtc, DeliveryStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NotificationLogs_Cleanup' AND object_id = OBJECT_ID(N'dbo.NotificationLogs'))
    CREATE INDEX IX_NotificationLogs_Cleanup ON dbo.NotificationLogs (CreatedOnUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NotificationLogs_RelatedEntity' AND object_id = OBJECT_ID(N'dbo.NotificationLogs'))
    CREATE INDEX IX_NotificationLogs_RelatedEntity ON dbo.NotificationLogs (RelatedEntityType, RelatedEntityId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NotificationLogs_Recipient' AND object_id = OBJECT_ID(N'dbo.NotificationLogs'))
    CREATE INDEX IX_NotificationLogs_Recipient ON dbo.NotificationLogs (RecipientAddress, Channel);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NotificationAttachments_QueueId' AND object_id = OBJECT_ID(N'dbo.NotificationAttachments'))
    CREATE INDEX IX_NotificationAttachments_QueueId ON dbo.NotificationAttachments (QueueId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NotificationProviderSettings_Hotel_Channel' AND object_id = OBJECT_ID(N'dbo.NotificationProviderSettings'))
    CREATE INDEX IX_NotificationProviderSettings_Hotel_Channel
    ON dbo.NotificationProviderSettings (HotelId, Channel, IsEnabled, Status);
GO

MERGE dbo.NotificationTemplateVariables AS target
USING
(
    VALUES
    ('BookingConfirmation','GuestName','Guest full name','Raj Patel'),
    ('BookingConfirmation','BookingNumber','Booking number','BK-2026-000101'),
    ('BookingConfirmation','HotelName','Hotel name','Atithi Grand Pune'),
    ('BookingConfirmation','CheckInDate','Check-in date','20-May-2026'),
    ('BookingConfirmation','CheckoutDate','Checkout date','22-May-2026'),
    ('BookingConfirmation','GrandTotalAmount','Grand total amount','INR 10640.00'),
    ('PaymentReceipt','ReceiptNumber','Receipt number','RCT-2026-000001'),
    ('PaymentReceipt','PaymentAmount','Payment amount','INR 5000.00'),
    ('InvoiceGenerated','InvoiceNumber','Invoice number','INV-2026-000001')
) AS source (TemplateType, VariableName, Description, ExampleValue)
ON target.TemplateType = source.TemplateType AND target.VariableName = source.VariableName
WHEN MATCHED THEN UPDATE SET Description = source.Description, ExampleValue = source.ExampleValue, Status = 'Active'
WHEN NOT MATCHED THEN INSERT (TemplateType, VariableName, Description, ExampleValue, Status)
VALUES (source.TemplateType, source.VariableName, source.Description, source.ExampleValue, 'Active');
GO

MERGE dbo.NotificationTemplates AS target
USING
(
    VALUES
    ('BOOKING_CONFIRMED','Booking Confirmation Email','BookingConfirmation','Email','en-IN',
        'Booking Confirmed - {{BookingNumber}}',
        'Dear {{GuestName}},' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10) +
        'Your booking at {{HotelName}} is confirmed.' + CHAR(13) + CHAR(10) +
        'Booking Number: {{BookingNumber}}' + CHAR(13) + CHAR(10) +
        'Check-in: {{CheckInDate}}' + CHAR(13) + CHAR(10) +
        'Checkout: {{CheckoutDate}}' + CHAR(13) + CHAR(10) +
        'Total Amount: {{GrandTotalAmount}}' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10) +
        'Thank you,' + CHAR(13) + CHAR(10) + '{{HotelName}}'),
    ('BOOKING_CANCELLED','Booking Cancellation Email','BookingCancellation','Email','en-IN',
        'Booking Cancelled - {{BookingNumber}}',
        'Dear {{GuestName}},' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10) +
        'Your booking {{BookingNumber}} has been cancelled.' + CHAR(13) + CHAR(10) +
        'For assistance, contact {{HotelPhone}}.' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10) +
        '{{HotelName}}'),
    ('PAYMENT_RECEIVED','Payment Receipt Email','PaymentReceipt','Email','en-IN',
        'Payment Received - {{ReceiptNumber}}',
        'Dear {{GuestName}},' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10) +
        'We have received your payment.' + CHAR(13) + CHAR(10) +
        'Booking Number: {{BookingNumber}}' + CHAR(13) + CHAR(10) +
        'Receipt Number: {{ReceiptNumber}}' + CHAR(13) + CHAR(10) +
        'Amount Paid: {{PaymentAmount}}' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10) +
        'Thank you,' + CHAR(13) + CHAR(10) + '{{HotelName}}'),
    ('REFUND_PROCESSED','Refund Processed Email','RefundProcessed','Email','en-IN',
        'Refund Processed - {{BookingNumber}}',
        'Dear {{GuestName}},' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10) +
        'Your refund for booking {{BookingNumber}} has been processed.' + CHAR(13) + CHAR(10) +
        'Refund Amount: {{RefundAmount}}' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10) +
        '{{HotelName}}'),
    ('INVOICE_GENERATED','Invoice Generated Email','InvoiceGenerated','Email','en-IN',
        'Invoice Generated - {{InvoiceNumber}}',
        'Dear {{GuestName}},' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10) +
        'Your invoice has been generated.' + CHAR(13) + CHAR(10) +
        'Invoice Number: {{InvoiceNumber}}' + CHAR(13) + CHAR(10) +
        'Booking Number: {{BookingNumber}}' + CHAR(13) + CHAR(10) +
        'Invoice Amount: {{InvoiceAmount}}' + CHAR(13) + CHAR(10) + CHAR(13) + CHAR(10) +
        'Thank you,' + CHAR(13) + CHAR(10) + '{{HotelName}}')
    ,('OTA_IMPORT_FAILED','OTA Import Failed In-App','OperationalAlert','InApp','en-IN','OTA import failed','{{ChannelName}} import needs review for {{HotelName}}.')
    ,('OTA_IMPORT_FAILED','OTA Import Failed Push','OperationalAlert','Push','en-IN','OTA import failed','An OTA import needs review.')
    ,('OTA_IMPORT_FAILED','OTA Import Failed In-App Marathi','OperationalAlert','InApp','mr-IN',N'OTA आयात अयशस्वी',N'{{HotelName}} साठी {{ChannelName}} आयात तपासणे आवश्यक आहे.')
    ,('OTA_IMPORT_FAILED','OTA Import Failed Push Marathi','OperationalAlert','Push','mr-IN',N'OTA आयात अयशस्वी',N'OTA आयात तपासणे आवश्यक आहे.')
    ,('OTA_BOOKING_RECEIVED','OTA Booking Received In-App','OperationalAlert','InApp','en-IN','OTA booking received','New {{ChannelName}} booking {{BookingNumber}} received.')
    ,('OTA_BOOKING_RECEIVED','OTA Booking Received Push','OperationalAlert','Push','en-IN','OTA booking received','A new OTA booking was received.')
    ,('OTA_BOOKING_RECEIVED','OTA Booking Received In-App Marathi','OperationalAlert','InApp','mr-IN',N'OTA बुकिंग प्राप्त',N'नवीन {{ChannelName}} बुकिंग {{BookingNumber}} प्राप्त झाले.')
    ,('OTA_BOOKING_RECEIVED','OTA Booking Received Push Marathi','OperationalAlert','Push','mr-IN',N'OTA बुकिंग प्राप्त',N'नवीन OTA बुकिंग प्राप्त झाले.')
    ,('PAYMENT_RECEIVED','Payment Received In-App','PaymentReceipt','InApp','en-IN','Payment received','Payment {{PaymentAmount}} received for booking {{BookingNumber}}.')
    ,('PAYMENT_RECEIVED','Payment Received Push','PaymentReceipt','Push','en-IN','Payment received','A booking payment was received.')
    ,('PAYMENT_RECEIVED','Payment Received In-App Marathi','PaymentReceipt','InApp','mr-IN',N'पेमेंट प्राप्त',N'बुकिंग {{BookingNumber}} साठी {{PaymentAmount}} पेमेंट प्राप्त झाले.')
    ,('PAYMENT_RECEIVED','Payment Received Push Marathi','PaymentReceipt','Push','mr-IN',N'पेमेंट प्राप्त',N'बुकिंग पेमेंट प्राप्त झाले.')
    ,('PAYMENT_FAILED','Payment Failed In-App','PaymentAlert','InApp','en-IN','Payment failed','Payment failed for booking {{BookingNumber}}.')
    ,('PAYMENT_FAILED','Payment Failed Push','PaymentAlert','Push','en-IN','Payment failed','A booking payment failed.')
    ,('PAYMENT_FAILED','Payment Failed In-App Marathi','PaymentAlert','InApp','mr-IN',N'पेमेंट अयशस्वी',N'बुकिंग {{BookingNumber}} साठी पेमेंट अयशस्वी झाले.')
    ,('PAYMENT_FAILED','Payment Failed Push Marathi','PaymentAlert','Push','mr-IN',N'पेमेंट अयशस्वी',N'बुकिंग पेमेंट अयशस्वी झाले.')
    ,('ROOM_READY','Room Ready In-App','HousekeepingAlert','InApp','en-IN','Room ready','Room {{RoomNumber}} is ready for {{GuestName}}.')
    ,('ROOM_READY','Room Ready Push','HousekeepingAlert','Push','en-IN','Room ready','A room is ready for arrival.')
    ,('ROOM_READY','Room Ready In-App Marathi','HousekeepingAlert','InApp','mr-IN',N'रूम तयार',N'{{GuestName}} साठी रूम {{RoomNumber}} तयार आहे.')
    ,('ROOM_READY','Room Ready Push Marathi','HousekeepingAlert','Push','mr-IN',N'रूम तयार',N'आगमनासाठी रूम तयार आहे.')
    ,('HOUSEKEEPING_TASK_ASSIGNED','Housekeeping Task Assigned In-App','HousekeepingAlert','InApp','en-IN','Housekeeping task assigned','Task {{TaskNumber}} assigned for room {{RoomNumber}}.')
    ,('HOUSEKEEPING_TASK_ASSIGNED','Housekeeping Task Assigned Push','HousekeepingAlert','Push','en-IN','Housekeeping task assigned','A housekeeping task was assigned.')
    ,('HOUSEKEEPING_TASK_ASSIGNED','Housekeeping Task Assigned In-App Marathi','HousekeepingAlert','InApp','mr-IN',N'हाउसकीपिंग काम दिले',N'रूम {{RoomNumber}} साठी काम {{TaskNumber}} दिले आहे.')
    ,('HOUSEKEEPING_TASK_ASSIGNED','Housekeeping Task Assigned Push Marathi','HousekeepingAlert','Push','mr-IN',N'हाउसकीपिंग काम दिले',N'हाउसकीपिंग काम दिले आहे.')
    ,('MAINTENANCE_REQUEST_CREATED','Maintenance Request Created In-App','MaintenanceAlert','InApp','en-IN','Maintenance request created','Maintenance request {{RequestNumber}} needs attention.')
    ,('MAINTENANCE_REQUEST_CREATED','Maintenance Request Created Push','MaintenanceAlert','Push','en-IN','Maintenance request created','A maintenance request needs attention.')
    ,('MAINTENANCE_REQUEST_CREATED','Maintenance Request Created In-App Marathi','MaintenanceAlert','InApp','mr-IN',N'मेंटेनन्स विनंती तयार',N'मेंटेनन्स विनंती {{RequestNumber}} तपासणे आवश्यक आहे.')
    ,('MAINTENANCE_REQUEST_CREATED','Maintenance Request Created Push Marathi','MaintenanceAlert','Push','mr-IN',N'मेंटेनन्स विनंती तयार',N'मेंटेनन्स विनंती तपासणे आवश्यक आहे.')
    ,('URGENT_MAINTENANCE','Urgent Maintenance In-App','MaintenanceAlert','InApp','en-IN','Urgent maintenance','Urgent maintenance alert for {{LocationName}}.')
    ,('URGENT_MAINTENANCE','Urgent Maintenance Push','MaintenanceAlert','Push','en-IN','Urgent maintenance','Urgent maintenance needs attention.')
    ,('URGENT_MAINTENANCE','Urgent Maintenance In-App Marathi','MaintenanceAlert','InApp','mr-IN',N'तातडीचे मेंटेनन्स',N'{{LocationName}} साठी तातडीचा मेंटेनन्स अलर्ट.')
    ,('URGENT_MAINTENANCE','Urgent Maintenance Push Marathi','MaintenanceAlert','Push','mr-IN',N'तातडीचे मेंटेनन्स',N'तातडीचे मेंटेनन्स तपासणे आवश्यक आहे.')
    ,('LINEN_STOCK_LOW','Linen Stock Low In-App','LinenAlert','InApp','en-IN','Linen stock low','{{ItemName}} linen stock is below par level.')
    ,('LINEN_STOCK_LOW','Linen Stock Low Push','LinenAlert','Push','en-IN','Linen stock low','A linen item is below par level.')
    ,('LINEN_STOCK_LOW','Linen Stock Low In-App Marathi','LinenAlert','InApp','mr-IN',N'लिनेन स्टॉक कमी',N'{{ItemName}} लिनेन स्टॉक आवश्यक पातळीपेक्षा कमी आहे.')
    ,('LINEN_STOCK_LOW','Linen Stock Low Push Marathi','LinenAlert','Push','mr-IN',N'लिनेन स्टॉक कमी',N'लिनेन स्टॉक कमी आहे.')
    ,('NIGHT_AUDIT_BLOCKED','Night Audit Blocked In-App','NightAuditAlert','InApp','en-IN','Night audit blocked','Night audit is blocked by {{BlockReason}}.')
    ,('NIGHT_AUDIT_BLOCKED','Night Audit Blocked Push','NightAuditAlert','Push','en-IN','Night audit blocked','Night audit needs attention.')
    ,('NIGHT_AUDIT_BLOCKED','Night Audit Blocked In-App Marathi','NightAuditAlert','InApp','mr-IN',N'नाईट ऑडिट थांबले',N'{{BlockReason}} मुळे नाईट ऑडिट थांबले आहे.')
    ,('NIGHT_AUDIT_BLOCKED','Night Audit Blocked Push Marathi','NightAuditAlert','Push','mr-IN',N'नाईट ऑडिट थांबले',N'नाईट ऑडिट तपासणे आवश्यक आहे.')
    ,('ACCOUNTING_POSTING_FAILED','Accounting Posting Failed In-App','AccountingAlert','InApp','en-IN','Accounting posting failed','Posting failed for {{DocumentNumber}}.')
    ,('ACCOUNTING_POSTING_FAILED','Accounting Posting Failed Push','AccountingAlert','Push','en-IN','Accounting posting failed','An accounting posting failed.')
    ,('ACCOUNTING_POSTING_FAILED','Accounting Posting Failed In-App Marathi','AccountingAlert','InApp','mr-IN',N'अकाउंटिंग पोस्टिंग अयशस्वी',N'{{DocumentNumber}} साठी पोस्टिंग अयशस्वी झाले.')
    ,('ACCOUNTING_POSTING_FAILED','Accounting Posting Failed Push Marathi','AccountingAlert','Push','mr-IN',N'अकाउंटिंग पोस्टिंग अयशस्वी',N'अकाउंटिंग पोस्टिंग अयशस्वी झाले.')
) AS source (TemplateCode, TemplateName, TemplateType, Channel, LanguageCode, SubjectTemplate, BodyTemplate)
ON target.HotelId IS NULL
   AND target.TemplateCode = source.TemplateCode
   AND target.Channel = source.Channel
   AND COALESCE(target.LanguageCode, 'en-IN') = source.LanguageCode
WHEN MATCHED THEN UPDATE SET
    TemplateName = source.TemplateName,
    TemplateType = source.TemplateType,
    LanguageCode = source.LanguageCode,
    SubjectTemplate = source.SubjectTemplate,
    BodyTemplate = source.BodyTemplate,
    Subject = source.SubjectTemplate,
    Body = source.BodyTemplate,
    IsDefault = 1,
    Status = 'Active',
    IsDeleted = 0,
    ModifiedOnUtc = SYSUTCDATETIME()
WHEN NOT MATCHED THEN INSERT
    (HotelId, TemplateCode, TemplateName, TemplateType, Channel, LanguageCode, SubjectTemplate, BodyTemplate, Subject, Body, IsHtml, IsDefault, Status, CreatedOnUtc)
VALUES
    (NULL, source.TemplateCode, source.TemplateName, source.TemplateType, source.Channel, source.LanguageCode, source.SubjectTemplate, source.BodyTemplate, source.SubjectTemplate, source.BodyTemplate, 0, 1, 'Active', SYSUTCDATETIME());
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationTemplate_List
    @Page INT = 1,
    @PageSize INT = 20,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @TemplateCode NVARCHAR(50) = NULL,
    @TemplateType NVARCHAR(50) = NULL,
    @Channel NVARCHAR(20) = NULL,
    @LanguageCode NVARCHAR(10) = NULL,
    @Status NVARCHAR(20) = NULL,
    @Search NVARCHAR(200) = NULL,
    @Sort NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 20 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;

    SELECT
        nt.Id, nt.HotelId, h.HotelName,
        nt.TemplateCode, nt.TemplateName, nt.TemplateType, nt.Channel,
        COALESCE(nt.LanguageCode, 'en-IN') AS LanguageCode,
        COALESCE(nt.SubjectTemplate, nt.Subject) AS SubjectTemplate,
        COALESCE(nt.BodyTemplate, nt.Body) AS BodyTemplate,
        ISNULL(nt.IsHtml, 0) AS IsHtml,
        nt.IsDefault, nt.Status, nt.RowVersion,
        COUNT(1) OVER() AS TotalCount
    FROM dbo.NotificationTemplates nt
    LEFT JOIN dbo.Hotels h ON h.HotelId = nt.HotelId
    WHERE ISNULL(nt.IsDeleted, 0) = 0
      AND (@HotelId IS NULL OR nt.HotelId = @HotelId)
      AND (@TemplateCode IS NULL OR nt.TemplateCode = @TemplateCode)
      AND (@TemplateType IS NULL OR nt.TemplateType = @TemplateType)
      AND (@Channel IS NULL OR nt.Channel = @Channel)
      AND (@LanguageCode IS NULL OR COALESCE(nt.LanguageCode, 'en-IN') = @LanguageCode)
      AND (@Status IS NULL OR nt.Status = @Status)
      AND (@Search IS NULL OR nt.TemplateCode LIKE CONCAT('%', @Search, '%') OR nt.TemplateName LIKE CONCAT('%', @Search, '%'))
    ORDER BY nt.TemplateCode, nt.Channel, COALESCE(nt.LanguageCode, 'en-IN')
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationTemplate_Get
    @Id UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 1
        nt.Id, nt.HotelId, h.HotelName,
        nt.TemplateCode, nt.TemplateName, nt.TemplateType, nt.Channel,
        COALESCE(nt.LanguageCode, 'en-IN') AS LanguageCode,
        COALESCE(nt.SubjectTemplate, nt.Subject) AS SubjectTemplate,
        COALESCE(nt.BodyTemplate, nt.Body) AS BodyTemplate,
        ISNULL(nt.IsHtml, 0) AS IsHtml,
        nt.IsDefault, nt.Status, nt.RowVersion
    FROM dbo.NotificationTemplates nt
    LEFT JOIN dbo.Hotels h ON h.HotelId = nt.HotelId
    WHERE nt.Id = @Id AND ISNULL(nt.IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationTemplate_SelectLocalized
    @HotelId UNIQUEIDENTIFIER = NULL,
    @TemplateCode NVARCHAR(50),
    @Channel NVARCHAR(20),
    @LanguageCode NVARCHAR(10) = 'en-IN',
    @HotelDefaultLanguageCode NVARCHAR(10) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @LanguageCode = ISNULL(NULLIF(@LanguageCode, N''), N'en-IN');
    SET @HotelDefaultLanguageCode = ISNULL(NULLIF(@HotelDefaultLanguageCode, N''), N'en-IN');

    SELECT TOP (1)
        nt.Id, nt.HotelId, h.HotelName,
        nt.TemplateCode, nt.TemplateName, nt.TemplateType, nt.Channel,
        COALESCE(nt.LanguageCode, 'en-IN') AS LanguageCode,
        COALESCE(nt.SubjectTemplate, nt.Subject) AS SubjectTemplate,
        COALESCE(nt.BodyTemplate, nt.Body) AS BodyTemplate,
        ISNULL(nt.IsHtml, 0) AS IsHtml,
        nt.IsDefault, nt.Status, nt.RowVersion
    FROM dbo.NotificationTemplates nt
    LEFT JOIN dbo.Hotels h ON h.HotelId = nt.HotelId
    WHERE ISNULL(nt.IsDeleted, 0) = 0
      AND nt.Status = N'Active'
      AND UPPER(nt.TemplateCode) = UPPER(@TemplateCode)
      AND nt.Channel = @Channel
      AND (nt.HotelId = @HotelId OR nt.HotelId IS NULL)
    ORDER BY
      CASE
        WHEN COALESCE(nt.LanguageCode, N'en-IN') = @LanguageCode THEN 0
        WHEN COALESCE(nt.LanguageCode, N'en-IN') = @HotelDefaultLanguageCode THEN 1
        WHEN COALESCE(nt.LanguageCode, N'en-IN') = N'en-IN' THEN 2
        ELSE 3
      END,
      CASE WHEN nt.HotelId = @HotelId THEN 0 ELSE 1 END,
      nt.IsDefault DESC,
      nt.ModifiedOnUtc DESC,
      nt.CreatedOnUtc DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationTemplate_Save
    @Id UNIQUEIDENTIFIER = NULL,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @TemplateCode NVARCHAR(50),
    @TemplateName NVARCHAR(150),
    @TemplateType NVARCHAR(50),
    @Channel NVARCHAR(20),
    @LanguageCode NVARCHAR(10) = 'en-IN',
    @SubjectTemplate NVARCHAR(300) = NULL,
    @BodyTemplate NVARCHAR(MAX),
    @IsHtml BIT = 0,
    @IsDefault BIT = 0,
    @Status NVARCHAR(20) = 'Active',
    @ActorId UNIQUEIDENTIFIER = NULL,
    @RowVersion VARBINARY(8) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @Id IS NULL OR @Id = '00000000-0000-0000-0000-000000000000'
    BEGIN
        SET @Id = NEWID();
        INSERT INTO dbo.NotificationTemplates
            (Id, HotelId, TemplateCode, TemplateName, TemplateType, Channel, LanguageCode, SubjectTemplate, BodyTemplate, Subject, Body, IsHtml, IsDefault, Status, CreatedBy, CreatedOnUtc)
        VALUES
            (@Id, @HotelId, UPPER(@TemplateCode), @TemplateName, @TemplateType, @Channel, ISNULL(@LanguageCode, 'en-IN'), @SubjectTemplate, @BodyTemplate, @SubjectTemplate, @BodyTemplate, @IsHtml, @IsDefault, @Status, @ActorId, SYSUTCDATETIME());
    END
    ELSE
    BEGIN
        UPDATE dbo.NotificationTemplates
        SET HotelId = @HotelId,
            TemplateCode = UPPER(@TemplateCode),
            TemplateName = @TemplateName,
            TemplateType = @TemplateType,
            Channel = @Channel,
            LanguageCode = ISNULL(@LanguageCode, 'en-IN'),
            SubjectTemplate = @SubjectTemplate,
            BodyTemplate = @BodyTemplate,
            Subject = @SubjectTemplate,
            Body = @BodyTemplate,
            IsHtml = @IsHtml,
            IsDefault = @IsDefault,
            Status = @Status,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @Id AND ISNULL(IsDeleted, 0) = 0;
    END

    EXEC dbo.sp_NotificationTemplate_Get @Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationTemplate_Delete
    @Id UNIQUEIDENTIFIER,
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.NotificationTemplates
    SET IsDeleted = 1, Status = 'Inactive', IsDefault = 0, ModifiedBy = @ActorId, ModifiedOnUtc = SYSUTCDATETIME()
    WHERE Id = @Id AND ISNULL(IsDeleted, 0) = 0;
    SELECT @@ROWCOUNT;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationTemplateVariables_List
    @TemplateType NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, TemplateType, VariableName, Description, ExampleValue, Status
    FROM dbo.NotificationTemplateVariables
    WHERE (@TemplateType IS NULL OR TemplateType = @TemplateType)
      AND Status = 'Active'
    ORDER BY TemplateType, VariableName;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_Enqueue
    @HotelId UNIQUEIDENTIFIER = NULL,
    @EventCode NVARCHAR(50),
    @Channel NVARCHAR(20),
    @RecipientType NVARCHAR(30),
    @RecipientName NVARCHAR(150) = NULL,
    @RecipientAddress NVARCHAR(300),
    @Subject NVARCHAR(300) = NULL,
    @Body NVARCHAR(MAX),
    @TemplateId UNIQUEIDENTIFIER = NULL,
    @LanguageCode NVARCHAR(10) = 'en-IN',
    @RelatedEntityType NVARCHAR(50) = NULL,
    @RelatedEntityId UNIQUEIDENTIFIER = NULL,
    @Priority NVARCHAR(20) = 'Normal',
    @ScheduledOnUtc DATETIME2(7) = NULL,
    @MaxAttempts INT = 3,
    @IdempotencyKey NVARCHAR(450) = NULL,
    @CreatedBy UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Id UNIQUEIDENTIFIER;
    SELECT TOP 1 @Id = Id FROM dbo.NotificationQueue WHERE @IdempotencyKey IS NOT NULL AND IdempotencyKey = @IdempotencyKey;
    IF @Id IS NULL
    BEGIN
        SET @Id = NEWID();
        INSERT INTO dbo.NotificationQueue
            (Id, HotelId, EventCode, Channel, RecipientType, RecipientName, RecipientAddress, Subject, Body, TemplateId, LanguageCode, RelatedEntityType, RelatedEntityId, Priority, ScheduledOnUtc, MaxAttempts, IdempotencyKey, CreatedBy)
        VALUES
            (@Id, @HotelId, @EventCode, @Channel, @RecipientType, @RecipientName, @RecipientAddress, @Subject, @Body, @TemplateId, ISNULL(@LanguageCode, 'en-IN'), @RelatedEntityType, @RelatedEntityId, @Priority, ISNULL(@ScheduledOnUtc, SYSUTCDATETIME()), @MaxAttempts, @IdempotencyKey, @CreatedBy);
    END
    EXEC dbo.sp_NotificationQueue_Get @Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_Get
    @Id UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 1 *, CAST(1 AS INT) AS TotalCount
    FROM dbo.NotificationQueue
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_List
    @Page INT = 1,
    @PageSize INT = 20,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @EventCode NVARCHAR(50) = NULL,
    @Channel NVARCHAR(20) = NULL,
    @QueueStatus NVARCHAR(30) = NULL,
    @Recipient NVARCHAR(200) = NULL,
    @ScheduledFromUtc DATETIME2(7) = NULL,
    @ScheduledToUtc DATETIME2(7) = NULL,
    @RelatedEntityType NVARCHAR(50) = NULL,
    @RelatedEntityId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 20 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;
    WITH Rows AS
    (
        SELECT *, COUNT(1) OVER() AS TotalCount
        FROM dbo.NotificationQueue
        WHERE (@HotelId IS NULL OR HotelId = @HotelId)
          AND (@EventCode IS NULL OR EventCode = @EventCode)
          AND (@Channel IS NULL OR Channel = @Channel)
          AND (@QueueStatus IS NULL OR QueueStatus = @QueueStatus)
          AND (@Recipient IS NULL OR RecipientAddress LIKE CONCAT('%', @Recipient, '%') OR RecipientName LIKE CONCAT('%', @Recipient, '%'))
          AND (@ScheduledFromUtc IS NULL OR ScheduledOnUtc >= @ScheduledFromUtc)
          AND (@ScheduledToUtc IS NULL OR ScheduledOnUtc <= @ScheduledToUtc)
          AND (@RelatedEntityType IS NULL OR RelatedEntityType = @RelatedEntityType)
          AND (@RelatedEntityId IS NULL OR RelatedEntityId = @RelatedEntityId)
    )
    SELECT * FROM Rows ORDER BY CreatedOnUtc DESC OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_ClaimDue
    @BatchSize INT = 25,
    @NowUtc DATETIME2(7),
    @ProcessingTimeoutMinutes INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    ;WITH DueRows AS
    (
        SELECT TOP (@BatchSize) *
        FROM dbo.NotificationQueue WITH (UPDLOCK, READPAST, ROWLOCK, READCOMMITTEDLOCK)
        WHERE (QueueStatus = 'Pending' AND ScheduledOnUtc <= @NowUtc)
           OR (QueueStatus = 'Processing' AND LastAttemptOnUtc < DATEADD(MINUTE, -@ProcessingTimeoutMinutes, @NowUtc))
        ORDER BY CASE Priority WHEN 'Urgent' THEN 0 WHEN 'High' THEN 1 WHEN 'Normal' THEN 2 ELSE 3 END, ScheduledOnUtc
    )
    UPDATE DueRows
    SET QueueStatus = 'Processing',
        AttemptCount = AttemptCount + 1,
        LastAttemptOnUtc = @NowUtc
    OUTPUT inserted.*;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_MarkSent
    @QueueId UNIQUEIDENTIFIER,
    @ProviderName NVARCHAR(100),
    @ProviderMessageId NVARCHAR(200) = NULL,
    @SentOnUtc DATETIME2(7),
    @ExpectedAttemptCount INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SentRows TABLE
    (
        Id UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NULL,
        EventCode NVARCHAR(50) NOT NULL,
        Channel NVARCHAR(20) NOT NULL,
        RecipientType NVARCHAR(30) NOT NULL,
        RecipientName NVARCHAR(150) NULL,
        RecipientAddress NVARCHAR(300) NOT NULL,
        Subject NVARCHAR(300) NULL,
        Body NVARCHAR(MAX) NOT NULL,
        TemplateId UNIQUEIDENTIFIER NULL,
        LanguageCode NVARCHAR(10) NOT NULL,
        RelatedEntityType NVARCHAR(50) NULL,
        RelatedEntityId UNIQUEIDENTIFIER NULL
    );

    UPDATE dbo.NotificationQueue
    SET QueueStatus = 'Sent', SentOnUtc = @SentOnUtc, ProviderName = @ProviderName, ProviderMessageId = @ProviderMessageId, LastError = NULL
    OUTPUT inserted.Id, inserted.HotelId, inserted.EventCode, inserted.Channel, inserted.RecipientType, inserted.RecipientName,
           inserted.RecipientAddress, inserted.Subject, inserted.Body, inserted.TemplateId, inserted.LanguageCode,
           inserted.RelatedEntityType, inserted.RelatedEntityId
    INTO @SentRows
    WHERE Id = @QueueId
      AND QueueStatus = 'Processing'
      AND (@ExpectedAttemptCount IS NULL OR AttemptCount = @ExpectedAttemptCount);

    INSERT INTO dbo.NotificationLogs
        (QueueId, HotelId, EventCode, Channel, RecipientType, RecipientName, RecipientAddress, Subject, Body, TemplateId, LanguageCode, RelatedEntityType, RelatedEntityId, DeliveryStatus, ProviderName, ProviderMessageId, SentOnUtc)
    SELECT Id, HotelId, EventCode, Channel, RecipientType, RecipientName, RecipientAddress, Subject, Body, TemplateId, LanguageCode, RelatedEntityType, RelatedEntityId, 'Sent', @ProviderName, @ProviderMessageId, @SentOnUtc
    FROM @SentRows;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_RetryFailedDue
    @BatchSize INT = 25,
    @NowUtc DATETIME2(7)
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    ;WITH RetryRows AS
    (
        SELECT TOP (@BatchSize) *
        FROM dbo.NotificationQueue WITH (UPDLOCK, READPAST, ROWLOCK, READCOMMITTEDLOCK)
        WHERE QueueStatus = 'Failed'
          AND AttemptCount < MaxAttempts
          AND ScheduledOnUtc <= @NowUtc
        ORDER BY CASE Priority WHEN 'Urgent' THEN 0 WHEN 'High' THEN 1 WHEN 'Normal' THEN 2 ELSE 3 END, ScheduledOnUtc
    )
    UPDATE RetryRows
    SET QueueStatus = 'Pending',
        ScheduledOnUtc = @NowUtc,
        LastError = NULL
    OUTPUT inserted.*;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_MarkFailed
    @QueueId UNIQUEIDENTIFIER,
    @ProviderName NVARCHAR(100),
    @ErrorMessage NVARCHAR(2000),
    @FailedOnUtc DATETIME2(7),
    @RetryDelayMinutes INT = 5,
    @ExpectedAttemptCount INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FailedRows TABLE
    (
        Id UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NULL,
        EventCode NVARCHAR(50) NOT NULL,
        Channel NVARCHAR(20) NOT NULL,
        RecipientType NVARCHAR(30) NOT NULL,
        RecipientName NVARCHAR(150) NULL,
        RecipientAddress NVARCHAR(300) NOT NULL,
        Subject NVARCHAR(300) NULL,
        Body NVARCHAR(MAX) NOT NULL,
        TemplateId UNIQUEIDENTIFIER NULL,
        LanguageCode NVARCHAR(10) NOT NULL,
        RelatedEntityType NVARCHAR(50) NULL,
        RelatedEntityId UNIQUEIDENTIFIER NULL,
        QueueStatus NVARCHAR(30) NOT NULL,
        AttemptCount INT NOT NULL,
        MaxAttempts INT NOT NULL
    );

    UPDATE dbo.NotificationQueue
    SET QueueStatus = 'Failed',
        ScheduledOnUtc = CASE WHEN AttemptCount >= MaxAttempts THEN ScheduledOnUtc ELSE DATEADD(MINUTE, @RetryDelayMinutes, @FailedOnUtc) END,
        ProviderName = @ProviderName,
        LastError = @ErrorMessage
    OUTPUT inserted.Id, inserted.HotelId, inserted.EventCode, inserted.Channel, inserted.RecipientType, inserted.RecipientName,
           inserted.RecipientAddress, inserted.Subject, inserted.Body, inserted.TemplateId, inserted.LanguageCode,
           inserted.RelatedEntityType, inserted.RelatedEntityId, inserted.QueueStatus, inserted.AttemptCount, inserted.MaxAttempts
    INTO @FailedRows
    WHERE Id = @QueueId
      AND QueueStatus = 'Processing'
      AND (@ExpectedAttemptCount IS NULL OR AttemptCount = @ExpectedAttemptCount);

    INSERT INTO dbo.NotificationLogs
        (QueueId, HotelId, EventCode, Channel, RecipientType, RecipientName, RecipientAddress, Subject, Body, TemplateId, LanguageCode, RelatedEntityType, RelatedEntityId, DeliveryStatus, ProviderName, ErrorMessage, FailedOnUtc)
    SELECT Id, HotelId, EventCode, Channel, RecipientType, RecipientName, RecipientAddress, Subject, Body, TemplateId, LanguageCode, RelatedEntityType, RelatedEntityId, 'Failed', @ProviderName, @ErrorMessage, @FailedOnUtc
    FROM @FailedRows
    WHERE AttemptCount >= MaxAttempts;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_Retry
    @Id UNIQUEIDENTIFIER,
    @ActorId UNIQUEIDENTIFIER = NULL,
    @Reason NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.NotificationQueue
    SET QueueStatus = 'Pending', ScheduledOnUtc = SYSUTCDATETIME(), LastError = NULL
    WHERE Id = @Id AND QueueStatus IN ('Failed','Pending','Processing');
    EXEC dbo.sp_NotificationQueue_Get @Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_Cancel
    @Id UNIQUEIDENTIFIER,
    @ActorId UNIQUEIDENTIFIER = NULL,
    @Reason NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.NotificationQueue SET QueueStatus = 'Cancelled', LastError = @Reason WHERE Id = @Id AND QueueStatus IN ('Pending','Processing','Failed');
    INSERT INTO dbo.NotificationLogs
        (QueueId, HotelId, EventCode, Channel, RecipientType, RecipientName, RecipientAddress, Subject, Body, TemplateId, LanguageCode, RelatedEntityType, RelatedEntityId, DeliveryStatus, ErrorMessage)
    SELECT Id, HotelId, EventCode, Channel, RecipientType, RecipientName, RecipientAddress, Subject, Body, TemplateId, LanguageCode, RelatedEntityType, RelatedEntityId, 'Cancelled', @Reason
    FROM dbo.NotificationQueue WHERE Id = @Id;
    EXEC dbo.sp_NotificationQueue_Get @Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_MarkSkipped
    @Id UNIQUEIDENTIFIER,
    @ActorId UNIQUEIDENTIFIER = NULL,
    @Reason NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SkippedRows TABLE
    (
        Id UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NULL,
        EventCode NVARCHAR(50) NOT NULL,
        Channel NVARCHAR(20) NOT NULL,
        RecipientType NVARCHAR(30) NOT NULL,
        RecipientName NVARCHAR(150) NULL,
        RecipientAddress NVARCHAR(300) NOT NULL,
        Subject NVARCHAR(300) NULL,
        Body NVARCHAR(MAX) NOT NULL,
        TemplateId UNIQUEIDENTIFIER NULL,
        LanguageCode NVARCHAR(10) NOT NULL,
        RelatedEntityType NVARCHAR(50) NULL,
        RelatedEntityId UNIQUEIDENTIFIER NULL
    );

    UPDATE dbo.NotificationQueue
    SET QueueStatus = 'Skipped', LastError = @Reason
    OUTPUT inserted.Id, inserted.HotelId, inserted.EventCode, inserted.Channel, inserted.RecipientType, inserted.RecipientName,
           inserted.RecipientAddress, inserted.Subject, inserted.Body, inserted.TemplateId, inserted.LanguageCode,
           inserted.RelatedEntityType, inserted.RelatedEntityId
    INTO @SkippedRows
    WHERE Id = @Id AND QueueStatus IN ('Pending','Processing','Failed');

    INSERT INTO dbo.NotificationLogs
        (QueueId, HotelId, EventCode, Channel, RecipientType, RecipientName, RecipientAddress, Subject, Body, TemplateId, LanguageCode, RelatedEntityType, RelatedEntityId, DeliveryStatus, ErrorMessage)
    SELECT Id, HotelId, EventCode, Channel, RecipientType, RecipientName, RecipientAddress, Subject, Body, TemplateId, LanguageCode, RelatedEntityType, RelatedEntityId, 'Skipped', @Reason
    FROM @SkippedRows;
    EXEC dbo.sp_NotificationQueue_Get @Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationLogs_List
    @Page INT = 1,
    @PageSize INT = 20,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @FromUtc DATETIME2(7) = NULL,
    @ToUtc DATETIME2(7) = NULL,
    @EventCode NVARCHAR(50) = NULL,
    @Channel NVARCHAR(20) = NULL,
    @DeliveryStatus NVARCHAR(30) = NULL,
    @Recipient NVARCHAR(200) = NULL,
    @RelatedEntityType NVARCHAR(50) = NULL,
    @RelatedEntityId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 20 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;
    WITH Rows AS
    (
        SELECT *, COUNT(1) OVER() AS TotalCount
        FROM dbo.NotificationLogs
        WHERE (@HotelId IS NULL OR HotelId = @HotelId)
          AND (@FromUtc IS NULL OR CreatedOnUtc >= @FromUtc)
          AND (@ToUtc IS NULL OR CreatedOnUtc <= @ToUtc)
          AND (@EventCode IS NULL OR EventCode = @EventCode)
          AND (@Channel IS NULL OR Channel = @Channel)
          AND (@DeliveryStatus IS NULL OR DeliveryStatus = @DeliveryStatus)
          AND (@Recipient IS NULL OR RecipientAddress LIKE CONCAT('%', @Recipient, '%') OR RecipientName LIKE CONCAT('%', @Recipient, '%'))
          AND (@RelatedEntityType IS NULL OR RelatedEntityType = @RelatedEntityType)
          AND (@RelatedEntityId IS NULL OR RelatedEntityId = @RelatedEntityId)
    )
    SELECT * FROM Rows ORDER BY CreatedOnUtc DESC OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationLogs_Get
    @Id UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 1 *, CAST(1 AS INT) AS TotalCount FROM dbo.NotificationLogs WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationLogs_Create
    @Id UNIQUEIDENTIFIER = NULL,
    @QueueId UNIQUEIDENTIFIER = NULL,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @EventCode NVARCHAR(50),
    @Channel NVARCHAR(20),
    @RecipientType NVARCHAR(30),
    @RecipientName NVARCHAR(150) = NULL,
    @RecipientAddress NVARCHAR(300),
    @Subject NVARCHAR(300) = NULL,
    @Body NVARCHAR(MAX) = NULL,
    @TemplateId UNIQUEIDENTIFIER = NULL,
    @LanguageCode NVARCHAR(10) = 'en-IN',
    @RelatedEntityType NVARCHAR(50) = NULL,
    @RelatedEntityId UNIQUEIDENTIFIER = NULL,
    @DeliveryStatus NVARCHAR(30),
    @ProviderName NVARCHAR(100) = NULL,
    @ProviderMessageId NVARCHAR(200) = NULL,
    @ErrorMessage NVARCHAR(2000) = NULL,
    @SentOnUtc DATETIME2(7) = NULL,
    @DeliveredOnUtc DATETIME2(7) = NULL,
    @FailedOnUtc DATETIME2(7) = NULL,
    @CreatedOnUtc DATETIME2(7) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Id = ISNULL(@Id, NEWID());
    INSERT INTO dbo.NotificationLogs
        (Id, QueueId, HotelId, EventCode, Channel, RecipientType, RecipientName, RecipientAddress, Subject, Body, TemplateId, LanguageCode, RelatedEntityType, RelatedEntityId, DeliveryStatus, ProviderName, ProviderMessageId, ErrorMessage, SentOnUtc, DeliveredOnUtc, FailedOnUtc, CreatedOnUtc)
    VALUES
        (@Id, @QueueId, @HotelId, @EventCode, @Channel, @RecipientType, @RecipientName, @RecipientAddress, @Subject, @Body, @TemplateId, ISNULL(@LanguageCode, 'en-IN'), @RelatedEntityType, @RelatedEntityId, @DeliveryStatus, @ProviderName, @ProviderMessageId, @ErrorMessage, @SentOnUtc, @DeliveredOnUtc, @FailedOnUtc, ISNULL(@CreatedOnUtc, SYSUTCDATETIME()));
    EXEC dbo.sp_NotificationLogs_Get @Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationLogs_Resend
    @LogId UNIQUEIDENTIFIER,
    @ActorId UNIQUEIDENTIFIER = NULL,
    @Reason NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @NewId UNIQUEIDENTIFIER = NEWID();
    INSERT INTO dbo.NotificationQueue
        (Id, HotelId, EventCode, Channel, RecipientType, RecipientName, RecipientAddress, Subject, Body, TemplateId, LanguageCode, RelatedEntityType, RelatedEntityId, Priority, ScheduledOnUtc, CreatedBy, IdempotencyKey)
    SELECT @NewId, HotelId, EventCode, Channel, RecipientType, RecipientName, RecipientAddress, Subject, ISNULL(Body, ''), TemplateId, LanguageCode, RelatedEntityType, RelatedEntityId, 'Normal', SYSUTCDATETIME(), @ActorId,
           CONCAT('resend:', CONVERT(nvarchar(36), @LogId), ':', CONVERT(nvarchar(36), @NewId))
    FROM dbo.NotificationLogs
    WHERE Id = @LogId;
    EXEC dbo.sp_NotificationQueue_Get @Id = @NewId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_NotificationProviderSettings_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @Channel NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        Id,
        HotelId,
        Channel,
        ProviderName,
        ApiBaseUrl,
        ApiKeyReference,
        SecretReference,
        SenderName,
        SenderEmail,
        SenderPhone,
        Environment,
        IsEnabled,
        Status
    FROM dbo.NotificationProviderSettings
    WHERE (@HotelId IS NULL OR HotelId = @HotelId)
      AND (@Channel IS NULL OR Channel = @Channel)
      AND Status = 'Active'

    UNION ALL

    SELECT
        Id,
        HotelId,
        CASE
            WHEN IntegrationType IN ('Email','SMS','WhatsApp','Push','InApp') THEN IntegrationType
            WHEN IntegrationType = 'EmailProvider' THEN 'Email'
            WHEN IntegrationType = 'SmsProvider' THEN 'SMS'
            WHEN IntegrationType = 'WhatsAppProvider' THEN 'WhatsApp'
            ELSE ISNULL(@Channel, IntegrationType)
        END AS Channel,
        ProviderName,
        ApiBaseUrl,
        ApiKeyReference,
        SecretReference,
        CAST(NULL AS nvarchar(150)) AS SenderName,
        CAST(NULL AS nvarchar(254)) AS SenderEmail,
        CAST(NULL AS nvarchar(30)) AS SenderPhone,
        Environment,
        IsEnabled,
        Status
    FROM dbo.HotelIntegrationSettings
    WHERE (@HotelId IS NULL OR HotelId = @HotelId)
      AND (@Channel IS NULL OR IntegrationType IN (@Channel, CONCAT(@Channel, 'Provider')))
      AND Status = 'Active';
END
GO
