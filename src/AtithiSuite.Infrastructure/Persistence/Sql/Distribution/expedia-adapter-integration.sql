SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH('dbo.OtaHotelConnections', 'ProviderMode') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD ProviderMode nvarchar(30) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'ApiBaseUrl') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD ApiBaseUrl nvarchar(500) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'ExpediaReservationManagementMode') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD ExpediaReservationManagementMode nvarchar(60) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'ExpediaProductApiEnabled') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD ExpediaProductApiEnabled bit NOT NULL CONSTRAINT DF_OtaHotelConnections_ExpediaProductApi DEFAULT (1);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'BookingPollingIntervalMinutes') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD BookingPollingIntervalMinutes int NOT NULL CONSTRAINT DF_OtaHotelConnections_ExpediaBookingPolling DEFAULT (5);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'AriBatchSizeLimitBytes') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD AriBatchSizeLimitBytes int NOT NULL CONSTRAINT DF_OtaHotelConnections_ExpediaAriBatchSize DEFAULT (1000000);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'MaxRequestsPerHour') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD MaxRequestsPerHour int NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'MaxRequestsPerDay') IS NULL
        ALTER TABLE dbo.OtaHotelConnections ADD MaxRequestsPerDay int NULL;

    IF COL_LENGTH('dbo.OtaRoomTypeMappings', 'ExternalProductCode') IS NULL
        ALTER TABLE dbo.OtaRoomTypeMappings ADD ExternalProductCode nvarchar(150) NULL;
    IF COL_LENGTH('dbo.OtaRoomTypeMappings', 'ExternalProductName') IS NULL
        ALTER TABLE dbo.OtaRoomTypeMappings ADD ExternalProductName nvarchar(250) NULL;
    IF COL_LENGTH('dbo.OtaRatePlanMappings', 'ExternalProductCode') IS NULL
        ALTER TABLE dbo.OtaRatePlanMappings ADD ExternalProductCode nvarchar(150) NULL;
    IF COL_LENGTH('dbo.OtaRatePlanMappings', 'ExternalProductName') IS NULL
        ALTER TABLE dbo.OtaRatePlanMappings ADD ExternalProductName nvarchar(250) NULL;
    IF COL_LENGTH('dbo.OtaRatePlanMappings', 'PricingMode') IS NULL
        ALTER TABLE dbo.OtaRatePlanMappings ADD PricingMode nvarchar(40) NOT NULL CONSTRAINT DF_OtaRatePlanMappings_ExpediaPricingMode DEFAULT (N'SellRate');

    IF COL_LENGTH('dbo.OtaReservationImports', 'GrossAmount') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD GrossAmount decimal(18,2) NULL;
    IF COL_LENGTH('dbo.OtaReservationImports', 'NetAmount') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD NetAmount decimal(18,2) NULL;
    IF COL_LENGTH('dbo.OtaReservationImports', 'TaxOnCommissionAmount') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD TaxOnCommissionAmount decimal(18,2) NULL;
    IF COL_LENGTH('dbo.OtaReservationImports', 'ExpediaBusinessModel') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD ExpediaBusinessModel nvarchar(60) NULL;
    IF COL_LENGTH('dbo.OtaReservationImports', 'VirtualCardStatus') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD VirtualCardStatus nvarchar(60) NULL;
    IF COL_LENGTH('dbo.OtaReservationImports', 'VirtualCardTokenReference') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD VirtualCardTokenReference nvarchar(300) NULL;
    IF COL_LENGTH('dbo.OtaReservationImports', 'MaskedCardNumber') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD MaskedCardNumber nvarchar(40) NULL;
    IF COL_LENGTH('dbo.OtaReservationImports', 'VirtualCardActivationDate') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD VirtualCardActivationDate datetime2(7) NULL;
    IF COL_LENGTH('dbo.OtaReservationImports', 'VirtualCardExpiryDate') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD VirtualCardExpiryDate datetime2(7) NULL;
    IF COL_LENGTH('dbo.OtaReservationImports', 'ProviderConfirmationStatus') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD ProviderConfirmationStatus nvarchar(40) NOT NULL CONSTRAINT DF_OtaReservationImports_ExpediaConfirmation DEFAULT (N'NotRequired');
    IF COL_LENGTH('dbo.OtaReservationImports', 'ProviderConfirmationNumber') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD ProviderConfirmationNumber nvarchar(100) NULL;
    IF COL_LENGTH('dbo.OtaReservationImports', 'ProviderConfirmedOnUtc') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD ProviderConfirmedOnUtc datetime2(7) NULL;
    IF COL_LENGTH('dbo.OtaReservationImports', 'ProviderConfirmationError') IS NULL
        ALTER TABLE dbo.OtaReservationImports ADD ProviderConfirmationError nvarchar(1000) NULL;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OtaReservationImports_ExpediaConfirmation' AND object_id = OBJECT_ID('dbo.OtaReservationImports'))
        CREATE INDEX IX_OtaReservationImports_ExpediaConfirmation ON dbo.OtaReservationImports(OtaConnectionId, ProviderConfirmationStatus) INCLUDE (ExternalReservationId, ImportStatus);

    UPDATE dbo.OtaChannels
       SET SupportsAriSync = 1,
           SupportsReservationImport = 1,
           SupportsWebhook = 1,
           SupportsContentSync = 0,
           CertificationStatus = N'Sandbox',
           Status = N'Active'
     WHERE ChannelCode = N'EXPEDIA';

    IF NOT EXISTS (SELECT 1 FROM dbo.OtaChannels WHERE ChannelCode = N'EXPEDIA')
    BEGIN
        INSERT INTO dbo.OtaChannels
            (ChannelCode, ChannelName, ProviderType, SupportsAriSync, SupportsReservationImport,
             SupportsWebhook, SupportsContentSync, CertificationStatus, DisplayOrder, Status)
        VALUES
            (N'EXPEDIA', N'Expedia', N'OTA', 1, 1, 1, 0, N'Sandbox', 25, N'Active');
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
        (N'ota.expedia.connection.manage', N'Manage Expedia settings', N'Configure Expedia credential references, reservation mode, and provider limits.', 1620),
        (N'ota.expedia.product.view', N'View Expedia products', N'Fetch and review Expedia product candidates for mapping.', 1621),
        (N'ota.expedia.reservation.pull', N'Pull Expedia reservations', N'Manually pull Expedia reservations, cancellations, and modifications for a bounded time window.', 1622),
        (N'ota.expedia.confirmation.manage', N'Manage Expedia confirmations', N'Confirm or retry Expedia reservation confirmation-back states.', 1623),
        (N'ota.expedia.health.view', N'View Expedia health', N'View Expedia connection, ARI, import, confirmation, and review health.', 1624),
        (N'ota.expedia.raw-payload.view', N'View Expedia raw payloads', N'View masked Expedia raw payloads without exposing card, CVV, credential, token, or secret values.', 1625);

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
                (N'ExpediaReservationPullJob', N'Expedia Reservation Pull Job', N'Polls Expedia reservations for active Expedia connections and records duplicate, confirmation, review, and error counts.', N'*/5 * * * *')
            ) AS source (JobName, DisplayName, Description, ScheduleExpression)
               ON target.JobName = source.JobName
            WHEN MATCHED THEN
                UPDATE SET DisplayName = source.DisplayName,
                           Description = source.Description,
                           ScheduleExpression = source.ScheduleExpression,
                           IsEnabled = 1,
                           AllowManualRun = 1,
                           AllowRetry = 1
            WHEN NOT MATCHED THEN
                INSERT (JobName, DisplayName, Description, ScheduleExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
                VALUES (source.JobName, source.DisplayName, source.Description, source.ScheduleExpression, 1, 1, 1, 'SkipIfRunning', 3);
        END
        ELSE IF COL_LENGTH('dbo.BackgroundJobDefinitions', 'CronExpression') IS NOT NULL
        BEGIN
            EXEC sp_executesql N'
                MERGE dbo.BackgroundJobDefinitions AS target
                USING (VALUES
                    (N''ExpediaReservationPullJob'', N''Expedia Reservation Pull Job'', N''Polls Expedia reservations for active Expedia connections and records duplicate, confirmation, review, and error counts.'', N''*/5 * * * *'')
                ) AS source (JobName, DisplayName, Description, CronExpression)
                   ON target.JobName = source.JobName
                WHEN MATCHED THEN
                    UPDATE SET DisplayName = source.DisplayName,
                               Description = source.Description,
                               CronExpression = source.CronExpression,
                               IsEnabled = 1,
                               AllowManualRun = 1,
                               AllowRetry = 1
                WHEN NOT MATCHED THEN
                    INSERT (JobName, DisplayName, Description, CronExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
                    VALUES (source.JobName, source.DisplayName, source.Description, source.CronExpression, 1, 1, 1, N''SkipIfRunning'', 3);';
        END
        ELSE IF COL_LENGTH('dbo.BackgroundJobDefinitions', 'IntervalSeconds') IS NOT NULL
        BEGIN
            EXEC sp_executesql N'
                MERGE dbo.BackgroundJobDefinitions AS target
                USING (VALUES
                    (N''ExpediaReservationPullJob'', N''Distribution'', N''Polls Expedia reservations for active Expedia connections and records duplicate, confirmation, review, and error counts.'', 1, 300)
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
        IF NOT EXISTS (SELECT 1 FROM dbo.NavigationMenus WHERE MenuCode = N'OTA_EXPEDIA_HEALTH')
        BEGIN
            INSERT INTO dbo.NavigationMenus
                (MenuCode, ParentMenuCode, MenuName, RoutePath, IconName, MenuScope, DisplayOrder)
            VALUES
                (N'OTA_EXPEDIA_HEALTH', N'ADMIN_DISTRIBUTION', N'Expedia Health', N'/distribution/expedia-health', N'activity', N'AdminNavigation', 1624);
        END;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
