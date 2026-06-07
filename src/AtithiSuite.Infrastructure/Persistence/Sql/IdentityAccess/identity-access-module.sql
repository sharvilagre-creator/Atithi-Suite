SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* Identity & Access additive migration for AtithiSuite_V1.
   Existing tables are extended in-place to preserve seeded users and current FKs. */

IF COL_LENGTH('dbo.Users', 'UserType') IS NULL
    ALTER TABLE dbo.Users ADD UserType NVARCHAR(30) NOT NULL CONSTRAINT DF_Users_UserType DEFAULT ('Customer');
GO
IF COL_LENGTH('dbo.Users', 'UserName') IS NULL
    ALTER TABLE dbo.Users ADD UserName NVARCHAR(100) NULL;
GO
IF COL_LENGTH('dbo.Users', 'NormalizedUserName') IS NULL
    ALTER TABLE dbo.Users ADD NormalizedUserName NVARCHAR(100) NULL;
GO
IF COL_LENGTH('dbo.Users', 'NormalizedEmail') IS NULL
    ALTER TABLE dbo.Users ADD NormalizedEmail NVARCHAR(254) NULL;
GO
IF COL_LENGTH('dbo.Users', 'EmailConfirmed') IS NULL
    ALTER TABLE dbo.Users ADD EmailConfirmed BIT NOT NULL CONSTRAINT DF_Users_EmailConfirmed DEFAULT (0);
GO
IF COL_LENGTH('dbo.Users', 'MobileNumber') IS NULL
    ALTER TABLE dbo.Users ADD MobileNumber NVARCHAR(30) NULL;
GO
IF COL_LENGTH('dbo.Users', 'MobileConfirmed') IS NULL
    ALTER TABLE dbo.Users ADD MobileConfirmed BIT NOT NULL CONSTRAINT DF_Users_MobileConfirmed DEFAULT (0);
GO
IF COL_LENGTH('dbo.Users', 'FullName') IS NULL
    ALTER TABLE dbo.Users ADD FullName NVARCHAR(150) NOT NULL CONSTRAINT DF_Users_FullName DEFAULT ('');
GO
IF COL_LENGTH('dbo.Users', 'ProfileImageUrl') IS NULL
    ALTER TABLE dbo.Users ADD ProfileImageUrl NVARCHAR(1000) NULL;
GO
IF COL_LENGTH('dbo.Users', 'IsSystemUser') IS NULL
    ALTER TABLE dbo.Users ADD IsSystemUser BIT NOT NULL CONSTRAINT DF_Users_IsSystemUser DEFAULT (0);
GO
IF COL_LENGTH('dbo.Users', 'IsMfaEnabled') IS NULL
    ALTER TABLE dbo.Users ADD IsMfaEnabled BIT NOT NULL CONSTRAINT DF_Users_IsMfaEnabled DEFAULT (0);
GO
IF COL_LENGTH('dbo.Users', 'AccessFailedCount') IS NULL
    ALTER TABLE dbo.Users ADD AccessFailedCount INT NOT NULL CONSTRAINT DF_Users_AccessFailedCount DEFAULT (0);
GO
IF COL_LENGTH('dbo.Users', 'LockoutEnabled') IS NULL
    ALTER TABLE dbo.Users ADD LockoutEnabled BIT NOT NULL CONSTRAINT DF_Users_LockoutEnabled DEFAULT (1);
GO
IF COL_LENGTH('dbo.Users', 'LockoutEndUtc') IS NULL
    ALTER TABLE dbo.Users ADD LockoutEndUtc DATETIME2(7) NULL;
GO
IF COL_LENGTH('dbo.Users', 'LastLoginOnUtc') IS NULL
    ALTER TABLE dbo.Users ADD LastLoginOnUtc DATETIME2(7) NULL;
GO
IF COL_LENGTH('dbo.Users', 'PasswordChangedOnUtc') IS NULL
    ALTER TABLE dbo.Users ADD PasswordChangedOnUtc DATETIME2(7) NULL;
GO
IF COL_LENGTH('dbo.Users', 'Status') IS NULL
    ALTER TABLE dbo.Users ADD Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Users_Status DEFAULT ('Active');
GO
IF COL_LENGTH('dbo.Users', 'CreatedBy') IS NULL
    ALTER TABLE dbo.Users ADD CreatedBy UNIQUEIDENTIFIER NULL;
GO
IF COL_LENGTH('dbo.Users', 'CreatedOnUtc') IS NULL
    ALTER TABLE dbo.Users ADD CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Users_CreatedOnUtc DEFAULT SYSUTCDATETIME();
GO
IF COL_LENGTH('dbo.Users', 'ModifiedBy') IS NULL
    ALTER TABLE dbo.Users ADD ModifiedBy UNIQUEIDENTIFIER NULL;
GO
IF COL_LENGTH('dbo.Users', 'ModifiedOnUtc') IS NULL
    ALTER TABLE dbo.Users ADD ModifiedOnUtc DATETIME2(7) NULL;
GO
IF COL_LENGTH('dbo.Users', 'IsDeleted') IS NULL
    ALTER TABLE dbo.Users ADD IsDeleted BIT NOT NULL CONSTRAINT DF_Users_IsDeleted DEFAULT (0);
GO
IF COL_LENGTH('dbo.Users', 'DeletedBy') IS NULL
    ALTER TABLE dbo.Users ADD DeletedBy UNIQUEIDENTIFIER NULL;
GO
IF COL_LENGTH('dbo.Users', 'DeletedOnUtc') IS NULL
    ALTER TABLE dbo.Users ADD DeletedOnUtc DATETIME2(7) NULL;
GO
IF COL_LENGTH('dbo.Users', 'RowVersion') IS NULL
    ALTER TABLE dbo.Users ADD RowVersion ROWVERSION;
GO

UPDATE u
SET
    UserName = COALESCE(NULLIF(u.UserName, ''), u.Email),
    NormalizedUserName = UPPER(COALESCE(NULLIF(u.UserName, ''), u.Email)),
    NormalizedEmail = UPPER(u.Email),
    MobileNumber = COALESCE(u.MobileNumber, u.Phone),
    FullName = NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', COALESCE(u.LastName, '')))), ''),
    CreatedOnUtc = COALESCE(u.CreatedOnUtc, u.CreatedAt),
    PasswordChangedOnUtc = COALESCE(u.PasswordChangedOnUtc, u.ModifiedOnUtc, u.CreatedOnUtc, u.CreatedAt),
    Status = CASE WHEN u.IsActive = 1 THEN 'Active' ELSE 'Inactive' END
FROM dbo.Users u;
GO

UPDATE u
SET UserType = CASE
    WHEN EXISTS (SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId = ur.RoleId WHERE ur.UserId = u.UserId AND r.RoleName = 'Admin') THEN 'SuperAdmin'
    WHEN EXISTS (SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId = ur.RoleId WHERE ur.UserId = u.UserId AND r.RoleName = 'Owner') THEN 'Owner'
    WHEN EXISTS (SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId = ur.RoleId WHERE ur.UserId = u.UserId AND r.RoleName = 'Staff') THEN 'Staff'
    WHEN EXISTS (SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId = ur.RoleId WHERE ur.UserId = u.UserId AND r.RoleName = 'Customer') THEN 'Customer'
    ELSE u.UserType
END
FROM dbo.Users u;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Users_UserType')
    ALTER TABLE dbo.Users WITH NOCHECK ADD CONSTRAINT CK_Users_UserType CHECK (UserType IN ('SuperAdmin','Owner','HotelAdmin','Manager','Staff','Customer','ApiClient'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Users_Status')
    ALTER TABLE dbo.Users WITH NOCHECK ADD CONSTRAINT CK_Users_Status CHECK (Status IN ('Active','Inactive','Locked','Pending','Blocked'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Users_NormalizedUserName' AND object_id = OBJECT_ID('dbo.Users'))
    CREATE UNIQUE INDEX UX_Users_NormalizedUserName ON dbo.Users (NormalizedUserName) WHERE IsDeleted = 0 AND NormalizedUserName IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Users_NormalizedEmail' AND object_id = OBJECT_ID('dbo.Users'))
    CREATE UNIQUE INDEX UX_Users_NormalizedEmail ON dbo.Users (NormalizedEmail) WHERE NormalizedEmail IS NOT NULL AND IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Users_Mobile' AND object_id = OBJECT_ID('dbo.Users'))
    CREATE INDEX IX_Users_Mobile ON dbo.Users (MobileNumber) WHERE MobileNumber IS NOT NULL AND IsDeleted = 0;
GO

IF COL_LENGTH('dbo.Roles', 'RoleCode') IS NULL
    ALTER TABLE dbo.Roles ADD RoleCode NVARCHAR(50) NULL;
GO
IF COL_LENGTH('dbo.Roles', 'Description') IS NULL
    ALTER TABLE dbo.Roles ADD Description NVARCHAR(500) NULL;
GO
IF COL_LENGTH('dbo.Roles', 'IsSystemRole') IS NULL
    ALTER TABLE dbo.Roles ADD IsSystemRole BIT NOT NULL CONSTRAINT DF_Roles_IsSystemRole DEFAULT (0);
GO
IF COL_LENGTH('dbo.Roles', 'Status') IS NULL
    ALTER TABLE dbo.Roles ADD Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Roles_Status DEFAULT ('Active');
GO
IF COL_LENGTH('dbo.Roles', 'SecurityRank') IS NULL
    ALTER TABLE dbo.Roles ADD SecurityRank INT NOT NULL CONSTRAINT DF_Roles_SecurityRank DEFAULT (0);
GO
IF COL_LENGTH('dbo.Roles', 'CreatedBy') IS NULL
    ALTER TABLE dbo.Roles ADD CreatedBy UNIQUEIDENTIFIER NULL;
GO
IF COL_LENGTH('dbo.Roles', 'CreatedOnUtc') IS NULL
    ALTER TABLE dbo.Roles ADD CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Roles_CreatedOnUtc DEFAULT SYSUTCDATETIME();
GO
IF COL_LENGTH('dbo.Roles', 'ModifiedBy') IS NULL
    ALTER TABLE dbo.Roles ADD ModifiedBy UNIQUEIDENTIFIER NULL;
GO
IF COL_LENGTH('dbo.Roles', 'ModifiedOnUtc') IS NULL
    ALTER TABLE dbo.Roles ADD ModifiedOnUtc DATETIME2(7) NULL;
GO
IF COL_LENGTH('dbo.Roles', 'IsDeleted') IS NULL
    ALTER TABLE dbo.Roles ADD IsDeleted BIT NOT NULL CONSTRAINT DF_Roles_IsDeleted DEFAULT (0);
GO
IF COL_LENGTH('dbo.Roles', 'RowVersion') IS NULL
    ALTER TABLE dbo.Roles ADD RowVersion ROWVERSION;
GO

UPDATE dbo.Roles
SET RoleCode = CASE RoleName
    WHEN 'Admin' THEN 'SUPER_ADMIN'
    WHEN 'Owner' THEN 'OWNER'
    WHEN 'Customer' THEN 'CUSTOMER'
    WHEN 'Staff' THEN 'STAFF'
    ELSE UPPER(REPLACE(RoleName, ' ', '_'))
END
WHERE RoleCode IS NULL OR RoleCode = '';
GO
UPDATE dbo.Roles
SET SecurityRank = CASE RoleCode
    WHEN 'SUPER_ADMIN' THEN 1000
    WHEN 'OWNER' THEN 900
    WHEN 'HOTEL_ADMIN' THEN 800
    WHEN 'GENERAL_MANAGER' THEN 700
    WHEN 'ACCOUNTANT' THEN 600
    WHEN 'RESERVATION_STAFF' THEN 550
    WHEN 'FRONT_DESK' THEN 500
    WHEN 'HOUSEKEEPING_SUPERVISOR' THEN 450
    WHEN 'MAINTENANCE_SUPERVISOR' THEN 450
    WHEN 'HOUSEKEEPING_STAFF' THEN 350
    WHEN 'MAINTENANCE_STAFF' THEN 350
    WHEN 'STAFF' THEN 300
    WHEN 'CUSTOMER' THEN 0
    ELSE SecurityRank
END
WHERE RoleCode IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Roles_Status')
    ALTER TABLE dbo.Roles WITH NOCHECK ADD CONSTRAINT CK_Roles_Status CHECK (Status IN ('Active','Inactive'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Roles_SecurityRank')
    ALTER TABLE dbo.Roles WITH NOCHECK ADD CONSTRAINT CK_Roles_SecurityRank CHECK (SecurityRank >= 0);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Roles_RoleCode' AND object_id = OBJECT_ID('dbo.Roles'))
    CREATE UNIQUE INDEX UX_Roles_RoleCode ON dbo.Roles (RoleCode) WHERE IsDeleted = 0 AND RoleCode IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Roles_SecurityRank' AND object_id = OBJECT_ID('dbo.Roles'))
    CREATE INDEX IX_Roles_SecurityRank ON dbo.Roles (SecurityRank, Status);
GO

IF COL_LENGTH('dbo.UserRoles', 'Id') IS NULL
    ALTER TABLE dbo.UserRoles ADD Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_UserRoles_Id DEFAULT NEWSEQUENTIALID();
GO
IF COL_LENGTH('dbo.UserRoles', 'AssignedBy') IS NULL
    ALTER TABLE dbo.UserRoles ADD AssignedBy UNIQUEIDENTIFIER NULL;
GO
IF COL_LENGTH('dbo.UserRoles', 'AssignedOnUtc') IS NULL
    ALTER TABLE dbo.UserRoles ADD AssignedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_UserRoles_AssignedOnUtc DEFAULT SYSUTCDATETIME();
GO
IF COL_LENGTH('dbo.UserRoles', 'Status') IS NULL
    ALTER TABLE dbo.UserRoles ADD Status NVARCHAR(20) NOT NULL CONSTRAINT DF_UserRoles_Status DEFAULT ('Active');
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_UserRoles_Status')
    ALTER TABLE dbo.UserRoles WITH NOCHECK ADD CONSTRAINT CK_UserRoles_Status CHECK (Status IN ('Active','Inactive'));
GO

IF OBJECT_ID('dbo.Permissions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Permissions
    (
        PermissionId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Permissions_PermissionId DEFAULT NEWSEQUENTIALID(),
        PermissionCode NVARCHAR(100) NOT NULL,
        PermissionName NVARCHAR(150) NOT NULL,
        ModuleName NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        DisplayOrder INT NOT NULL CONSTRAINT DF_Permissions_DisplayOrder DEFAULT (0),
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Permissions_Status DEFAULT ('Active'),
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Permissions_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_Permissions PRIMARY KEY CLUSTERED (PermissionId),
        CONSTRAINT UQ_Permissions_Code UNIQUE (PermissionCode),
        CONSTRAINT CK_Permissions_Status CHECK (Status IN ('Active','Inactive'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Permissions_Module' AND object_id = OBJECT_ID('dbo.Permissions'))
    CREATE INDEX IX_Permissions_Module ON dbo.Permissions (ModuleName, Status);
GO

IF OBJECT_ID('dbo.RolePermissions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.RolePermissions
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RolePermissions_Id DEFAULT NEWSEQUENTIALID(),
        RoleId INT NOT NULL,
        PermissionId UNIQUEIDENTIFIER NOT NULL,
        CanAccess BIT NOT NULL CONSTRAINT DF_RolePermissions_CanAccess DEFAULT (1),
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RolePermissions_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_RolePermissions PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_RolePermissions_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles (RoleId),
        CONSTRAINT FK_RolePermissions_Permissions FOREIGN KEY (PermissionId) REFERENCES dbo.Permissions (PermissionId),
        CONSTRAINT FK_RolePermissions_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES dbo.Users (UserId)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_RolePermissions_Role_Permission' AND object_id = OBJECT_ID('dbo.RolePermissions'))
    CREATE UNIQUE INDEX UX_RolePermissions_Role_Permission ON dbo.RolePermissions (RoleId, PermissionId);
GO

IF OBJECT_ID('dbo.Menus', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Menus
    (
        MenuId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Menus_MenuId DEFAULT NEWSEQUENTIALID(),
        ParentMenuId UNIQUEIDENTIFIER NULL,
        MenuCode NVARCHAR(100) NOT NULL,
        MenuName NVARCHAR(150) NOT NULL,
        RoutePath NVARCHAR(250) NULL,
        Icon NVARCHAR(100) NULL,
        ModuleName NVARCHAR(100) NULL,
        DisplayOrder INT NOT NULL CONSTRAINT DF_Menus_DisplayOrder DEFAULT (0),
        IsVisible BIT NOT NULL CONSTRAINT DF_Menus_IsVisible DEFAULT (1),
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Menus_Status DEFAULT ('Active'),
        CONSTRAINT PK_Menus PRIMARY KEY CLUSTERED (MenuId),
        CONSTRAINT FK_Menus_Parent FOREIGN KEY (ParentMenuId) REFERENCES dbo.Menus (MenuId),
        CONSTRAINT UQ_Menus_Code UNIQUE (MenuCode),
        CONSTRAINT CK_Menus_Status CHECK (Status IN ('Active','Inactive'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Menus_Parent_Display' AND object_id = OBJECT_ID('dbo.Menus'))
    CREATE INDEX IX_Menus_Parent_Display ON dbo.Menus (ParentMenuId, DisplayOrder);
GO

IF OBJECT_ID('dbo.RoleMenuPermissions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.RoleMenuPermissions
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoleMenuPermissions_Id DEFAULT NEWSEQUENTIALID(),
        RoleId INT NOT NULL,
        MenuId UNIQUEIDENTIFIER NOT NULL,
        CanView BIT NOT NULL CONSTRAINT DF_RoleMenuPermissions_CanView DEFAULT (0),
        CanAdd BIT NOT NULL CONSTRAINT DF_RoleMenuPermissions_CanAdd DEFAULT (0),
        CanEdit BIT NOT NULL CONSTRAINT DF_RoleMenuPermissions_CanEdit DEFAULT (0),
        CanDelete BIT NOT NULL CONSTRAINT DF_RoleMenuPermissions_CanDelete DEFAULT (0),
        CanApprove BIT NOT NULL CONSTRAINT DF_RoleMenuPermissions_CanApprove DEFAULT (0),
        CanExport BIT NOT NULL CONSTRAINT DF_RoleMenuPermissions_CanExport DEFAULT (0),
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoleMenuPermissions_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_RoleMenuPermissions PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_RoleMenuPermissions_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles (RoleId),
        CONSTRAINT FK_RoleMenuPermissions_Menus FOREIGN KEY (MenuId) REFERENCES dbo.Menus (MenuId),
        CONSTRAINT FK_RoleMenuPermissions_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES dbo.Users (UserId)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_RoleMenuPermissions_Role_Menu' AND object_id = OBJECT_ID('dbo.RoleMenuPermissions'))
    CREATE UNIQUE INDEX UX_RoleMenuPermissions_Role_Menu ON dbo.RoleMenuPermissions (RoleId, MenuId);
GO

IF OBJECT_ID('dbo.CustomerAccounts', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerAccounts
    (
        CustomerAccountId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CustomerAccounts_Id DEFAULT NEWSEQUENTIALID(),
        UserId UNIQUEIDENTIFIER NULL,
        CustomerId UNIQUEIDENTIFIER NULL,
        GuestId UNIQUEIDENTIFIER NULL,
        MobileNumber NVARCHAR(30) NULL,
        Email NVARCHAR(254) NULL,
        IsMobileVerified BIT NOT NULL CONSTRAINT DF_CustomerAccounts_IsMobileVerified DEFAULT (0),
        IsEmailVerified BIT NOT NULL CONSTRAINT DF_CustomerAccounts_IsEmailVerified DEFAULT (0),
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_CustomerAccounts_Status DEFAULT ('Active'),
        LastLoginOnUtc DATETIME2(7) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CustomerAccounts_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_CustomerAccounts PRIMARY KEY CLUSTERED (CustomerAccountId),
        CONSTRAINT FK_CustomerAccounts_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_CustomerAccounts_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers (CustomerId),
        CONSTRAINT FK_CustomerAccounts_Guests FOREIGN KEY (GuestId) REFERENCES dbo.Guests (GuestId),
        CONSTRAINT CK_CustomerAccounts_Status CHECK (Status IN ('Active','Inactive','Blocked'))
    );
END
GO
IF COL_LENGTH('dbo.CustomerAccounts', 'UserId') IS NULL
    ALTER TABLE dbo.CustomerAccounts ADD UserId UNIQUEIDENTIFIER NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_CustomerAccounts_Email' AND object_id = OBJECT_ID('dbo.CustomerAccounts'))
    CREATE UNIQUE INDEX UX_CustomerAccounts_Email ON dbo.CustomerAccounts (Email) WHERE Email IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_CustomerAccounts_Mobile' AND object_id = OBJECT_ID('dbo.CustomerAccounts'))
    CREATE UNIQUE INDEX UX_CustomerAccounts_Mobile ON dbo.CustomerAccounts (MobileNumber) WHERE MobileNumber IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CustomerAccounts_User' AND object_id = OBJECT_ID('dbo.CustomerAccounts'))
    CREATE INDEX IX_CustomerAccounts_User ON dbo.CustomerAccounts (UserId) WHERE UserId IS NOT NULL;
GO

IF OBJECT_ID('dbo.CustomerOtpRequests', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerOtpRequests
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CustomerOtpRequests_Id DEFAULT NEWSEQUENTIALID(),
        MobileNumber NVARCHAR(30) NULL,
        Email NVARCHAR(254) NULL,
        OtpHash NVARCHAR(500) NOT NULL,
        Purpose NVARCHAR(30) NOT NULL,
        ExpiresOnUtc DATETIME2(7) NOT NULL,
        VerifiedOnUtc DATETIME2(7) NULL,
        AttemptCount INT NOT NULL CONSTRAINT DF_CustomerOtpRequests_AttemptCount DEFAULT (0),
        IsUsed BIT NOT NULL CONSTRAINT DF_CustomerOtpRequests_IsUsed DEFAULT (0),
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CustomerOtpRequests_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_CustomerOtpRequests PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_CustomerOtpRequests_Purpose CHECK (Purpose IN ('Login','BookingLookup','Payment','Cancellation'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CustomerOtpRequests_Mobile' AND object_id = OBJECT_ID('dbo.CustomerOtpRequests'))
    CREATE INDEX IX_CustomerOtpRequests_Mobile ON dbo.CustomerOtpRequests (MobileNumber, Purpose, ExpiresOnUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CustomerOtpRequests_Email' AND object_id = OBJECT_ID('dbo.CustomerOtpRequests'))
    CREATE INDEX IX_CustomerOtpRequests_Email ON dbo.CustomerOtpRequests (Email, Purpose, ExpiresOnUtc);
GO

IF COL_LENGTH('dbo.RefreshTokens', 'TokenHash') IS NULL
    ALTER TABLE dbo.RefreshTokens ADD TokenHash NVARCHAR(500) NULL;
GO
IF COL_LENGTH('dbo.RefreshTokens', 'CustomerAccountId') IS NULL
    ALTER TABLE dbo.RefreshTokens ADD CustomerAccountId UNIQUEIDENTIFIER NULL;
GO
IF COL_LENGTH('dbo.RefreshTokens', 'DeviceId') IS NULL
    ALTER TABLE dbo.RefreshTokens ADD DeviceId NVARCHAR(150) NULL;
GO
IF COL_LENGTH('dbo.RefreshTokens', 'DeviceName') IS NULL
    ALTER TABLE dbo.RefreshTokens ADD DeviceName NVARCHAR(150) NULL;
GO
IF COL_LENGTH('dbo.RefreshTokens', 'IpAddress') IS NULL
    ALTER TABLE dbo.RefreshTokens ADD IpAddress NVARCHAR(100) NULL;
GO
IF COL_LENGTH('dbo.RefreshTokens', 'UserAgent') IS NULL
    ALTER TABLE dbo.RefreshTokens ADD UserAgent NVARCHAR(500) NULL;
GO
IF COL_LENGTH('dbo.RefreshTokens', 'ExpiresOnUtc') IS NULL
    EXEC sp_rename 'dbo.RefreshTokens.ExpiresAt', 'ExpiresOnUtc', 'COLUMN';
GO
IF COL_LENGTH('dbo.RefreshTokens', 'CreatedOnUtc') IS NULL
    EXEC sp_rename 'dbo.RefreshTokens.CreatedAt', 'CreatedOnUtc', 'COLUMN';
GO
IF COL_LENGTH('dbo.RefreshTokens', 'RevokedOnUtc') IS NULL
    EXEC sp_rename 'dbo.RefreshTokens.RevokedAt', 'RevokedOnUtc', 'COLUMN';
GO
IF COL_LENGTH('dbo.RefreshTokens', 'ReplacedByTokenHash') IS NULL
    ALTER TABLE dbo.RefreshTokens ADD ReplacedByTokenHash NVARCHAR(500) NULL;
GO
UPDATE dbo.RefreshTokens SET TokenHash = COALESCE(TokenHash, Token) WHERE TokenHash IS NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RefreshTokens_User' AND object_id = OBJECT_ID('dbo.RefreshTokens'))
    CREATE INDEX IX_RefreshTokens_User ON dbo.RefreshTokens (UserId, ExpiresOnUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RefreshTokens_Customer' AND object_id = OBJECT_ID('dbo.RefreshTokens'))
    CREATE INDEX IX_RefreshTokens_Customer ON dbo.RefreshTokens (CustomerAccountId, ExpiresOnUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RefreshTokens_TokenHash' AND object_id = OBJECT_ID('dbo.RefreshTokens'))
    CREATE INDEX IX_RefreshTokens_TokenHash ON dbo.RefreshTokens (TokenHash);
GO

IF OBJECT_ID('dbo.LoginActivityLogs', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.LoginActivityLogs
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_LoginActivityLogs_Id DEFAULT NEWSEQUENTIALID(),
        UserId UNIQUEIDENTIFIER NULL,
        CustomerAccountId UNIQUEIDENTIFIER NULL,
        LoginType NVARCHAR(30) NOT NULL,
        LoginIdentifier NVARCHAR(254) NULL,
        IpAddress NVARCHAR(100) NULL,
        UserAgent NVARCHAR(500) NULL,
        DeviceId NVARCHAR(150) NULL,
        LoginStatus NVARCHAR(30) NOT NULL,
        FailureReason NVARCHAR(500) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_LoginActivityLogs_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_LoginActivityLogs PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_LoginActivityLogs_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_LoginActivityLogs_CustomerAccounts FOREIGN KEY (CustomerAccountId) REFERENCES dbo.CustomerAccounts (CustomerAccountId),
        CONSTRAINT CK_LoginActivityLogs_LoginType CHECK (LoginType IN ('StaffPassword','CustomerOtp','RefreshToken','ExternalOidc')),
        CONSTRAINT CK_LoginActivityLogs_Status CHECK (LoginStatus IN ('Success','Failed','Locked','Blocked'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LoginActivityLogs_User_Date' AND object_id = OBJECT_ID('dbo.LoginActivityLogs'))
    CREATE INDEX IX_LoginActivityLogs_User_Date ON dbo.LoginActivityLogs (UserId, CreatedOnUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LoginActivityLogs_Customer_Date' AND object_id = OBJECT_ID('dbo.LoginActivityLogs'))
    CREATE INDEX IX_LoginActivityLogs_Customer_Date ON dbo.LoginActivityLogs (CustomerAccountId, CreatedOnUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LoginActivityLogs_Status_Date' AND object_id = OBJECT_ID('dbo.LoginActivityLogs'))
    CREATE INDEX IX_LoginActivityLogs_Status_Date ON dbo.LoginActivityLogs (LoginStatus, CreatedOnUtc);
GO

IF OBJECT_ID('dbo.UserSessions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserSessions
    (
        SessionId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_UserSessions_SessionId DEFAULT NEWSEQUENTIALID(),
        UserId UNIQUEIDENTIFIER NULL,
        CustomerAccountId UNIQUEIDENTIFIER NULL,
        SessionType NVARCHAR(30) NOT NULL,
        IpAddress NVARCHAR(100) NULL,
        UserAgent NVARCHAR(500) NULL,
        DeviceId NVARCHAR(150) NULL,
        StartedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_UserSessions_StartedOnUtc DEFAULT SYSUTCDATETIME(),
        LastActivityOnUtc DATETIME2(7) NULL,
        ExpiresOnUtc DATETIME2(7) NULL,
        RevokedOnUtc DATETIME2(7) NULL,
        RevokeReason NVARCHAR(500) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_UserSessions_Status DEFAULT ('Active'),
        CONSTRAINT PK_UserSessions PRIMARY KEY CLUSTERED (SessionId),
        CONSTRAINT FK_UserSessions_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_UserSessions_CustomerAccounts FOREIGN KEY (CustomerAccountId) REFERENCES dbo.CustomerAccounts (CustomerAccountId),
        CONSTRAINT CK_UserSessions_Type CHECK (SessionType IN ('AdminWeb','CustomerWeb','Mobile')),
        CONSTRAINT CK_UserSessions_Status CHECK (Status IN ('Active','Expired','Revoked'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_UserSessions_User_Status' AND object_id = OBJECT_ID('dbo.UserSessions'))
    CREATE INDEX IX_UserSessions_User_Status ON dbo.UserSessions (UserId, Status, LastActivityOnUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_UserSessions_Customer_Status' AND object_id = OBJECT_ID('dbo.UserSessions'))
    CREATE INDEX IX_UserSessions_Customer_Status ON dbo.UserSessions (CustomerAccountId, Status, LastActivityOnUtc);
GO

IF OBJECT_ID('dbo.UserMfaMethods', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserMfaMethods
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_UserMfaMethods_Id DEFAULT NEWSEQUENTIALID(),
        UserId UNIQUEIDENTIFIER NOT NULL,
        MethodType NVARCHAR(30) NOT NULL,
        SecretReference NVARCHAR(500) NULL,
        PhoneNumber NVARCHAR(30) NULL,
        Email NVARCHAR(254) NULL,
        IsDefault BIT NOT NULL CONSTRAINT DF_UserMfaMethods_IsDefault DEFAULT (0),
        IsVerified BIT NOT NULL CONSTRAINT DF_UserMfaMethods_IsVerified DEFAULT (0),
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_UserMfaMethods_Status DEFAULT ('Active'),
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_UserMfaMethods_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_UserMfaMethods PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_UserMfaMethods_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_UserMfaMethods_Type CHECK (MethodType IN ('AuthenticatorApp','SMS','Email','RecoveryCode')),
        CONSTRAINT CK_UserMfaMethods_Status CHECK (Status IN ('Active','Inactive'))
    );
END
GO

IF OBJECT_ID('dbo.StaffMfaChallenges', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.StaffMfaChallenges
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_StaffMfaChallenges_Id DEFAULT NEWSEQUENTIALID(),
        UserId UNIQUEIDENTIFIER NOT NULL,
        OtpHash NVARCHAR(500) NOT NULL,
        ExpiresOnUtc DATETIME2(7) NOT NULL,
        VerifiedOnUtc DATETIME2(7) NULL,
        AttemptCount INT NOT NULL CONSTRAINT DF_StaffMfaChallenges_AttemptCount DEFAULT (0),
        IsUsed BIT NOT NULL CONSTRAINT DF_StaffMfaChallenges_IsUsed DEFAULT (0),
        DeviceId NVARCHAR(150) NULL,
        IpAddress NVARCHAR(100) NULL,
        UserAgent NVARCHAR(500) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_StaffMfaChallenges_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_StaffMfaChallenges PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StaffMfaChallenges_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_StaffMfaChallenges_User_Expires' AND object_id = OBJECT_ID('dbo.StaffMfaChallenges'))
    CREATE INDEX IX_StaffMfaChallenges_User_Expires ON dbo.StaffMfaChallenges (UserId, ExpiresOnUtc, IsUsed);
GO

IF OBJECT_ID('dbo.PasswordResetTokens', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.PasswordResetTokens
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_PasswordResetTokens_Id DEFAULT NEWSEQUENTIALID(),
        UserId UNIQUEIDENTIFIER NOT NULL,
        TokenHash NVARCHAR(500) NOT NULL,
        ExpiresOnUtc DATETIME2(7) NOT NULL,
        UsedOnUtc DATETIME2(7) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_PasswordResetTokens_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        IpAddress NVARCHAR(100) NULL,
        UserAgent NVARCHAR(500) NULL,
        CONSTRAINT PK_PasswordResetTokens PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PasswordResetTokens_User FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PasswordResetTokens_TokenHash' AND object_id = OBJECT_ID('dbo.PasswordResetTokens'))
    CREATE INDEX IX_PasswordResetTokens_TokenHash ON dbo.PasswordResetTokens (TokenHash, ExpiresOnUtc, UsedOnUtc);
GO

IF OBJECT_ID('dbo.AuditLogs', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditLogs
    (
        AuditLogId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_AuditLogs_Id DEFAULT NEWSEQUENTIALID(),
        ActorUserId UNIQUEIDENTIFIER NULL,
        ActorCustomerAccountId UNIQUEIDENTIFIER NULL,
        Action NVARCHAR(100) NOT NULL,
        EntityName NVARCHAR(100) NOT NULL,
        EntityId NVARCHAR(100) NULL,
        HotelId UNIQUEIDENTIFIER NULL,
        CorrelationId NVARCHAR(100) NULL,
        IpAddress NVARCHAR(100) NULL,
        UserAgent NVARCHAR(500) NULL,
        BeforeValue NVARCHAR(MAX) NULL,
        AfterValue NVARCHAR(MAX) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_AuditLogs_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_AuditLogs PRIMARY KEY CLUSTERED (AuditLogId)
    );
END
GO
IF COL_LENGTH('dbo.AuditLogs', 'Id') IS NULL AND COL_LENGTH('dbo.AuditLogs', 'AuditLogId') IS NOT NULL
    EXEC sp_rename 'dbo.AuditLogs.AuditLogId', 'Id', 'COLUMN';
GO
IF COL_LENGTH('dbo.AuditLogs', 'UserId') IS NULL AND COL_LENGTH('dbo.AuditLogs', 'ActorUserId') IS NOT NULL
    EXEC sp_rename 'dbo.AuditLogs.ActorUserId', 'UserId', 'COLUMN';
GO
IF COL_LENGTH('dbo.AuditLogs', 'ActionType') IS NULL AND COL_LENGTH('dbo.AuditLogs', 'Action') IS NOT NULL
    EXEC sp_rename 'dbo.AuditLogs.Action', 'ActionType', 'COLUMN';
GO
IF COL_LENGTH('dbo.AuditLogs', 'TraceId') IS NULL AND COL_LENGTH('dbo.AuditLogs', 'CorrelationId') IS NOT NULL
    EXEC sp_rename 'dbo.AuditLogs.CorrelationId', 'TraceId', 'COLUMN';
GO
IF COL_LENGTH('dbo.AuditLogs', 'OldValueJson') IS NULL AND COL_LENGTH('dbo.AuditLogs', 'BeforeValue') IS NOT NULL
    EXEC sp_rename 'dbo.AuditLogs.BeforeValue', 'OldValueJson', 'COLUMN';
GO
IF COL_LENGTH('dbo.AuditLogs', 'NewValueJson') IS NULL AND COL_LENGTH('dbo.AuditLogs', 'AfterValue') IS NOT NULL
    EXEC sp_rename 'dbo.AuditLogs.AfterValue', 'NewValueJson', 'COLUMN';
GO
IF COL_LENGTH('dbo.AuditLogs', 'CustomerAccountId') IS NULL
    ALTER TABLE dbo.AuditLogs ADD CustomerAccountId UNIQUEIDENTIFIER NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditLogs_Action_Date' AND object_id = OBJECT_ID('dbo.AuditLogs'))
    CREATE INDEX IX_AuditLogs_Action_Date ON dbo.AuditLogs (ActionType, CreatedOnUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditLogs_Actor_Date' AND object_id = OBJECT_ID('dbo.AuditLogs'))
    CREATE INDEX IX_AuditLogs_Actor_Date ON dbo.AuditLogs (UserId, CreatedOnUtc);
GO

IF TYPE_ID('dbo.GuidListType') IS NULL
    EXEC('CREATE TYPE dbo.GuidListType AS TABLE (Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY)');
GO
IF TYPE_ID('dbo.IntListType') IS NULL
    EXEC('CREATE TYPE dbo.IntListType AS TABLE (Id INT NOT NULL PRIMARY KEY)');
GO
IF TYPE_ID('dbo.RolePermissionListType') IS NULL
    EXEC('CREATE TYPE dbo.RolePermissionListType AS TABLE (PermissionId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY, CanAccess BIT NOT NULL)');
GO
IF TYPE_ID('dbo.MenuPermissionListType') IS NULL
    EXEC('CREATE TYPE dbo.MenuPermissionListType AS TABLE (MenuId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY, CanView BIT NOT NULL, CanAdd BIT NOT NULL, CanEdit BIT NOT NULL, CanDelete BIT NOT NULL, CanApprove BIT NOT NULL, CanExport BIT NOT NULL)');
GO
IF TYPE_ID('dbo.HotelAccessListType') IS NULL
    EXEC('CREATE TYPE dbo.HotelAccessListType AS TABLE (HotelId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY, EmployeeId NVARCHAR(50) NULL, DepartmentId UNIQUEIDENTIFIER NULL, Designation NVARCHAR(100) NULL, CanAccessHotel BIT NOT NULL, IsPrimaryHotel BIT NOT NULL)');
GO

DECLARE @SeedRoles TABLE (RoleCode NVARCHAR(50), RoleName NVARCHAR(100), Description NVARCHAR(500), IsSystemRole BIT, SecurityRank INT);
INSERT INTO @SeedRoles (RoleCode, RoleName, Description, IsSystemRole, SecurityRank)
VALUES
('SUPER_ADMIN', 'Admin', 'Platform-wide administrator with all permissions.', 1, 1000),
('OWNER', 'Owner', 'Tenant or hotel-group owner.', 1, 900),
('HOTEL_ADMIN', 'Hotel Admin', 'Property administrator for hotel setup and operations.', 1, 800),
('GENERAL_MANAGER', 'General Manager', 'General manager with operational and reporting access.', 1, 700),
('FRONT_DESK', 'Front Desk', 'Front office reservations, check-in, checkout, and payment collection.', 1, 500),
('RESERVATION_STAFF', 'Reservation Staff', 'Reservation handling and booking operations.', 1, 550),
('ACCOUNTANT', 'Accountant', 'Billing, payment, invoice, refund, and tax reporting access.', 1, 600),
('HOUSEKEEPING_SUPERVISOR', 'Housekeeping Supervisor', 'Housekeeping assignment, inspection, and reports.', 1, 450),
('HOUSEKEEPING_STAFF', 'Housekeeping Staff', 'Housekeeping task execution.', 1, 350),
('MAINTENANCE_SUPERVISOR', 'Maintenance Supervisor', 'Maintenance assignment and monitoring.', 1, 450),
('MAINTENANCE_STAFF', 'Maintenance Staff', 'Maintenance task execution.', 1, 350),
('CUSTOMER', 'Customer', 'Customer self-service account.', 1, 0),
('STAFF', 'Staff', 'Generic staff role retained for compatibility.', 1, 300);

MERGE dbo.Roles AS target
USING @SeedRoles AS source
ON target.RoleCode = source.RoleCode OR target.RoleName = source.RoleName
WHEN MATCHED THEN
    UPDATE SET RoleCode = source.RoleCode, Description = source.Description, IsSystemRole = source.IsSystemRole, SecurityRank = source.SecurityRank, Status = 'Active';

DECLARE @CurrentMaxRoleId INT = (SELECT ISNULL(MAX(RoleId), 0) FROM dbo.Roles);

INSERT INTO dbo.Roles (RoleId, RoleCode, RoleName, Description, IsSystemRole, SecurityRank, Status, CreatedOnUtc, IsDeleted)
SELECT @CurrentMaxRoleId + ROW_NUMBER() OVER (ORDER BY source.RoleCode),
       source.RoleCode, source.RoleName, source.Description, source.IsSystemRole, source.SecurityRank, 'Active', SYSUTCDATETIME(), 0
FROM @SeedRoles source
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.Roles target WHERE target.RoleCode = source.RoleCode OR target.RoleName = source.RoleName
);
GO

DECLARE @SeedPermissions TABLE (PermissionCode NVARCHAR(100), PermissionName NVARCHAR(150), ModuleName NVARCHAR(100), DisplayOrder INT);
INSERT INTO @SeedPermissions (PermissionCode, PermissionName, ModuleName, DisplayOrder)
VALUES
('booking.view','View bookings','Booking',10),
('booking.create','Create booking','Booking',20),
('booking.edit','Edit booking','Booking',30),
('booking.cancel','Cancel booking','Booking',40),
('booking.no-show','Mark no-show','Booking',50),
('booking.modify-stay','Modify stay','Booking',60),
('booking.modify-rate','Modify rate','Booking',70),
('booking.modify-room-type','Modify room type','Booking',75),
('booking.export','Export bookings','Booking',80),
('planner.view','View planner','Planner',90),
('planner.drag-move','Drag move booking','Planner',91),
('planner.resize-booking','Resize booking','Planner',92),
('planner.direct-create-booking','Create booking from planner','Planner',93),
('planner.direct-block-room','Block room from planner','Planner',94),
('planner.direct-maintenance','Create maintenance from planner','Planner',95),
('planner.split-room','Split room stay','Planner',96),
('planner.merge-room','Merge room segments','Planner',97),
('planner.override-conflict','Override planner conflict','Planner',98),
('planner.overlay.view','View planner overlays','Planner',99),
('planner.overlay.manage','Manage planner overlays','Planner',100),
('holiday-calendar.view','View holiday calendars','Demand Calendar',101),
('holiday-calendar.create','Create holiday calendars','Demand Calendar',102),
('holiday-calendar.edit','Edit holiday calendars','Demand Calendar',103),
('holiday-calendar.import','Import holiday calendars','Demand Calendar',104),
('holiday-calendar.delete','Delete holiday calendars','Demand Calendar',105),
('season.view','View seasons','Demand Calendar',106),
('season.create','Create seasons','Demand Calendar',107),
('season.edit','Edit seasons','Demand Calendar',108),
('season.rate-rule.manage','Manage season rate rules','Demand Calendar',109),
('rate-rule.apply','Apply rate rules','Demand Calendar',110),
('rate-rule.approve','Approve rate rules','Demand Calendar',111),
('payment.view','View payments','Payment',100),
('payment.collect','Collect payment','Payment',110),
('payment.refund','Refund payment','Payment',120),
('payment.adjust','Adjust payment','Payment',130),
('payment.print-receipt','Print receipt','Payment',140),
('payment.export','Export payments','Payment',150),
('payment-gateway.settings.view','View payment gateway settings','Payment Gateway',160),
('payment-gateway.settings.manage','Manage payment gateway settings','Payment Gateway',161),
('payment-gateway.session.view','View online payment sessions','Payment Gateway',162),
('payment-gateway.session.reconcile','Reconcile online payment sessions','Payment Gateway',163),
('payment-gateway.event.view','View payment gateway events','Payment Gateway',164),
('payment-gateway.event.retry','Retry payment gateway events','Payment Gateway',165),
('payment-gateway.refund.create','Create payment gateway refund','Payment Gateway',166),
('payment-gateway.refund.view','View payment gateway refunds','Payment Gateway',167),
('checkin.view','View check-in','Check-in / Checkout',200),
('checkin.perform','Perform check-in','Check-in / Checkout',210),
('checkin.with-balance','Check in with balance','Check-in / Checkout',220),
('checkout.view','View checkout','Check-in / Checkout',230),
('checkout.perform','Perform checkout','Check-in / Checkout',240),
('checkout.with-balance','Checkout with balance','Check-in / Checkout',250),
('room.view','View rooms','Room / Housekeeping',300),
('room.create','Create rooms','Room / Housekeeping',310),
('room.edit','Edit rooms','Room / Housekeeping',320),
('room.status-update','Update room status','Room / Housekeeping',330),
('room.status.override','Override room status','Room / Housekeeping',335),
('room.status.history.view','View room status history','Room / Housekeeping',336),
('room.assignment.create','Assign room','Room / Housekeeping',340),
('room.assignment.change','Change room assignment','Room / Housekeeping',345),
('room.block.view','View room blocks','Room / Housekeeping',348),
('room.block.create','Block room','Room / Housekeeping',350),
('room.block.release','Release room block','Room / Housekeeping',360),
('room.move','Move checked-in room','Room / Housekeeping',365),
('housekeeping.task.view','View housekeeping tasks','Room / Housekeeping',370),
('housekeeping.task.create','Create housekeeping task','Room / Housekeeping',375),
('housekeeping.task.assign','Assign housekeeping tasks','Room / Housekeeping',380),
('housekeeping.task.start','Start housekeeping task','Room / Housekeeping',390),
('housekeeping.task.complete','Complete housekeeping task','Room / Housekeeping',400),
('housekeeping.task.inspect','Inspect housekeeping task','Room / Housekeeping',410),
('housekeeping.task.fail-inspection','Fail housekeeping inspection','Room / Housekeeping',420),
('linen.dashboard.view','View linen dashboard','Linen & Laundry',430),
('linen.item.view','View linen items','Linen & Laundry',431),
('linen.item.manage','Manage linen items','Linen & Laundry',432),
('linen.location.view','View linen locations','Linen & Laundry',433),
('linen.location.manage','Manage linen locations','Linen & Laundry',434),
('linen.stock.view','View linen stock','Linen & Laundry',435),
('linen.stock.adjust','Adjust linen stock','Linen & Laundry',436),
('linen.dirty-collection.view','View dirty linen collections','Linen & Laundry',437),
('linen.dirty-collection.create','Create dirty linen collections','Linen & Laundry',438),
('linen.dirty-collection.post','Post dirty linen collections','Linen & Laundry',439),
('linen.laundry-outward.view','View laundry outward','Linen & Laundry',440),
('linen.laundry-outward.create','Create laundry outward','Linen & Laundry',441),
('linen.laundry-outward.post','Post laundry outward','Linen & Laundry',442),
('linen.laundry-inward.view','View laundry inward','Linen & Laundry',443),
('linen.laundry-inward.create','Create laundry inward','Linen & Laundry',444),
('linen.laundry-inward.post','Post laundry inward','Linen & Laundry',445),
('linen.issue.view','View linen issues','Linen & Laundry',446),
('linen.issue.create','Create linen issues','Linen & Laundry',447),
('linen.issue.post','Post linen issues','Linen & Laundry',448),
('linen.damage-loss.view','View linen damage/loss','Linen & Laundry',449),
('linen.damage-loss.create','Create linen damage/loss','Linen & Laundry',450),
('linen.damage-loss.approve','Approve linen damage/loss','Linen & Laundry',451),
('linen.damage-loss.post','Post linen damage/loss','Linen & Laundry',452),
('linen.damage-loss.create-guest-charge','Create linen guest charge','Linen & Laundry',453),
('linen.report.view','View linen reports','Linen & Laundry',454),
('maintenance.request.view','View maintenance requests','Maintenance',500),
('maintenance.request.create','Create maintenance request','Maintenance',505),
('maintenance.request.assign','Assign maintenance requests','Maintenance',510),
('maintenance.request.start','Start maintenance request','Maintenance',520),
('maintenance.request.complete','Complete maintenance request','Maintenance',530),
('maintenance.request.reopen','Reopen maintenance request','Maintenance',535),
('maintenance.request.update','Update maintenance request','Maintenance',540),
('maintenance.request.cancel','Cancel maintenance request','Maintenance',545),
('report.view','View reports','Reports',590),
('report.booking.view','View booking report','Reports',600),
('report.revenue.view','View revenue report','Reports',610),
('report.payment.view','View payment report','Reports',620),
('report.tax.view','View tax report','Reports',630),
('report.audit.view','View audit report','Reports',640),
('report.occupancy.view','View occupancy report','Reports',650),
('report.housekeeping.view','View housekeeping report','Reports',660),
('report.export','Export reports','Reports',670),
('finance.coa.view','View chart of accounts','Finance',201),
('finance.coa.manage','Manage chart of accounts','Finance',202),
('finance.ledger-mapping.view','View ledger mappings','Finance',203),
('finance.ledger-mapping.manage','Manage ledger mappings','Finance',204),
('finance.period.view','View accounting periods','Finance',205),
('finance.period.manage','Manage accounting periods','Finance',206),
('finance.period.lock','Lock accounting periods','Finance',207),
('finance.period.reopen','Reopen accounting periods','Finance',208),
('finance.posting.view','View accounting postings','Finance',209),
('finance.posting.retry','Retry accounting postings','Finance',210),
('finance.posting.manual','Manage posting rules','Finance',211),
('finance.journal.view','View journals','Finance',212),
('finance.journal.create','Create journals','Finance',213),
('finance.journal.post','Post journals','Finance',214),
('finance.journal.reverse','Reverse journals','Finance',215),
('finance.receivable.view','View receivables','Finance',216),
('finance.receivable.adjust','Adjust receivables','Finance',217),
('finance.cashier.open','Open cashier shifts','Finance',218),
('finance.cashier.close','Close cashier shifts','Finance',219),
('finance.cashier.approve','Approve cashier shifts','Finance',220),
('finance.bank-recon.view','View bank reconciliation','Finance',221),
('finance.bank-recon.manage','Manage bank reconciliation','Finance',222),
('finance.tax.view','View tax reports','Finance',223),
('finance.tax.export','Export tax reports','Finance',224),
('finance.report.trial-balance','View trial balance','Finance',225),
('finance.report.general-ledger','View general ledger','Finance',226),
('finance.report.profit-loss','View profit and loss','Finance',227),
('finance.report.balance-sheet','View balance sheet','Finance',228),
('finance.report.receivables','View receivable reports','Finance',229),
('finance.report.tax','View tax reports','Finance',230),
('finance.export','Export finance data','Finance',231),
('guest.view','View guests','Guest',700),
('guest.edit','Edit guests','Guest',710),
('guest-customer.view','View guest and customer setup','Guest & Customer',720),
('guest-customer.manage','Manage guest and customer setup','Guest & Customer',730),
('source-channels.view','View source and channel setup','Source & Channels',740),
('source-channels.manage','Manage source and channel setup','Source & Channels',750),
('billing-promotions.view','View billing and promotions setup','Billing & Promotions',760),
('billing-promotions.manage','Manage billing and promotions setup','Billing & Promotions',770),
('folio.view','View folio','Billing',800),
('folio.post-charge','Post folio charge','Billing',810),
('folio.void-charge','Void folio charge','Billing',815),
('invoice.view','View invoice','Billing',820),
('invoice.print','Print invoice','Billing',830),
('notification.manage','Manage notifications','Communication',850),
('user.view','View users','Security',900),
('user.create','Create users','Security',910),
('user.edit','Edit users','Security',920),
('user.lock','Lock users','Security',930),
('user.manage','Manage users','Security',940),
('role.manage','Manage roles','Security',950),
('permission.manage','Manage permissions','Security',960),
('menu-access.manage','Manage menu access','Security',970),
('hotel-access.manage','Manage hotel access','Security',980),
('settings.manage','Manage settings','Security',990),
('customer.account.view','View customer accounts','Security',1000),
('session.manage','Manage sessions','Security',1010),
('audit.view','View audit logs','Security',1020),
('customer.api.access','Access customer APIs','Security',1030),
('hotel.view','View hotels/properties','Hotel Property',1040),
('hotel.standard.edit','Edit hotel standard details','Hotel Property',1041),
('hotel.operations.edit','Edit hotel operations','Hotel Property',1042),
('hotel.policy.edit','Edit hotel booking policy','Hotel Property',1043),
('hotel.billing.edit','Edit hotel billing and tax','Hotel Property',1044),
('hotel.sequence.manage','Manage hotel number sequences','Hotel Property',1045),
('hotel.media.edit','Edit hotel amenities and media','Hotel Property',1046),
('hotel.structure.manage','Manage hotel buildings','Hotel Property',1047),
('hotel.create','Create hotels/properties','Hotel Property',1048),
('hotel.lifecycle.manage','Activate, inactivate, and default hotels','Hotel Property',1049),
('hotel.delete','Delete hotels/properties','Hotel Property',1050),
('admin.manage','Manage system administration','System Administration',1060),
('housekeeping.task.update','Update housekeeping task','Room / Housekeeping',1070);

MERGE dbo.Permissions AS target
USING @SeedPermissions AS source
ON target.PermissionCode = source.PermissionCode
WHEN MATCHED THEN
    UPDATE SET PermissionName = source.PermissionName, ModuleName = source.ModuleName, DisplayOrder = source.DisplayOrder, Status = 'Active'
WHEN NOT MATCHED THEN
    INSERT (PermissionCode, PermissionName, ModuleName, DisplayOrder, Status)
    VALUES (source.PermissionCode, source.PermissionName, source.ModuleName, source.DisplayOrder, 'Active');
GO

DECLARE @AdminRoles TABLE (RoleId INT);
INSERT INTO @AdminRoles
SELECT RoleId FROM dbo.Roles WHERE RoleCode IN ('SUPER_ADMIN','OWNER','HOTEL_ADMIN');

INSERT INTO dbo.RolePermissions (RoleId, PermissionId, CanAccess, CreatedOnUtc)
SELECT r.RoleId, p.PermissionId, 1, SYSUTCDATETIME()
FROM @AdminRoles r
CROSS JOIN dbo.Permissions p
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.RolePermissions rp WHERE rp.RoleId = r.RoleId AND rp.PermissionId = p.PermissionId
);

DECLARE @AllowedHotelPermissions TABLE (RoleCode NVARCHAR(50), PermissionCode NVARCHAR(100));
INSERT INTO @AllowedHotelPermissions (RoleCode, PermissionCode)
VALUES
('OWNER','hotel.view'),('OWNER','hotel.standard.edit'),('OWNER','hotel.operations.edit'),('OWNER','hotel.policy.edit'),('OWNER','hotel.media.edit'),('OWNER','hotel.structure.manage'),
('HOTEL_ADMIN','hotel.view'),('HOTEL_ADMIN','hotel.standard.edit'),('HOTEL_ADMIN','hotel.operations.edit'),('HOTEL_ADMIN','hotel.policy.edit'),('HOTEL_ADMIN','hotel.media.edit'),('HOTEL_ADMIN','hotel.structure.manage');

UPDATE rp
SET CanAccess = 1
FROM dbo.RolePermissions rp
JOIN dbo.Roles r ON r.RoleId = rp.RoleId
JOIN dbo.Permissions p ON p.PermissionId = rp.PermissionId
JOIN @AllowedHotelPermissions seed ON seed.RoleCode = r.RoleCode AND seed.PermissionCode = p.PermissionCode;

INSERT INTO dbo.RolePermissions (RoleId, PermissionId, CanAccess, CreatedOnUtc)
SELECT r.RoleId, p.PermissionId, 1, SYSUTCDATETIME()
FROM @AllowedHotelPermissions seed
JOIN dbo.Roles r ON r.RoleCode = seed.RoleCode
JOIN dbo.Permissions p ON p.PermissionCode = seed.PermissionCode
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.RolePermissions rp WHERE rp.RoleId = r.RoleId AND rp.PermissionId = p.PermissionId
);

DECLARE @ProtectedHotelPermissions TABLE (PermissionCode NVARCHAR(100));
INSERT INTO @ProtectedHotelPermissions (PermissionCode)
VALUES
('hotel.create'),
('hotel.lifecycle.manage'),
('hotel.delete'),
('hotel.billing.edit'),
('hotel.sequence.manage');

UPDATE rp
SET CanAccess = 0
FROM dbo.RolePermissions rp
JOIN dbo.Roles r ON r.RoleId = rp.RoleId
JOIN dbo.Permissions p ON p.PermissionId = rp.PermissionId
JOIN @ProtectedHotelPermissions protected ON protected.PermissionCode = p.PermissionCode
WHERE r.RoleCode IN ('OWNER','HOTEL_ADMIN');

DECLARE @RolePermissionSeed TABLE (RoleCode NVARCHAR(50), PermissionCode NVARCHAR(100));
INSERT INTO @RolePermissionSeed (RoleCode, PermissionCode)
VALUES
('FRONT_DESK','booking.view'),('FRONT_DESK','booking.create'),('FRONT_DESK','booking.edit'),('FRONT_DESK','booking.cancel'),('FRONT_DESK','booking.no-show'),('FRONT_DESK','booking.modify-stay'),('FRONT_DESK','planner.view'),('FRONT_DESK','planner.overlay.view'),('FRONT_DESK','planner.drag-move'),('FRONT_DESK','planner.direct-create-booking'),('FRONT_DESK','checkin.perform'),('FRONT_DESK','checkout.perform'),('FRONT_DESK','payment.collect'),('FRONT_DESK','guest.view'),('FRONT_DESK','guest.edit'),('FRONT_DESK','room.assignment.create'),('FRONT_DESK','room.assignment.change'),('FRONT_DESK','folio.view'),('FRONT_DESK','folio.post-charge'),
('RESERVATION_STAFF','booking.view'),('RESERVATION_STAFF','booking.create'),('RESERVATION_STAFF','booking.edit'),('RESERVATION_STAFF','booking.cancel'),('RESERVATION_STAFF','booking.modify-stay'),('RESERVATION_STAFF','booking.export'),('RESERVATION_STAFF','planner.view'),('RESERVATION_STAFF','planner.overlay.view'),('RESERVATION_STAFF','planner.drag-move'),('RESERVATION_STAFF','planner.direct-create-booking'),('RESERVATION_STAFF','guest.view'),('RESERVATION_STAFF','guest.edit'),('RESERVATION_STAFF','room.assignment.change'),
('ACCOUNTANT','payment.view'),('ACCOUNTANT','payment.collect'),('ACCOUNTANT','payment.refund'),('ACCOUNTANT','payment-gateway.settings.view'),('ACCOUNTANT','payment-gateway.session.view'),('ACCOUNTANT','payment-gateway.session.reconcile'),('ACCOUNTANT','payment-gateway.event.view'),('ACCOUNTANT','payment-gateway.refund.create'),('ACCOUNTANT','payment-gateway.refund.view'),('ACCOUNTANT','invoice.view'),('ACCOUNTANT','invoice.print'),('ACCOUNTANT','report.view'),('ACCOUNTANT','report.payment.view'),('ACCOUNTANT','report.revenue.view'),('ACCOUNTANT','report.tax.view'),('ACCOUNTANT','folio.view'),('ACCOUNTANT','finance.coa.view'),('ACCOUNTANT','finance.coa.manage'),('ACCOUNTANT','finance.ledger-mapping.view'),('ACCOUNTANT','finance.ledger-mapping.manage'),('ACCOUNTANT','finance.period.view'),('ACCOUNTANT','finance.period.manage'),('ACCOUNTANT','finance.period.lock'),('ACCOUNTANT','finance.period.reopen'),('ACCOUNTANT','finance.posting.view'),('ACCOUNTANT','finance.posting.retry'),('ACCOUNTANT','finance.posting.manual'),('ACCOUNTANT','finance.journal.view'),('ACCOUNTANT','finance.journal.create'),('ACCOUNTANT','finance.journal.post'),('ACCOUNTANT','finance.journal.reverse'),('ACCOUNTANT','finance.receivable.view'),('ACCOUNTANT','finance.receivable.adjust'),('ACCOUNTANT','finance.cashier.open'),('ACCOUNTANT','finance.cashier.close'),('ACCOUNTANT','finance.cashier.approve'),('ACCOUNTANT','finance.bank-recon.view'),('ACCOUNTANT','finance.bank-recon.manage'),('ACCOUNTANT','finance.tax.view'),('ACCOUNTANT','finance.tax.export'),('ACCOUNTANT','finance.report.trial-balance'),('ACCOUNTANT','finance.report.general-ledger'),('ACCOUNTANT','finance.report.profit-loss'),('ACCOUNTANT','finance.report.balance-sheet'),('ACCOUNTANT','finance.report.receivables'),('ACCOUNTANT','finance.report.tax'),('ACCOUNTANT','finance.export'),
('HOUSEKEEPING_STAFF','housekeeping.task.view'),('HOUSEKEEPING_STAFF','housekeeping.task.update'),('HOUSEKEEPING_STAFF','housekeeping.task.start'),('HOUSEKEEPING_STAFF','housekeeping.task.complete'),('HOUSEKEEPING_STAFF','room.view'),('HOUSEKEEPING_STAFF','room.status-update'),('HOUSEKEEPING_STAFF','linen.dirty-collection.create'),('HOUSEKEEPING_STAFF','linen.stock.view'),('HOUSEKEEPING_STAFF','linen.issue.view'),
('HOUSEKEEPING_SUPERVISOR','housekeeping.task.view'),('HOUSEKEEPING_SUPERVISOR','housekeeping.task.create'),('HOUSEKEEPING_SUPERVISOR','housekeeping.task.update'),('HOUSEKEEPING_SUPERVISOR','housekeeping.task.assign'),('HOUSEKEEPING_SUPERVISOR','housekeeping.task.inspect'),('HOUSEKEEPING_SUPERVISOR','housekeeping.task.fail-inspection'),('HOUSEKEEPING_SUPERVISOR','room.status-update'),('HOUSEKEEPING_SUPERVISOR','room.status.override'),('HOUSEKEEPING_SUPERVISOR','room.status.history.view'),('HOUSEKEEPING_SUPERVISOR','planner.direct-block-room'),('HOUSEKEEPING_SUPERVISOR','room.block.view'),('HOUSEKEEPING_SUPERVISOR','room.block.create'),('HOUSEKEEPING_SUPERVISOR','room.block.release'),('HOUSEKEEPING_SUPERVISOR','report.view'),('HOUSEKEEPING_SUPERVISOR','report.housekeeping.view'),('HOUSEKEEPING_SUPERVISOR','linen.dashboard.view'),('HOUSEKEEPING_SUPERVISOR','linen.item.view'),('HOUSEKEEPING_SUPERVISOR','linen.location.view'),('HOUSEKEEPING_SUPERVISOR','linen.stock.view'),('HOUSEKEEPING_SUPERVISOR','linen.dirty-collection.view'),('HOUSEKEEPING_SUPERVISOR','linen.dirty-collection.create'),('HOUSEKEEPING_SUPERVISOR','linen.dirty-collection.post'),('HOUSEKEEPING_SUPERVISOR','linen.laundry-outward.view'),('HOUSEKEEPING_SUPERVISOR','linen.laundry-outward.create'),('HOUSEKEEPING_SUPERVISOR','linen.laundry-outward.post'),('HOUSEKEEPING_SUPERVISOR','linen.laundry-inward.view'),('HOUSEKEEPING_SUPERVISOR','linen.laundry-inward.create'),('HOUSEKEEPING_SUPERVISOR','linen.laundry-inward.post'),('HOUSEKEEPING_SUPERVISOR','linen.issue.view'),('HOUSEKEEPING_SUPERVISOR','linen.issue.create'),('HOUSEKEEPING_SUPERVISOR','linen.issue.post'),('HOUSEKEEPING_SUPERVISOR','linen.damage-loss.view'),('HOUSEKEEPING_SUPERVISOR','linen.damage-loss.create'),('HOUSEKEEPING_SUPERVISOR','linen.report.view'),
('MAINTENANCE_STAFF','maintenance.request.view'),('MAINTENANCE_STAFF','maintenance.request.start'),('MAINTENANCE_STAFF','maintenance.request.complete'),('MAINTENANCE_STAFF','maintenance.request.update'),('MAINTENANCE_STAFF','room.view'),
('MAINTENANCE_SUPERVISOR','maintenance.request.view'),('MAINTENANCE_SUPERVISOR','maintenance.request.create'),('MAINTENANCE_SUPERVISOR','maintenance.request.assign'),('MAINTENANCE_SUPERVISOR','maintenance.request.reopen'),('MAINTENANCE_SUPERVISOR','maintenance.request.cancel'),('MAINTENANCE_SUPERVISOR','maintenance.request.update'),('MAINTENANCE_SUPERVISOR','planner.direct-maintenance'),('MAINTENANCE_SUPERVISOR','planner.direct-block-room'),('MAINTENANCE_SUPERVISOR','room.block.view'),('MAINTENANCE_SUPERVISOR','room.block.create'),('MAINTENANCE_SUPERVISOR','room.block.release'),('MAINTENANCE_SUPERVISOR','room.view'),
('GENERAL_MANAGER','booking.view'),('GENERAL_MANAGER','booking.modify-stay'),('GENERAL_MANAGER','booking.modify-room-type'),('GENERAL_MANAGER','planner.view'),('GENERAL_MANAGER','planner.overlay.view'),('GENERAL_MANAGER','planner.overlay.manage'),('GENERAL_MANAGER','planner.drag-move'),('GENERAL_MANAGER','planner.resize-booking'),('GENERAL_MANAGER','planner.split-room'),('GENERAL_MANAGER','planner.merge-room'),('GENERAL_MANAGER','planner.override-conflict'),('GENERAL_MANAGER','holiday-calendar.view'),('GENERAL_MANAGER','holiday-calendar.create'),('GENERAL_MANAGER','holiday-calendar.edit'),('GENERAL_MANAGER','holiday-calendar.import'),('GENERAL_MANAGER','season.view'),('GENERAL_MANAGER','season.create'),('GENERAL_MANAGER','season.edit'),('GENERAL_MANAGER','season.rate-rule.manage'),('GENERAL_MANAGER','rate-rule.approve'),('GENERAL_MANAGER','rate-rule.apply'),('GENERAL_MANAGER','payment.view'),('GENERAL_MANAGER','payment.refund'),('GENERAL_MANAGER','payment-gateway.settings.view'),('GENERAL_MANAGER','payment-gateway.session.view'),('GENERAL_MANAGER','payment-gateway.event.view'),('GENERAL_MANAGER','payment-gateway.refund.view'),('GENERAL_MANAGER','report.view'),('GENERAL_MANAGER','report.booking.view'),('GENERAL_MANAGER','report.revenue.view'),('GENERAL_MANAGER','report.occupancy.view'),('GENERAL_MANAGER','checkout.with-balance'),('GENERAL_MANAGER','checkin.with-balance'),('GENERAL_MANAGER','room.view'),('GENERAL_MANAGER','room.assignment.change'),('GENERAL_MANAGER','room.block.view'),('GENERAL_MANAGER','room.block.create'),('GENERAL_MANAGER','room.block.release'),('GENERAL_MANAGER','room.move'),('GENERAL_MANAGER','linen.dashboard.view'),('GENERAL_MANAGER','linen.item.view'),('GENERAL_MANAGER','linen.item.manage'),('GENERAL_MANAGER','linen.location.view'),('GENERAL_MANAGER','linen.location.manage'),('GENERAL_MANAGER','linen.stock.view'),('GENERAL_MANAGER','linen.stock.adjust'),('GENERAL_MANAGER','linen.dirty-collection.view'),('GENERAL_MANAGER','linen.dirty-collection.post'),('GENERAL_MANAGER','linen.laundry-outward.view'),('GENERAL_MANAGER','linen.laundry-outward.post'),('GENERAL_MANAGER','linen.laundry-inward.view'),('GENERAL_MANAGER','linen.laundry-inward.post'),('GENERAL_MANAGER','linen.issue.view'),('GENERAL_MANAGER','linen.issue.post'),('GENERAL_MANAGER','linen.damage-loss.view'),('GENERAL_MANAGER','linen.damage-loss.approve'),('GENERAL_MANAGER','linen.damage-loss.post'),('GENERAL_MANAGER','linen.damage-loss.create-guest-charge'),('GENERAL_MANAGER','linen.report.view'),('GENERAL_MANAGER','finance.coa.view'),('GENERAL_MANAGER','finance.coa.manage'),('GENERAL_MANAGER','finance.ledger-mapping.view'),('GENERAL_MANAGER','finance.ledger-mapping.manage'),('GENERAL_MANAGER','finance.period.view'),('GENERAL_MANAGER','finance.period.manage'),('GENERAL_MANAGER','finance.period.lock'),('GENERAL_MANAGER','finance.period.reopen'),('GENERAL_MANAGER','finance.posting.view'),('GENERAL_MANAGER','finance.posting.retry'),('GENERAL_MANAGER','finance.posting.manual'),('GENERAL_MANAGER','finance.journal.view'),('GENERAL_MANAGER','finance.journal.create'),('GENERAL_MANAGER','finance.journal.post'),('GENERAL_MANAGER','finance.journal.reverse'),('GENERAL_MANAGER','finance.receivable.view'),('GENERAL_MANAGER','finance.receivable.adjust'),('GENERAL_MANAGER','finance.cashier.open'),('GENERAL_MANAGER','finance.cashier.close'),('GENERAL_MANAGER','finance.cashier.approve'),('GENERAL_MANAGER','finance.bank-recon.view'),('GENERAL_MANAGER','finance.bank-recon.manage'),('GENERAL_MANAGER','finance.tax.view'),('GENERAL_MANAGER','finance.tax.export'),('GENERAL_MANAGER','finance.report.trial-balance'),('GENERAL_MANAGER','finance.report.general-ledger'),('GENERAL_MANAGER','finance.report.profit-loss'),('GENERAL_MANAGER','finance.report.balance-sheet'),('GENERAL_MANAGER','finance.report.receivables'),('GENERAL_MANAGER','finance.report.tax'),('GENERAL_MANAGER','finance.export'),
('STAFF','booking.view'),('STAFF','planner.view'),('STAFF','planner.overlay.view'),('STAFF','checkin.view'),('STAFF','checkout.view'),('STAFF','room.view'),('STAFF','room.block.view'),
('STAFF','finance.cashier.open'),('STAFF','finance.cashier.close'),
('FRONT_DESK','finance.cashier.open'),('FRONT_DESK','finance.cashier.close'),
('CUSTOMER','booking.view'),('CUSTOMER','customer.api.access');

INSERT INTO @RolePermissionSeed (RoleCode, PermissionCode)
SELECT linen.RoleCode, linen.PermissionCode
FROM
(
    VALUES
    ('HOUSEKEEPING_STAFF','linen.dashboard.view'),
    ('HOUSEKEEPING_STAFF','linen.stock.view'),
    ('HOUSEKEEPING_STAFF','linen.dirty-collection.view'),
    ('HOUSEKEEPING_STAFF','linen.dirty-collection.create'),
    ('HOUSEKEEPING_STAFF','linen.issue.view'),
    ('HOUSEKEEPING_SUPERVISOR','linen.dashboard.view'),
    ('HOUSEKEEPING_SUPERVISOR','linen.item.view'),
    ('HOUSEKEEPING_SUPERVISOR','linen.item.manage'),
    ('HOUSEKEEPING_SUPERVISOR','linen.location.view'),
    ('HOUSEKEEPING_SUPERVISOR','linen.location.manage'),
    ('HOUSEKEEPING_SUPERVISOR','linen.stock.view'),
    ('HOUSEKEEPING_SUPERVISOR','linen.stock.adjust'),
    ('HOUSEKEEPING_SUPERVISOR','linen.dirty-collection.view'),
    ('HOUSEKEEPING_SUPERVISOR','linen.dirty-collection.create'),
    ('HOUSEKEEPING_SUPERVISOR','linen.dirty-collection.post'),
    ('HOUSEKEEPING_SUPERVISOR','linen.laundry-outward.view'),
    ('HOUSEKEEPING_SUPERVISOR','linen.laundry-outward.create'),
    ('HOUSEKEEPING_SUPERVISOR','linen.laundry-outward.post'),
    ('HOUSEKEEPING_SUPERVISOR','linen.laundry-inward.view'),
    ('HOUSEKEEPING_SUPERVISOR','linen.laundry-inward.create'),
    ('HOUSEKEEPING_SUPERVISOR','linen.laundry-inward.post'),
    ('HOUSEKEEPING_SUPERVISOR','linen.issue.view'),
    ('HOUSEKEEPING_SUPERVISOR','linen.issue.create'),
    ('HOUSEKEEPING_SUPERVISOR','linen.issue.post'),
    ('HOUSEKEEPING_SUPERVISOR','linen.damage-loss.view'),
    ('HOUSEKEEPING_SUPERVISOR','linen.damage-loss.create'),
    ('HOUSEKEEPING_SUPERVISOR','linen.report.view'),
    ('ACCOUNTANT','linen.stock.view'),
    ('ACCOUNTANT','linen.laundry-inward.view'),
    ('ACCOUNTANT','linen.damage-loss.view'),
    ('ACCOUNTANT','linen.damage-loss.create-guest-charge'),
    ('ACCOUNTANT','linen.report.view'),
    ('GENERAL_MANAGER','linen.dashboard.view'),
    ('GENERAL_MANAGER','linen.item.view'),
    ('GENERAL_MANAGER','linen.item.manage'),
    ('GENERAL_MANAGER','linen.location.view'),
    ('GENERAL_MANAGER','linen.location.manage'),
    ('GENERAL_MANAGER','linen.stock.view'),
    ('GENERAL_MANAGER','linen.stock.adjust'),
    ('GENERAL_MANAGER','linen.dirty-collection.view'),
    ('GENERAL_MANAGER','linen.dirty-collection.create'),
    ('GENERAL_MANAGER','linen.dirty-collection.post'),
    ('GENERAL_MANAGER','linen.laundry-outward.view'),
    ('GENERAL_MANAGER','linen.laundry-outward.create'),
    ('GENERAL_MANAGER','linen.laundry-outward.post'),
    ('GENERAL_MANAGER','linen.laundry-inward.view'),
    ('GENERAL_MANAGER','linen.laundry-inward.create'),
    ('GENERAL_MANAGER','linen.laundry-inward.post'),
    ('GENERAL_MANAGER','linen.issue.view'),
    ('GENERAL_MANAGER','linen.issue.create'),
    ('GENERAL_MANAGER','linen.issue.post'),
    ('GENERAL_MANAGER','linen.damage-loss.view'),
    ('GENERAL_MANAGER','linen.damage-loss.create'),
    ('GENERAL_MANAGER','linen.damage-loss.approve'),
    ('GENERAL_MANAGER','linen.damage-loss.post'),
    ('GENERAL_MANAGER','linen.damage-loss.create-guest-charge'),
    ('GENERAL_MANAGER','linen.report.view')
) linen(RoleCode, PermissionCode)
WHERE NOT EXISTS
(
    SELECT 1
    FROM @RolePermissionSeed existing
    WHERE existing.RoleCode = linen.RoleCode
      AND existing.PermissionCode = linen.PermissionCode
);

INSERT INTO dbo.RolePermissions (RoleId, PermissionId, CanAccess, CreatedOnUtc)
SELECT r.RoleId, p.PermissionId, 1, SYSUTCDATETIME()
FROM @RolePermissionSeed seed
JOIN dbo.Roles r ON r.RoleCode = seed.RoleCode
JOIN dbo.Permissions p ON p.PermissionCode = seed.PermissionCode
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.RolePermissions rp WHERE rp.RoleId = r.RoleId AND rp.PermissionId = p.PermissionId
);
GO

DECLARE @SeedMenus TABLE
(
    MenuCode NVARCHAR(100) NOT NULL PRIMARY KEY,
    ParentMenuCode NVARCHAR(100) NULL,
    MenuName NVARCHAR(150) NOT NULL,
    RoutePath NVARCHAR(250) NULL,
    Icon NVARCHAR(100) NULL,
    ModuleName NVARCHAR(100) NULL,
    DisplayOrder INT NOT NULL
);

INSERT INTO @SeedMenus (MenuCode, ParentMenuCode, MenuName, RoutePath, Icon, ModuleName, DisplayOrder)
VALUES
('ADMIN_HOME', NULL, 'Home', '/admin/dashboard', 'home', 'AdminNavigation', 1),
('USER_SECURITY', NULL, 'User & Security', NULL, 'security', 'AdminNavigation', 2),
('SECURITY_USERS', 'USER_SECURITY', 'Users', '/admin/identity-access', 'submenu-security-users', 'AdminNavigation', 10),
('SECURITY_ROLES', 'USER_SECURITY', 'Roles', '/admin/identity-access', 'submenu-security-roles', 'AdminNavigation', 20),
('SECURITY_PERMISSIONS', 'USER_SECURITY', 'Permissions', '/admin/identity-access', 'submenu-security-permissions', 'AdminNavigation', 30),
('SECURITY_ROLE_PERMISSIONS', 'USER_SECURITY', 'Role Permissions', '/admin/identity-access', 'submenu-security-role-permissions', 'AdminNavigation', 40),
('SECURITY_MENU_PERMISSIONS', 'USER_SECURITY', 'Menu Permissions', '/admin/identity-access', 'submenu-security-menu-permissions', 'AdminNavigation', 50),
('SECURITY_HOTEL_ACCESS', 'USER_SECURITY', 'Hotel Access', '/admin/identity-access', 'submenu-security-hotel-access', 'AdminNavigation', 60),
('SECURITY_CUSTOMER_ACCOUNTS', 'USER_SECURITY', 'Customer Accounts', '/admin/identity-access', 'submenu-security-customer-accounts', 'AdminNavigation', 70),
('SECURITY_LOGIN_ACTIVITY', 'USER_SECURITY', 'Login Activity', '/admin/identity-access', 'submenu-security-login-activity', 'AdminNavigation', 80),
('SECURITY_ACTIVE_SESSIONS', 'USER_SECURITY', 'Active Sessions', '/admin/identity-access', 'submenu-security-active-sessions', 'AdminNavigation', 90),
('ADMIN_SYSTEM_ADMINISTRATION', NULL, 'System Administration', NULL, 'settings', 'AdminNavigation', 3),
('ADMIN_BACKGROUND_JOBS', 'ADMIN_SYSTEM_ADMINISTRATION', 'Background Jobs', '/admin/system-administration/background-jobs', 'submenu-background-jobs', 'AdminNavigation', 10),
('ADMIN_AUDIT_LOGS', 'ADMIN_SYSTEM_ADMINISTRATION', 'Audit Logs', '/admin/system-administration/audit-logs', 'submenu-audit-logs', 'AdminNavigation', 20),
('ADMIN_ERROR_LOGS', 'ADMIN_SYSTEM_ADMINISTRATION', 'Error Logs', '/admin/system-administration/error-logs', 'submenu-error-logs', 'AdminNavigation', 30),
('ADMIN_FAILED_NOTIFICATIONS', 'ADMIN_SYSTEM_ADMINISTRATION', 'Failed Notifications', '/admin/system-administration/failed-notifications', 'submenu-failed-notifications', 'AdminNavigation', 40),
('ADMIN_FAILED_PAYMENTS', 'ADMIN_SYSTEM_ADMINISTRATION', 'Failed Payments', '/admin/system-administration/failed-payments', 'submenu-failed-payments', 'AdminNavigation', 50),
('ADMIN_INVENTORY_TOOLS', 'ADMIN_SYSTEM_ADMINISTRATION', 'Inventory Tools', '/admin/system-administration/inventory-tools', 'submenu-inventory-tools', 'AdminNavigation', 60),
('ADMIN_DATA_RECALCULATION_TOOLS', 'ADMIN_SYSTEM_ADMINISTRATION', 'Data Recalculation Tools', '/admin/system-administration/data-recalculation-tools', 'submenu-data-recalculation-tools', 'AdminNavigation', 70),
('ADMIN_SYSTEM_HEALTH', 'ADMIN_SYSTEM_ADMINISTRATION', 'System Health', '/admin/system-administration/system-health', 'submenu-system-health', 'AdminNavigation', 80),
('ADMIN_READINESS_CHECKLISTS', 'ADMIN_SYSTEM_ADMINISTRATION', 'Readiness Checklists', '/admin/system-administration/readiness-checklists', 'submenu-readiness-checklists', 'AdminNavigation', 90),
('ADMIN_MASTERS_SETUP', NULL, 'Masters / Setup', NULL, 'setup', 'AdminNavigation', 4),
('ADMIN_PROPERTY_SETUP', 'ADMIN_MASTERS_SETUP', 'Property Setup', NULL, 'master-property', 'AdminNavigation', 1),
('ADMIN_HOTELS_PROPERTIES', 'ADMIN_PROPERTY_SETUP', 'Hotels / Properties', '/admin/property/hotels', 'submenu-hotels-properties', 'AdminNavigation', 1),
('ADMIN_HOTEL_SETTINGS', 'ADMIN_PROPERTY_SETUP', 'Hotel Settings', '/admin/property/hotels/operational-settings', 'submenu-hotel-settings', 'AdminNavigation', 2),
('ADMIN_BOOKING_POLICY_SETTINGS', 'ADMIN_PROPERTY_SETUP', 'Booking Policy Settings', '/admin/property/hotels/booking-policy-settings', 'submenu-booking-policy-settings', 'AdminNavigation', 3),
('ADMIN_BUILDINGS_WINGS', 'ADMIN_PROPERTY_SETUP', 'Buildings / Wings', '/admin/property/hotels/view-buildings', 'submenu-buildings-wings', 'AdminNavigation', 4),
('ADMIN_FLOORS', 'ADMIN_PROPERTY_SETUP', 'Floors', '/admin/property/hotels/floors', 'submenu-floors', 'AdminNavigation', 5),
('ADMIN_ROOM_SETUP', 'ADMIN_MASTERS_SETUP', 'Room Setup', NULL, 'master-room', 'AdminNavigation', 2),
('ADMIN_ROOM_TYPES', 'ADMIN_ROOM_SETUP', 'Room Types', '/admin/property/rooms/room-types', 'submenu-room-types', 'AdminNavigation', 6),
('ADMIN_BED_TYPES', 'ADMIN_ROOM_SETUP', 'Bed Types', '/admin/property/rooms/bed-types', 'submenu-bed-types', 'AdminNavigation', 7),
('ADMIN_ROOM_VIEW_TYPES', 'ADMIN_ROOM_SETUP', 'Room View Types', '/admin/property/rooms/room-view-types', 'submenu-room-view-types', 'AdminNavigation', 8),
('ADMIN_ROOMS', 'ADMIN_ROOM_SETUP', 'Rooms', '/admin/property/rooms/rooms', 'submenu-rooms', 'AdminNavigation', 9),
('ADMIN_AMENITIES_MASTER', 'ADMIN_MASTERS_SETUP', 'Amenities Master', NULL, 'master-amenity', 'AdminNavigation', 3),
('ADMIN_AMENITY_CATEGORIES', 'ADMIN_AMENITIES_MASTER', 'Amenity Categories', '/admin/amenities-master/categories', 'submenu-amenity-categories', 'AdminNavigation', 10),
('ADMIN_AMENITIES', 'ADMIN_AMENITIES_MASTER', 'Amenities', '/admin/amenities-master/amenities', 'submenu-amenities', 'AdminNavigation', 11),
('ADMIN_HOTEL_AMENITIES', 'ADMIN_AMENITIES_MASTER', 'Hotel Amenities', '/admin/amenities-master/hotel-amenities', 'submenu-hotel-amenities', 'AdminNavigation', 12),
('ADMIN_ROOM_TYPE_AMENITIES', 'ADMIN_AMENITIES_MASTER', 'Room Type Amenities', '/admin/amenities-master/room-type-amenities', 'submenu-room-type-amenities', 'AdminNavigation', 13),
('ADMIN_ROOM_AMENITIES', 'ADMIN_AMENITIES_MASTER', 'Room Amenities', '/admin/amenities-master/room-amenities', 'submenu-room-amenities', 'AdminNavigation', 14),
('ADMIN_RATE_INVENTORY', 'ADMIN_MASTERS_SETUP', 'Rate & Inventory', NULL, 'master-rate', 'AdminNavigation', 4),
('ADMIN_MEAL_PLANS', 'ADMIN_RATE_INVENTORY', 'Meal Plans', '/admin/property/rate-inventory/meal-plans', 'submenu-meal-plans', 'AdminNavigation', 15),
('ADMIN_CANCELLATION_NO_SHOW_POLICIES', 'ADMIN_RATE_INVENTORY', 'Cancellation / No-show Policies', '/admin/property/rate-inventory/cancellation-policies', 'submenu-cancellation-no-show-policies', 'AdminNavigation', 16),
('ADMIN_RATE_PLANS', 'ADMIN_RATE_INVENTORY', 'Rate Plans', '/admin/property/rate-inventory/rate-plans', 'submenu-rate-plans', 'AdminNavigation', 17),
('ADMIN_TAX_PROFILES', 'ADMIN_RATE_INVENTORY', 'Tax Profiles', '/admin/property/rate-inventory/tax-profiles', 'submenu-tax-profiles', 'AdminNavigation', 18),
('ADMIN_ROOM_RATE_CALENDAR', 'ADMIN_RATE_INVENTORY', 'Room Rate Calendar', '/admin/property/rate-inventory/room-rate-calendar', 'submenu-room-rate-calendar', 'AdminNavigation', 19),
('ADMIN_ROOM_INVENTORY_CALENDAR', 'ADMIN_RATE_INVENTORY', 'Room Inventory Calendar', '/admin/property/rate-inventory/room-inventory-calendar', 'submenu-room-inventory-calendar', 'AdminNavigation', 20),
('ADMIN_HOLIDAY_SEASON_CALENDAR', 'ADMIN_RATE_INVENTORY', 'Holiday / Season Calendar', '/admin/property/rate-inventory/holiday-season-calendar', 'submenu-holiday-season-calendar', 'AdminNavigation', 21),
('ADMIN_GUEST_CUSTOMER', 'ADMIN_MASTERS_SETUP', 'Guest & Customer', NULL, 'master-guest', 'AdminNavigation', 5),
('ADMIN_CUSTOMER_TYPES', 'ADMIN_GUEST_CUSTOMER', 'Customer Types', '/admin/property/guest-customer/customer-types', 'submenu-customer-types', 'AdminNavigation', 21),
('ADMIN_GUEST_TYPES', 'ADMIN_GUEST_CUSTOMER', 'Guest Types', '/admin/property/guest-customer/guest-types', 'submenu-guest-types', 'AdminNavigation', 22),
('ADMIN_GUEST_CATEGORIES', 'ADMIN_GUEST_CUSTOMER', 'Guest Categories', '/admin/property/guest-customer/guest-categories', 'submenu-guest-categories', 'AdminNavigation', 23),
('ADMIN_DOCUMENT_TYPES', 'ADMIN_GUEST_CUSTOMER', 'Document Types', '/admin/property/guest-customer/document-types', 'submenu-document-types', 'AdminNavigation', 24),
('ADMIN_CORPORATE_CUSTOMERS', 'ADMIN_GUEST_CUSTOMER', 'Corporate Customers', '/admin/property/guest-customer/corporate-customers', 'submenu-corporate-customers', 'AdminNavigation', 25),
('ADMIN_SOURCE_CHANNELS', 'ADMIN_MASTERS_SETUP', 'Source & Channels', NULL, 'master-channel', 'AdminNavigation', 6),
('ADMIN_BOOKING_SOURCES', 'ADMIN_SOURCE_CHANNELS', 'Booking Sources', '/admin/property/source-channels/booking-sources', 'submenu-booking-sources', 'AdminNavigation', 26),
('ADMIN_TRAVEL_AGENTS_OTA', 'ADMIN_SOURCE_CHANNELS', 'Travel Agents / OTA', '/admin/property/source-channels/travel-agents-ota', 'submenu-travel-agents-ota', 'AdminNavigation', 27),
('ADMIN_BILLING_PROMOTIONS', 'ADMIN_MASTERS_SETUP', 'Billing & Promotions', NULL, 'master-promotion', 'AdminNavigation', 7),
('ADMIN_PAYMENT_METHODS', 'ADMIN_BILLING_PROMOTIONS', 'Payment Methods', '/admin/property/billing-promotions/payment-methods', 'submenu-payment-methods', 'AdminNavigation', 28),
('ADMIN_PROMO_CODES_DISCOUNTS', 'ADMIN_BILLING_PROMOTIONS', 'Promo Codes / Discounts', '/admin/property/billing-promotions/promo-codes-discounts', 'submenu-promo-codes-discounts', 'AdminNavigation', 29),
('ADMIN_DASHBOARDS', NULL, 'Dashboard', NULL, 'dashboard', 'AdminNavigation', 5),
('ADMIN_DASHBOARD_ANALYTICAL', 'ADMIN_DASHBOARDS', 'Analytical Dashboard', '/admin/dashboard', 'submenu-dashboard-analytical', 'AdminNavigation', 1),
('ADMIN_DASHBOARD_MANAGEMENT', 'ADMIN_DASHBOARDS', 'Management', '/admin/dashboards/management', 'submenu-dashboard-management', 'AdminNavigation', 2),
('ADMIN_DASHBOARD_FRONT_DESK', 'ADMIN_DASHBOARDS', 'Front Desk', '/admin/dashboards/front-desk', 'submenu-dashboard-front-desk', 'AdminNavigation', 3),
('ADMIN_DASHBOARD_REVENUE', 'ADMIN_DASHBOARDS', 'Revenue', '/admin/dashboards/revenue', 'submenu-dashboard-revenue', 'AdminNavigation', 4),
('ADMIN_DASHBOARD_HOUSEKEEPING', 'ADMIN_DASHBOARDS', 'Housekeeping', '/admin/dashboards/housekeeping', 'submenu-dashboard-housekeeping', 'AdminNavigation', 5),
('ADMIN_DASHBOARD_MAINTENANCE', 'ADMIN_DASHBOARDS', 'Maintenance', '/admin/dashboards/maintenance', 'submenu-dashboard-maintenance', 'AdminNavigation', 6),
('ADMIN_FRONT_OFFICE', NULL, 'Front Office', NULL, 'accounts', 'AdminNavigation', 6),
('ADMIN_AVAILABILITY_SEARCH', 'ADMIN_FRONT_OFFICE', 'Availability Search', '/admin/availability-search', 'submenu-front-office-availability-search', 'AdminNavigation', 1),
('ADMIN_BOOKING_QUOTE_PRICE_CALCULATION', 'ADMIN_FRONT_OFFICE', 'Booking Quote / Price Calculation', '/admin/front-office-booking-quote-price-calculation', 'submenu-front-office-booking-quote-price-calculation', 'AdminNavigation', 2),
('ADMIN_NEW_RESERVATION', 'ADMIN_FRONT_OFFICE', 'New Reservation', '/admin/front-office-new-reservation', 'submenu-front-office-new-reservation', 'AdminNavigation', 3),
('ADMIN_WALK_IN_BOOKING', 'ADMIN_FRONT_OFFICE', 'Walk-in Booking', '/admin/front-office/walk-in', 'submenu-front-office-walk-in', 'AdminNavigation', 4),
('ADMIN_BOOKING_PLANNER', 'ADMIN_FRONT_OFFICE', 'Booking Planner', '/admin/front-office/bookings/planner', 'submenu-front-office-booking-planner', 'AdminNavigation', 5),
('ADMIN_BOOKING_LIST', 'ADMIN_FRONT_OFFICE', 'Booking List', '/admin/front-office/bookings', 'submenu-front-office-booking-list', 'AdminNavigation', 6),
('ADMIN_CANCELLED_BOOKINGS', 'ADMIN_FRONT_OFFICE', 'Cancelled Bookings', '/admin/front-office/cancelled-bookings', 'submenu-front-office-cancelled-bookings', 'AdminNavigation', 7),
('ADMIN_NO_SHOW_BOOKINGS', 'ADMIN_FRONT_OFFICE', 'No-show Bookings', '/admin/front-office/no-show-bookings', 'submenu-front-office-no-show-bookings', 'AdminNavigation', 8),
('ADMIN_NO_SHOW_PENDING', 'ADMIN_FRONT_OFFICE', 'No-show Pending', '/admin/front-office/no-show-pending', 'submenu-front-office-no-show-pending', 'AdminNavigation', 9),
('ADMIN_CHECK_IN', 'ADMIN_FRONT_OFFICE', 'Check-in', '/admin/front-office/check-in', 'submenu-front-office-check-in', 'AdminNavigation', 10),
('ADMIN_ROOM_ASSIGNMENT', 'ADMIN_FRONT_OFFICE', 'Room Assignment', '/admin/front-office/room-assignment', 'submenu-front-office-room-assignment', 'AdminNavigation', 11),
('ADMIN_ROOM_MOVE', 'ADMIN_FRONT_OFFICE', 'Room Move', '/admin/front-office/room-move', 'submenu-front-office-room-move', 'AdminNavigation', 12),
('ADMIN_IN_HOUSE_GUESTS', 'ADMIN_FRONT_OFFICE', 'In-house Guests', '/admin/front-office/in-house-guests', 'submenu-front-office-in-house-guests', 'AdminNavigation', 13),
('ADMIN_DEPARTURES_CHECKOUT', 'ADMIN_FRONT_OFFICE', 'Departures & Checkout', '/admin/front-office/departures', 'submenu-front-office-departures', 'AdminNavigation', 14),
('ADMIN_BILLING_PAYMENTS', NULL, 'Billing & Payments', NULL, 'billing', 'AdminNavigation', 7),
('ADMIN_PAYMENT_COLLECTION', 'ADMIN_BILLING_PAYMENTS', 'Payment Collection', '/admin/billing/payments', 'submenu-billing-payment-collection', 'AdminNavigation', 1),
('ADMIN_GUEST_FOLIO', 'ADMIN_BILLING_PAYMENTS', 'Guest Folio', '/admin/billing/folios', 'submenu-billing-guest-folio', 'AdminNavigation', 2),
('ADMIN_POST_EXTRA_CHARGES', 'ADMIN_BILLING_PAYMENTS', 'Post Extra Charges', '/admin/billing/post-charges', 'submenu-billing-post-extra-charges', 'AdminNavigation', 3),
('ADMIN_CHARGE_TYPE_MASTER', 'ADMIN_BILLING_PAYMENTS', 'Charge Type Master', '/admin/billing/charge-types', 'submenu-billing-charge-type-master', 'AdminNavigation', 4),
('ADMIN_FOLIO_STATEMENT', 'ADMIN_BILLING_PAYMENTS', 'Folio Statement', '/admin/billing/folios', 'submenu-billing-folio-statement', 'AdminNavigation', 5),
('ADMIN_INVOICES', 'ADMIN_BILLING_PAYMENTS', 'Invoices', '/admin/billing/invoices', 'submenu-billing-invoices', 'AdminNavigation', 6),
('ADMIN_FOLIO_ADJUSTMENTS', 'ADMIN_BILLING_PAYMENTS', 'Folio Adjustments', '/admin/billing/folios', 'submenu-billing-folio-adjustments', 'AdminNavigation', 7),
('ADMIN_PAYMENT_HISTORY', 'ADMIN_BILLING_PAYMENTS', 'Payment History', '/admin/billing/history', 'submenu-billing-payment-history', 'AdminNavigation', 8),
('ADMIN_REFUND_DUE', 'ADMIN_BILLING_PAYMENTS', 'Refund Due', '/admin/billing/refunds', 'submenu-billing-refund-due', 'AdminNavigation', 9),
('ADMIN_ONLINE_PAYMENT_SESSIONS', 'ADMIN_BILLING_PAYMENTS', 'Online Payment Sessions', '/admin/billing/online-payment-sessions', 'submenu-billing-online-payment-sessions', 'AdminNavigation', 10),
('ADMIN_PAYMENT_GATEWAY_EVENTS', 'ADMIN_BILLING_PAYMENTS', 'Payment Gateway Events', '/admin/billing/gateway-events', 'submenu-billing-payment-gateway-events', 'AdminNavigation', 11),
('ADMIN_PAYMENT_GATEWAY_SETTINGS', 'ADMIN_BILLING_PAYMENTS', 'Payment Gateway Settings', '/admin/billing/gateway-settings', 'submenu-billing-payment-gateway-settings', 'AdminNavigation', 12),
('ADMIN_HOUSEKEEPING_MAINTENANCE', NULL, 'Housekeeping & Maintenance', NULL, 'housekeeping', 'AdminNavigation', 8),
('ADMIN_HOUSEKEEPING_DASHBOARD', 'ADMIN_HOUSEKEEPING_MAINTENANCE', 'Housekeeping Dashboard', '/admin/housekeeping-maintenance/dashboard', 'submenu-housekeeping-dashboard', 'AdminNavigation', 1),
('ADMIN_ROOM_CLEANING_TASKS', 'ADMIN_HOUSEKEEPING_MAINTENANCE', 'Room Cleaning Tasks', '/admin/housekeeping-maintenance/tasks', 'submenu-housekeeping-room-cleaning-tasks', 'AdminNavigation', 2),
('ADMIN_ROOM_STATUS_BOARD', 'ADMIN_HOUSEKEEPING_MAINTENANCE', 'Room Status Board', '/admin/housekeeping-maintenance/room-status-board', 'submenu-housekeeping-room-status-board', 'AdminNavigation', 3),
('ADMIN_MAINTENANCE_REQUESTS', 'ADMIN_HOUSEKEEPING_MAINTENANCE', 'Maintenance Requests', '/admin/housekeeping-maintenance/maintenance-requests', 'submenu-housekeeping-maintenance-requests', 'AdminNavigation', 4),
('ADMIN_OUT_OF_SERVICE', 'ADMIN_HOUSEKEEPING_MAINTENANCE', 'Out of Service', '/admin/housekeeping-maintenance/out-of-service', 'submenu-housekeeping-out-of-service', 'AdminNavigation', 5),
('ADMIN_ROOM_STATUS_HISTORY', 'ADMIN_HOUSEKEEPING_MAINTENANCE', 'Room Status History', '/admin/housekeeping-maintenance/status-history', 'submenu-housekeeping-room-status-history', 'AdminNavigation', 6),
('ADMIN_LINEN_MANAGEMENT', 'ADMIN_HOUSEKEEPING_MAINTENANCE', 'Linen Management', NULL, 'submenu-linen-management', 'AdminNavigation', 7),
('ADMIN_LINEN_DASHBOARD', 'ADMIN_LINEN_MANAGEMENT', 'Linen Dashboard', '/admin/housekeeping-maintenance/linen-dashboard', 'submenu-linen-dashboard', 'AdminNavigation', 1),
('ADMIN_LINEN_ITEMS', 'ADMIN_LINEN_MANAGEMENT', 'Linen Items', '/admin/housekeeping-maintenance/linen-items', 'submenu-linen-items', 'AdminNavigation', 2),
('ADMIN_LINEN_LOCATIONS', 'ADMIN_LINEN_MANAGEMENT', 'Linen Locations', '/admin/housekeeping-maintenance/linen-locations', 'submenu-linen-locations', 'AdminNavigation', 3),
('ADMIN_LINEN_STOCK_BALANCES', 'ADMIN_LINEN_MANAGEMENT', 'Linen Stock Balances', '/admin/housekeeping-maintenance/linen-stock-balances', 'submenu-linen-stock-balances', 'AdminNavigation', 4),
('ADMIN_DIRTY_LINEN_COLLECTIONS', 'ADMIN_LINEN_MANAGEMENT', 'Dirty Linen Collections', '/admin/housekeeping-maintenance/dirty-linen-collections', 'submenu-dirty-linen-collections', 'AdminNavigation', 5),
('ADMIN_LAUNDRY_OUTWARDS', 'ADMIN_LINEN_MANAGEMENT', 'Laundry Outwards', '/admin/housekeeping-maintenance/laundry-outwards', 'submenu-laundry-outwards', 'AdminNavigation', 6),
('ADMIN_LAUNDRY_INWARDS', 'ADMIN_LINEN_MANAGEMENT', 'Laundry Inwards', '/admin/housekeeping-maintenance/laundry-inwards', 'submenu-laundry-inwards', 'AdminNavigation', 7),
('ADMIN_LINEN_ISSUES', 'ADMIN_LINEN_MANAGEMENT', 'Linen Issues', '/admin/housekeeping-maintenance/linen-issues', 'submenu-linen-issues', 'AdminNavigation', 8),
('ADMIN_LINEN_DAMAGE_LOSS', 'ADMIN_LINEN_MANAGEMENT', 'Linen Damage & Loss', '/admin/housekeeping-maintenance/linen-damage-loss', 'submenu-linen-damage-loss', 'AdminNavigation', 9),
('ADMIN_LINEN_REPORTS', 'ADMIN_LINEN_MANAGEMENT', 'Linen Reports', '/admin/housekeeping-maintenance/linen-reports', 'submenu-linen-reports', 'AdminNavigation', 10),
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
('ADMIN_DISTRIBUTION', NULL, 'Distribution', NULL, 'distribution', 'AdminNavigation', 10),
('ADMIN_OTA_SETTLEMENT', 'ADMIN_DISTRIBUTION', 'OTA Settlement', NULL, 'submenu-ota-settlement', 'AdminNavigation', 30),
('ADMIN_OTA_SETTLEMENT_DASHBOARD', 'ADMIN_OTA_SETTLEMENT', 'Settlement Dashboard', '/admin/distribution/ota-settlement-dashboard', 'submenu-ota-settlement-dashboard', 'AdminNavigation', 10),
('ADMIN_OTA_SETTLEMENT_IMPORT', 'ADMIN_OTA_SETTLEMENT', 'Settlement Import', '/admin/distribution/ota-settlement-import', 'submenu-ota-settlement-import', 'AdminNavigation', 20),
('ADMIN_OTA_SETTLEMENT_WORKBENCH', 'ADMIN_OTA_SETTLEMENT', 'Settlement Workbench', '/admin/distribution/ota-settlement-workbench', 'submenu-ota-settlement-workbench', 'AdminNavigation', 30),
('ADMIN_OTA_SETTLEMENT_BANK_MATCHING', 'ADMIN_OTA_SETTLEMENT', 'Bank Matching', '/admin/distribution/ota-settlement-bank-match', 'submenu-ota-settlement-bank-matching', 'AdminNavigation', 40),
('ADMIN_OTA_SETTLEMENT_EXCEPTIONS', 'ADMIN_OTA_SETTLEMENT', 'Settlement Exceptions', '/admin/distribution/ota-settlement-disputes', 'submenu-ota-settlement-exceptions', 'AdminNavigation', 50),
('ADMIN_OTA_SETTLEMENT_REPORTS', 'ADMIN_OTA_SETTLEMENT', 'Settlement Reports', '/admin/distribution/ota-settlement-dashboard', 'submenu-ota-settlement-reports', 'AdminNavigation', 60),
('ADMIN_REPORTS', NULL, 'Reports', NULL, 'reports', 'AdminNavigation', 9),
('ADMIN_BOOKING_REPORT', 'ADMIN_REPORTS', 'Booking Report', '/admin/reports/booking-report', 'submenu-reports-reservation-report', 'AdminNavigation', 1),
('ADMIN_ARRIVAL_REPORT', 'ADMIN_REPORTS', 'Arrival Report', '/admin/reports/arrival-report', 'submenu-reports-arrival-report', 'AdminNavigation', 2),
('ADMIN_DEPARTURE_REPORT', 'ADMIN_REPORTS', 'Departure Report', '/admin/reports/departure-report', 'submenu-reports-departure-report', 'AdminNavigation', 3),
('ADMIN_CANCELLATION_REPORT', 'ADMIN_REPORTS', 'Cancellation Report', '/admin/reports/cancellation-report', 'submenu-reports-cancellation-report', 'AdminNavigation', 4),
('ADMIN_NO_SHOW_REPORT', 'ADMIN_REPORTS', 'No-show Report', '/admin/reports/no-show-report', 'submenu-reports-no-show-report', 'AdminNavigation', 5),
('ADMIN_DAILY_OCCUPANCY_REPORT', 'ADMIN_REPORTS', 'Daily Occupancy Report', '/admin/reports/daily-occupancy-report', 'submenu-reports-occupancy-report', 'AdminNavigation', 6),
('ADMIN_INVOICE_REPORT', 'ADMIN_REPORTS', 'Invoice Report', '/admin/reports/invoice-report', 'submenu-reports-revenue-report', 'AdminNavigation', 7),
('ADMIN_PAYMENT_COLLECTION_REPORT', 'ADMIN_REPORTS', 'Payment Collection Report', '/admin/reports/payment-collection-report', 'submenu-reports-payment-report', 'AdminNavigation', 8),
('ADMIN_TAX_REPORT', 'ADMIN_REPORTS', 'Tax Report', '/admin/reports/tax-report', 'submenu-reports-tax-report', 'AdminNavigation', 9),
('ADMIN_BALANCE_DUE_REPORT', 'ADMIN_REPORTS', 'Balance Due Report', '/admin/reports/balance-due-report', 'submenu-reports-balance-due-report', 'AdminNavigation', 10),
('ADMIN_HOUSEKEEPING_TASK_REPORT', 'ADMIN_REPORTS', 'Housekeeping Task Report', '/admin/reports/housekeeping-task-report', 'submenu-reports-housekeeping-task-report', 'AdminNavigation', 11),
('ADMIN_MAINTENANCE_REQUEST_REPORT', 'ADMIN_REPORTS', 'Maintenance Request Report', '/admin/reports/maintenance-request-report', 'submenu-reports-maintenance-request-report', 'AdminNavigation', 12),
('ADMIN_COMMUNICATION', NULL, 'Communication', NULL, 'communication', 'AdminNavigation', 10),
('ADMIN_COMMUNICATION_DASHBOARD', 'ADMIN_COMMUNICATION', 'Dashboard', '/admin/property/communication/dashboard', 'submenu-communication-dashboard', 'AdminNavigation', 1),
('ADMIN_NOTIFICATION_TEMPLATES', 'ADMIN_COMMUNICATION', 'Templates', '/admin/property/communication/templates', 'submenu-notification-templates', 'AdminNavigation', 2),
('ADMIN_NOTIFICATION_REMINDERS', 'ADMIN_COMMUNICATION', 'Reminders', '/admin/property/communication/reminders', 'submenu-notification-reminders', 'AdminNavigation', 3),
('ADMIN_IN_APP_NOTIFICATIONS', 'ADMIN_COMMUNICATION', 'In-app Notifications', '/admin/property/communication/in-app-notifications', 'submenu-in-app-notifications', 'AdminNavigation', 4),
('ADMIN_NOTIFICATION_QUEUE', 'ADMIN_COMMUNICATION', 'Queue', '/admin/property/communication/queue', 'submenu-notification-queue', 'AdminNavigation', 5),
('ADMIN_NOTIFICATION_LOGS', 'ADMIN_COMMUNICATION', 'Logs', '/admin/property/communication/logs', 'submenu-notification-logs', 'AdminNavigation', 6),
('ADMIN_MANUAL_SEND', 'ADMIN_COMMUNICATION', 'Manual Send', '/admin/property/communication/manual-send', 'submenu-manual-send', 'AdminNavigation', 7),
('ADMIN_PROVIDER_SETTINGS', 'ADMIN_COMMUNICATION', 'Provider Settings', '/admin/property/communication/provider-settings', 'submenu-provider-settings', 'AdminNavigation', 8),
('ADMIN_NOTIFICATION_RULES', 'ADMIN_COMMUNICATION', 'Rules', '/admin/property/communication/rules', 'submenu-notification-rules', 'AdminNavigation', 9),
('ADMIN_SETTINGS', NULL, 'Settings', NULL, 'settings', 'AdminNavigation', 11),
('ADMIN_THEME_MASTER', 'ADMIN_SETTINGS', 'Theme Master', '/admin/property/theme-master/themes', 'submenu-theme-master', 'AdminNavigation', 1),
('ADMIN_HELP', NULL, 'Help', '/admin/dashboard', 'help', 'AdminNavigation', 12),
('OWNER_HOME', NULL, 'Home', '/owner/dashboard', 'home', 'OwnerNavigation', 1),
('OWNER_DASHBOARD', NULL, 'Dashboard', '/owner/hotel-dashboard', 'dashboard', 'OwnerNavigation', 2),
('OWNER_MASTERS_SETUP', NULL, 'Masters / Setup', NULL, 'setup', 'OwnerNavigation', 3),
('OWNER_PROPERTY_SETUP', 'OWNER_MASTERS_SETUP', 'Property Setup', NULL, 'master-property', 'OwnerNavigation', 1),
('OWNER_HOTELS_PROPERTIES', 'OWNER_PROPERTY_SETUP', 'Hotels / Properties', '/owner/property/hotels', 'submenu-hotels-properties', 'OwnerNavigation', 1),
('OWNER_HOTEL_SETTINGS', 'OWNER_PROPERTY_SETUP', 'Hotel Settings', '/owner/property/hotels/operational-settings', 'submenu-hotel-settings', 'OwnerNavigation', 2),
('OWNER_BOOKING_POLICY_SETTINGS', 'OWNER_PROPERTY_SETUP', 'Booking Policy Settings', '/owner/property/hotels/booking-policy-settings', 'submenu-booking-policy-settings', 'OwnerNavigation', 3),
('OWNER_BUILDINGS_WINGS', 'OWNER_PROPERTY_SETUP', 'Buildings / Wings', '/owner/property/hotels/view-buildings', 'submenu-buildings-wings', 'OwnerNavigation', 4),
('OWNER_FLOORS', 'OWNER_PROPERTY_SETUP', 'Floors', '/owner/property/hotels/floors', 'submenu-floors', 'OwnerNavigation', 5),
('OWNER_ROOM_SETUP', 'OWNER_MASTERS_SETUP', 'Room Setup', NULL, 'master-room', 'OwnerNavigation', 2),
('OWNER_ROOM_TYPES', 'OWNER_ROOM_SETUP', 'Room Types', '/owner/property/rooms/room-types', 'submenu-room-types', 'OwnerNavigation', 6),
('OWNER_BED_TYPES', 'OWNER_ROOM_SETUP', 'Bed Types', '/owner/property/rooms/bed-types', 'submenu-bed-types', 'OwnerNavigation', 7),
('OWNER_ROOM_VIEW_TYPES', 'OWNER_ROOM_SETUP', 'Room View Types', '/owner/property/rooms/room-view-types', 'submenu-room-view-types', 'OwnerNavigation', 8),
('OWNER_ROOMS', 'OWNER_ROOM_SETUP', 'Rooms', '/owner/property/rooms/rooms', 'submenu-rooms', 'OwnerNavigation', 9),
('OWNER_AMENITIES_MASTER', 'OWNER_MASTERS_SETUP', 'Amenities Master', NULL, 'master-amenity', 'OwnerNavigation', 3),
('OWNER_AMENITY_CATEGORIES', 'OWNER_AMENITIES_MASTER', 'Amenity Categories', '/owner/amenities-master/categories', 'submenu-amenity-categories', 'OwnerNavigation', 10),
('OWNER_AMENITIES', 'OWNER_AMENITIES_MASTER', 'Amenities', '/owner/amenities-master/amenities', 'submenu-amenities', 'OwnerNavigation', 11),
('OWNER_HOTEL_AMENITIES', 'OWNER_AMENITIES_MASTER', 'Hotel Amenities', '/owner/amenities-master/hotel-amenities', 'submenu-hotel-amenities', 'OwnerNavigation', 12),
('OWNER_ROOM_TYPE_AMENITIES', 'OWNER_AMENITIES_MASTER', 'Room Type Amenities', '/owner/amenities-master/room-type-amenities', 'submenu-room-type-amenities', 'OwnerNavigation', 13),
('OWNER_ROOM_AMENITIES', 'OWNER_AMENITIES_MASTER', 'Room Amenities', '/owner/amenities-master/room-amenities', 'submenu-room-amenities', 'OwnerNavigation', 14),
('OWNER_RATE_INVENTORY', 'OWNER_MASTERS_SETUP', 'Rate & Inventory', NULL, 'master-rate', 'OwnerNavigation', 4),
('OWNER_MEAL_PLANS', 'OWNER_RATE_INVENTORY', 'Meal Plans', '/owner/property/rate-inventory/meal-plans', 'submenu-meal-plans', 'OwnerNavigation', 15),
('OWNER_CANCELLATION_NO_SHOW_POLICIES', 'OWNER_RATE_INVENTORY', 'Cancellation / No-show Policies', '/owner/property/rate-inventory/cancellation-policies', 'submenu-cancellation-no-show-policies', 'OwnerNavigation', 16),
('OWNER_RATE_PLANS', 'OWNER_RATE_INVENTORY', 'Rate Plans', '/owner/property/rate-inventory/rate-plans', 'submenu-rate-plans', 'OwnerNavigation', 17),
('OWNER_TAX_PROFILES', 'OWNER_RATE_INVENTORY', 'Tax Profiles', '/owner/property/rate-inventory/tax-profiles', 'submenu-tax-profiles', 'OwnerNavigation', 18),
('OWNER_ROOM_RATE_CALENDAR', 'OWNER_RATE_INVENTORY', 'Room Rate Calendar', '/owner/property/rate-inventory/room-rate-calendar', 'submenu-room-rate-calendar', 'OwnerNavigation', 19),
('OWNER_ROOM_INVENTORY_CALENDAR', 'OWNER_RATE_INVENTORY', 'Room Inventory Calendar', '/owner/property/rate-inventory/room-inventory-calendar', 'submenu-room-inventory-calendar', 'OwnerNavigation', 20),
('OWNER_HOLIDAY_SEASON_CALENDAR', 'OWNER_RATE_INVENTORY', 'Holiday / Season Calendar', '/owner/property/rate-inventory/holiday-season-calendar', 'submenu-holiday-season-calendar', 'OwnerNavigation', 21),
('OWNER_GUEST_CUSTOMER', 'OWNER_MASTERS_SETUP', 'Guest & Customer', NULL, 'master-guest', 'OwnerNavigation', 5),
('OWNER_CUSTOMER_TYPES', 'OWNER_GUEST_CUSTOMER', 'Customer Types', '/owner/property/guest-customer/customer-types', 'submenu-customer-types', 'OwnerNavigation', 21),
('OWNER_GUEST_TYPES', 'OWNER_GUEST_CUSTOMER', 'Guest Types', '/owner/property/guest-customer/guest-types', 'submenu-guest-types', 'OwnerNavigation', 22),
('OWNER_GUEST_CATEGORIES', 'OWNER_GUEST_CUSTOMER', 'Guest Categories', '/owner/property/guest-customer/guest-categories', 'submenu-guest-categories', 'OwnerNavigation', 23),
('OWNER_DOCUMENT_TYPES', 'OWNER_GUEST_CUSTOMER', 'Document Types', '/owner/property/guest-customer/document-types', 'submenu-document-types', 'OwnerNavigation', 24),
('OWNER_CORPORATE_CUSTOMERS', 'OWNER_GUEST_CUSTOMER', 'Corporate Customers', '/owner/property/guest-customer/corporate-customers', 'submenu-corporate-customers', 'OwnerNavigation', 25),
('OWNER_SOURCE_CHANNELS', 'OWNER_MASTERS_SETUP', 'Source & Channels', NULL, 'master-channel', 'OwnerNavigation', 6),
('OWNER_BOOKING_SOURCES', 'OWNER_SOURCE_CHANNELS', 'Booking Sources', '/owner/property/source-channels/booking-sources', 'submenu-booking-sources', 'OwnerNavigation', 26),
('OWNER_TRAVEL_AGENTS_OTA', 'OWNER_SOURCE_CHANNELS', 'Travel Agents / OTA', '/owner/property/source-channels/travel-agents-ota', 'submenu-travel-agents-ota', 'OwnerNavigation', 27),
('OWNER_BILLING_PROMOTIONS', 'OWNER_MASTERS_SETUP', 'Billing & Promotions', NULL, 'master-promotion', 'OwnerNavigation', 7),
('OWNER_PAYMENT_METHODS', 'OWNER_BILLING_PROMOTIONS', 'Payment Methods', '/owner/property/billing-promotions/payment-methods', 'submenu-payment-methods', 'OwnerNavigation', 28),
('OWNER_PROMO_CODES_DISCOUNTS', 'OWNER_BILLING_PROMOTIONS', 'Promo Codes / Discounts', '/owner/property/billing-promotions/promo-codes-discounts', 'submenu-promo-codes-discounts', 'OwnerNavigation', 29),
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
('OWNER_FINANCE_GST_OUTPUT_REGISTER', 'OWNER_FINANCE_ACCOUNTING', 'GST Output Register', '/owner/finance-accounting/gst-output-register', 'submenu-finance-gst-output-register', 'OwnerNavigation', 14),
('OWNER_COMMUNICATION', NULL, 'Communication', NULL, 'communication', 'OwnerNavigation', 4),
('OWNER_COMMUNICATION_DASHBOARD', 'OWNER_COMMUNICATION', 'Dashboard', '/owner/property/communication/dashboard', 'submenu-communication-dashboard', 'OwnerNavigation', 1),
('OWNER_NOTIFICATION_TEMPLATES', 'OWNER_COMMUNICATION', 'Templates', '/owner/property/communication/templates', 'submenu-notification-templates', 'OwnerNavigation', 2),
('OWNER_NOTIFICATION_REMINDERS', 'OWNER_COMMUNICATION', 'Reminders', '/owner/property/communication/reminders', 'submenu-notification-reminders', 'OwnerNavigation', 3),
('OWNER_IN_APP_NOTIFICATIONS', 'OWNER_COMMUNICATION', 'In-app Notifications', '/owner/property/communication/in-app-notifications', 'submenu-in-app-notifications', 'OwnerNavigation', 4),
('OWNER_NOTIFICATION_QUEUE', 'OWNER_COMMUNICATION', 'Queue', '/owner/property/communication/queue', 'submenu-notification-queue', 'OwnerNavigation', 5),
('OWNER_NOTIFICATION_LOGS', 'OWNER_COMMUNICATION', 'Logs', '/owner/property/communication/logs', 'submenu-notification-logs', 'OwnerNavigation', 6),
('OWNER_MANUAL_SEND', 'OWNER_COMMUNICATION', 'Manual Send', '/owner/property/communication/manual-send', 'submenu-manual-send', 'OwnerNavigation', 7),
('OWNER_PROVIDER_SETTINGS', 'OWNER_COMMUNICATION', 'Provider Settings', '/owner/property/communication/provider-settings', 'submenu-provider-settings', 'OwnerNavigation', 8),
('OWNER_NOTIFICATION_RULES', 'OWNER_COMMUNICATION', 'Rules', '/owner/property/communication/rules', 'submenu-notification-rules', 'OwnerNavigation', 9),
('OWNER_REPORTS', NULL, 'Reports', '/owner/bookings', 'reports', 'OwnerNavigation', 5),
('OWNER_SETTINGS', NULL, 'Settings', NULL, 'settings', 'OwnerNavigation', 6),
('OWNER_THEME_MASTER', 'OWNER_SETTINGS', 'Theme Master', '/owner/property/theme-master/themes', 'submenu-theme-master', 'OwnerNavigation', 1),
('OWNER_HELP', NULL, 'Help', '/owner/dashboard', 'help', 'OwnerNavigation', 7);

MERGE dbo.Menus AS target
USING (SELECT * FROM @SeedMenus WHERE ParentMenuCode IS NULL) AS source
ON target.MenuCode = source.MenuCode
WHEN MATCHED THEN
    UPDATE SET ParentMenuId = NULL, MenuName = source.MenuName, RoutePath = source.RoutePath, Icon = source.Icon, ModuleName = source.ModuleName, DisplayOrder = source.DisplayOrder, IsVisible = 1, Status = 'Active'
WHEN NOT MATCHED THEN
    INSERT (ParentMenuId, MenuCode, MenuName, RoutePath, Icon, ModuleName, DisplayOrder, IsVisible, Status)
    VALUES (NULL, source.MenuCode, source.MenuName, source.RoutePath, source.Icon, source.ModuleName, source.DisplayOrder, 1, 'Active');

DECLARE @MenuSeedPass INT = 0;
WHILE @MenuSeedPass < 4
BEGIN
    MERGE dbo.Menus AS target
    USING (
        SELECT s.MenuCode, p.MenuId AS ParentMenuId, s.MenuName, s.RoutePath, s.Icon, s.ModuleName, s.DisplayOrder
        FROM @SeedMenus s
        JOIN dbo.Menus p ON p.MenuCode = s.ParentMenuCode
        WHERE s.ParentMenuCode IS NOT NULL
    ) AS source
    ON target.MenuCode = source.MenuCode
    WHEN MATCHED THEN
        UPDATE SET ParentMenuId = source.ParentMenuId, MenuName = source.MenuName, RoutePath = source.RoutePath, Icon = source.Icon, ModuleName = source.ModuleName, DisplayOrder = source.DisplayOrder, IsVisible = 1, Status = 'Active'
    WHEN NOT MATCHED THEN
        INSERT (ParentMenuId, MenuCode, MenuName, RoutePath, Icon, ModuleName, DisplayOrder, IsVisible, Status)
        VALUES (source.ParentMenuId, source.MenuCode, source.MenuName, source.RoutePath, source.Icon, source.ModuleName, source.DisplayOrder, 1, 'Active');

    SET @MenuSeedPass += 1;
END

DECLARE @MenuPermissionSeed TABLE (MenuCode NVARCHAR(100) NOT NULL, PermissionCode NVARCHAR(100) NOT NULL);
INSERT INTO @MenuPermissionSeed (MenuCode, PermissionCode)
VALUES
('SECURITY_USERS','user.view'),('SECURITY_ROLES','role.manage'),('SECURITY_PERMISSIONS','permission.manage'),('SECURITY_ROLE_PERMISSIONS','role.manage'),('SECURITY_MENU_PERMISSIONS','menu-access.manage'),('SECURITY_HOTEL_ACCESS','hotel-access.manage'),('SECURITY_CUSTOMER_ACCOUNTS','customer.account.view'),('SECURITY_LOGIN_ACTIVITY','session.manage'),('SECURITY_ACTIVE_SESSIONS','session.manage'),
('ADMIN_BACKGROUND_JOBS','admin.manage'),('ADMIN_AUDIT_LOGS','admin.manage'),('ADMIN_ERROR_LOGS','admin.manage'),('ADMIN_FAILED_NOTIFICATIONS','admin.manage'),('ADMIN_FAILED_PAYMENTS','admin.manage'),('ADMIN_INVENTORY_TOOLS','admin.manage'),('ADMIN_DATA_RECALCULATION_TOOLS','admin.manage'),('ADMIN_SYSTEM_HEALTH','admin.manage'),('ADMIN_READINESS_CHECKLISTS','admin.manage'),
('ADMIN_HOTELS_PROPERTIES','hotel.view'),('ADMIN_HOTEL_SETTINGS','hotel.operations.edit'),('ADMIN_BOOKING_POLICY_SETTINGS','hotel.policy.edit'),('ADMIN_BUILDINGS_WINGS','hotel.structure.manage'),('ADMIN_FLOORS','admin.manage'),('ADMIN_ROOM_TYPES','admin.manage'),('ADMIN_BED_TYPES','admin.manage'),('ADMIN_ROOM_VIEW_TYPES','admin.manage'),('ADMIN_ROOMS','admin.manage'),('ADMIN_AMENITY_CATEGORIES','admin.manage'),('ADMIN_AMENITIES','admin.manage'),('ADMIN_HOTEL_AMENITIES','hotel.media.edit'),('ADMIN_ROOM_TYPE_AMENITIES','admin.manage'),('ADMIN_ROOM_AMENITIES','admin.manage'),('ADMIN_MEAL_PLANS','admin.manage'),('ADMIN_CANCELLATION_NO_SHOW_POLICIES','admin.manage'),('ADMIN_RATE_PLANS','admin.manage'),('ADMIN_TAX_PROFILES','hotel.billing.edit'),('ADMIN_ROOM_RATE_CALENDAR','admin.manage'),('ADMIN_ROOM_INVENTORY_CALENDAR','admin.manage'),('ADMIN_HOLIDAY_SEASON_CALENDAR','holiday-calendar.view'),('ADMIN_HOLIDAY_SEASON_CALENDAR','season.view'),('ADMIN_CUSTOMER_TYPES','guest-customer.view'),('ADMIN_GUEST_TYPES','guest-customer.view'),('ADMIN_GUEST_CATEGORIES','guest-customer.view'),('ADMIN_DOCUMENT_TYPES','guest-customer.view'),('ADMIN_CORPORATE_CUSTOMERS','guest-customer.view'),('ADMIN_BOOKING_SOURCES','source-channels.view'),('ADMIN_TRAVEL_AGENTS_OTA','source-channels.view'),('ADMIN_PAYMENT_METHODS','billing-promotions.view'),('ADMIN_PROMO_CODES_DISCOUNTS','billing-promotions.view'),
('ADMIN_DASHBOARD_ANALYTICAL','booking.view'),('ADMIN_DASHBOARD_MANAGEMENT','report.occupancy.view'),('ADMIN_DASHBOARD_FRONT_DESK','booking.view'),('ADMIN_DASHBOARD_REVENUE','report.revenue.view'),('ADMIN_DASHBOARD_HOUSEKEEPING','housekeeping.task.update'),('ADMIN_DASHBOARD_MAINTENANCE','maintenance.request.update'),
('ADMIN_AVAILABILITY_SEARCH','booking.view'),('ADMIN_BOOKING_QUOTE_PRICE_CALCULATION','booking.create'),('ADMIN_NEW_RESERVATION','booking.create'),('ADMIN_WALK_IN_BOOKING','booking.create'),('ADMIN_BOOKING_PLANNER','booking.view'),('ADMIN_BOOKING_LIST','booking.view'),('ADMIN_CANCELLED_BOOKINGS','booking.view'),('ADMIN_NO_SHOW_BOOKINGS','booking.view'),('ADMIN_NO_SHOW_PENDING','booking.no-show'),('ADMIN_CHECK_IN','checkin.perform'),('ADMIN_ROOM_ASSIGNMENT','checkin.perform'),('ADMIN_ROOM_MOVE','checkin.perform'),('ADMIN_IN_HOUSE_GUESTS','booking.view'),('ADMIN_DEPARTURES_CHECKOUT','checkout.perform'),
('ADMIN_PAYMENT_COLLECTION','payment.collect'),('ADMIN_GUEST_FOLIO','folio.view'),('ADMIN_POST_EXTRA_CHARGES','folio.post-charge'),('ADMIN_CHARGE_TYPE_MASTER','admin.manage'),('ADMIN_FOLIO_STATEMENT','folio.view'),('ADMIN_INVOICES','invoice.view'),('ADMIN_FOLIO_ADJUSTMENTS','folio.view'),('ADMIN_PAYMENT_HISTORY','payment.view'),('ADMIN_REFUND_DUE','payment.refund'),('ADMIN_ONLINE_PAYMENT_SESSIONS','payment-gateway.session.view'),('ADMIN_PAYMENT_GATEWAY_EVENTS','payment-gateway.event.view'),('ADMIN_PAYMENT_GATEWAY_SETTINGS','payment-gateway.settings.view'),
('ADMIN_HOUSEKEEPING_DASHBOARD','housekeeping.task.assign'),('ADMIN_ROOM_CLEANING_TASKS','housekeeping.task.update'),('ADMIN_ROOM_STATUS_BOARD','housekeeping.task.assign'),('ADMIN_MAINTENANCE_REQUESTS','maintenance.request.update'),('ADMIN_OUT_OF_SERVICE','maintenance.request.update'),('ADMIN_ROOM_STATUS_HISTORY','housekeeping.task.inspect'),
('ADMIN_LINEN_DASHBOARD','linen.dashboard.view'),('ADMIN_LINEN_ITEMS','linen.item.view'),('ADMIN_LINEN_ITEMS','linen.item.manage'),('ADMIN_LINEN_LOCATIONS','linen.location.view'),('ADMIN_LINEN_LOCATIONS','linen.location.manage'),('ADMIN_LINEN_STOCK_BALANCES','linen.stock.view'),('ADMIN_LINEN_STOCK_BALANCES','linen.stock.adjust'),('ADMIN_DIRTY_LINEN_COLLECTIONS','linen.dirty-collection.view'),('ADMIN_DIRTY_LINEN_COLLECTIONS','linen.dirty-collection.create'),('ADMIN_LAUNDRY_OUTWARDS','linen.laundry-outward.view'),('ADMIN_LAUNDRY_OUTWARDS','linen.laundry-outward.create'),('ADMIN_LAUNDRY_INWARDS','linen.laundry-inward.view'),('ADMIN_LAUNDRY_INWARDS','linen.laundry-inward.create'),('ADMIN_LINEN_ISSUES','linen.issue.view'),('ADMIN_LINEN_ISSUES','linen.issue.create'),('ADMIN_LINEN_DAMAGE_LOSS','linen.damage-loss.view'),('ADMIN_LINEN_DAMAGE_LOSS','linen.damage-loss.create'),('ADMIN_LINEN_DAMAGE_LOSS','linen.damage-loss.approve'),('ADMIN_LINEN_REPORTS','linen.report.view'),
('ADMIN_FINANCE_ACCOUNT_GROUPS','finance.coa.view'),('ADMIN_FINANCE_CHART_OF_ACCOUNTS','finance.coa.view'),('ADMIN_FINANCE_LEDGER_MAPPINGS','finance.ledger-mapping.view'),('ADMIN_FINANCE_FISCAL_PERIODS','finance.period.view'),('ADMIN_FINANCE_POSTING_RULES','finance.posting.view'),('ADMIN_FINANCE_POSTING_QUEUE','finance.posting.view'),('ADMIN_FINANCE_JOURNALS','finance.journal.view'),('ADMIN_FINANCE_RECEIVABLES','finance.receivable.view'),('ADMIN_FINANCE_CASH_BANK','finance.bank-recon.view'),('ADMIN_FINANCE_CASHIER_CLOSING','finance.cashier.open'),('ADMIN_FINANCE_BANK_ACCOUNTS','finance.bank-recon.view'),('ADMIN_FINANCE_BANK_RECONCILIATION','finance.bank-recon.view'),('ADMIN_FINANCE_REPORTS','finance.report.trial-balance'),('ADMIN_FINANCE_GST_OUTPUT_REGISTER','finance.tax.view'),
('ADMIN_OTA_SETTLEMENT_DASHBOARD','ota-settlement.dashboard.view'),('ADMIN_OTA_SETTLEMENT_IMPORT','ota-settlement.import'),('ADMIN_OTA_SETTLEMENT_WORKBENCH','ota-settlement.batch.view'),('ADMIN_OTA_SETTLEMENT_BANK_MATCHING','ota-settlement.bank-match'),('ADMIN_OTA_SETTLEMENT_EXCEPTIONS','ota-settlement.batch.view'),('ADMIN_OTA_SETTLEMENT_REPORTS','ota-settlement.report.view'),
('ADMIN_BOOKING_REPORT','report.booking.view'),('ADMIN_ARRIVAL_REPORT','report.booking.view'),('ADMIN_DEPARTURE_REPORT','report.booking.view'),('ADMIN_CANCELLATION_REPORT','report.booking.view'),('ADMIN_NO_SHOW_REPORT','report.booking.view'),('ADMIN_DAILY_OCCUPANCY_REPORT','report.occupancy.view'),('ADMIN_INVOICE_REPORT','report.revenue.view'),('ADMIN_PAYMENT_COLLECTION_REPORT','report.payment.view'),('ADMIN_TAX_REPORT','report.tax.view'),('ADMIN_BALANCE_DUE_REPORT','report.payment.view'),('ADMIN_HOUSEKEEPING_TASK_REPORT','report.housekeeping.view'),('ADMIN_MAINTENANCE_REQUEST_REPORT','report.housekeeping.view'),
('ADMIN_COMMUNICATION_DASHBOARD','notification.manage'),('ADMIN_NOTIFICATION_TEMPLATES','notification.manage'),('ADMIN_NOTIFICATION_REMINDERS','notification.manage'),('ADMIN_IN_APP_NOTIFICATIONS','notification.manage'),('ADMIN_NOTIFICATION_QUEUE','notification.manage'),('ADMIN_NOTIFICATION_LOGS','notification.manage'),('ADMIN_MANUAL_SEND','notification.manage'),('ADMIN_PROVIDER_SETTINGS','notification.manage'),('ADMIN_NOTIFICATION_RULES','notification.manage'),
('ADMIN_THEME_MASTER','admin.manage'),
('OWNER_HOTELS_PROPERTIES','hotel.view'),('OWNER_HOTEL_SETTINGS','hotel.operations.edit'),('OWNER_BOOKING_POLICY_SETTINGS','hotel.policy.edit'),('OWNER_BUILDINGS_WINGS','hotel.structure.manage'),('OWNER_FLOORS','admin.manage'),('OWNER_ROOM_TYPES','admin.manage'),('OWNER_BED_TYPES','admin.manage'),('OWNER_ROOM_VIEW_TYPES','admin.manage'),('OWNER_ROOMS','admin.manage'),('OWNER_AMENITY_CATEGORIES','admin.manage'),('OWNER_AMENITIES','admin.manage'),('OWNER_HOTEL_AMENITIES','hotel.media.edit'),('OWNER_ROOM_TYPE_AMENITIES','admin.manage'),('OWNER_ROOM_AMENITIES','admin.manage'),('OWNER_MEAL_PLANS','admin.manage'),('OWNER_CANCELLATION_NO_SHOW_POLICIES','admin.manage'),('OWNER_RATE_PLANS','admin.manage'),('OWNER_TAX_PROFILES','hotel.billing.edit'),('OWNER_ROOM_RATE_CALENDAR','admin.manage'),('OWNER_ROOM_INVENTORY_CALENDAR','admin.manage'),('OWNER_HOLIDAY_SEASON_CALENDAR','holiday-calendar.view'),('OWNER_HOLIDAY_SEASON_CALENDAR','season.view'),('OWNER_CUSTOMER_TYPES','guest-customer.view'),('OWNER_GUEST_TYPES','guest-customer.view'),('OWNER_GUEST_CATEGORIES','guest-customer.view'),('OWNER_DOCUMENT_TYPES','guest-customer.view'),('OWNER_CORPORATE_CUSTOMERS','guest-customer.view'),('OWNER_BOOKING_SOURCES','source-channels.view'),('OWNER_TRAVEL_AGENTS_OTA','source-channels.view'),('OWNER_PAYMENT_METHODS','billing-promotions.view'),('OWNER_PROMO_CODES_DISCOUNTS','billing-promotions.view'),
('OWNER_FINANCE_ACCOUNT_GROUPS','finance.coa.view'),('OWNER_FINANCE_CHART_OF_ACCOUNTS','finance.coa.view'),('OWNER_FINANCE_LEDGER_MAPPINGS','finance.ledger-mapping.view'),('OWNER_FINANCE_FISCAL_PERIODS','finance.period.view'),('OWNER_FINANCE_POSTING_RULES','finance.posting.view'),('OWNER_FINANCE_POSTING_QUEUE','finance.posting.view'),('OWNER_FINANCE_JOURNALS','finance.journal.view'),('OWNER_FINANCE_RECEIVABLES','finance.receivable.view'),('OWNER_FINANCE_CASH_BANK','finance.bank-recon.view'),('OWNER_FINANCE_CASHIER_CLOSING','finance.cashier.open'),('OWNER_FINANCE_BANK_ACCOUNTS','finance.bank-recon.view'),('OWNER_FINANCE_BANK_RECONCILIATION','finance.bank-recon.view'),('OWNER_FINANCE_REPORTS','finance.report.trial-balance'),('OWNER_FINANCE_GST_OUTPUT_REGISTER','finance.tax.view'),
('OWNER_COMMUNICATION_DASHBOARD','notification.manage'),('OWNER_NOTIFICATION_TEMPLATES','notification.manage'),('OWNER_NOTIFICATION_REMINDERS','notification.manage'),('OWNER_IN_APP_NOTIFICATIONS','notification.manage'),('OWNER_NOTIFICATION_QUEUE','notification.manage'),('OWNER_NOTIFICATION_LOGS','notification.manage'),('OWNER_MANUAL_SEND','notification.manage'),('OWNER_PROVIDER_SETTINGS','notification.manage'),('OWNER_NOTIFICATION_RULES','notification.manage'),('OWNER_THEME_MASTER','admin.manage');

DECLARE @GrantedRoleMenus TABLE (RoleId INT NOT NULL, MenuId UNIQUEIDENTIFIER NOT NULL, PRIMARY KEY (RoleId, MenuId));

INSERT INTO @GrantedRoleMenus (RoleId, MenuId)
SELECT DISTINCT r.RoleId, m.MenuId
FROM dbo.RolePermissions rp
JOIN dbo.Roles r ON r.RoleId = rp.RoleId
JOIN dbo.Permissions p ON p.PermissionId = rp.PermissionId
JOIN @MenuPermissionSeed seed ON seed.PermissionCode = p.PermissionCode
JOIN dbo.Menus m ON m.MenuCode = seed.MenuCode
WHERE rp.CanAccess = 1
  AND COALESCE(r.Status, 'Active') = 'Active'
  AND p.Status = 'Active'
  AND COALESCE(r.IsDeleted, 0) = 0
  AND r.RoleCode <> 'CUSTOMER'
  AND (m.ModuleName <> 'OwnerNavigation' OR r.RoleCode = 'OWNER');

INSERT INTO @GrantedRoleMenus (RoleId, MenuId)
SELECT DISTINCT r.RoleId, m.MenuId
FROM dbo.Roles r
JOIN dbo.Menus m ON m.MenuCode IN ('ADMIN_HOME','ADMIN_HELP')
WHERE r.RoleCode IN ('SUPER_ADMIN','OWNER','HOTEL_ADMIN','GENERAL_MANAGER','FRONT_DESK','RESERVATION_STAFF','ACCOUNTANT','HOUSEKEEPING_SUPERVISOR','HOUSEKEEPING_STAFF','MAINTENANCE_SUPERVISOR','MAINTENANCE_STAFF','STAFF')
  AND NOT EXISTS (SELECT 1 FROM @GrantedRoleMenus existing WHERE existing.RoleId = r.RoleId AND existing.MenuId = m.MenuId);

INSERT INTO @GrantedRoleMenus (RoleId, MenuId)
SELECT DISTINCT r.RoleId, m.MenuId
FROM dbo.Roles r
JOIN dbo.Menus m ON m.MenuCode IN ('OWNER_HOME','OWNER_DASHBOARD','OWNER_REPORTS','OWNER_HELP')
WHERE r.RoleCode = 'OWNER'
  AND NOT EXISTS (SELECT 1 FROM @GrantedRoleMenus existing WHERE existing.RoleId = r.RoleId AND existing.MenuId = m.MenuId);

;WITH Ancestors AS
(
    SELECT gr.RoleId, parent.MenuId, parent.ParentMenuId
    FROM @GrantedRoleMenus gr
    JOIN dbo.Menus child ON child.MenuId = gr.MenuId
    JOIN dbo.Menus parent ON parent.MenuId = child.ParentMenuId
    UNION ALL
    SELECT a.RoleId, parent.MenuId, parent.ParentMenuId
    FROM Ancestors a
    JOIN dbo.Menus child ON child.MenuId = a.MenuId
    JOIN dbo.Menus parent ON parent.MenuId = child.ParentMenuId
)
INSERT INTO @GrantedRoleMenus (RoleId, MenuId)
SELECT DISTINCT RoleId, MenuId
FROM Ancestors a
WHERE NOT EXISTS (SELECT 1 FROM @GrantedRoleMenus existing WHERE existing.RoleId = a.RoleId AND existing.MenuId = a.MenuId);

INSERT INTO dbo.RoleMenuPermissions (RoleId, MenuId, CanView, CanAdd, CanEdit, CanDelete, CanApprove, CanExport, CreatedOnUtc)
SELECT r.RoleId, m.MenuId, 1, 1, 1, 1, 1, 1, SYSUTCDATETIME()
FROM dbo.Roles r
CROSS JOIN dbo.Menus m
WHERE ((
        r.RoleCode IN ('SUPER_ADMIN','HOTEL_ADMIN') AND m.ModuleName = 'AdminNavigation'
      )
   OR (
        r.RoleCode = 'OWNER' AND m.ModuleName IN ('AdminNavigation','OwnerNavigation')
      ))
  AND NOT EXISTS (SELECT 1 FROM dbo.RoleMenuPermissions x WHERE x.RoleId = r.RoleId AND x.MenuId = m.MenuId);

INSERT INTO dbo.RoleMenuPermissions (RoleId, MenuId, CanView, CanAdd, CanEdit, CanDelete, CanApprove, CanExport, CreatedOnUtc)
SELECT gr.RoleId, gr.MenuId, 1, 0, 0, 0, 0, 0, SYSUTCDATETIME()
FROM @GrantedRoleMenus gr
WHERE NOT EXISTS (SELECT 1 FROM dbo.RoleMenuPermissions x WHERE x.RoleId = gr.RoleId AND x.MenuId = gr.MenuId);

UPDATE rmp
SET CanView = 0, CanAdd = 0, CanEdit = 0, CanDelete = 0, CanApprove = 0, CanExport = 0
FROM dbo.RoleMenuPermissions rmp
JOIN dbo.Roles r ON r.RoleId = rmp.RoleId
JOIN dbo.Menus m ON m.MenuId = rmp.MenuId
WHERE r.RoleCode = 'CUSTOMER'
  AND m.ModuleName IN ('AdminNavigation','OwnerNavigation');

UPDATE rmp
SET CanView = 0, CanAdd = 0, CanEdit = 0, CanDelete = 0, CanApprove = 0, CanExport = 0
FROM dbo.RoleMenuPermissions rmp
JOIN dbo.Roles r ON r.RoleId = rmp.RoleId
JOIN dbo.Menus m ON m.MenuId = rmp.MenuId
WHERE r.RoleCode IN ('SUPER_ADMIN','HOTEL_ADMIN')
  AND m.ModuleName = 'OwnerNavigation';

UPDATE rmp
SET CanView = 0, CanAdd = 0, CanEdit = 0, CanDelete = 0, CanApprove = 0, CanExport = 0
FROM dbo.RoleMenuPermissions rmp
JOIN dbo.Roles r ON r.RoleId = rmp.RoleId
JOIN dbo.Menus m ON m.MenuId = rmp.MenuId
WHERE r.RoleCode = 'HOUSEKEEPING_STAFF'
  AND m.MenuCode IN ('ADMIN_HOUSEKEEPING_DASHBOARD','ADMIN_ROOM_STATUS_BOARD','ADMIN_ROOM_STATUS_HISTORY');
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_User_GetByIdentifier
    @Identifier NVARCHAR(254)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Normalized NVARCHAR(254) = UPPER(LTRIM(RTRIM(@Identifier)));

    SELECT TOP (1)
        u.UserId, u.FirstName, u.LastName, u.Email, u.PasswordHash, u.Phone, u.IsActive,
        u.UserType, u.UserName, u.NormalizedUserName, u.NormalizedEmail, u.MobileNumber,
        u.FullName, u.IsMfaEnabled, u.AccessFailedCount, u.LockoutEnabled, u.LockoutEndUtc,
        u.LastLoginOnUtc, u.Status, u.IsDeleted
    FROM dbo.Users u
    WHERE u.IsDeleted = 0
      AND (
          u.NormalizedEmail = @Normalized
          OR u.NormalizedUserName = @Normalized
          OR UPPER(u.Email) = @Normalized
          OR UPPER(COALESCE(u.Phone, '')) = @Normalized
          OR UPPER(COALESCE(u.MobileNumber, '')) = @Normalized
      );
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_User_GetById
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1)
        u.UserId, u.FirstName, u.LastName, u.Email, u.PasswordHash, u.Phone, u.IsActive,
        u.UserType, u.UserName, u.NormalizedUserName, u.NormalizedEmail, u.MobileNumber,
        u.FullName, u.IsMfaEnabled, u.AccessFailedCount, u.LockoutEnabled, u.LockoutEndUtc,
        u.LastLoginOnUtc, u.Status, u.IsDeleted
    FROM dbo.Users u
    WHERE u.UserId = @UserId AND u.IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_User_GetRoles
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.RoleId, r.RoleCode, r.RoleName, r.SecurityRank
    FROM dbo.UserRoles ur
    JOIN dbo.Roles r ON r.RoleId = ur.RoleId
    WHERE ur.UserId = @UserId
      AND COALESCE(ur.Status, 'Active') = 'Active'
      AND COALESCE(r.Status, 'Active') = 'Active'
      AND COALESCE(r.IsDeleted, 0) = 0
    ORDER BY r.RoleName;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_User_GetPermissions
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT DISTINCT p.PermissionId, p.PermissionCode, p.PermissionName, p.ModuleName
    FROM dbo.UserRoles ur
    JOIN dbo.Roles r ON r.RoleId = ur.RoleId
    JOIN dbo.RolePermissions rp ON rp.RoleId = r.RoleId AND rp.CanAccess = 1
    JOIN dbo.Permissions p ON p.PermissionId = rp.PermissionId
    WHERE ur.UserId = @UserId
      AND COALESCE(ur.Status, 'Active') = 'Active'
      AND COALESCE(r.Status, 'Active') = 'Active'
      AND p.Status = 'Active'
    ORDER BY p.ModuleName, p.PermissionCode;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_Me_Get
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IsSuperAdmin BIT = CASE WHEN EXISTS (
        SELECT 1
        FROM dbo.UserRoles ur
        JOIN dbo.Roles r ON r.RoleId = ur.RoleId
        WHERE ur.UserId = @UserId AND COALESCE(ur.Status, 'Active') = 'Active' AND r.RoleCode IN ('SUPER_ADMIN')
    ) THEN 1 ELSE 0 END;

    EXEC dbo.sp_IdentityAccess_User_GetById @UserId = @UserId;
    EXEC dbo.sp_IdentityAccess_User_GetRoles @UserId = @UserId;
    EXEC dbo.sp_IdentityAccess_User_GetPermissions @UserId = @UserId;

    IF @IsSuperAdmin = 1
    BEGIN
        SELECT h.HotelId, h.HotelName, CAST(CASE WHEN ROW_NUMBER() OVER (ORDER BY h.HotelName) = 1 THEN 1 ELSE 0 END AS BIT) AS IsPrimaryHotel,
               CAST(1 AS BIT) AS CanAccessHotel, CAST(NULL AS UNIQUEIDENTIFIER) AS DepartmentId, CAST(NULL AS NVARCHAR(150)) AS DepartmentName,
               CAST(NULL AS NVARCHAR(50)) AS EmployeeId, CAST('Super Admin' AS NVARCHAR(100)) AS Designation
        FROM dbo.Hotels h
        WHERE COALESCE(h.IsDeleted, 0) = 0 AND COALESCE(h.Status, 'Active') = 'Active'
        ORDER BY h.HotelName;
    END
    ELSE
    BEGIN
        SELECT h.HotelId, h.HotelName, hsa.IsPrimaryHotel, hsa.CanAccessHotel, hsa.DepartmentId, hd.DepartmentName,
               hsa.EmployeeId, hsa.Designation
        FROM dbo.HotelStaffAssignments hsa
        JOIN dbo.Hotels h ON h.HotelId = hsa.HotelId
        LEFT JOIN dbo.HotelDepartments hd ON hd.Id = hsa.DepartmentId
        WHERE hsa.UserId = @UserId
          AND hsa.CanAccessHotel = 1
          AND hsa.Status = 'Active'
          AND COALESCE(h.IsDeleted, 0) = 0
        ORDER BY hsa.IsPrimaryHotel DESC, h.HotelName;
    END

    IF @IsSuperAdmin = 1
    BEGIN
        SELECT m.MenuId, m.ParentMenuId, m.MenuCode, m.MenuName, m.RoutePath, m.Icon, m.ModuleName,
               m.DisplayOrder, CAST(1 AS BIT) AS CanView, CAST(1 AS BIT) AS CanAdd, CAST(1 AS BIT) AS CanEdit,
               CAST(1 AS BIT) AS CanDelete, CAST(1 AS BIT) AS CanApprove, CAST(1 AS BIT) AS CanExport
        FROM dbo.Menus m
        WHERE m.Status = 'Active' AND m.IsVisible = 1
        ORDER BY COALESCE((SELECT DisplayOrder FROM dbo.Menus p WHERE p.MenuId = m.ParentMenuId), m.DisplayOrder), m.ParentMenuId, m.DisplayOrder;
    END
    ELSE
    BEGIN
        SELECT m.MenuId, m.ParentMenuId, m.MenuCode, m.MenuName, m.RoutePath, m.Icon, m.ModuleName,
               m.DisplayOrder,
               CAST(MAX(CAST(rmp.CanView AS INT)) AS BIT) AS CanView,
               CAST(MAX(CAST(rmp.CanAdd AS INT)) AS BIT) AS CanAdd,
               CAST(MAX(CAST(rmp.CanEdit AS INT)) AS BIT) AS CanEdit,
               CAST(MAX(CAST(rmp.CanDelete AS INT)) AS BIT) AS CanDelete,
               CAST(MAX(CAST(rmp.CanApprove AS INT)) AS BIT) AS CanApprove,
               CAST(MAX(CAST(rmp.CanExport AS INT)) AS BIT) AS CanExport
        FROM dbo.UserRoles ur
        JOIN dbo.RoleMenuPermissions rmp ON rmp.RoleId = ur.RoleId
        JOIN dbo.Menus m ON m.MenuId = rmp.MenuId
        WHERE ur.UserId = @UserId
          AND COALESCE(ur.Status, 'Active') = 'Active'
          AND m.Status = 'Active'
          AND m.IsVisible = 1
          AND rmp.CanView = 1
        GROUP BY m.MenuId, m.ParentMenuId, m.MenuCode, m.MenuName, m.RoutePath, m.Icon, m.ModuleName, m.DisplayOrder
        ORDER BY COALESCE((SELECT DisplayOrder FROM dbo.Menus p WHERE p.MenuId = m.ParentMenuId), m.DisplayOrder), m.ParentMenuId, m.DisplayOrder;
    END
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_LoginActivity_Insert
    @UserId UNIQUEIDENTIFIER = NULL,
    @CustomerAccountId UNIQUEIDENTIFIER = NULL,
    @LoginType NVARCHAR(30),
    @LoginIdentifier NVARCHAR(254) = NULL,
    @IpAddress NVARCHAR(100) = NULL,
    @UserAgent NVARCHAR(500) = NULL,
    @DeviceId NVARCHAR(150) = NULL,
    @LoginStatus NVARCHAR(30),
    @FailureReason NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.LoginActivityLogs (UserId, CustomerAccountId, LoginType, LoginIdentifier, IpAddress, UserAgent, DeviceId, LoginStatus, FailureReason)
    VALUES (@UserId, @CustomerAccountId, @LoginType, @LoginIdentifier, @IpAddress, @UserAgent, @DeviceId, @LoginStatus, @FailureReason);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_User_RecordFailedLogin
    @UserId UNIQUEIDENTIFIER,
    @LockoutThreshold INT = 5,
    @LockoutMinutes INT = 15
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users
    SET AccessFailedCount = AccessFailedCount + 1,
        LockoutEndUtc = CASE WHEN LockoutEnabled = 1 AND AccessFailedCount + 1 >= @LockoutThreshold THEN DATEADD(MINUTE, @LockoutMinutes, SYSUTCDATETIME()) ELSE LockoutEndUtc END,
        Status = CASE WHEN LockoutEnabled = 1 AND AccessFailedCount + 1 >= @LockoutThreshold THEN 'Locked' ELSE Status END,
        IsActive = CASE WHEN LockoutEnabled = 1 AND AccessFailedCount + 1 >= @LockoutThreshold THEN 0 ELSE IsActive END
    WHERE UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_User_RecordSuccessfulLogin
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users
    SET AccessFailedCount = 0,
        LockoutEndUtc = NULL,
        LastLoginOnUtc = SYSUTCDATETIME(),
        Status = CASE WHEN Status = 'Locked' THEN 'Active' ELSE Status END,
        IsActive = 1
    WHERE UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_RefreshToken_Create
    @UserId UNIQUEIDENTIFIER = NULL,
    @CustomerAccountId UNIQUEIDENTIFIER = NULL,
    @TokenHash NVARCHAR(500),
    @DeviceId NVARCHAR(150) = NULL,
    @DeviceName NVARCHAR(150) = NULL,
    @IpAddress NVARCHAR(100) = NULL,
    @UserAgent NVARCHAR(500) = NULL,
    @ExpiresOnUtc DATETIME2(7)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Id UNIQUEIDENTIFIER = NEWID();
    INSERT INTO dbo.RefreshTokens (RefreshTokenId, UserId, CustomerAccountId, Token, TokenHash, DeviceId, DeviceName, IpAddress, UserAgent, ExpiresOnUtc, CreatedOnUtc)
    VALUES (@Id, @UserId, @CustomerAccountId, @TokenHash, @TokenHash, @DeviceId, @DeviceName, @IpAddress, @UserAgent, @ExpiresOnUtc, SYSUTCDATETIME());
    SELECT @Id AS RefreshTokenId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_RefreshToken_Get
    @TokenHash NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1) RefreshTokenId, UserId, CustomerAccountId, TokenHash, ExpiresOnUtc, RevokedOnUtc, CreatedOnUtc, DeviceId, DeviceName, IpAddress, UserAgent
    FROM dbo.RefreshTokens
    WHERE TokenHash = @TokenHash OR Token = @TokenHash
    ORDER BY CreatedOnUtc DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_RefreshToken_Revoke
    @TokenHash NVARCHAR(500),
    @ReplacedByTokenHash NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.RefreshTokens
    SET RevokedOnUtc = COALESCE(RevokedOnUtc, SYSUTCDATETIME()),
        ReplacedBy = COALESCE(@ReplacedByTokenHash, ReplacedBy),
        ReplacedByTokenHash = COALESCE(@ReplacedByTokenHash, ReplacedByTokenHash)
    WHERE TokenHash = @TokenHash OR Token = @TokenHash;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_RefreshToken_RevokeAllForUser
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.RefreshTokens
    SET RevokedOnUtc = COALESCE(RevokedOnUtc, SYSUTCDATETIME())
    WHERE UserId = @UserId AND RevokedOnUtc IS NULL;

    UPDATE dbo.UserSessions
    SET Status = 'Revoked', RevokedOnUtc = COALESCE(RevokedOnUtc, SYSUTCDATETIME()), RevokeReason = COALESCE(RevokeReason, 'Password reset or security action')
    WHERE UserId = @UserId AND Status = 'Active';
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_UserSession_Create
    @UserId UNIQUEIDENTIFIER = NULL,
    @CustomerAccountId UNIQUEIDENTIFIER = NULL,
    @SessionType NVARCHAR(30),
    @IpAddress NVARCHAR(100) = NULL,
    @UserAgent NVARCHAR(500) = NULL,
    @DeviceId NVARCHAR(150) = NULL,
    @ExpiresOnUtc DATETIME2(7) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SessionId UNIQUEIDENTIFIER = NEWID();
    INSERT INTO dbo.UserSessions (SessionId, UserId, CustomerAccountId, SessionType, IpAddress, UserAgent, DeviceId, LastActivityOnUtc, ExpiresOnUtc)
    VALUES (@SessionId, @UserId, @CustomerAccountId, @SessionType, @IpAddress, @UserAgent, @DeviceId, SYSUTCDATETIME(), @ExpiresOnUtc);
    SELECT @SessionId AS SessionId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_User_HasHotelAccess
    @UserId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Allowed BIT = 0;
    IF EXISTS (
        SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId = ur.RoleId
        WHERE ur.UserId = @UserId AND COALESCE(ur.Status, 'Active') = 'Active' AND r.RoleCode = 'SUPER_ADMIN'
    )
        SET @Allowed = 1;
    ELSE IF EXISTS (
        SELECT 1 FROM dbo.HotelStaffAssignments
        WHERE UserId = @UserId AND HotelId = @HotelId AND CanAccessHotel = 1 AND Status = 'Active'
    )
        SET @Allowed = 1;
    SELECT @Allowed AS IsAllowed;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_User_Save
    @UserId UNIQUEIDENTIFIER = NULL,
    @UserType NVARCHAR(30),
    @UserName NVARCHAR(100),
    @Email NVARCHAR(254),
    @MobileNumber NVARCHAR(30) = NULL,
    @PasswordHash NVARCHAR(MAX) = NULL,
    @FullName NVARCHAR(150),
    @FirstName NVARCHAR(100) = NULL,
    @LastName NVARCHAR(100) = NULL,
    @IsMfaEnabled BIT = 0,
    @Status NVARCHAR(20) = 'Active',
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Now DATETIME2(7) = SYSUTCDATETIME();
    DECLARE @NewId UNIQUEIDENTIFIER = COALESCE(@UserId, NEWID());
    DECLARE @NormalizedUserName NVARCHAR(100) = UPPER(LTRIM(RTRIM(@UserName)));
    DECLARE @NormalizedEmail NVARCHAR(254) = UPPER(LTRIM(RTRIM(@Email)));
    DECLARE @Name NVARCHAR(150) = NULLIF(LTRIM(RTRIM(@FullName)), '');
    DECLARE @First NVARCHAR(100) = COALESCE(NULLIF(@FirstName, ''), LEFT(@Name, CHARINDEX(' ', @Name + ' ') - 1));
    DECLARE @Last NVARCHAR(100) = COALESCE(NULLIF(@LastName, ''), NULLIF(LTRIM(SUBSTRING(@Name, LEN(@First) + 1, 150)), ''));

    IF EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = @NewId)
    BEGIN
        UPDATE dbo.Users
        SET UserType = @UserType,
            UserName = @UserName,
            NormalizedUserName = @NormalizedUserName,
            Email = @Email,
            NormalizedEmail = @NormalizedEmail,
            MobileNumber = @MobileNumber,
            Phone = @MobileNumber,
            PasswordHash = COALESCE(@PasswordHash, PasswordHash),
            FullName = @Name,
            FirstName = @First,
            LastName = @Last,
            PasswordChangedOnUtc = CASE WHEN @PasswordHash IS NULL THEN PasswordChangedOnUtc ELSE @Now END,
            IsMfaEnabled = @IsMfaEnabled,
            Status = @Status,
            IsActive = CASE WHEN @Status = 'Active' THEN 1 ELSE 0 END,
            ModifiedBy = @ActorUserId,
            ModifiedOnUtc = @Now
        WHERE UserId = @NewId;

        EXEC dbo.sp_IdentityAccess_Audit_Insert @ActorUserId, 'UserUpdated', 'Users', @NewId, NULL, NULL, NULL, NULL, NULL, NULL;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.Users
        (
            UserId, UserType, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed,
            MobileNumber, MobileConfirmed, PasswordHash, FullName, FirstName, LastName, Phone,
            PasswordChangedOnUtc, IsMfaEnabled, Status, IsActive, CreatedBy, CreatedOnUtc, CreatedAt, IsDeleted
        )
        VALUES
        (
            @NewId, @UserType, @UserName, @NormalizedUserName, @Email, @NormalizedEmail, CASE WHEN @Email IS NULL THEN 0 ELSE 1 END,
            @MobileNumber, CASE WHEN @MobileNumber IS NULL THEN 0 ELSE 1 END, COALESCE(@PasswordHash, ''), @Name, @First, @Last, @MobileNumber,
            CASE WHEN @PasswordHash IS NULL THEN NULL ELSE @Now END, @IsMfaEnabled, @Status, CASE WHEN @Status = 'Active' THEN 1 ELSE 0 END, @ActorUserId, @Now, @Now, 0
        );

        EXEC dbo.sp_IdentityAccess_Audit_Insert @ActorUserId, 'UserCreated', 'Users', @NewId, NULL, NULL, NULL, NULL, NULL, NULL;
    END

    SELECT @NewId AS UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_User_SetRoles
    @UserId UNIQUEIDENTIFIER,
    @Roles dbo.IntListType READONLY,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    UPDATE dbo.UserRoles
    SET Status = 'Inactive'
    WHERE UserId = @UserId AND RoleId NOT IN (SELECT Id FROM @Roles);

    MERGE dbo.UserRoles AS target
    USING (SELECT Id FROM @Roles) AS source
    ON target.UserId = @UserId AND target.RoleId = source.Id
    WHEN MATCHED THEN
        UPDATE SET Status = 'Active', AssignedBy = @ActorUserId, AssignedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN
        INSERT (UserId, RoleId, AssignedBy, AssignedOnUtc, Status)
        VALUES (@UserId, source.Id, @ActorUserId, SYSUTCDATETIME(), 'Active');

    EXEC dbo.sp_IdentityAccess_Audit_Insert @ActorUserId, 'UserRolesChanged', 'Users', @UserId, NULL, NULL, NULL, NULL, NULL, NULL;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_User_SetStatus
    @UserId UNIQUEIDENTIFIER,
    @Status NVARCHAR(20),
    @ActorUserId UNIQUEIDENTIFIER = NULL,
    @Reason NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @PreviousStatus NVARCHAR(20);
    SELECT @PreviousStatus = Status FROM dbo.Users WHERE UserId = @UserId;

    UPDATE dbo.Users
    SET Status = @Status,
        IsActive = CASE WHEN @Status = 'Active' THEN 1 ELSE 0 END,
        LockoutEndUtc = CASE WHEN @Status = 'Active' THEN NULL ELSE LockoutEndUtc END,
        ModifiedBy = @ActorUserId,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE UserId = @UserId;

    DECLARE @TrimmedReason NVARCHAR(500) = NULLIF(LTRIM(RTRIM(@Reason)), '');
    DECLARE @BeforeValue NVARCHAR(MAX) = CASE WHEN @PreviousStatus IS NULL THEN NULL ELSE CONCAT('Status: ', @PreviousStatus) END;
    DECLARE @AfterValue NVARCHAR(MAX) = CONCAT('Status: ', @Status, CASE WHEN @TrimmedReason IS NULL THEN '' ELSE CONCAT('; Reason: ', @TrimmedReason) END);

    EXEC dbo.sp_IdentityAccess_Audit_Insert
        @ActorUserId = @ActorUserId,
        @Action = 'UserStatusChanged',
        @EntityName = 'Users',
        @EntityId = @UserId,
        @BeforeValue = @BeforeValue,
        @AfterValue = @AfterValue;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_User_List
    @Search NVARCHAR(100) = NULL,
    @UserType NVARCHAR(30) = NULL,
    @ExcludeUserType NVARCHAR(30) = NULL,
    @Status NVARCHAR(20) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @PageNumber = CASE WHEN @PageNumber < 1 THEN 1 ELSE @PageNumber END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 25 WHEN @PageSize > 5000 THEN 5000 ELSE @PageSize END;

    DECLARE @ActorMaxRoleRank INT = NULL;
    DECLARE @ActorIsSuperAdmin BIT = 0;

    IF @ActorUserId IS NOT NULL
    BEGIN
        SELECT
            @ActorMaxRoleRank = CASE
                WHEN actorType.UserTypeSecurityRank > COALESCE(actorRoles.RoleSecurityRank, 0) THEN actorType.UserTypeSecurityRank
                ELSE COALESCE(actorRoles.RoleSecurityRank, 0)
            END,
            @ActorIsSuperAdmin = CASE
                WHEN actorType.UserTypeSecurityRank >= 1000 OR COALESCE(actorRoles.IsSuperAdminRole, 0) = 1 THEN 1
                ELSE 0
            END
        FROM dbo.Users actor
        CROSS APPLY (
            SELECT CASE COALESCE(actor.UserType, 'Customer')
                WHEN 'SuperAdmin' THEN 1000
                WHEN 'Owner' THEN 900
                WHEN 'HotelAdmin' THEN 800
                WHEN 'ApiClient' THEN 800
                WHEN 'Manager' THEN 700
                WHEN 'Staff' THEN 300
                WHEN 'Customer' THEN 0
                ELSE 0
            END AS UserTypeSecurityRank
        ) actorType
        OUTER APPLY (
            SELECT
                MAX(COALESCE(r.SecurityRank, 0)) AS RoleSecurityRank,
                MAX(CASE WHEN r.RoleCode = 'SUPER_ADMIN' OR COALESCE(r.SecurityRank, 0) >= 1000 THEN 1 ELSE 0 END) AS IsSuperAdminRole
            FROM dbo.UserRoles ur
            JOIN dbo.Roles r ON r.RoleId = ur.RoleId
            WHERE ur.UserId = actor.UserId
              AND COALESCE(ur.Status, 'Active') = 'Active'
              AND COALESCE(r.Status, 'Active') = 'Active'
              AND COALESCE(r.IsDeleted, 0) = 0
        ) actorRoles
        WHERE actor.UserId = @ActorUserId
          AND COALESCE(actor.IsDeleted, 0) = 0;

        SET @ActorMaxRoleRank = COALESCE(@ActorMaxRoleRank, -1);
        SET @ActorIsSuperAdmin = COALESCE(@ActorIsSuperAdmin, 0);
    END

    ;WITH Filtered AS
    (
        SELECT u.UserId, u.FullName, u.UserName, u.Email, u.MobileNumber, u.UserType, u.Status, u.LastLoginOnUtc,
                u.IsMfaEnabled, u.AccessFailedCount, u.PasswordChangedOnUtc, u.CreatedOnUtc, latestSession.LastActivityOnUtc, u.LockoutEndUtc,
                STRING_AGG(r.RoleName, ', ') WITHIN GROUP (ORDER BY r.RoleName) AS Roles,
                MAX(CASE WHEN hsa.IsPrimaryHotel = 1 THEN h.HotelName END) AS PrimaryHotel,
                MAX(CASE WHEN hsa.IsPrimaryHotel = 1 THEN hd.DepartmentName END) AS Department,
                CASE
                    WHEN userTypeRank.UserTypeSecurityRank > COALESCE(MAX(r.SecurityRank), 0) THEN userTypeRank.UserTypeSecurityRank
                    ELSE COALESCE(MAX(r.SecurityRank), 0)
                END AS HighestRoleRank,
                COUNT(*) OVER () AS TotalCount
        FROM dbo.Users u
        LEFT JOIN dbo.UserRoles ur ON ur.UserId = u.UserId AND COALESCE(ur.Status, 'Active') = 'Active'
        LEFT JOIN dbo.Roles r ON r.RoleId = ur.RoleId
        LEFT JOIN dbo.HotelStaffAssignments hsa ON hsa.UserId = u.UserId AND hsa.Status = 'Active'
        LEFT JOIN dbo.Hotels h ON h.HotelId = hsa.HotelId
        LEFT JOIN dbo.HotelDepartments hd ON hd.Id = hsa.DepartmentId
        OUTER APPLY (
            SELECT MAX(COALESCE(s.LastActivityOnUtc, s.StartedOnUtc)) AS LastActivityOnUtc
            FROM dbo.UserSessions s
            WHERE s.UserId = u.UserId
        ) latestSession
        CROSS APPLY (
            SELECT CASE COALESCE(u.UserType, 'Customer')
                WHEN 'SuperAdmin' THEN 1000
                WHEN 'Owner' THEN 900
                WHEN 'HotelAdmin' THEN 800
                WHEN 'ApiClient' THEN 800
                WHEN 'Manager' THEN 700
                WHEN 'Staff' THEN 300
                WHEN 'Customer' THEN 0
                ELSE 0
            END AS UserTypeSecurityRank
        ) userTypeRank
        OUTER APPLY (
            SELECT MAX(COALESCE(targetRole.SecurityRank, 0)) AS RoleSecurityRank
            FROM dbo.UserRoles targetUr
            INNER JOIN dbo.Roles targetRole ON targetRole.RoleId = targetUr.RoleId
            WHERE targetUr.UserId = u.UserId
              AND COALESCE(targetUr.Status, 'Active') = 'Active'
              AND COALESCE(targetRole.Status, 'Active') = 'Active'
              AND COALESCE(targetRole.IsDeleted, 0) = 0
        ) targetRank
        WHERE u.IsDeleted = 0
          AND (
              @Search IS NULL
              OR u.FullName LIKE '%' + @Search + '%'
              OR u.Email LIKE '%' + @Search + '%'
              OR u.UserName LIKE '%' + @Search + '%'
              OR u.MobileNumber LIKE '%' + @Search + '%'
              OR EXISTS (
                  SELECT 1
                  FROM dbo.UserRoles searchUr
                  INNER JOIN dbo.Roles searchRole ON searchRole.RoleId = searchUr.RoleId
                  WHERE searchUr.UserId = u.UserId
                    AND COALESCE(searchUr.Status, 'Active') = 'Active'
                    AND (searchRole.RoleName LIKE '%' + @Search + '%' OR searchRole.RoleCode LIKE '%' + @Search + '%')
              )
           )
           AND (@UserType IS NULL OR u.UserType = @UserType)
           AND (@ExcludeUserType IS NULL OR COALESCE(u.UserType, '') <> @ExcludeUserType)
           AND (@Status IS NULL OR u.Status = @Status)
           AND (
               @ActorUserId IS NULL
               OR @ActorIsSuperAdmin = 1
               OR CASE
                   WHEN userTypeRank.UserTypeSecurityRank > COALESCE(targetRank.RoleSecurityRank, 0) THEN userTypeRank.UserTypeSecurityRank
                   ELSE COALESCE(targetRank.RoleSecurityRank, 0)
               END < @ActorMaxRoleRank
            )
        GROUP BY u.UserId, u.FullName, u.UserName, u.Email, u.MobileNumber, u.UserType, u.Status, u.LastLoginOnUtc,
                 u.IsMfaEnabled, u.AccessFailedCount, u.PasswordChangedOnUtc, u.CreatedOnUtc, latestSession.LastActivityOnUtc, u.LockoutEndUtc,
                 userTypeRank.UserTypeSecurityRank
    )
    SELECT *
    FROM Filtered
    ORDER BY FullName
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_User_Get
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.sp_IdentityAccess_User_GetById @UserId = @UserId;
    EXEC dbo.sp_IdentityAccess_User_GetRoles @UserId = @UserId;
    EXEC dbo.sp_IdentityAccess_User_GetHotelAccess @UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_Role_List
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @ActorMaxRoleRank INT = NULL;
    DECLARE @ActorIsSuperAdmin BIT = 0;

    IF @ActorUserId IS NOT NULL
    BEGIN
        SELECT
            @ActorMaxRoleRank = CASE
                WHEN actorType.UserTypeSecurityRank > COALESCE(actorRoles.RoleSecurityRank, 0) THEN actorType.UserTypeSecurityRank
                ELSE COALESCE(actorRoles.RoleSecurityRank, 0)
            END,
            @ActorIsSuperAdmin = CASE
                WHEN actorType.UserTypeSecurityRank >= 1000 OR COALESCE(actorRoles.IsSuperAdminRole, 0) = 1 THEN 1
                ELSE 0
            END
        FROM dbo.Users actor
        CROSS APPLY (
            SELECT CASE COALESCE(actor.UserType, 'Customer')
                WHEN 'SuperAdmin' THEN 1000
                WHEN 'Owner' THEN 900
                WHEN 'HotelAdmin' THEN 800
                WHEN 'ApiClient' THEN 800
                WHEN 'Manager' THEN 700
                WHEN 'Staff' THEN 300
                WHEN 'Customer' THEN 0
                ELSE 0
            END AS UserTypeSecurityRank
        ) actorType
        OUTER APPLY (
            SELECT
                MAX(COALESCE(r.SecurityRank, 0)) AS RoleSecurityRank,
                MAX(CASE WHEN r.RoleCode = 'SUPER_ADMIN' OR COALESCE(r.SecurityRank, 0) >= 1000 THEN 1 ELSE 0 END) AS IsSuperAdminRole
            FROM dbo.UserRoles ur
            JOIN dbo.Roles r ON r.RoleId = ur.RoleId
            WHERE ur.UserId = actor.UserId
              AND COALESCE(ur.Status, 'Active') = 'Active'
              AND COALESCE(r.Status, 'Active') = 'Active'
              AND COALESCE(r.IsDeleted, 0) = 0
        ) actorRoles
        WHERE actor.UserId = @ActorUserId
          AND COALESCE(actor.IsDeleted, 0) = 0;

        SET @ActorMaxRoleRank = COALESCE(@ActorMaxRoleRank, -1);
        SET @ActorIsSuperAdmin = COALESCE(@ActorIsSuperAdmin, 0);
    END

    SELECT r.RoleId, r.RoleCode, r.RoleName, r.Description, r.IsSystemRole, r.SecurityRank, r.Status,
           COUNT(DISTINCT ur.UserId) AS UserCount,
           COUNT(DISTINCT rp.PermissionId) AS PermissionCount
    FROM dbo.Roles r
    LEFT JOIN dbo.UserRoles ur ON ur.RoleId = r.RoleId AND COALESCE(ur.Status, 'Active') = 'Active'
    LEFT JOIN dbo.RolePermissions rp ON rp.RoleId = r.RoleId AND rp.CanAccess = 1
    WHERE COALESCE(r.IsDeleted, 0) = 0
      AND (
          @ActorUserId IS NULL
          OR @ActorIsSuperAdmin = 1
          OR COALESCE(r.SecurityRank, 0) < @ActorMaxRoleRank
      )
    GROUP BY r.RoleId, r.RoleCode, r.RoleName, r.Description, r.IsSystemRole, r.SecurityRank, r.Status
    ORDER BY r.RoleName;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_Role_Save
    @RoleId INT = NULL,
    @RoleCode NVARCHAR(50),
    @RoleName NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @IsSystemRole BIT = 0,
    @Status NVARCHAR(20) = 'Active',
    @SecurityRank INT = NULL,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @ResolvedRoleId INT = @RoleId;
    IF @ResolvedRoleId IS NULL
        SELECT @ResolvedRoleId = RoleId FROM dbo.Roles WHERE RoleCode = @RoleCode AND IsDeleted = 0;

    IF @ResolvedRoleId IS NULL
    BEGIN
        SELECT @ResolvedRoleId = ISNULL(MAX(RoleId), 0) + 1 FROM dbo.Roles;
        INSERT INTO dbo.Roles (RoleId, RoleCode, RoleName, Description, IsSystemRole, SecurityRank, Status, CreatedBy, CreatedOnUtc, IsDeleted)
        VALUES (@ResolvedRoleId, UPPER(@RoleCode), @RoleName, @Description, @IsSystemRole, COALESCE(@SecurityRank, 0), @Status, @ActorUserId, SYSUTCDATETIME(), 0);
        EXEC dbo.sp_IdentityAccess_Audit_Insert @ActorUserId, 'RoleCreated', 'Roles', @ResolvedRoleId, NULL, NULL, NULL, NULL, NULL, NULL;
    END
    ELSE
    BEGIN
        UPDATE dbo.Roles
        SET RoleCode = UPPER(@RoleCode), RoleName = @RoleName, Description = @Description, IsSystemRole = @IsSystemRole,
            SecurityRank = COALESCE(@SecurityRank, SecurityRank), Status = @Status, ModifiedBy = @ActorUserId, ModifiedOnUtc = SYSUTCDATETIME()
        WHERE RoleId = @ResolvedRoleId;
        EXEC dbo.sp_IdentityAccess_Audit_Insert @ActorUserId, 'RoleUpdated', 'Roles', @ResolvedRoleId, NULL, NULL, NULL, NULL, NULL, NULL;
    END

    SELECT @ResolvedRoleId AS RoleId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_Permission_List
AS
BEGIN
    SET NOCOUNT ON;
    SELECT PermissionId, PermissionCode, PermissionName, ModuleName, Description, DisplayOrder, Status
    FROM dbo.Permissions
    ORDER BY ModuleName, DisplayOrder, PermissionCode;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_RolePermissions_Get
    @RoleId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.PermissionId, p.PermissionCode, p.PermissionName, p.ModuleName, p.DisplayOrder,
           CAST(COALESCE(rp.CanAccess, 0) AS BIT) AS CanAccess
    FROM dbo.Permissions p
    LEFT JOIN dbo.RolePermissions rp ON rp.PermissionId = p.PermissionId AND rp.RoleId = @RoleId
    WHERE p.Status = 'Active'
    ORDER BY p.ModuleName, p.DisplayOrder, p.PermissionCode;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_RolePermissions_Set
    @RoleId INT,
    @Permissions dbo.RolePermissionListType READONLY,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    MERGE dbo.RolePermissions AS target
    USING (SELECT PermissionId, CanAccess FROM @Permissions) AS source
    ON target.RoleId = @RoleId AND target.PermissionId = source.PermissionId
    WHEN MATCHED THEN UPDATE SET CanAccess = source.CanAccess
    WHEN NOT MATCHED THEN INSERT (RoleId, PermissionId, CanAccess, CreatedBy, CreatedOnUtc)
        VALUES (@RoleId, source.PermissionId, source.CanAccess, @ActorUserId, SYSUTCDATETIME());

    UPDATE dbo.RolePermissions
    SET CanAccess = 0
    WHERE RoleId = @RoleId AND PermissionId NOT IN (SELECT PermissionId FROM @Permissions);

    EXEC dbo.sp_IdentityAccess_Audit_Insert @ActorUserId, 'RolePermissionsChanged', 'Roles', @RoleId, NULL, NULL, NULL, NULL, NULL, NULL;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_Menu_List
AS
BEGIN
    SET NOCOUNT ON;
    SELECT MenuId,
           ParentMenuId,
           MenuCode,
           MenuName,
           RoutePath,
           Icon,
           ModuleName,
           DisplayOrder,
           IsVisible,
           Status,
           CAST(0 AS BIT) AS CanView,
           CAST(0 AS BIT) AS CanAdd,
           CAST(0 AS BIT) AS CanEdit,
           CAST(0 AS BIT) AS CanDelete,
           CAST(0 AS BIT) AS CanApprove,
           CAST(0 AS BIT) AS CanExport
    FROM dbo.Menus
    ORDER BY COALESCE(ParentMenuId, MenuId), DisplayOrder, MenuName;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_RoleMenuPermissions_Get
    @RoleId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT m.MenuId, m.ParentMenuId, m.MenuCode, m.MenuName, m.RoutePath, m.Icon, m.ModuleName, m.DisplayOrder,
           CAST(COALESCE(rmp.CanView, 0) AS BIT) AS CanView,
           CAST(COALESCE(rmp.CanAdd, 0) AS BIT) AS CanAdd,
           CAST(COALESCE(rmp.CanEdit, 0) AS BIT) AS CanEdit,
           CAST(COALESCE(rmp.CanDelete, 0) AS BIT) AS CanDelete,
           CAST(COALESCE(rmp.CanApprove, 0) AS BIT) AS CanApprove,
           CAST(COALESCE(rmp.CanExport, 0) AS BIT) AS CanExport
    FROM dbo.Menus m
    LEFT JOIN dbo.RoleMenuPermissions rmp ON rmp.MenuId = m.MenuId AND rmp.RoleId = @RoleId
    WHERE m.Status = 'Active'
    ORDER BY COALESCE(m.ParentMenuId, m.MenuId), m.DisplayOrder, m.MenuName;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_RoleMenuPermissions_Set
    @RoleId INT,
    @Menus dbo.MenuPermissionListType READONLY,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    MERGE dbo.RoleMenuPermissions AS target
    USING (SELECT * FROM @Menus) AS source
    ON target.RoleId = @RoleId AND target.MenuId = source.MenuId
    WHEN MATCHED THEN UPDATE SET CanView = source.CanView, CanAdd = source.CanAdd, CanEdit = source.CanEdit, CanDelete = source.CanDelete, CanApprove = source.CanApprove, CanExport = source.CanExport
    WHEN NOT MATCHED THEN INSERT (RoleId, MenuId, CanView, CanAdd, CanEdit, CanDelete, CanApprove, CanExport, CreatedBy, CreatedOnUtc)
        VALUES (@RoleId, source.MenuId, source.CanView, source.CanAdd, source.CanEdit, source.CanDelete, source.CanApprove, source.CanExport, @ActorUserId, SYSUTCDATETIME());

    UPDATE dbo.RoleMenuPermissions
    SET CanView = 0, CanAdd = 0, CanEdit = 0, CanDelete = 0, CanApprove = 0, CanExport = 0
    WHERE RoleId = @RoleId AND MenuId NOT IN (SELECT MenuId FROM @Menus);

    EXEC dbo.sp_IdentityAccess_Audit_Insert @ActorUserId, 'MenuPermissionsChanged', 'Roles', @RoleId, NULL, NULL, NULL, NULL, NULL, NULL;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_User_GetHotelAccess
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT h.HotelId, h.HotelName, hsa.Id AS AssignmentId, hsa.EmployeeId, hsa.DepartmentId, hd.DepartmentName,
           hsa.Designation, CAST(COALESCE(hsa.CanAccessHotel, 0) AS BIT) AS CanAccessHotel,
           CAST(COALESCE(hsa.IsPrimaryHotel, 0) AS BIT) AS IsPrimaryHotel, COALESCE(hsa.Status, 'Inactive') AS Status
    FROM dbo.Hotels h
    LEFT JOIN dbo.HotelStaffAssignments hsa ON hsa.HotelId = h.HotelId AND hsa.UserId = @UserId
    LEFT JOIN dbo.HotelDepartments hd ON hd.Id = hsa.DepartmentId
    WHERE COALESCE(h.IsDeleted, 0) = 0
    ORDER BY h.HotelName;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_User_SetHotelAccess
    @UserId UNIQUEIDENTIFIER,
    @Hotels dbo.HotelAccessListType READONLY,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = @UserId AND UserType = 'Customer')
        THROW 51000, 'Customer users cannot receive hotel staff access.', 1;

    IF (SELECT COUNT(*) FROM @Hotels WHERE IsPrimaryHotel = 1 AND CanAccessHotel = 1) > 1
        THROW 51001, 'Only one primary hotel is allowed.', 1;

    UPDATE dbo.HotelStaffAssignments
    SET CanAccessHotel = 0, IsPrimaryHotel = 0, Status = 'Inactive', ModifiedBy = @ActorUserId, ModifiedOnUtc = SYSUTCDATETIME()
    WHERE UserId = @UserId AND HotelId NOT IN (SELECT HotelId FROM @Hotels);

    MERGE dbo.HotelStaffAssignments AS target
    USING (SELECT * FROM @Hotels) AS source
    ON target.UserId = @UserId AND target.HotelId = source.HotelId
    WHEN MATCHED THEN UPDATE SET
        EmployeeId = source.EmployeeId,
        DepartmentId = source.DepartmentId,
        Designation = source.Designation,
        CanAccessHotel = source.CanAccessHotel,
        IsPrimaryHotel = source.IsPrimaryHotel,
        Status = CASE WHEN source.CanAccessHotel = 1 THEN 'Active' ELSE 'Inactive' END,
        ModifiedBy = @ActorUserId,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT (HotelId, UserId, EmployeeId, DepartmentId, Designation, CanAccessHotel, IsPrimaryHotel, Status, CreatedBy, CreatedOnUtc)
        VALUES (source.HotelId, @UserId, source.EmployeeId, source.DepartmentId, source.Designation, source.CanAccessHotel, source.IsPrimaryHotel, CASE WHEN source.CanAccessHotel = 1 THEN 'Active' ELSE 'Inactive' END, @ActorUserId, SYSUTCDATETIME());

    EXEC dbo.sp_IdentityAccess_Audit_Insert @ActorUserId, 'HotelAccessChanged', 'Users', @UserId, NULL, NULL, NULL, NULL, NULL, NULL;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_CustomerOtp_Create
    @MobileNumber NVARCHAR(30) = NULL,
    @Email NVARCHAR(254) = NULL,
    @OtpHash NVARCHAR(500),
    @Purpose NVARCHAR(30),
    @ExpiresOnUtc DATETIME2(7)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Id UNIQUEIDENTIFIER = NEWID();
    INSERT INTO dbo.CustomerOtpRequests (Id, MobileNumber, Email, OtpHash, Purpose, ExpiresOnUtc)
    VALUES (@Id, @MobileNumber, @Email, @OtpHash, @Purpose, @ExpiresOnUtc);
    SELECT @Id AS OtpRequestId, @ExpiresOnUtc AS ExpiresOnUtc;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_CustomerOtp_Get
    @OtpRequestId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1) Id AS OtpRequestId, MobileNumber, Email, OtpHash, Purpose, ExpiresOnUtc, VerifiedOnUtc, AttemptCount, IsUsed, CreatedOnUtc
    FROM dbo.CustomerOtpRequests
    WHERE Id = @OtpRequestId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_CustomerOtp_MarkAttempt
    @OtpRequestId UNIQUEIDENTIFIER,
    @IsVerified BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.CustomerOtpRequests
    SET AttemptCount = AttemptCount + CASE WHEN @IsVerified = 1 THEN 0 ELSE 1 END,
        VerifiedOnUtc = CASE WHEN @IsVerified = 1 THEN SYSUTCDATETIME() ELSE VerifiedOnUtc END,
        IsUsed = CASE WHEN @IsVerified = 1 THEN 1 ELSE IsUsed END
    WHERE Id = @OtpRequestId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_StaffMfaChallenge_Create
    @UserId UNIQUEIDENTIFIER,
    @OtpHash NVARCHAR(500),
    @ExpiresOnUtc DATETIME2(7),
    @DeviceId NVARCHAR(150) = NULL,
    @IpAddress NVARCHAR(100) = NULL,
    @UserAgent NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.StaffMfaChallenges
    SET IsUsed = 1
    WHERE UserId = @UserId
      AND IsUsed = 0
      AND VerifiedOnUtc IS NULL
      AND ExpiresOnUtc > SYSUTCDATETIME();

    DECLARE @Id UNIQUEIDENTIFIER = NEWID();
    INSERT INTO dbo.StaffMfaChallenges (Id, UserId, OtpHash, ExpiresOnUtc, DeviceId, IpAddress, UserAgent)
    VALUES (@Id, @UserId, @OtpHash, @ExpiresOnUtc, @DeviceId, @IpAddress, @UserAgent);

    SELECT @Id AS MfaChallengeId, @ExpiresOnUtc AS ExpiresOnUtc;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_StaffMfaChallenge_Get
    @MfaChallengeId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        Id AS MfaChallengeId,
        UserId,
        OtpHash,
        ExpiresOnUtc,
        VerifiedOnUtc,
        AttemptCount,
        IsUsed,
        DeviceId,
        IpAddress,
        UserAgent,
        CreatedOnUtc
    FROM dbo.StaffMfaChallenges
    WHERE Id = @MfaChallengeId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_StaffMfaChallenge_MarkAttempt
    @MfaChallengeId UNIQUEIDENTIFIER,
    @IsVerified BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.StaffMfaChallenges
    SET AttemptCount = AttemptCount + CASE WHEN @IsVerified = 1 THEN 0 ELSE 1 END,
        VerifiedOnUtc = CASE WHEN @IsVerified = 1 THEN SYSUTCDATETIME() ELSE VerifiedOnUtc END,
        IsUsed = CASE WHEN @IsVerified = 1 THEN 1 ELSE IsUsed END
    WHERE Id = @MfaChallengeId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_CustomerAccount_GetOrCreate
    @MobileNumber NVARCHAR(30) = NULL,
    @Email NVARCHAR(254) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AccountId UNIQUEIDENTIFIER;
    DECLARE @UserId UNIQUEIDENTIFIER;
    DECLARE @RoleId INT = (SELECT TOP (1) RoleId FROM dbo.Roles WHERE RoleCode = 'CUSTOMER');

    SELECT TOP (1) @AccountId = CustomerAccountId, @UserId = UserId
    FROM dbo.CustomerAccounts
    WHERE (@MobileNumber IS NOT NULL AND MobileNumber = @MobileNumber)
       OR (@Email IS NOT NULL AND Email = @Email);

    IF @AccountId IS NULL
    BEGIN
        SET @AccountId = NEWID();
        SET @UserId = NEWID();
        DECLARE @EmailValue NVARCHAR(254) = COALESCE(@Email, CONCAT('customer-', CONVERT(NVARCHAR(36), @UserId), '@customers.atithi.local'));
        DECLARE @Name NVARCHAR(150) = COALESCE(@MobileNumber, @Email, 'Customer');

        INSERT INTO dbo.Users (UserId, UserType, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed, MobileNumber, MobileConfirmed, PasswordHash, FullName, FirstName, LastName, Phone, IsMfaEnabled, Status, IsActive, CreatedOnUtc, CreatedAt, IsDeleted)
        VALUES (@UserId, 'Customer', COALESCE(@MobileNumber, @EmailValue), UPPER(COALESCE(@MobileNumber, @EmailValue)), @EmailValue, UPPER(@EmailValue), CASE WHEN @Email IS NULL THEN 0 ELSE 1 END, @MobileNumber, CASE WHEN @MobileNumber IS NULL THEN 0 ELSE 1 END, '', @Name, @Name, NULL, @MobileNumber, 0, 'Active', 1, SYSUTCDATETIME(), SYSUTCDATETIME(), 0);

        IF @RoleId IS NOT NULL
            INSERT INTO dbo.UserRoles (UserId, RoleId, Status) VALUES (@UserId, @RoleId, 'Active');

        INSERT INTO dbo.CustomerAccounts (CustomerAccountId, UserId, MobileNumber, Email, IsMobileVerified, IsEmailVerified, Status)
        VALUES (@AccountId, @UserId, @MobileNumber, @Email, CASE WHEN @MobileNumber IS NULL THEN 0 ELSE 1 END, CASE WHEN @Email IS NULL THEN 0 ELSE 1 END, 'Active');
    END
    ELSE
    BEGIN
        UPDATE dbo.CustomerAccounts
        SET LastLoginOnUtc = SYSUTCDATETIME(),
            IsMobileVerified = CASE WHEN @MobileNumber IS NULL THEN IsMobileVerified ELSE 1 END,
            IsEmailVerified = CASE WHEN @Email IS NULL THEN IsEmailVerified ELSE 1 END
        WHERE CustomerAccountId = @AccountId;
    END

    SELECT ca.CustomerAccountId, ca.UserId, ca.CustomerId, ca.GuestId, ca.MobileNumber, ca.Email, ca.Status, ca.LastLoginOnUtc
    FROM dbo.CustomerAccounts ca
    WHERE ca.CustomerAccountId = @AccountId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_PasswordReset_Create
    @UserId UNIQUEIDENTIFIER,
    @TokenHash NVARCHAR(500),
    @ExpiresOnUtc DATETIME2(7),
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @IpAddress NVARCHAR(100) = NULL,
    @UserAgent NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Id UNIQUEIDENTIFIER = NEWID();
    INSERT INTO dbo.PasswordResetTokens (Id, UserId, TokenHash, ExpiresOnUtc, CreatedBy, IpAddress, UserAgent)
    VALUES (@Id, @UserId, @TokenHash, @ExpiresOnUtc, @CreatedBy, @IpAddress, @UserAgent);
    SELECT @Id AS PasswordResetTokenId, @ExpiresOnUtc AS ExpiresOnUtc;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_PasswordReset_Get
    @TokenHash NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1) Id, UserId, TokenHash, ExpiresOnUtc, UsedOnUtc, CreatedOnUtc
    FROM dbo.PasswordResetTokens
    WHERE TokenHash = @TokenHash
    ORDER BY CreatedOnUtc DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_Password_Update
    @UserId UNIQUEIDENTIFIER,
    @PasswordHash NVARCHAR(MAX),
    @TokenHash NVARCHAR(500) = NULL,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users
    SET PasswordHash = @PasswordHash,
        AccessFailedCount = 0,
        LockoutEndUtc = NULL,
        PasswordChangedOnUtc = SYSUTCDATETIME(),
        Status = 'Active',
        IsActive = 1,
        ModifiedBy = @ActorUserId,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE UserId = @UserId;

    IF @TokenHash IS NOT NULL
        UPDATE dbo.PasswordResetTokens SET UsedOnUtc = SYSUTCDATETIME() WHERE TokenHash = @TokenHash AND UsedOnUtc IS NULL;

    EXEC dbo.sp_IdentityAccess_RefreshToken_RevokeAllForUser @UserId = @UserId;
    EXEC dbo.sp_IdentityAccess_Audit_Insert @ActorUserId, 'PasswordReset', 'Users', @UserId, NULL, NULL, NULL, NULL, NULL, NULL;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_CustomerAccounts_List
    @Search NVARCHAR(100) = NULL,
    @Status NVARCHAR(20) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SET @PageNumber = CASE WHEN @PageNumber < 1 THEN 1 ELSE @PageNumber END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 25 WHEN @PageSize > 5000 THEN 5000 ELSE @PageSize END;

    SELECT ca.CustomerAccountId, u.UserId, ca.CustomerId, ca.GuestId,
           u.FullName, u.UserName, COALESCE(u.UserType, 'Customer') AS UserType,
           u.Email AS UserEmail, u.MobileNumber AS UserMobileNumber,
           CAST(CASE WHEN u.UserId IS NULL THEN 0 ELSE 1 END AS BIT) AS HasLinkedUser,
           ca.MobileNumber, ca.Email, ca.IsMobileVerified, ca.IsEmailVerified,
           u.Status AS UserStatus, ca.Status,
           COALESCE(u.LastLoginOnUtc, ca.LastLoginOnUtc) AS LastLoginOnUtc,
           COALESCE(u.IsMfaEnabled, 0) AS IsMfaEnabled,
           COALESCE(u.AccessFailedCount, 0) AS AccessFailedCount,
           u.PasswordChangedOnUtc,
           latestSession.LastActivityOnUtc,
           u.LockoutEndUtc,
           roles.Roles,
           ca.CreatedOnUtc,
           COUNT(*) OVER () AS TotalCount
    FROM dbo.CustomerAccounts ca
    LEFT JOIN dbo.Users u ON u.UserId = ca.UserId AND COALESCE(u.IsDeleted, 0) = 0
    OUTER APPLY (
        SELECT STRING_AGG(r.RoleName, ', ') WITHIN GROUP (ORDER BY r.RoleName) AS Roles
        FROM dbo.UserRoles ur
        INNER JOIN dbo.Roles r ON r.RoleId = ur.RoleId
        WHERE ur.UserId = u.UserId
          AND COALESCE(ur.Status, 'Active') = 'Active'
          AND COALESCE(r.Status, 'Active') = 'Active'
          AND COALESCE(r.IsDeleted, 0) = 0
    ) roles
    OUTER APPLY (
        SELECT MAX(COALESCE(s.LastActivityOnUtc, s.StartedOnUtc)) AS LastActivityOnUtc
        FROM dbo.UserSessions s
        WHERE s.UserId = ca.UserId
           OR s.CustomerAccountId = ca.CustomerAccountId
    ) latestSession
    WHERE (
        @Search IS NULL
        OR ca.MobileNumber LIKE '%' + @Search + '%'
        OR ca.Email LIKE '%' + @Search + '%'
        OR u.FullName LIKE '%' + @Search + '%'
        OR u.UserName LIKE '%' + @Search + '%'
    )
      AND (@Status IS NULL OR COALESCE(u.Status, ca.Status) = @Status)
    ORDER BY ca.CreatedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_LoginActivity_List
    @Search NVARCHAR(100) = NULL,
    @Status NVARCHAR(30) = NULL,
    @FromDate DATETIME2(7) = NULL,
    @ToDate DATETIME2(7) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SELECT l.Id, l.UserId, u.FullName, l.CustomerAccountId, l.LoginType, l.LoginIdentifier, l.IpAddress, l.UserAgent, l.DeviceId, l.LoginStatus, l.FailureReason, l.CreatedOnUtc,
           COUNT(*) OVER () AS TotalCount
    FROM dbo.LoginActivityLogs l
    LEFT JOIN dbo.Users u ON u.UserId = l.UserId
    WHERE (@Search IS NULL OR l.LoginIdentifier LIKE '%' + @Search + '%' OR u.FullName LIKE '%' + @Search + '%')
      AND (@Status IS NULL OR l.LoginStatus = @Status)
      AND (@FromDate IS NULL OR l.CreatedOnUtc >= @FromDate)
      AND (@ToDate IS NULL OR l.CreatedOnUtc < @ToDate)
    ORDER BY l.CreatedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_UserSessions_List
    @Search NVARCHAR(100) = NULL,
    @Status NVARCHAR(20) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @ActorMaxRoleRank INT = NULL;
    DECLARE @ActorIsSuperAdmin BIT = 0;

    IF @ActorUserId IS NOT NULL
    BEGIN
        SELECT
            @ActorMaxRoleRank = CASE
                WHEN actorType.UserTypeSecurityRank > COALESCE(actorRoles.RoleSecurityRank, 0) THEN actorType.UserTypeSecurityRank
                ELSE COALESCE(actorRoles.RoleSecurityRank, 0)
            END,
            @ActorIsSuperAdmin = CASE
                WHEN actorType.UserTypeSecurityRank >= 1000 OR COALESCE(actorRoles.IsSuperAdminRole, 0) = 1 THEN 1
                ELSE 0
            END
        FROM dbo.Users actor
        CROSS APPLY (
            SELECT CASE COALESCE(actor.UserType, 'Customer')
                WHEN 'SuperAdmin' THEN 1000
                WHEN 'Owner' THEN 900
                WHEN 'HotelAdmin' THEN 800
                WHEN 'ApiClient' THEN 800
                WHEN 'Manager' THEN 700
                WHEN 'Staff' THEN 300
                WHEN 'Customer' THEN 0
                ELSE 0
            END AS UserTypeSecurityRank
        ) actorType
        OUTER APPLY (
            SELECT
                MAX(COALESCE(r.SecurityRank, 0)) AS RoleSecurityRank,
                MAX(CASE WHEN r.RoleCode = 'SUPER_ADMIN' OR COALESCE(r.SecurityRank, 0) >= 1000 THEN 1 ELSE 0 END) AS IsSuperAdminRole
            FROM dbo.UserRoles ur
            JOIN dbo.Roles r ON r.RoleId = ur.RoleId
            WHERE ur.UserId = actor.UserId
              AND COALESCE(ur.Status, 'Active') = 'Active'
              AND COALESCE(r.Status, 'Active') = 'Active'
              AND COALESCE(r.IsDeleted, 0) = 0
        ) actorRoles
        WHERE actor.UserId = @ActorUserId
          AND COALESCE(actor.IsDeleted, 0) = 0;

        SET @ActorMaxRoleRank = COALESCE(@ActorMaxRoleRank, -1);
        SET @ActorIsSuperAdmin = COALESCE(@ActorIsSuperAdmin, 0);
    END

    SELECT s.SessionId, s.UserId, u.FullName, s.CustomerAccountId, s.SessionType, s.IpAddress, s.UserAgent, s.DeviceId, s.StartedOnUtc, s.LastActivityOnUtc, s.ExpiresOnUtc, s.RevokedOnUtc, s.RevokeReason, s.Status,
           CASE
               WHEN userTypeRank.UserTypeSecurityRank > COALESCE(targetRank.RoleSecurityRank, 0) THEN userTypeRank.UserTypeSecurityRank
               ELSE COALESCE(targetRank.RoleSecurityRank, 0)
           END AS HighestRoleRank,
           COUNT(*) OVER () AS TotalCount
    FROM dbo.UserSessions s
    LEFT JOIN dbo.Users u ON u.UserId = s.UserId
    CROSS APPLY (
        SELECT CASE COALESCE(u.UserType, 'Customer')
            WHEN 'SuperAdmin' THEN 1000
            WHEN 'Owner' THEN 900
            WHEN 'HotelAdmin' THEN 800
            WHEN 'ApiClient' THEN 800
            WHEN 'Manager' THEN 700
            WHEN 'Staff' THEN 300
            WHEN 'Customer' THEN 0
            ELSE 0
        END AS UserTypeSecurityRank
    ) userTypeRank
    OUTER APPLY (
        SELECT MAX(COALESCE(r.SecurityRank, 0)) AS RoleSecurityRank
        FROM dbo.UserRoles ur
        INNER JOIN dbo.Roles r ON r.RoleId = ur.RoleId
        WHERE ur.UserId = s.UserId
          AND COALESCE(ur.Status, 'Active') = 'Active'
          AND COALESCE(r.Status, 'Active') = 'Active'
          AND COALESCE(r.IsDeleted, 0) = 0
    ) targetRank
    WHERE (@Search IS NULL OR u.FullName LIKE '%' + @Search + '%' OR s.IpAddress LIKE '%' + @Search + '%')
      AND (@Status IS NULL OR s.Status = @Status)
      AND (
          @ActorUserId IS NULL
          OR @ActorIsSuperAdmin = 1
          OR CASE
              WHEN userTypeRank.UserTypeSecurityRank > COALESCE(targetRank.RoleSecurityRank, 0) THEN userTypeRank.UserTypeSecurityRank
              ELSE COALESCE(targetRank.RoleSecurityRank, 0)
          END < @ActorMaxRoleRank
      )
    ORDER BY s.StartedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_UserSession_Get
    @SessionId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1)
           s.SessionId, s.UserId, u.FullName, s.CustomerAccountId, s.SessionType, s.IpAddress, s.UserAgent, s.DeviceId, s.StartedOnUtc, s.LastActivityOnUtc, s.ExpiresOnUtc, s.RevokedOnUtc, s.RevokeReason, s.Status,
           CASE
               WHEN userTypeRank.UserTypeSecurityRank > COALESCE(targetRank.RoleSecurityRank, 0) THEN userTypeRank.UserTypeSecurityRank
               ELSE COALESCE(targetRank.RoleSecurityRank, 0)
           END AS HighestRoleRank,
           0 AS TotalCount
    FROM dbo.UserSessions s
    LEFT JOIN dbo.Users u ON u.UserId = s.UserId
    CROSS APPLY (
        SELECT CASE COALESCE(u.UserType, 'Customer')
            WHEN 'SuperAdmin' THEN 1000
            WHEN 'Owner' THEN 900
            WHEN 'HotelAdmin' THEN 800
            WHEN 'ApiClient' THEN 800
            WHEN 'Manager' THEN 700
            WHEN 'Staff' THEN 300
            WHEN 'Customer' THEN 0
            ELSE 0
        END AS UserTypeSecurityRank
    ) userTypeRank
    OUTER APPLY (
        SELECT MAX(COALESCE(r.SecurityRank, 0)) AS RoleSecurityRank
        FROM dbo.UserRoles ur
        INNER JOIN dbo.Roles r ON r.RoleId = ur.RoleId
        WHERE ur.UserId = s.UserId
          AND COALESCE(ur.Status, 'Active') = 'Active'
          AND COALESCE(r.Status, 'Active') = 'Active'
          AND COALESCE(r.IsDeleted, 0) = 0
    ) targetRank
    WHERE s.SessionId = @SessionId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_UserSession_Revoke
    @SessionId UNIQUEIDENTIFIER,
    @Reason NVARCHAR(500) = NULL,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @ActorUserId IS NULL
        THROW 51000, 'Authenticated actor is required to revoke sessions.', 1;

    DECLARE @TargetUserId UNIQUEIDENTIFIER;
    DECLARE @ActorMaxRoleRank INT = NULL;
    DECLARE @ActorIsSuperAdmin BIT = 0;
    DECLARE @TargetRoleRank INT = 0;
    DECLARE @TargetUserTypeRank INT = 0;
    DECLARE @TargetMaxRank INT = 0;

    SELECT @TargetUserId = UserId
    FROM dbo.UserSessions
    WHERE SessionId = @SessionId;

    IF @@ROWCOUNT = 0
        THROW 51001, 'Session was not found.', 1;

    SELECT
        @ActorMaxRoleRank = CASE
            WHEN actorType.UserTypeSecurityRank > COALESCE(actorRoles.RoleSecurityRank, 0) THEN actorType.UserTypeSecurityRank
            ELSE COALESCE(actorRoles.RoleSecurityRank, 0)
        END,
        @ActorIsSuperAdmin = CASE
            WHEN actorType.UserTypeSecurityRank >= 1000 OR COALESCE(actorRoles.IsSuperAdminRole, 0) = 1 THEN 1
            ELSE 0
        END
    FROM dbo.Users actor
    CROSS APPLY (
        SELECT CASE COALESCE(actor.UserType, 'Customer')
            WHEN 'SuperAdmin' THEN 1000
            WHEN 'Owner' THEN 900
            WHEN 'HotelAdmin' THEN 800
            WHEN 'ApiClient' THEN 800
            WHEN 'Manager' THEN 700
            WHEN 'Staff' THEN 300
            WHEN 'Customer' THEN 0
            ELSE 0
        END AS UserTypeSecurityRank
    ) actorType
    OUTER APPLY (
        SELECT
            MAX(COALESCE(r.SecurityRank, 0)) AS RoleSecurityRank,
            MAX(CASE WHEN r.RoleCode = 'SUPER_ADMIN' OR COALESCE(r.SecurityRank, 0) >= 1000 THEN 1 ELSE 0 END) AS IsSuperAdminRole
        FROM dbo.UserRoles ur
        JOIN dbo.Roles r ON r.RoleId = ur.RoleId
        WHERE ur.UserId = actor.UserId
          AND COALESCE(ur.Status, 'Active') = 'Active'
          AND COALESCE(r.Status, 'Active') = 'Active'
          AND COALESCE(r.IsDeleted, 0) = 0
    ) actorRoles
    WHERE actor.UserId = @ActorUserId
      AND COALESCE(actor.IsDeleted, 0) = 0;

    SET @ActorMaxRoleRank = COALESCE(@ActorMaxRoleRank, -1);
    SET @ActorIsSuperAdmin = COALESCE(@ActorIsSuperAdmin, 0);

    IF @TargetUserId IS NOT NULL AND @ActorIsSuperAdmin = 0
    BEGIN
        SELECT @TargetUserTypeRank = CASE COALESCE(UserType, 'Customer')
            WHEN 'SuperAdmin' THEN 1000
            WHEN 'Owner' THEN 900
            WHEN 'HotelAdmin' THEN 800
            WHEN 'ApiClient' THEN 800
            WHEN 'Manager' THEN 700
            WHEN 'Staff' THEN 300
            WHEN 'Customer' THEN 0
            ELSE 0
        END
        FROM dbo.Users
        WHERE UserId = @TargetUserId;

        SELECT @TargetRoleRank = COALESCE(MAX(COALESCE(r.SecurityRank, 0)), 0)
        FROM dbo.UserRoles ur
        JOIN dbo.Roles r ON r.RoleId = ur.RoleId
        WHERE ur.UserId = @TargetUserId
          AND COALESCE(ur.Status, 'Active') = 'Active'
          AND COALESCE(r.Status, 'Active') = 'Active'
          AND COALESCE(r.IsDeleted, 0) = 0;

        SET @TargetMaxRank = CASE WHEN @TargetUserTypeRank > @TargetRoleRank THEN @TargetUserTypeRank ELSE @TargetRoleRank END;

        IF @TargetMaxRank >= @ActorMaxRoleRank
            THROW 51002, 'Cannot revoke sessions for users at this role level.', 1;
    END

    UPDATE dbo.UserSessions
    SET Status = 'Revoked', RevokedOnUtc = COALESCE(RevokedOnUtc, SYSUTCDATETIME()), RevokeReason = @Reason
    WHERE SessionId = @SessionId;
    EXEC dbo.sp_IdentityAccess_Audit_Insert @ActorUserId, 'SessionRevoked', 'UserSessions', @SessionId, NULL, NULL, NULL, NULL, NULL, NULL;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_Audit_Insert
    @ActorUserId UNIQUEIDENTIFIER = NULL,
    @Action NVARCHAR(100),
    @EntityName NVARCHAR(100),
    @EntityId SQL_VARIANT = NULL,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @CorrelationId NVARCHAR(100) = NULL,
    @IpAddress NVARCHAR(100) = NULL,
    @UserAgent NVARCHAR(500) = NULL,
    @BeforeValue NVARCHAR(MAX) = NULL,
    @AfterValue NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.AuditLogs (UserId, ActionType, EntityName, EntityId, HotelId, TraceId, IpAddress, UserAgent, OldValueJson, NewValueJson)
    VALUES (@ActorUserId, @Action, @EntityName, CONVERT(NVARCHAR(100), @EntityId), @HotelId, @CorrelationId, @IpAddress, @UserAgent, @BeforeValue, @AfterValue);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_Audit_List
    @Search NVARCHAR(100) = NULL,
    @Status NVARCHAR(20) = NULL,
    @Action NVARCHAR(100) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SELECT a.Id AS AuditLogId, a.UserId AS ActorUserId, u.FullName AS ActorName, a.ActionType AS Action, a.EntityName, a.EntityId, a.HotelId, h.HotelName, a.TraceId AS CorrelationId, a.IpAddress, a.UserAgent, a.OldValueJson AS BeforeValue, a.NewValueJson AS AfterValue, a.CreatedOnUtc,
           COUNT(*) OVER () AS TotalCount
    FROM dbo.AuditLogs a
    LEFT JOIN dbo.Users u ON u.UserId = a.UserId
    LEFT JOIN dbo.Hotels h ON h.HotelId = a.HotelId
    WHERE (@Search IS NULL OR a.EntityName LIKE '%' + @Search + '%' OR a.EntityId LIKE '%' + @Search + '%' OR u.FullName LIKE '%' + @Search + '%')
      AND (@Action IS NULL OR a.ActionType = @Action)
    ORDER BY a.CreatedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO
