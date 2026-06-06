SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH('dbo.OtaHotelConnections', 'ProviderMode') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD ProviderMode nvarchar(30) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'ApiBaseUrl') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD ApiBaseUrl nvarchar(500) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'OAuthClientIdReference') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD OAuthClientIdReference nvarchar(300) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'OAuthClientSecretReference') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD OAuthClientSecretReference nvarchar(300) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'AccessTokenCacheKey') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD AccessTokenCacheKey nvarchar(300) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'AccessTokenExpiresOnUtc') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD AccessTokenExpiresOnUtc datetime2(7) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'AgodaApiVersion') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD AgodaApiVersion nvarchar(30) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'WhitelistedIpNotes') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD WhitelistedIpNotes nvarchar(1000) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'MaxRequestsPerHour') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD MaxRequestsPerHour int NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'MaxRequestsPerDay') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD MaxRequestsPerDay int NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'BookingPollingIntervalMinutes') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD BookingPollingIntervalMinutes int NOT NULL CONSTRAINT DF_OtaHotelConnections_AgodaBookingPolling DEFAULT (5);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'AriBatchSizeLimitBytes') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD AriBatchSizeLimitBytes int NOT NULL CONSTRAINT DF_OtaHotelConnections_AgodaAriBatchSize DEFAULT (1000000);

    IF OBJECT_ID('dbo.OtaProviderTokenCaches', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.OtaProviderTokenCaches
        (
            OtaProviderTokenCacheId uniqueidentifier NOT NULL CONSTRAINT PK_OtaProviderTokenCaches PRIMARY KEY,
            OtaConnectionId uniqueidentifier NOT NULL,
            OtaChannelId int NOT NULL,
            TokenType nvarchar(40) NOT NULL CONSTRAINT DF_OtaProviderTokenCaches_TokenType DEFAULT (N'Bearer'),
            AccessTokenEncrypted nvarchar(max) NOT NULL,
            ExpiresOnUtc datetime2(7) NOT NULL,
            LastRefreshedOnUtc datetime2(7) NOT NULL CONSTRAINT DF_OtaProviderTokenCaches_LastRefreshed DEFAULT (SYSUTCDATETIME()),
            RefreshStatus nvarchar(40) NOT NULL CONSTRAINT DF_OtaProviderTokenCaches_Status DEFAULT (N'Active'),
            LastError nvarchar(1000) NULL,
            CreatedOnUtc datetime2(7) NOT NULL CONSTRAINT DF_OtaProviderTokenCaches_Created DEFAULT (SYSUTCDATETIME()),
            ModifiedOnUtc datetime2(7) NULL,
            CONSTRAINT FK_OtaProviderTokenCaches_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections(OtaConnectionId),
            CONSTRAINT FK_OtaProviderTokenCaches_Channels FOREIGN KEY (OtaChannelId) REFERENCES dbo.OtaChannels(OtaChannelId)
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_OtaProviderTokenCaches_Connection' AND object_id = OBJECT_ID('dbo.OtaProviderTokenCaches'))
        CREATE UNIQUE INDEX UX_OtaProviderTokenCaches_Connection ON dbo.OtaProviderTokenCaches(OtaConnectionId);

    IF COL_LENGTH('dbo.OtaRoomTypeMappings', 'ExternalProductCode') IS NULL
        ALTER TABLE dbo.OtaRoomTypeMappings ADD ExternalProductCode nvarchar(150) NULL;
    IF COL_LENGTH('dbo.OtaRoomTypeMappings', 'ExternalProductName') IS NULL
        ALTER TABLE dbo.OtaRoomTypeMappings ADD ExternalProductName nvarchar(250) NULL;
    IF COL_LENGTH('dbo.OtaRatePlanMappings', 'ExternalProductCode') IS NULL
        ALTER TABLE dbo.OtaRatePlanMappings ADD ExternalProductCode nvarchar(150) NULL;
    IF COL_LENGTH('dbo.OtaRatePlanMappings', 'ExternalProductName') IS NULL
        ALTER TABLE dbo.OtaRatePlanMappings ADD ExternalProductName nvarchar(250) NULL;

    IF COL_LENGTH('dbo.OtaReservationImports', 'ReferenceSellAmount') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD ReferenceSellAmount decimal(18,2) NULL;
    IF COL_LENGTH('dbo.OtaReservationImports', 'NetInclusiveAmount') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD NetInclusiveAmount decimal(18,2) NULL;
    IF COL_LENGTH('dbo.OtaReservationImports', 'AgodaPriceJson') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD AgodaPriceJson nvarchar(max) NULL;

    UPDATE dbo.OtaChannels
       SET SupportsAriSync = 1,
           SupportsReservationImport = 1,
           SupportsWebhook = 1,
           CertificationStatus = N'Sandbox',
           Status = N'Active'
     WHERE ChannelCode = N'AGODA';

    IF NOT EXISTS (SELECT 1 FROM dbo.OtaChannels WHERE ChannelCode = N'AGODA')
    BEGIN
        INSERT INTO dbo.OtaChannels
            (ChannelCode, ChannelName, ProviderType, SupportsAriSync, SupportsReservationImport,
             SupportsWebhook, SupportsContentSync, CertificationStatus, DisplayOrder, Status)
        VALUES
            (N'AGODA', N'Agoda', N'OTA', 1, 1, 1, 0, N'Sandbox', 30, N'Active');
    END;

    DECLARE @Permissions TABLE
    (
        PermissionCode nvarchar(100) NOT NULL,
        PermissionName nvarchar(150) NOT NULL,
        Description nvarchar(500) NOT NULL,
        DisplayOrder int NOT NULL
    );

    INSERT INTO @Permissions (PermissionCode, PermissionName, Description, DisplayOrder)
    VALUES
        (N'ota.agoda.connection.manage', N'Manage Agoda settings', N'Configure Agoda mode, OAuth references, IP whitelist notes, and provider limits.', 1630),
        (N'ota.agoda.token.manage', N'Refresh Agoda tokens', N'Refresh and inspect masked Agoda OAuth token health.', 1631),
        (N'ota.agoda.product.view', N'View Agoda products', N'Fetch and review Agoda product candidates for mapping.', 1632),
        (N'ota.agoda.booking.pull', N'Pull Agoda bookings', N'Manually pull Agoda bookings and cancellations for a bounded time window.', 1633),
        (N'ota.agoda.health.view', N'View Agoda health', N'View Agoda connection token, ARI, booking poll, and review health.', 1634);

    IF OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL
    BEGIN
        MERGE dbo.Permissions AS target
        USING @Permissions AS source
           ON target.PermissionCode = source.PermissionCode
        WHEN MATCHED THEN
            UPDATE SET PermissionName = source.PermissionName,
                       ModuleName = N'Distribution',
                       Description = source.Description,
                       DisplayOrder = source.DisplayOrder,
                       Status = N'Active'
        WHEN NOT MATCHED THEN
            INSERT (PermissionCode, PermissionName, ModuleName, Description, DisplayOrder, Status)
            VALUES (source.PermissionCode, source.PermissionName, N'Distribution', source.Description, source.DisplayOrder, N'Active');
    END;

    IF OBJECT_ID('dbo.BackgroundJobDefinitions', 'U') IS NOT NULL
    BEGIN
        IF COL_LENGTH('dbo.BackgroundJobDefinitions', 'ScheduleExpression') IS NOT NULL
        BEGIN
            MERGE dbo.BackgroundJobDefinitions AS target
            USING (VALUES
                (N'AgodaBookingPollJob', N'Agoda Booking Poll Job', N'Polls Agoda bookings for active Agoda connections and records duplicate, review, and error counts.', N'*/5 * * * *'),
                (N'AgodaTokenRefreshJob', N'Agoda Token Refresh Job', N'Refreshes Agoda OAuth tokens before expiry and reports repeated auth failures.', N'*/15 * * * *')
            ) AS source (JobName, DisplayName, Description, ScheduleExpression)
               ON target.JobName = source.JobName
            WHEN MATCHED THEN
                UPDATE SET DisplayName = source.DisplayName,
                           Description = source.Description,
                           ScheduleExpression = source.ScheduleExpression,
                           IsEnabled = 0,
                           AllowManualRun = 1,
                           AllowRetry = 1
            WHEN NOT MATCHED THEN
                INSERT (JobName, DisplayName, Description, ScheduleExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
                VALUES (source.JobName, source.DisplayName, source.Description, source.ScheduleExpression, 0, 1, 1, 'SkipIfRunning', 3);
        END
        ELSE IF COL_LENGTH('dbo.BackgroundJobDefinitions', 'CronExpression') IS NOT NULL
        BEGIN
            EXEC sp_executesql N'
                MERGE dbo.BackgroundJobDefinitions AS target
                USING (VALUES
                    (N''AgodaBookingPollJob'', N''Agoda Booking Poll Job'', N''Polls Agoda bookings for active Agoda connections and records duplicate, review, and error counts.'', N''*/5 * * * *''),
                    (N''AgodaTokenRefreshJob'', N''Agoda Token Refresh Job'', N''Refreshes Agoda OAuth tokens before expiry and reports repeated auth failures.'', N''*/15 * * * *'')
                ) AS source (JobName, DisplayName, Description, CronExpression)
                   ON target.JobName = source.JobName
                WHEN MATCHED THEN
                    UPDATE SET DisplayName = source.DisplayName,
                               Description = source.Description,
                               CronExpression = source.CronExpression,
                               IsEnabled = 0,
                               AllowManualRun = 1,
                               AllowRetry = 1
                WHEN NOT MATCHED THEN
                    INSERT (JobName, DisplayName, Description, CronExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
                    VALUES (source.JobName, source.DisplayName, source.Description, source.CronExpression, 0, 1, 1, N''SkipIfRunning'', 3);';
        END
        ELSE IF COL_LENGTH('dbo.BackgroundJobDefinitions', 'IntervalSeconds') IS NOT NULL
        BEGIN
            EXEC sp_executesql N'
                MERGE dbo.BackgroundJobDefinitions AS target
                USING (VALUES
                    (N''AgodaBookingPollJob'', N''Distribution'', N''Polls Agoda bookings for active Agoda connections and records duplicate, review, and error counts.'', 0, 300),
                    (N''AgodaTokenRefreshJob'', N''Distribution'', N''Refreshes Agoda OAuth tokens before expiry and reports repeated auth failures.'', 0, 900)
                ) AS source (JobName, ModuleName, Description, IsEnabled, IntervalSeconds)
                   ON target.JobName = source.JobName
                WHEN MATCHED THEN
                    UPDATE SET ModuleName = source.ModuleName,
                               Description = source.Description,
                               IsEnabled = source.IsEnabled,
                               IntervalSeconds = source.IntervalSeconds
                WHEN NOT MATCHED THEN
                    INSERT (JobName, ModuleName, Description, IsEnabled, IntervalSeconds)
                    VALUES (source.JobName, source.ModuleName, source.Description, source.IsEnabled, source.IntervalSeconds);';
        END;
    END;

    IF OBJECT_ID('dbo.NavigationMenus', 'U') IS NOT NULL
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.NavigationMenus WHERE MenuCode = N'OTA_AGODA_HEALTH')
        BEGIN
            INSERT INTO dbo.NavigationMenus
                (MenuCode, ParentMenuCode, MenuName, RoutePath, IconName, MenuScope, DisplayOrder)
            VALUES
                (N'OTA_AGODA_HEALTH', N'ADMIN_DISTRIBUTION', N'Agoda Health', N'/distribution/agoda-health', N'activity', N'AdminNavigation', 1634);
        END;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
