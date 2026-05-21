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
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Roles_Status')
    ALTER TABLE dbo.Roles WITH NOCHECK ADD CONSTRAINT CK_Roles_Status CHECK (Status IN ('Active','Inactive'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Roles_RoleCode' AND object_id = OBJECT_ID('dbo.Roles'))
    CREATE UNIQUE INDEX UX_Roles_RoleCode ON dbo.Roles (RoleCode) WHERE IsDeleted = 0 AND RoleCode IS NOT NULL;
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditLogs_Action_Date' AND object_id = OBJECT_ID('dbo.AuditLogs'))
    CREATE INDEX IX_AuditLogs_Action_Date ON dbo.AuditLogs (Action, CreatedOnUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditLogs_Actor_Date' AND object_id = OBJECT_ID('dbo.AuditLogs'))
    CREATE INDEX IX_AuditLogs_Actor_Date ON dbo.AuditLogs (ActorUserId, CreatedOnUtc);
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

DECLARE @SeedRoles TABLE (RoleCode NVARCHAR(50), RoleName NVARCHAR(100), Description NVARCHAR(500), IsSystemRole BIT);
INSERT INTO @SeedRoles (RoleCode, RoleName, Description, IsSystemRole)
VALUES
('SUPER_ADMIN', 'Admin', 'Platform-wide administrator with all permissions.', 1),
('OWNER', 'Owner', 'Tenant or hotel-group owner.', 1),
('HOTEL_ADMIN', 'Hotel Admin', 'Property administrator for hotel setup and operations.', 1),
('GENERAL_MANAGER', 'General Manager', 'General manager with operational and reporting access.', 1),
('FRONT_DESK', 'Front Desk', 'Front office reservations, check-in, checkout, and payment collection.', 1),
('RESERVATION_STAFF', 'Reservation Staff', 'Reservation handling and booking operations.', 1),
('ACCOUNTANT', 'Accountant', 'Billing, payment, invoice, refund, and tax reporting access.', 1),
('HOUSEKEEPING_SUPERVISOR', 'Housekeeping Supervisor', 'Housekeeping assignment, inspection, and reports.', 1),
('HOUSEKEEPING_STAFF', 'Housekeeping Staff', 'Housekeeping task execution.', 1),
('MAINTENANCE_SUPERVISOR', 'Maintenance Supervisor', 'Maintenance assignment and monitoring.', 1),
('MAINTENANCE_STAFF', 'Maintenance Staff', 'Maintenance task execution.', 1),
('CUSTOMER', 'Customer', 'Customer self-service account.', 1),
('STAFF', 'Staff', 'Generic staff role retained for compatibility.', 1);

MERGE dbo.Roles AS target
USING @SeedRoles AS source
ON target.RoleCode = source.RoleCode OR target.RoleName = source.RoleName
WHEN MATCHED THEN
    UPDATE SET RoleCode = source.RoleCode, Description = source.Description, IsSystemRole = source.IsSystemRole, Status = 'Active';

DECLARE @CurrentMaxRoleId INT = (SELECT ISNULL(MAX(RoleId), 0) FROM dbo.Roles);

INSERT INTO dbo.Roles (RoleId, RoleCode, RoleName, Description, IsSystemRole, Status, CreatedOnUtc, IsDeleted)
SELECT @CurrentMaxRoleId + ROW_NUMBER() OVER (ORDER BY source.RoleCode),
       source.RoleCode, source.RoleName, source.Description, source.IsSystemRole, 'Active', SYSUTCDATETIME(), 0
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
('booking.export','Export bookings','Booking',80),
('payment.view','View payments','Payment',100),
('payment.collect','Collect payment','Payment',110),
('payment.refund','Refund payment','Payment',120),
('payment.adjust','Adjust payment','Payment',130),
('payment.print-receipt','Print receipt','Payment',140),
('payment.export','Export payments','Payment',150),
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
('room.assignment.create','Assign room','Room / Housekeeping',340),
('room.block.create','Block room','Room / Housekeeping',350),
('room.block.release','Release room block','Room / Housekeeping',360),
('housekeeping.task.view','View housekeeping tasks','Room / Housekeeping',370),
('housekeeping.task.assign','Assign housekeeping tasks','Room / Housekeeping',380),
('housekeeping.task.start','Start housekeeping task','Room / Housekeeping',390),
('housekeeping.task.complete','Complete housekeeping task','Room / Housekeeping',400),
('housekeeping.task.inspect','Inspect housekeeping task','Room / Housekeeping',410),
('housekeeping.task.fail-inspection','Fail housekeeping inspection','Room / Housekeeping',420),
('maintenance.request.view','View maintenance requests','Maintenance',500),
('maintenance.request.assign','Assign maintenance requests','Maintenance',510),
('maintenance.request.start','Start maintenance request','Maintenance',520),
('maintenance.request.complete','Complete maintenance request','Maintenance',530),
('maintenance.request.update','Update maintenance request','Maintenance',540),
('report.booking.view','View booking report','Reports',600),
('report.revenue.view','View revenue report','Reports',610),
('report.payment.view','View payment report','Reports',620),
('report.tax.view','View tax report','Reports',630),
('report.audit.view','View audit report','Reports',640),
('report.occupancy.view','View occupancy report','Reports',650),
('report.housekeeping.view','View housekeeping report','Reports',660),
('report.export','Export reports','Reports',670),
('guest.view','View guests','Guest',700),
('guest.edit','Edit guests','Guest',710),
('folio.view','View folio','Billing',800),
('folio.post-charge','Post folio charge','Billing',810),
('invoice.view','View invoice','Billing',820),
('invoice.print','Print invoice','Billing',830),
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
('audit.view','View audit logs','Security',1020);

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

DECLARE @RolePermissionSeed TABLE (RoleCode NVARCHAR(50), PermissionCode NVARCHAR(100));
INSERT INTO @RolePermissionSeed (RoleCode, PermissionCode)
VALUES
('FRONT_DESK','booking.view'),('FRONT_DESK','booking.create'),('FRONT_DESK','booking.edit'),('FRONT_DESK','booking.cancel'),('FRONT_DESK','checkin.perform'),('FRONT_DESK','checkout.perform'),('FRONT_DESK','payment.collect'),('FRONT_DESK','guest.view'),('FRONT_DESK','guest.edit'),('FRONT_DESK','room.assignment.create'),('FRONT_DESK','folio.view'),('FRONT_DESK','folio.post-charge'),
('RESERVATION_STAFF','booking.view'),('RESERVATION_STAFF','booking.create'),('RESERVATION_STAFF','booking.edit'),('RESERVATION_STAFF','booking.cancel'),('RESERVATION_STAFF','booking.export'),('RESERVATION_STAFF','guest.view'),('RESERVATION_STAFF','guest.edit'),
('ACCOUNTANT','payment.view'),('ACCOUNTANT','payment.collect'),('ACCOUNTANT','payment.refund'),('ACCOUNTANT','invoice.view'),('ACCOUNTANT','invoice.print'),('ACCOUNTANT','report.payment.view'),('ACCOUNTANT','report.revenue.view'),('ACCOUNTANT','report.tax.view'),('ACCOUNTANT','folio.view'),
('HOUSEKEEPING_STAFF','housekeeping.task.view'),('HOUSEKEEPING_STAFF','housekeeping.task.start'),('HOUSEKEEPING_STAFF','housekeeping.task.complete'),('HOUSEKEEPING_STAFF','room.view'),('HOUSEKEEPING_STAFF','room.status-update'),
('HOUSEKEEPING_SUPERVISOR','housekeeping.task.view'),('HOUSEKEEPING_SUPERVISOR','housekeeping.task.assign'),('HOUSEKEEPING_SUPERVISOR','housekeeping.task.inspect'),('HOUSEKEEPING_SUPERVISOR','housekeeping.task.fail-inspection'),('HOUSEKEEPING_SUPERVISOR','room.status-update'),('HOUSEKEEPING_SUPERVISOR','report.housekeeping.view'),
('MAINTENANCE_STAFF','maintenance.request.view'),('MAINTENANCE_STAFF','maintenance.request.start'),('MAINTENANCE_STAFF','maintenance.request.complete'),('MAINTENANCE_STAFF','room.view'),
('MAINTENANCE_SUPERVISOR','maintenance.request.view'),('MAINTENANCE_SUPERVISOR','maintenance.request.assign'),('MAINTENANCE_SUPERVISOR','maintenance.request.update'),('MAINTENANCE_SUPERVISOR','room.view'),
('GENERAL_MANAGER','booking.view'),('GENERAL_MANAGER','payment.view'),('GENERAL_MANAGER','payment.refund'),('GENERAL_MANAGER','report.booking.view'),('GENERAL_MANAGER','report.revenue.view'),('GENERAL_MANAGER','report.occupancy.view'),('GENERAL_MANAGER','checkout.with-balance'),('GENERAL_MANAGER','checkin.with-balance'),('GENERAL_MANAGER','room.view'),
('STAFF','booking.view'),('STAFF','checkin.view'),('STAFF','checkout.view'),('STAFF','room.view'),
('CUSTOMER','booking.view');

INSERT INTO dbo.RolePermissions (RoleId, PermissionId, CanAccess, CreatedOnUtc)
SELECT r.RoleId, p.PermissionId, 1, SYSUTCDATETIME()
FROM @RolePermissionSeed seed
JOIN dbo.Roles r ON r.RoleCode = seed.RoleCode
JOIN dbo.Permissions p ON p.PermissionCode = seed.PermissionCode
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.RolePermissions rp WHERE rp.RoleId = r.RoleId AND rp.PermissionId = p.PermissionId
);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuCode = 'USER_SECURITY')
BEGIN
    INSERT INTO dbo.Menus (MenuCode, MenuName, RoutePath, Icon, ModuleName, DisplayOrder)
    VALUES ('USER_SECURITY', 'User & Security', NULL, 'shield', 'Security', 10);
END
GO

DECLARE @Parent UNIQUEIDENTIFIER = (SELECT MenuId FROM dbo.Menus WHERE MenuCode = 'USER_SECURITY');
DECLARE @SeedMenus TABLE (MenuCode NVARCHAR(100), MenuName NVARCHAR(150), RoutePath NVARCHAR(250), Icon NVARCHAR(100), DisplayOrder INT);
INSERT INTO @SeedMenus (MenuCode, MenuName, RoutePath, Icon, DisplayOrder)
VALUES
('SECURITY_USERS','Users','/admin/identity-access','users',10),
('SECURITY_ROLES','Roles','/admin/identity-access','badge',20),
('SECURITY_PERMISSIONS','Permissions','/admin/identity-access','key',30),
('SECURITY_ROLE_PERMISSIONS','Role Permissions','/admin/identity-access','list-checks',40),
('SECURITY_MENU_PERMISSIONS','Menu Permissions','/admin/identity-access','menu',50),
('SECURITY_HOTEL_ACCESS','Hotel Access','/admin/identity-access','hotel',60),
('SECURITY_CUSTOMER_ACCOUNTS','Customer Accounts','/admin/identity-access','user-round',70),
('SECURITY_LOGIN_ACTIVITY','Login Activity','/admin/identity-access','activity',80),
('SECURITY_ACTIVE_SESSIONS','Active Sessions','/admin/identity-access','monitor',90);

MERGE dbo.Menus AS target
USING @SeedMenus AS source
ON target.MenuCode = source.MenuCode
WHEN MATCHED THEN
    UPDATE SET ParentMenuId = @Parent, MenuName = source.MenuName, RoutePath = source.RoutePath, Icon = source.Icon, ModuleName = 'Security', DisplayOrder = source.DisplayOrder, IsVisible = 1, Status = 'Active'
WHEN NOT MATCHED THEN
    INSERT (ParentMenuId, MenuCode, MenuName, RoutePath, Icon, ModuleName, DisplayOrder, IsVisible, Status)
    VALUES (@Parent, source.MenuCode, source.MenuName, source.RoutePath, source.Icon, 'Security', source.DisplayOrder, 1, 'Active');
GO

INSERT INTO dbo.RoleMenuPermissions (RoleId, MenuId, CanView, CanAdd, CanEdit, CanDelete, CanApprove, CanExport, CreatedOnUtc)
SELECT r.RoleId, m.MenuId, 1, 1, 1, 1, 1, 1, SYSUTCDATETIME()
FROM dbo.Roles r
CROSS JOIN dbo.Menus m
WHERE r.RoleCode IN ('SUPER_ADMIN','OWNER','HOTEL_ADMIN')
  AND m.ModuleName = 'Security'
  AND NOT EXISTS (SELECT 1 FROM dbo.RoleMenuPermissions x WHERE x.RoleId = r.RoleId AND x.MenuId = m.MenuId);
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
    SELECT r.RoleId, r.RoleCode, r.RoleName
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
            IsMfaEnabled, Status, IsActive, CreatedBy, CreatedOnUtc, CreatedAt, IsDeleted
        )
        VALUES
        (
            @NewId, @UserType, @UserName, @NormalizedUserName, @Email, @NormalizedEmail, CASE WHEN @Email IS NULL THEN 0 ELSE 1 END,
            @MobileNumber, CASE WHEN @MobileNumber IS NULL THEN 0 ELSE 1 END, COALESCE(@PasswordHash, ''), @Name, @First, @Last, @MobileNumber,
            @IsMfaEnabled, @Status, CASE WHEN @Status = 'Active' THEN 1 ELSE 0 END, @ActorUserId, @Now, @Now, 0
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
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users
    SET Status = @Status,
        IsActive = CASE WHEN @Status = 'Active' THEN 1 ELSE 0 END,
        LockoutEndUtc = CASE WHEN @Status = 'Active' THEN NULL ELSE LockoutEndUtc END,
        ModifiedBy = @ActorUserId,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE UserId = @UserId;

    EXEC dbo.sp_IdentityAccess_Audit_Insert @ActorUserId, 'UserStatusChanged', 'Users', @UserId, NULL, NULL, NULL, NULL, NULL, NULL;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_User_List
    @Search NVARCHAR(100) = NULL,
    @UserType NVARCHAR(30) = NULL,
    @Status NVARCHAR(20) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SET @PageNumber = CASE WHEN @PageNumber < 1 THEN 1 ELSE @PageNumber END;
    SET @PageSize = CASE WHEN @PageSize < 1 OR @PageSize > 200 THEN 25 ELSE @PageSize END;

    ;WITH Filtered AS
    (
        SELECT u.UserId, u.FullName, u.UserName, u.Email, u.MobileNumber, u.UserType, u.Status, u.LastLoginOnUtc,
               STRING_AGG(r.RoleName, ', ') WITHIN GROUP (ORDER BY r.RoleName) AS Roles,
               MAX(CASE WHEN hsa.IsPrimaryHotel = 1 THEN h.HotelName END) AS PrimaryHotel,
               MAX(CASE WHEN hsa.IsPrimaryHotel = 1 THEN hd.DepartmentName END) AS Department,
               COUNT(*) OVER () AS TotalCount
        FROM dbo.Users u
        LEFT JOIN dbo.UserRoles ur ON ur.UserId = u.UserId AND COALESCE(ur.Status, 'Active') = 'Active'
        LEFT JOIN dbo.Roles r ON r.RoleId = ur.RoleId
        LEFT JOIN dbo.HotelStaffAssignments hsa ON hsa.UserId = u.UserId AND hsa.Status = 'Active'
        LEFT JOIN dbo.Hotels h ON h.HotelId = hsa.HotelId
        LEFT JOIN dbo.HotelDepartments hd ON hd.Id = hsa.DepartmentId
        WHERE u.IsDeleted = 0
          AND (@Search IS NULL OR u.FullName LIKE '%' + @Search + '%' OR u.Email LIKE '%' + @Search + '%' OR u.UserName LIKE '%' + @Search + '%' OR u.MobileNumber LIKE '%' + @Search + '%')
          AND (@UserType IS NULL OR u.UserType = @UserType)
          AND (@Status IS NULL OR u.Status = @Status)
        GROUP BY u.UserId, u.FullName, u.UserName, u.Email, u.MobileNumber, u.UserType, u.Status, u.LastLoginOnUtc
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
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.RoleId, r.RoleCode, r.RoleName, r.Description, r.IsSystemRole, r.Status,
           COUNT(DISTINCT ur.UserId) AS UserCount,
           COUNT(DISTINCT rp.PermissionId) AS PermissionCount
    FROM dbo.Roles r
    LEFT JOIN dbo.UserRoles ur ON ur.RoleId = r.RoleId AND COALESCE(ur.Status, 'Active') = 'Active'
    LEFT JOIN dbo.RolePermissions rp ON rp.RoleId = r.RoleId AND rp.CanAccess = 1
    WHERE COALESCE(r.IsDeleted, 0) = 0
    GROUP BY r.RoleId, r.RoleCode, r.RoleName, r.Description, r.IsSystemRole, r.Status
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
        INSERT INTO dbo.Roles (RoleId, RoleCode, RoleName, Description, IsSystemRole, Status, CreatedBy, CreatedOnUtc, IsDeleted)
        VALUES (@ResolvedRoleId, UPPER(@RoleCode), @RoleName, @Description, @IsSystemRole, @Status, @ActorUserId, SYSUTCDATETIME(), 0);
        EXEC dbo.sp_IdentityAccess_Audit_Insert @ActorUserId, 'RoleCreated', 'Roles', @ResolvedRoleId, NULL, NULL, NULL, NULL, NULL, NULL;
    END
    ELSE
    BEGIN
        UPDATE dbo.Roles
        SET RoleCode = UPPER(@RoleCode), RoleName = @RoleName, Description = @Description, IsSystemRole = @IsSystemRole,
            Status = @Status, ModifiedBy = @ActorUserId, ModifiedOnUtc = SYSUTCDATETIME()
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
    SELECT MenuId, ParentMenuId, MenuCode, MenuName, RoutePath, Icon, ModuleName, DisplayOrder, IsVisible, Status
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
    @PageNumber INT = 1,
    @PageSize INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ca.CustomerAccountId, ca.UserId, ca.CustomerId, ca.GuestId, ca.MobileNumber, ca.Email, ca.IsMobileVerified, ca.IsEmailVerified, ca.Status, ca.LastLoginOnUtc, ca.CreatedOnUtc,
           COUNT(*) OVER () AS TotalCount
    FROM dbo.CustomerAccounts ca
    WHERE (@Search IS NULL OR ca.MobileNumber LIKE '%' + @Search + '%' OR ca.Email LIKE '%' + @Search + '%')
    ORDER BY ca.CreatedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_LoginActivity_List
    @Search NVARCHAR(100) = NULL,
    @Status NVARCHAR(30) = NULL,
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
    ORDER BY l.CreatedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_UserSessions_List
    @Search NVARCHAR(100) = NULL,
    @Status NVARCHAR(20) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SELECT s.SessionId, s.UserId, u.FullName, s.CustomerAccountId, s.SessionType, s.IpAddress, s.UserAgent, s.DeviceId, s.StartedOnUtc, s.LastActivityOnUtc, s.ExpiresOnUtc, s.RevokedOnUtc, s.RevokeReason, s.Status,
           COUNT(*) OVER () AS TotalCount
    FROM dbo.UserSessions s
    LEFT JOIN dbo.Users u ON u.UserId = s.UserId
    WHERE (@Search IS NULL OR u.FullName LIKE '%' + @Search + '%' OR s.IpAddress LIKE '%' + @Search + '%')
      AND (@Status IS NULL OR s.Status = @Status)
    ORDER BY s.StartedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_UserSession_Revoke
    @SessionId UNIQUEIDENTIFIER,
    @Reason NVARCHAR(500) = NULL,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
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
    INSERT INTO dbo.AuditLogs (ActorUserId, Action, EntityName, EntityId, HotelId, CorrelationId, IpAddress, UserAgent, BeforeValue, AfterValue)
    VALUES (@ActorUserId, @Action, @EntityName, CONVERT(NVARCHAR(100), @EntityId), @HotelId, @CorrelationId, @IpAddress, @UserAgent, @BeforeValue, @AfterValue);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_Audit_List
    @Search NVARCHAR(100) = NULL,
    @Action NVARCHAR(100) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SELECT a.AuditLogId, a.ActorUserId, u.FullName AS ActorName, a.Action, a.EntityName, a.EntityId, a.HotelId, h.HotelName, a.CorrelationId, a.IpAddress, a.UserAgent, a.BeforeValue, a.AfterValue, a.CreatedOnUtc,
           COUNT(*) OVER () AS TotalCount
    FROM dbo.AuditLogs a
    LEFT JOIN dbo.Users u ON u.UserId = a.ActorUserId
    LEFT JOIN dbo.Hotels h ON h.HotelId = a.HotelId
    WHERE (@Search IS NULL OR a.EntityName LIKE '%' + @Search + '%' OR a.EntityId LIKE '%' + @Search + '%' OR u.FullName LIKE '%' + @Search + '%')
      AND (@Action IS NULL OR a.Action = @Action)
    ORDER BY a.CreatedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO
