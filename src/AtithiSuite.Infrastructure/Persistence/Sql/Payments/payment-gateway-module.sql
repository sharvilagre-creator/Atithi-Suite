/* Payment Gateway Module - repeatable schema and seed script.
   Stores gateway secret references only; never stores plain gateway secrets. */

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
GO

IF OBJECT_ID(N'dbo.PaymentGatewayProviders', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PaymentGatewayProviders
    (
        Id INT IDENTITY(1,1) NOT NULL,
        ProviderCode NVARCHAR(50) NOT NULL,
        ProviderName NVARCHAR(100) NOT NULL,
        SupportsRefund BIT NOT NULL CONSTRAINT DF_PaymentGatewayProviders_SupportsRefund DEFAULT 1,
        SupportsWebhook BIT NOT NULL CONSTRAINT DF_PaymentGatewayProviders_SupportsWebhook DEFAULT 1,
        SupportsPartialPayment BIT NOT NULL CONSTRAINT DF_PaymentGatewayProviders_SupportsPartialPayment DEFAULT 0,
        DisplayOrder INT NOT NULL CONSTRAINT DF_PaymentGatewayProviders_DisplayOrder DEFAULT 0,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PaymentGatewayProviders_Status DEFAULT 'Active',
        CONSTRAINT PK_PaymentGatewayProviders PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UQ_PaymentGatewayProviders_Code UNIQUE (ProviderCode),
        CONSTRAINT CK_PaymentGatewayProviders_Status CHECK (Status IN ('Active', 'Inactive'))
    );
END
GO

MERGE dbo.PaymentGatewayProviders AS target
USING (VALUES
    ('RAZORPAY', 'Razorpay', 1, 1, 1, 1),
    ('STRIPE', 'Stripe', 1, 1, 0, 2),
    ('CASHFREE', 'Cashfree', 1, 1, 0, 3),
    ('PAYU', 'PayU', 1, 1, 0, 4)
) AS source (ProviderCode, ProviderName, SupportsRefund, SupportsWebhook, SupportsPartialPayment, DisplayOrder)
ON target.ProviderCode = source.ProviderCode
WHEN MATCHED THEN UPDATE SET
    ProviderName = source.ProviderName,
    SupportsRefund = source.SupportsRefund,
    SupportsWebhook = source.SupportsWebhook,
    SupportsPartialPayment = source.SupportsPartialPayment,
    DisplayOrder = source.DisplayOrder,
    Status = 'Active'
WHEN NOT MATCHED THEN
    INSERT (ProviderCode, ProviderName, SupportsRefund, SupportsWebhook, SupportsPartialPayment, DisplayOrder)
    VALUES (source.ProviderCode, source.ProviderName, source.SupportsRefund, source.SupportsWebhook, source.SupportsPartialPayment, source.DisplayOrder);
GO

IF OBJECT_ID(N'dbo.PaymentGatewaySettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PaymentGatewaySettings
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_PaymentGatewaySettings_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        ProviderId INT NOT NULL,
        Environment NVARCHAR(20) NOT NULL CONSTRAINT DF_PaymentGatewaySettings_Environment DEFAULT 'Sandbox',
        MerchantId NVARCHAR(150) NULL,
        ApiKeyReference NVARCHAR(250) NULL,
        SecretReference NVARCHAR(250) NULL,
        WebhookSecretReference NVARCHAR(250) NULL,
        WebhookUrl NVARCHAR(1000) NULL,
        SuccessRedirectUrl NVARCHAR(1000) NULL,
        FailureRedirectUrl NVARCHAR(1000) NULL,
        IsDefault BIT NOT NULL CONSTRAINT DF_PaymentGatewaySettings_IsDefault DEFAULT 0,
        IsEnabled BIT NOT NULL CONSTRAINT DF_PaymentGatewaySettings_IsEnabled DEFAULT 1,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PaymentGatewaySettings_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_PaymentGatewaySettings_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_PaymentGatewaySettings PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PaymentGatewaySettings_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_PaymentGatewaySettings_Providers FOREIGN KEY (ProviderId) REFERENCES dbo.PaymentGatewayProviders (Id),
        CONSTRAINT CK_PaymentGatewaySettings_Environment CHECK (Environment IN ('Sandbox', 'Production')),
        CONSTRAINT CK_PaymentGatewaySettings_Status CHECK (Status IN ('Active', 'Inactive'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PaymentGatewaySettings_Hotel' AND object_id = OBJECT_ID(N'dbo.PaymentGatewaySettings'))
    CREATE INDEX IX_PaymentGatewaySettings_Hotel ON dbo.PaymentGatewaySettings (HotelId, IsEnabled, Status);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PaymentGatewaySettings_Hotel_Default' AND object_id = OBJECT_ID(N'dbo.PaymentGatewaySettings'))
    CREATE UNIQUE INDEX UX_PaymentGatewaySettings_Hotel_Default ON dbo.PaymentGatewaySettings (HotelId) WHERE IsDefault = 1 AND IsEnabled = 1 AND Status = 'Active';
GO

IF OBJECT_ID(N'dbo.PaymentSessions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PaymentSessions
    (
        PaymentSessionId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_PaymentSessions_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        BookingId UNIQUEIDENTIFIER NOT NULL,
        PaymentGatewaySettingId UNIQUEIDENTIFIER NOT NULL,
        ProviderId INT NOT NULL,
        SessionNumber NVARCHAR(50) NOT NULL,
        GatewayOrderId NVARCHAR(200) NULL,
        GatewayPaymentId NVARCHAR(200) NULL,
        GatewaySignature NVARCHAR(1000) NULL,
        Amount DECIMAL(18,2) NOT NULL,
        AmountInSubUnits BIGINT NOT NULL,
        CurrencyCode CHAR(3) NOT NULL,
        PaymentPurpose NVARCHAR(50) NOT NULL CONSTRAINT DF_PaymentSessions_Purpose DEFAULT 'BookingPayment',
        PaymentSessionStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_PaymentSessions_Status DEFAULT 'Created',
        PaymentMethod NVARCHAR(50) NULL,
        CustomerName NVARCHAR(150) NULL,
        CustomerEmail NVARCHAR(254) NULL,
        CustomerMobile NVARCHAR(30) NULL,
        ProviderRequestJson NVARCHAR(MAX) NULL,
        ProviderResponseJson NVARCHAR(MAX) NULL,
        ReturnUrl NVARCHAR(1000) NULL,
        CancelUrl NVARCHAR(1000) NULL,
        ExpiresOnUtc DATETIME2(7) NULL,
        InitiatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_PaymentSessions_InitiatedOnUtc DEFAULT SYSUTCDATETIME(),
        AuthorizedOnUtc DATETIME2(7) NULL,
        CapturedOnUtc DATETIME2(7) NULL,
        FailedOnUtc DATETIME2(7) NULL,
        CancelledOnUtc DATETIME2(7) NULL,
        FailureCode NVARCHAR(100) NULL,
        FailureReason NVARCHAR(1000) NULL,
        IdempotencyKey NVARCHAR(150) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_PaymentSessions_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_PaymentSessions PRIMARY KEY CLUSTERED (PaymentSessionId),
        CONSTRAINT FK_PaymentSessions_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_PaymentSessions_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings (BookingId),
        CONSTRAINT FK_PaymentSessions_GatewaySettings FOREIGN KEY (PaymentGatewaySettingId) REFERENCES dbo.PaymentGatewaySettings (Id),
        CONSTRAINT FK_PaymentSessions_Providers FOREIGN KEY (ProviderId) REFERENCES dbo.PaymentGatewayProviders (Id),
        CONSTRAINT CK_PaymentSessions_Amount CHECK (Amount > 0 AND AmountInSubUnits > 0),
        CONSTRAINT CK_PaymentSessions_Purpose CHECK (PaymentPurpose IN ('BookingAdvance','BookingPayment','BalancePayment','Refund','Deposit')),
        CONSTRAINT CK_PaymentSessions_Status CHECK (PaymentSessionStatus IN ('Created','Initiated','Authorized','Captured','Paid','Failed','Cancelled','Expired','Refunded'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PaymentSessions_Hotel_SessionNumber' AND object_id = OBJECT_ID(N'dbo.PaymentSessions'))
    CREATE UNIQUE INDEX UX_PaymentSessions_Hotel_SessionNumber ON dbo.PaymentSessions (HotelId, SessionNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PaymentSessions_Booking' AND object_id = OBJECT_ID(N'dbo.PaymentSessions'))
    CREATE INDEX IX_PaymentSessions_Booking ON dbo.PaymentSessions (BookingId, PaymentSessionStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PaymentSessions_GatewayOrder' AND object_id = OBJECT_ID(N'dbo.PaymentSessions'))
    CREATE INDEX IX_PaymentSessions_GatewayOrder ON dbo.PaymentSessions (ProviderId, GatewayOrderId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PaymentSessions_GatewayPayment' AND object_id = OBJECT_ID(N'dbo.PaymentSessions'))
    CREATE INDEX IX_PaymentSessions_GatewayPayment ON dbo.PaymentSessions (ProviderId, GatewayPaymentId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PaymentSessions_IdempotencyKey' AND object_id = OBJECT_ID(N'dbo.PaymentSessions'))
    CREATE UNIQUE INDEX UX_PaymentSessions_IdempotencyKey ON dbo.PaymentSessions (IdempotencyKey) WHERE IdempotencyKey IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.PaymentGatewayEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PaymentGatewayEvents
    (
        PaymentGatewayEventId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_PaymentGatewayEvents_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NULL,
        ProviderId INT NOT NULL,
        EventId NVARCHAR(200) NULL,
        EventType NVARCHAR(100) NOT NULL,
        GatewayOrderId NVARCHAR(200) NULL,
        GatewayPaymentId NVARCHAR(200) NULL,
        PaymentSessionId UNIQUEIDENTIFIER NULL,
        BookingId UNIQUEIDENTIFIER NULL,
        RawPayload NVARCHAR(MAX) NOT NULL,
        HeadersJson NVARCHAR(MAX) NULL,
        SignatureHeader NVARCHAR(2000) NULL,
        IsSignatureVerified BIT NOT NULL CONSTRAINT DF_PaymentGatewayEvents_IsSignatureVerified DEFAULT 0,
        ProcessingStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_PaymentGatewayEvents_ProcessingStatus DEFAULT 'Received',
        ProcessedOnUtc DATETIME2(7) NULL,
        ErrorMessage NVARCHAR(2000) NULL,
        ReceivedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_PaymentGatewayEvents_ReceivedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_PaymentGatewayEvents PRIMARY KEY CLUSTERED (PaymentGatewayEventId),
        CONSTRAINT FK_PaymentGatewayEvents_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_PaymentGatewayEvents_Providers FOREIGN KEY (ProviderId) REFERENCES dbo.PaymentGatewayProviders (Id),
        CONSTRAINT FK_PaymentGatewayEvents_PaymentSessions FOREIGN KEY (PaymentSessionId) REFERENCES dbo.PaymentSessions (PaymentSessionId),
        CONSTRAINT FK_PaymentGatewayEvents_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings (BookingId),
        CONSTRAINT CK_PaymentGatewayEvents_Status CHECK (ProcessingStatus IN ('Received','Verified','Processed','Ignored','Failed','Duplicate'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PaymentGatewayEvents_Order' AND object_id = OBJECT_ID(N'dbo.PaymentGatewayEvents'))
    CREATE INDEX IX_PaymentGatewayEvents_Order ON dbo.PaymentGatewayEvents (ProviderId, GatewayOrderId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PaymentGatewayEvents_Payment' AND object_id = OBJECT_ID(N'dbo.PaymentGatewayEvents'))
    CREATE INDEX IX_PaymentGatewayEvents_Payment ON dbo.PaymentGatewayEvents (ProviderId, GatewayPaymentId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PaymentGatewayEvents_Status' AND object_id = OBJECT_ID(N'dbo.PaymentGatewayEvents'))
    CREATE INDEX IX_PaymentGatewayEvents_Status ON dbo.PaymentGatewayEvents (ProcessingStatus, ReceivedOnUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PaymentGatewayEvents_Provider_EventId' AND object_id = OBJECT_ID(N'dbo.PaymentGatewayEvents'))
    CREATE UNIQUE INDEX UX_PaymentGatewayEvents_Provider_EventId ON dbo.PaymentGatewayEvents (ProviderId, EventId) WHERE EventId IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.PaymentGatewayRefunds', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PaymentGatewayRefunds
    (
        PaymentGatewayRefundId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_PaymentGatewayRefunds_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        BookingId UNIQUEIDENTIFIER NOT NULL,
        PaymentSessionId UNIQUEIDENTIFIER NULL,
        BookingPaymentId UNIQUEIDENTIFIER NULL,
        ProviderId INT NOT NULL,
        GatewayPaymentId NVARCHAR(200) NOT NULL,
        GatewayRefundId NVARCHAR(200) NULL,
        RefundAmount DECIMAL(18,2) NOT NULL,
        RefundAmountInSubUnits BIGINT NOT NULL,
        CurrencyCode CHAR(3) NOT NULL,
        RefundReason NVARCHAR(500) NULL,
        RefundStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_PaymentGatewayRefunds_Status DEFAULT 'Requested',
        ProviderRequestJson NVARCHAR(MAX) NULL,
        ProviderResponseJson NVARCHAR(MAX) NULL,
        RequestedBy UNIQUEIDENTIFIER NULL,
        RequestedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_PaymentGatewayRefunds_RequestedOnUtc DEFAULT SYSUTCDATETIME(),
        ProcessedOnUtc DATETIME2(7) NULL,
        FailedOnUtc DATETIME2(7) NULL,
        FailureReason NVARCHAR(1000) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_PaymentGatewayRefunds PRIMARY KEY CLUSTERED (PaymentGatewayRefundId),
        CONSTRAINT FK_PaymentGatewayRefunds_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_PaymentGatewayRefunds_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings (BookingId),
        CONSTRAINT FK_PaymentGatewayRefunds_PaymentSessions FOREIGN KEY (PaymentSessionId) REFERENCES dbo.PaymentSessions (PaymentSessionId),
        CONSTRAINT FK_PaymentGatewayRefunds_Providers FOREIGN KEY (ProviderId) REFERENCES dbo.PaymentGatewayProviders (Id),
        CONSTRAINT CK_PaymentGatewayRefunds_Amount CHECK (RefundAmount > 0 AND RefundAmountInSubUnits > 0),
        CONSTRAINT CK_PaymentGatewayRefunds_Status CHECK (RefundStatus IN ('Requested','Processing','Processed','Failed','Cancelled'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PaymentGatewayRefunds_Booking' AND object_id = OBJECT_ID(N'dbo.PaymentGatewayRefunds'))
    CREATE INDEX IX_PaymentGatewayRefunds_Booking ON dbo.PaymentGatewayRefunds (BookingId, RefundStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PaymentGatewayRefunds_GatewayPayment' AND object_id = OBJECT_ID(N'dbo.PaymentGatewayRefunds'))
    CREATE INDEX IX_PaymentGatewayRefunds_GatewayPayment ON dbo.PaymentGatewayRefunds (ProviderId, GatewayPaymentId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PaymentGatewayRefunds_GatewayRefund' AND object_id = OBJECT_ID(N'dbo.PaymentGatewayRefunds'))
    CREATE INDEX IX_PaymentGatewayRefunds_GatewayRefund ON dbo.PaymentGatewayRefunds (ProviderId, GatewayRefundId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PaymentGatewayRefunds_Provider_GatewayRefund' AND object_id = OBJECT_ID(N'dbo.PaymentGatewayRefunds'))
    CREATE UNIQUE INDEX UX_PaymentGatewayRefunds_Provider_GatewayRefund
    ON dbo.PaymentGatewayRefunds (ProviderId, GatewayRefundId)
    WHERE GatewayRefundId IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.BookingPayments', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.BookingPayments', 'GatewayTransactionId') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_BookingPayments_GatewayTransaction' AND object_id = OBJECT_ID(N'dbo.BookingPayments'))
    CREATE UNIQUE INDEX UX_BookingPayments_GatewayTransaction
    ON dbo.BookingPayments (GatewayTransactionId)
    WHERE GatewayTransactionId IS NOT NULL AND PaymentDirection = 'In' AND PaymentStatus = 'Success';
GO

IF OBJECT_ID(N'dbo.BookingPayments', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.BookingPayments', 'GatewayTransactionId') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_BookingPayments_GatewayRefundTransaction' AND object_id = OBJECT_ID(N'dbo.BookingPayments'))
    CREATE UNIQUE INDEX UX_BookingPayments_GatewayRefundTransaction
    ON dbo.BookingPayments (GatewayTransactionId)
    WHERE GatewayTransactionId IS NOT NULL AND PaymentDirection = 'Out' AND PaymentStatus = 'Success';
GO

IF OBJECT_ID('dbo.Permissions', 'U') IS NOT NULL
BEGIN
    MERGE dbo.Permissions AS target
    USING (VALUES
        ('payment-gateway.settings.view', 'View payment gateway settings', 'PaymentGateway', 101),
        ('payment-gateway.settings.manage', 'Manage payment gateway settings', 'PaymentGateway', 102),
        ('payment-gateway.session.view', 'View online payment sessions', 'PaymentGateway', 103),
        ('payment-gateway.session.reconcile', 'Reconcile online payment sessions', 'PaymentGateway', 104),
        ('payment-gateway.event.view', 'View payment gateway events', 'PaymentGateway', 105),
        ('payment-gateway.event.retry', 'Retry payment gateway events', 'PaymentGateway', 106),
        ('payment-gateway.refund.create', 'Create gateway refunds', 'PaymentGateway', 107),
        ('payment-gateway.refund.view', 'View gateway refunds', 'PaymentGateway', 108)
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
    DECLARE @PaymentGatewayRolePermissions TABLE (RoleCode NVARCHAR(50), PermissionCode NVARCHAR(100));

    INSERT INTO @PaymentGatewayRolePermissions (RoleCode, PermissionCode)
    VALUES
        ('SUPER_ADMIN', 'payment-gateway.settings.view'),
        ('SUPER_ADMIN', 'payment-gateway.settings.manage'),
        ('SUPER_ADMIN', 'payment-gateway.session.view'),
        ('SUPER_ADMIN', 'payment-gateway.session.reconcile'),
        ('SUPER_ADMIN', 'payment-gateway.event.view'),
        ('SUPER_ADMIN', 'payment-gateway.event.retry'),
        ('SUPER_ADMIN', 'payment-gateway.refund.create'),
        ('SUPER_ADMIN', 'payment-gateway.refund.view'),
        ('OWNER', 'payment-gateway.settings.view'),
        ('OWNER', 'payment-gateway.settings.manage'),
        ('OWNER', 'payment-gateway.session.view'),
        ('OWNER', 'payment-gateway.session.reconcile'),
        ('OWNER', 'payment-gateway.event.view'),
        ('OWNER', 'payment-gateway.event.retry'),
        ('OWNER', 'payment-gateway.refund.create'),
        ('OWNER', 'payment-gateway.refund.view'),
        ('HOTEL_ADMIN', 'payment-gateway.settings.view'),
        ('HOTEL_ADMIN', 'payment-gateway.settings.manage'),
        ('HOTEL_ADMIN', 'payment-gateway.session.view'),
        ('HOTEL_ADMIN', 'payment-gateway.event.view'),
        ('GENERAL_MANAGER', 'payment-gateway.session.view'),
        ('GENERAL_MANAGER', 'payment-gateway.event.view'),
        ('ACCOUNTANT', 'payment-gateway.session.view'),
        ('ACCOUNTANT', 'payment-gateway.session.reconcile'),
        ('ACCOUNTANT', 'payment-gateway.refund.create'),
        ('ACCOUNTANT', 'payment-gateway.refund.view'),
        ('ACCOUNTANT', 'payment-gateway.event.view');

    INSERT INTO dbo.RolePermissions (RoleId, PermissionId, CanAccess, CreatedOnUtc)
    SELECT r.RoleId, p.PermissionId, 1, SYSUTCDATETIME()
    FROM @PaymentGatewayRolePermissions seed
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
    DECLARE @PaymentGatewayMenuSeed TABLE
    (
        MenuCode NVARCHAR(100) NOT NULL,
        ParentMenuCode NVARCHAR(100) NULL,
        MenuName NVARCHAR(150) NOT NULL,
        RoutePath NVARCHAR(500) NULL,
        Icon NVARCHAR(100) NULL,
        ModuleName NVARCHAR(100) NOT NULL,
        DisplayOrder INT NOT NULL
    );

    INSERT INTO @PaymentGatewayMenuSeed (MenuCode, ParentMenuCode, MenuName, RoutePath, Icon, ModuleName, DisplayOrder)
    VALUES
        ('ADMIN_ONLINE_PAYMENT_SESSIONS', 'ADMIN_BILLING_PAYMENTS', 'Online Payment Sessions', '/admin/billing/online-payment-sessions', 'submenu-billing-online-payment-sessions', 'AdminNavigation', 10),
        ('ADMIN_PAYMENT_GATEWAY_EVENTS', 'ADMIN_BILLING_PAYMENTS', 'Payment Gateway Events', '/admin/billing/gateway-events', 'submenu-billing-payment-gateway-events', 'AdminNavigation', 11),
        ('ADMIN_PAYMENT_GATEWAY_SETTINGS', 'ADMIN_BILLING_PAYMENTS', 'Payment Gateway Settings', '/admin/billing/gateway-settings', 'submenu-billing-payment-gateway-settings', 'AdminNavigation', 12);

    MERGE dbo.Menus AS target
    USING
    (
        SELECT seed.MenuCode, parent.MenuId AS ParentMenuId, seed.MenuName, seed.RoutePath, seed.Icon, seed.ModuleName, seed.DisplayOrder
        FROM @PaymentGatewayMenuSeed seed
        JOIN dbo.Menus parent ON parent.MenuCode = seed.ParentMenuCode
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
        DECLARE @PaymentGatewayMenuPermissionSeed TABLE (MenuCode NVARCHAR(100) NOT NULL, PermissionCode NVARCHAR(100) NOT NULL);
        INSERT INTO @PaymentGatewayMenuPermissionSeed (MenuCode, PermissionCode)
        VALUES
            ('ADMIN_ONLINE_PAYMENT_SESSIONS', 'payment-gateway.session.view'),
            ('ADMIN_PAYMENT_GATEWAY_EVENTS', 'payment-gateway.event.view'),
            ('ADMIN_PAYMENT_GATEWAY_SETTINGS', 'payment-gateway.settings.view');

        DECLARE @PaymentGatewayGrantedRoleMenus TABLE
        (
            RoleId INT NOT NULL,
            MenuId UNIQUEIDENTIFIER NOT NULL,
            PRIMARY KEY (RoleId, MenuId)
        );

        INSERT INTO @PaymentGatewayGrantedRoleMenus (RoleId, MenuId)
        SELECT DISTINCT r.RoleId, m.MenuId
        FROM dbo.RolePermissions rp
        JOIN dbo.Roles r ON r.RoleId = rp.RoleId
        JOIN dbo.Permissions p ON p.PermissionId = rp.PermissionId
        JOIN @PaymentGatewayMenuPermissionSeed seed ON seed.PermissionCode = p.PermissionCode
        JOIN dbo.Menus m ON m.MenuCode = seed.MenuCode
        WHERE rp.CanAccess = 1
          AND COALESCE(r.Status, 'Active') = 'Active'
          AND p.Status = 'Active'
          AND COALESCE(r.IsDeleted, 0) = 0
          AND r.RoleCode <> 'CUSTOMER';

        ;WITH Ancestors AS
        (
            SELECT gr.RoleId, parent.MenuId, parent.ParentMenuId
            FROM @PaymentGatewayGrantedRoleMenus gr
            JOIN dbo.Menus child ON child.MenuId = gr.MenuId
            JOIN dbo.Menus parent ON parent.MenuId = child.ParentMenuId
            UNION ALL
            SELECT a.RoleId, parent.MenuId, parent.ParentMenuId
            FROM Ancestors a
            JOIN dbo.Menus child ON child.MenuId = a.MenuId
            JOIN dbo.Menus parent ON parent.MenuId = child.ParentMenuId
        )
        INSERT INTO @PaymentGatewayGrantedRoleMenus (RoleId, MenuId)
        SELECT DISTINCT RoleId, MenuId
        FROM Ancestors a
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM @PaymentGatewayGrantedRoleMenus existing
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
        FROM @PaymentGatewayGrantedRoleMenus gr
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
            USING (VALUES (N''BookingHoldExpiryJob'', N''Booking hold expiry'', N''Expires unpaid online booking holds and payment sessions.'', NULL, 1, 1, 1, N''SkipIfRunning'', 3))
                AS source (JobName, DisplayName, Description, CronExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
            ON target.JobName = source.JobName
            WHEN MATCHED THEN UPDATE SET
                DisplayName = source.DisplayName,
                Description = source.Description,
                CronExpression = source.CronExpression,
                IsEnabled = source.IsEnabled,
                AllowManualRun = source.AllowManualRun,
                AllowRetry = source.AllowRetry,
                ConcurrencyPolicy = source.ConcurrencyPolicy,
                MaxRetryCount = source.MaxRetryCount
            WHEN NOT MATCHED THEN
                INSERT (JobName, DisplayName, Description, CronExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
                VALUES (source.JobName, source.DisplayName, source.Description, source.CronExpression, source.IsEnabled, source.AllowManualRun, source.AllowRetry, source.ConcurrencyPolicy, source.MaxRetryCount);';
    END
    ELSE IF COL_LENGTH('dbo.BackgroundJobDefinitions', 'ScheduleExpression') IS NOT NULL
    BEGIN
        EXEC sp_executesql N'
            MERGE dbo.BackgroundJobDefinitions AS target
            USING (VALUES (N''BookingHoldExpiryJob'', N''Booking hold expiry'', N''Expires unpaid online booking holds and payment sessions.'', NULL, 1, 1, 1, N''SkipIfRunning'', 3))
                AS source (JobName, DisplayName, Description, ScheduleExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
            ON target.JobName = source.JobName
            WHEN MATCHED THEN UPDATE SET
                DisplayName = source.DisplayName,
                Description = source.Description,
                ScheduleExpression = source.ScheduleExpression,
                IsEnabled = source.IsEnabled,
                AllowManualRun = source.AllowManualRun,
                AllowRetry = source.AllowRetry,
                ConcurrencyPolicy = source.ConcurrencyPolicy,
                MaxRetryCount = source.MaxRetryCount
            WHEN NOT MATCHED THEN
                INSERT (JobName, DisplayName, Description, ScheduleExpression, IsEnabled, AllowManualRun, AllowRetry, ConcurrencyPolicy, MaxRetryCount)
                VALUES (source.JobName, source.DisplayName, source.Description, source.ScheduleExpression, source.IsEnabled, source.AllowManualRun, source.AllowRetry, source.ConcurrencyPolicy, source.MaxRetryCount);';
    END

    IF EXISTS (SELECT 1 FROM dbo.BackgroundJobDefinitions WHERE JobName = N'BookingPaymentHoldExpiryJob')
    BEGIN
        IF OBJECT_ID('dbo.BackgroundJobRuns', 'U') IS NOT NULL
        BEGIN
            UPDATE dbo.BackgroundJobRuns
            SET JobName = N'BookingHoldExpiryJob'
            WHERE JobName = N'BookingPaymentHoldExpiryJob';
        END

        DELETE FROM dbo.BackgroundJobDefinitions
        WHERE JobName = N'BookingPaymentHoldExpiryJob';
    END
END
GO
