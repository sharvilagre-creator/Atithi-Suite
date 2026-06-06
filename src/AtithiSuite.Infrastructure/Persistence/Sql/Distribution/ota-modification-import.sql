SET XACT_ABORT ON;
GO

IF OBJECT_ID('dbo.OtaHotelConnections', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.OtaHotelConnections', 'AutoApplyLowRiskModifications') IS NULL ALTER TABLE dbo.OtaHotelConnections ADD AutoApplyLowRiskModifications BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_AutoApplyLowRiskModifications DEFAULT (1);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'AutoApplyMediumRiskModifications') IS NULL ALTER TABLE dbo.OtaHotelConnections ADD AutoApplyMediumRiskModifications BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_AutoApplyMediumRiskModifications DEFAULT (0);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'AutoApplyHighRiskModifications') IS NULL ALTER TABLE dbo.OtaHotelConnections ADD AutoApplyHighRiskModifications BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_AutoApplyHighRiskModifications DEFAULT (0);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'ModificationPriceToleranceAmount') IS NULL ALTER TABLE dbo.OtaHotelConnections ADD ModificationPriceToleranceAmount DECIMAL(18,2) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'ModificationPriceTolerancePercentage') IS NULL ALTER TABLE dbo.OtaHotelConnections ADD ModificationPriceTolerancePercentage DECIMAL(9,4) NULL;
    IF COL_LENGTH('dbo.OtaHotelConnections', 'RequireApprovalForDateChange') IS NULL ALTER TABLE dbo.OtaHotelConnections ADD RequireApprovalForDateChange BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_RequireApprovalForDateChange DEFAULT (1);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'RequireApprovalForRoomTypeChange') IS NULL ALTER TABLE dbo.OtaHotelConnections ADD RequireApprovalForRoomTypeChange BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_RequireApprovalForRoomTypeChange DEFAULT (1);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'RequireApprovalForPriceChange') IS NULL ALTER TABLE dbo.OtaHotelConnections ADD RequireApprovalForPriceChange BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_RequireApprovalForPriceChange DEFAULT (1);
    IF COL_LENGTH('dbo.OtaHotelConnections', 'RequireApprovalForCheckedInBooking') IS NULL ALTER TABLE dbo.OtaHotelConnections ADD RequireApprovalForCheckedInBooking BIT NOT NULL CONSTRAINT DF_OtaHotelConnections_RequireApprovalForCheckedInBooking DEFAULT (1);
END;
GO

IF OBJECT_ID('dbo.OtaHotelConnections', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_OtaHotelConnections_ModificationTolerance')
BEGIN
    ALTER TABLE dbo.OtaHotelConnections WITH NOCHECK ADD CONSTRAINT CK_OtaHotelConnections_ModificationTolerance
    CHECK (
        (ModificationPriceToleranceAmount IS NULL OR ModificationPriceToleranceAmount >= 0)
        AND (ModificationPriceTolerancePercentage IS NULL OR (ModificationPriceTolerancePercentage >= 0 AND ModificationPriceTolerancePercentage <= 100))
    );
END;
GO

IF OBJECT_ID('dbo.OtaBookingReferences', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.OtaBookingReferences', 'LastExternalModifiedOnUtc') IS NULL ALTER TABLE dbo.OtaBookingReferences ADD LastExternalModifiedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.OtaBookingReferences', 'LastExternalMessageId') IS NULL ALTER TABLE dbo.OtaBookingReferences ADD LastExternalMessageId NVARCHAR(150) NULL;
END;
GO

IF OBJECT_ID('dbo.OtaModificationReviews', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaModificationReviews
    (
        OtaModificationReviewId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaModificationReviews_Id DEFAULT NEWSEQUENTIALID(),
        OtaReservationImportId UNIQUEIDENTIFIER NOT NULL,
        OtaConnectionId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        OtaChannelId INT NOT NULL,
        BookingId UNIQUEIDENTIFIER NULL,
        ExternalReservationId NVARCHAR(150) NOT NULL,
        ExternalReservationCode NVARCHAR(150) NULL,
        ExternalMessageId NVARCHAR(150) NULL,
        ExternalModifiedOnUtc DATETIME2(7) NULL,
        ModificationType NVARCHAR(50) NOT NULL CONSTRAINT DF_OtaModificationReviews_Type DEFAULT ('Unknown'),
        RiskLevel NVARCHAR(20) NOT NULL CONSTRAINT DF_OtaModificationReviews_Risk DEFAULT ('Low'),
        ReviewStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaModificationReviews_Status DEFAULT ('Received'),
        CanAutoApply BIT NOT NULL CONSTRAINT DF_OtaModificationReviews_CanAutoApply DEFAULT (0),
        RequiresApproval BIT NOT NULL CONSTRAINT DF_OtaModificationReviews_RequiresApproval DEFAULT (1),
        CurrentBookingSnapshotJson NVARCHAR(MAX) NULL,
        OtaModifiedSnapshotJson NVARCHAR(MAX) NULL,
        ImpactSummaryJson NVARCHAR(MAX) NULL,
        ValidationStatus NVARCHAR(30) NULL,
        ValidationErrorsJson NVARCHAR(MAX) NULL,
        ReviewedBy UNIQUEIDENTIFIER NULL,
        ReviewedOnUtc DATETIME2(7) NULL,
        ReviewRemarks NVARCHAR(1000) NULL,
        AppliedBy UNIQUEIDENTIFIER NULL,
        AppliedOnUtc DATETIME2(7) NULL,
        ApplyErrorMessage NVARCHAR(1000) NULL,
        RawPayloadJson NVARCHAR(MAX) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaModificationReviews_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_OtaModificationReviews PRIMARY KEY CLUSTERED (OtaModificationReviewId),
        CONSTRAINT FK_OtaModificationReviews_Imports FOREIGN KEY (OtaReservationImportId) REFERENCES dbo.OtaReservationImports (OtaReservationImportId),
        CONSTRAINT FK_OtaModificationReviews_Connections FOREIGN KEY (OtaConnectionId) REFERENCES dbo.OtaHotelConnections (OtaConnectionId),
        CONSTRAINT FK_OtaModificationReviews_Channels FOREIGN KEY (OtaChannelId) REFERENCES dbo.OtaChannels (OtaChannelId),
        CONSTRAINT CK_OtaModificationReviews_Risk CHECK (RiskLevel IN ('Low','Medium','High','Critical')),
        CONSTRAINT CK_OtaModificationReviews_Status CHECK (ReviewStatus IN ('Received','Parsed','Matched','Compared','Validated','AutoApplied','NeedsReview','Approved','Rejected','Applied','Failed','Duplicate','Ignored')),
        CONSTRAINT CK_OtaModificationReviews_Validation CHECK (ValidationStatus IS NULL OR ValidationStatus IN ('NotValidated','Valid','Warning','Invalid'))
    );
END;
GO

IF OBJECT_ID('dbo.OtaModificationChanges', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaModificationChanges
    (
        OtaModificationChangeId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaModificationChanges_Id DEFAULT NEWSEQUENTIALID(),
        OtaModificationReviewId UNIQUEIDENTIFIER NOT NULL,
        ChangeGroup NVARCHAR(50) NOT NULL,
        FieldName NVARCHAR(100) NOT NULL,
        OldValue NVARCHAR(1000) NULL,
        NewValue NVARCHAR(1000) NULL,
        ChangeSeverity NVARCHAR(20) NOT NULL CONSTRAINT DF_OtaModificationChanges_Severity DEFAULT ('Low'),
        RequiresInventoryRecheck BIT NOT NULL CONSTRAINT DF_OtaModificationChanges_Inventory DEFAULT (0),
        RequiresRateRecalculation BIT NOT NULL CONSTRAINT DF_OtaModificationChanges_Rate DEFAULT (0),
        RequiresPaymentUpdate BIT NOT NULL CONSTRAINT DF_OtaModificationChanges_Payment DEFAULT (0),
        RequiresGuestReview BIT NOT NULL CONSTRAINT DF_OtaModificationChanges_Guest DEFAULT (0),
        ApplyStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_OtaModificationChanges_ApplyStatus DEFAULT ('Pending'),
        ApplyMessage NVARCHAR(1000) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaModificationChanges_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaModificationChanges PRIMARY KEY CLUSTERED (OtaModificationChangeId),
        CONSTRAINT FK_OtaModificationChanges_Reviews FOREIGN KEY (OtaModificationReviewId) REFERENCES dbo.OtaModificationReviews (OtaModificationReviewId),
        CONSTRAINT CK_OtaModificationChanges_Severity CHECK (ChangeSeverity IN ('Low','Medium','High','Critical')),
        CONSTRAINT CK_OtaModificationChanges_ApplyStatus CHECK (ApplyStatus IN ('Pending','Applied','Skipped','Failed'))
    );
END;
GO

IF OBJECT_ID('dbo.OtaModificationStatusHistory', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaModificationStatusHistory
    (
        OtaModificationStatusHistoryId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_OtaModificationStatusHistory_Id DEFAULT NEWSEQUENTIALID(),
        OtaModificationReviewId UNIQUEIDENTIFIER NOT NULL,
        OldStatus NVARCHAR(30) NULL,
        NewStatus NVARCHAR(30) NOT NULL,
        Reason NVARCHAR(200) NULL,
        Remarks NVARCHAR(1000) NULL,
        ChangedBy UNIQUEIDENTIFIER NULL,
        ChangedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_OtaModificationStatusHistory_ChangedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_OtaModificationStatusHistory PRIMARY KEY CLUSTERED (OtaModificationStatusHistoryId),
        CONSTRAINT FK_OtaModificationStatusHistory_Reviews FOREIGN KEY (OtaModificationReviewId) REFERENCES dbo.OtaModificationReviews (OtaModificationReviewId)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_OtaModificationReviews_Message' AND object_id = OBJECT_ID('dbo.OtaModificationReviews'))
BEGIN
    CREATE UNIQUE INDEX UX_OtaModificationReviews_Message
    ON dbo.OtaModificationReviews (OtaConnectionId, ExternalMessageId)
    WHERE ExternalMessageId IS NOT NULL;
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OtaModificationReviews_StatusRisk' AND object_id = OBJECT_ID('dbo.OtaModificationReviews'))
BEGIN
    CREATE INDEX IX_OtaModificationReviews_StatusRisk
    ON dbo.OtaModificationReviews (HotelId, ReviewStatus, RiskLevel, CreatedOnUtc)
    INCLUDE (OtaConnectionId, ExternalReservationId, BookingId);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OtaModificationChanges_Review' AND object_id = OBJECT_ID('dbo.OtaModificationChanges'))
BEGIN
    CREATE INDEX IX_OtaModificationChanges_Review
    ON dbo.OtaModificationChanges (OtaModificationReviewId, ChangeGroup, FieldName);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OtaModificationStatusHistory_Review' AND object_id = OBJECT_ID('dbo.OtaModificationStatusHistory'))
BEGIN
    CREATE INDEX IX_OtaModificationStatusHistory_Review
    ON dbo.OtaModificationStatusHistory (OtaModificationReviewId, ChangedOnUtc);
END;
GO

IF OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL
BEGIN
    MERGE dbo.Permissions AS target
    USING (VALUES
        (N'ota.modification.view', N'View OTA modifications', N'Distribution', N'View OTA reservation modification reviews and comparison summaries.', 1619),
        (N'ota.modification.compare', N'Compare OTA modifications', N'Distribution', N'View field-level OTA modification comparison data.', 1620),
        (N'ota.modification.validate', N'Validate OTA modifications', N'Distribution', N'Revalidate OTA modification reviews before approval or apply.', 1621),
        (N'ota.modification.approve', N'Approve OTA modifications', N'Distribution', N'Approve OTA modification settings and manual review decisions.', 1622),
        (N'ota.modification.apply', N'Apply OTA modifications', N'Distribution', N'Apply approved OTA modifications and queue ARI impact.', 1623),
        (N'ota.modification.reject', N'Reject OTA modifications', N'Distribution', N'Reject OTA modification requests without PMS mutation.', 1624),
        (N'ota.modification.retry', N'Retry OTA modifications', N'Distribution', N'Retry failed or ignored OTA modification processing.', 1625),
        (N'ota.modification.raw-payload.view', N'View OTA modification raw payloads', N'Distribution', N'View permission-gated raw OTA modification payloads.', 1626)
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

IF OBJECT_ID('dbo.Menus', 'U') IS NOT NULL
BEGIN
    DECLARE @OtaModificationMenuSeed TABLE (MenuCode NVARCHAR(100), ParentMenuCode NVARCHAR(100), MenuName NVARCHAR(150), RoutePath NVARCHAR(250), Icon NVARCHAR(100), ModuleName NVARCHAR(100), DisplayOrder INT);
    INSERT INTO @OtaModificationMenuSeed (MenuCode, ParentMenuCode, MenuName, RoutePath, Icon, ModuleName, DisplayOrder)
    VALUES
        (N'ADMIN_OTA_MODIFICATIONS', N'ADMIN_DISTRIBUTION', N'OTA Modifications', N'/admin/distribution/ota-modifications', N'submenu-ota-modifications', N'AdminNavigation', 6),
        (N'OWNER_OTA_MODIFICATIONS', N'OWNER_DISTRIBUTION', N'OTA Modifications', N'/owner/distribution/ota-modifications', N'submenu-ota-modifications', N'OwnerNavigation', 6);

    MERGE dbo.Menus AS target
    USING (
        SELECT seed.MenuCode, parent.MenuId AS ParentMenuId, seed.MenuName, seed.RoutePath, seed.Icon, seed.ModuleName, seed.DisplayOrder
        FROM @OtaModificationMenuSeed seed
        JOIN dbo.Menus parent ON parent.MenuCode = seed.ParentMenuCode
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
END;
GO

IF OBJECT_ID('dbo.NotificationTemplates', 'U') IS NOT NULL
BEGIN
    IF EXISTS (
        SELECT 1
        FROM sys.check_constraints
        WHERE name = N'CK_NotificationTemplates_Channel'
          AND parent_object_id = OBJECT_ID(N'dbo.NotificationTemplates')
          AND definition NOT LIKE N'%InApp%'
    )
    BEGIN
        ALTER TABLE dbo.NotificationTemplates DROP CONSTRAINT CK_NotificationTemplates_Channel;
        ALTER TABLE dbo.NotificationTemplates WITH CHECK ADD CONSTRAINT CK_NotificationTemplates_Channel CHECK (Channel IN (N'Email', N'Sms', N'SMS', N'WhatsApp', N'Push', N'InApp'));
    END;

    MERGE dbo.NotificationTemplates AS target
    USING (VALUES
        (N'OTA_MODIFICATION_RECEIVED', N'OTA modification received', N'OtaModification', N'InApp', N'en-IN', N'OTA modification received', N'An OTA reservation modification was received and queued for review.'),
        (N'OTA_MODIFICATION_NEEDS_REVIEW', N'OTA modification needs review', N'OtaModification', N'InApp', N'en-IN', N'OTA modification needs review', N'An OTA modification needs approval before PMS changes are applied.'),
        (N'OTA_MODIFICATION_AUTO_APPLIED', N'OTA modification auto-applied', N'OtaModification', N'InApp', N'en-IN', N'OTA modification auto-applied', N'A low-risk OTA modification was applied automatically.')
    ) AS source (TemplateCode, TemplateName, TemplateType, Channel, LanguageCode, SubjectTemplate, BodyTemplate)
    ON target.TemplateCode = source.TemplateCode AND target.Channel = source.Channel AND target.LanguageCode = source.LanguageCode AND target.HotelId IS NULL
    WHEN MATCHED THEN UPDATE SET
        TemplateName = source.TemplateName,
        TemplateType = source.TemplateType,
        SubjectTemplate = source.SubjectTemplate,
        BodyTemplate = source.BodyTemplate,
        Subject = source.SubjectTemplate,
        Body = source.BodyTemplate,
        Status = N'Active'
    WHEN NOT MATCHED THEN
        INSERT (HotelId, TemplateCode, TemplateName, TemplateType, Channel, LanguageCode, SubjectTemplate, BodyTemplate, Subject, Body, IsHtml, IsDefault, Status)
        VALUES (NULL, source.TemplateCode, source.TemplateName, source.TemplateType, source.Channel, source.LanguageCode, source.SubjectTemplate, source.BodyTemplate, source.SubjectTemplate, source.BodyTemplate, 0, 1, N'Active');
END;
GO

IF OBJECT_ID('dbo.ReportDefinitions', 'U') IS NOT NULL
BEGIN
    MERGE dbo.ReportDefinitions AS target
    USING (VALUES
        (N'OTA_MODIFICATION_IMPACT', N'OTA Modification Impact', N'Reservation', N'Reviews OTA modification status, risk, validation, and financial impact.', N'/admin/distribution/ota-modifications', N'/api/v1/admin/ota/modifications', 1626)
    ) AS source (ReportCode, ReportName, ReportCategory, Description, RoutePath, ApiEndpoint, DisplayOrder)
    ON target.ReportCode = source.ReportCode
    WHEN MATCHED THEN UPDATE SET ReportName = source.ReportName, ReportCategory = source.ReportCategory, Description = source.Description, RoutePath = source.RoutePath, ApiEndpoint = source.ApiEndpoint, DisplayOrder = source.DisplayOrder, Status = N'Active'
    WHEN NOT MATCHED THEN
        INSERT (ReportCode, ReportName, ReportCategory, Description, RoutePath, ApiEndpoint, DisplayOrder, Status)
        VALUES (source.ReportCode, source.ReportName, source.ReportCategory, source.Description, source.RoutePath, source.ApiEndpoint, source.DisplayOrder, N'Active');
END;
GO
