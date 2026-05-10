/*
    Notification Template Master support
    - Adds optional LanguageCode used by the Notification Template UI/API.
    - Aligns Channel values with the requested Email/SMS/WhatsApp/Push list.
    - Updates uniqueness to include language per global or hotel-scoped template.
*/

IF COL_LENGTH('dbo.NotificationTemplates', 'LanguageCode') IS NULL
BEGIN
    ALTER TABLE dbo.NotificationTemplates ADD LanguageCode NVARCHAR(10) NULL;
END;
GO

UPDATE dbo.NotificationTemplates
SET Channel = N'SMS'
WHERE Channel = N'Sms';
GO

IF EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE name = N'CK_NotificationTemplates_Channel'
      AND parent_object_id = OBJECT_ID(N'dbo.NotificationTemplates')
)
BEGIN
    ALTER TABLE dbo.NotificationTemplates DROP CONSTRAINT CK_NotificationTemplates_Channel;
END;
GO

ALTER TABLE dbo.NotificationTemplates WITH CHECK ADD CONSTRAINT CK_NotificationTemplates_Channel
CHECK (Channel IN (N'Email', N'SMS', N'WhatsApp', N'Push'));
GO

IF EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_NotificationTemplates_Global_Code_NotDeleted'
      AND object_id = OBJECT_ID(N'dbo.NotificationTemplates')
)
BEGIN
    DROP INDEX UX_NotificationTemplates_Global_Code_NotDeleted ON dbo.NotificationTemplates;
END;
GO

CREATE UNIQUE INDEX UX_NotificationTemplates_Global_Code_NotDeleted
ON dbo.NotificationTemplates(TemplateCode, Channel, LanguageCode)
WHERE HotelId IS NULL AND IsDeleted = 0;
GO

IF EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_NotificationTemplates_Hotel_Code_NotDeleted'
      AND object_id = OBJECT_ID(N'dbo.NotificationTemplates')
)
BEGIN
    DROP INDEX UX_NotificationTemplates_Hotel_Code_NotDeleted ON dbo.NotificationTemplates;
END;
GO

CREATE UNIQUE INDEX UX_NotificationTemplates_Hotel_Code_NotDeleted
ON dbo.NotificationTemplates(HotelId, TemplateCode, Channel, LanguageCode)
WHERE HotelId IS NOT NULL AND IsDeleted = 0;
GO
