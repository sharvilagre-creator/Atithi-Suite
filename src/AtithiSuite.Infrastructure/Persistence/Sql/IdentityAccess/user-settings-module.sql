/* User Settings module: self-service profile, preferences, contact verification, and activity. */

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.UserDisplayPreferences', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserDisplayPreferences
    (
        UserDisplayPreferenceId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_UserDisplayPreferences PRIMARY KEY DEFAULT NEWID(),
        UserId UNIQUEIDENTIFIER NOT NULL,
        DateFormat NVARCHAR(20) NOT NULL CONSTRAINT DF_UserDisplayPreferences_DateFormat DEFAULT N'dd-MM-yyyy',
        TimeFormat NVARCHAR(20) NOT NULL CONSTRAINT DF_UserDisplayPreferences_TimeFormat DEFAULT N'12-hour',
        Theme NVARCHAR(20) NOT NULL CONSTRAINT DF_UserDisplayPreferences_Theme DEFAULT N'System',
        DefaultLandingPage NVARCHAR(100) NULL,
        RowsPerPage INT NOT NULL CONSTRAINT DF_UserDisplayPreferences_RowsPerPage DEFAULT 20,
        DefaultHotelIdsJson NVARCHAR(MAX) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_UserDisplayPreferences_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT FK_UserDisplayPreferences_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId),
        CONSTRAINT UQ_UserDisplayPreferences_UserId UNIQUE (UserId)
    );
END
GO

IF COL_LENGTH('dbo.UserDisplayPreferences', 'DefaultLandingPage') IS NULL
    ALTER TABLE dbo.UserDisplayPreferences ADD DefaultLandingPage NVARCHAR(100) NULL;
GO

IF COL_LENGTH('dbo.UserDisplayPreferences', 'RowsPerPage') IS NULL
    ALTER TABLE dbo.UserDisplayPreferences ADD RowsPerPage INT NOT NULL CONSTRAINT DF_UserDisplayPreferences_RowsPerPage DEFAULT 20;
GO

IF COL_LENGTH('dbo.UserDisplayPreferences', 'DefaultHotelIdsJson') IS NULL
    ALTER TABLE dbo.UserDisplayPreferences ADD DefaultHotelIdsJson NVARCHAR(MAX) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_UserDisplayPreferences_DateFormat')
    ALTER TABLE dbo.UserDisplayPreferences ADD CONSTRAINT CK_UserDisplayPreferences_DateFormat CHECK (DateFormat IN (N'dd-MM-yyyy', N'yyyy-MM-dd', N'dd/MM/yyyy'));
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_UserDisplayPreferences_TimeFormat')
    ALTER TABLE dbo.UserDisplayPreferences ADD CONSTRAINT CK_UserDisplayPreferences_TimeFormat CHECK (TimeFormat IN (N'12-hour', N'24-hour'));
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_UserDisplayPreferences_Theme')
    ALTER TABLE dbo.UserDisplayPreferences ADD CONSTRAINT CK_UserDisplayPreferences_Theme CHECK (Theme IN (N'System', N'Light', N'Dark'));
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_UserDisplayPreferences_RowsPerPage')
    ALTER TABLE dbo.UserDisplayPreferences ADD CONSTRAINT CK_UserDisplayPreferences_RowsPerPage CHECK (RowsPerPage BETWEEN 1 AND 100);
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_UserDisplayPreferences_DefaultHotelIdsJson')
    ALTER TABLE dbo.UserDisplayPreferences ADD CONSTRAINT CK_UserDisplayPreferences_DefaultHotelIdsJson CHECK (DefaultHotelIdsJson IS NULL OR ISJSON(DefaultHotelIdsJson) = 1);
GO

IF OBJECT_ID('dbo.PendingContactVerifications', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.PendingContactVerifications
    (
        PendingContactVerificationId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_PendingContactVerifications PRIMARY KEY DEFAULT NEWID(),
        UserId UNIQUEIDENTIFIER NOT NULL,
        ContactType NVARCHAR(20) NOT NULL,
        PendingValue NVARCHAR(320) NOT NULL,
        PendingNormalizedValue NVARCHAR(320) NOT NULL,
        VerificationHash NVARCHAR(500) NOT NULL,
        DeliveryChannel NVARCHAR(20) NOT NULL,
        Purpose NVARCHAR(80) NOT NULL CONSTRAINT DF_PendingContactVerifications_Purpose DEFAULT N'UserSettingsContactChange',
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PendingContactVerifications_Status DEFAULT N'Pending',
        ExpiresOnUtc DATETIME2(7) NOT NULL,
        AttemptCount INT NOT NULL CONSTRAINT DF_PendingContactVerifications_AttemptCount DEFAULT 0,
        MaxAttempts INT NOT NULL CONSTRAINT DF_PendingContactVerifications_MaxAttempts DEFAULT 5,
        RequestedFromIp NVARCHAR(100) NULL,
        RequestedUserAgent NVARCHAR(500) NULL,
        VerifiedOnUtc DATETIME2(7) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_PendingContactVerifications_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT FK_PendingContactVerifications_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_PendingContactVerifications_ContactType')
    ALTER TABLE dbo.PendingContactVerifications ADD CONSTRAINT CK_PendingContactVerifications_ContactType CHECK (ContactType IN (N'Email', N'Mobile'));
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_PendingContactVerifications_DeliveryChannel')
    ALTER TABLE dbo.PendingContactVerifications ADD CONSTRAINT CK_PendingContactVerifications_DeliveryChannel CHECK (DeliveryChannel IN (N'Email', N'SMS', N'WhatsApp'));
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_PendingContactVerifications_Status')
    ALTER TABLE dbo.PendingContactVerifications ADD CONSTRAINT CK_PendingContactVerifications_Status CHECK (Status IN (N'Pending', N'Verified', N'Expired', N'Cancelled', N'Failed'));
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PendingContactVerifications_Active' AND object_id = OBJECT_ID('dbo.PendingContactVerifications'))
    CREATE UNIQUE INDEX IX_PendingContactVerifications_Active ON dbo.PendingContactVerifications(UserId, ContactType) WHERE Status = N'Pending';
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserSettings_Profile_Get
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
           u.UserId,
           u.FullName,
           u.UserName,
           u.Email,
           COALESCE(u.EmailConfirmed, 0) AS EmailConfirmed,
           pendingEmail.PendingValue AS PendingEmail,
           u.MobileNumber,
           COALESCE(u.MobileConfirmed, 0) AS MobileConfirmed,
           pendingMobile.PendingValue AS PendingMobileNumber,
           u.ProfileImageUrl,
           COALESCE(u.UserType, N'Staff') AS UserType,
           roleNames.RoleNames,
           roleNames.RoleCodes,
           primaryHotel.HotelId AS PrimaryHotelId,
           primaryHotel.HotelName AS PrimaryHotelName,
           primaryHotel.DepartmentName,
           primaryHotel.Designation,
           COALESCE(u.Status, CASE WHEN COALESCE(u.IsActive, 0) = 1 THEN N'Active' ELSE N'Inactive' END) AS Status,
           u.RowVersion
    FROM dbo.Users u
    OUTER APPLY (
        SELECT STRING_AGG(r.RoleName, N',') WITHIN GROUP (ORDER BY r.RoleName, r.RoleCode) AS RoleNames,
               STRING_AGG(r.RoleCode, N',') WITHIN GROUP (ORDER BY r.RoleName, r.RoleCode) AS RoleCodes
        FROM dbo.UserRoles ur
        INNER JOIN dbo.Roles r ON r.RoleId = ur.RoleId
        WHERE ur.UserId = u.UserId
          AND COALESCE(ur.Status, N'Active') = N'Active'
          AND COALESCE(r.Status, N'Active') = N'Active'
          AND COALESCE(r.IsDeleted, 0) = 0
    ) roleNames
    OUTER APPLY (
        SELECT TOP (1) h.HotelId, h.HotelName, hd.DepartmentName, hsa.Designation
        FROM dbo.HotelStaffAssignments hsa
        INNER JOIN dbo.Hotels h ON h.HotelId = hsa.HotelId
        LEFT JOIN dbo.HotelDepartments hd ON hd.Id = hsa.DepartmentId
        WHERE hsa.UserId = u.UserId
          AND hsa.CanAccessHotel = 1
          AND hsa.Status = N'Active'
          AND COALESCE(h.IsDeleted, 0) = 0
        ORDER BY hsa.IsPrimaryHotel DESC, h.HotelName
    ) primaryHotel
    OUTER APPLY (
        SELECT TOP (1) PendingValue
        FROM dbo.PendingContactVerifications
        WHERE UserId = u.UserId
          AND ContactType = N'Email'
          AND Status = N'Pending'
        ORDER BY CreatedOnUtc DESC
    ) pendingEmail
    OUTER APPLY (
        SELECT TOP (1) PendingValue
        FROM dbo.PendingContactVerifications
        WHERE UserId = u.UserId
          AND ContactType = N'Mobile'
          AND Status = N'Pending'
        ORDER BY CreatedOnUtc DESC
    ) pendingMobile
    WHERE u.UserId = @UserId
      AND COALESCE(u.IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserSettings_Profile_Update
    @UserId UNIQUEIDENTIFIER,
    @FullName NVARCHAR(150),
    @ProfileImageUrl NVARCHAR(1000) = NULL,
    @RowVersion VARBINARY(8) = NULL,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Users
    SET FullName = @FullName,
        ProfileImageUrl = @ProfileImageUrl,
        ModifiedBy = @ActorUserId,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE UserId = @UserId
      AND COALESCE(IsDeleted, 0) = 0
      AND (@RowVersion IS NULL OR RowVersion = @RowVersion);

    IF @@ROWCOUNT = 0
        RETURN;

    EXEC dbo.sp_IdentityAccess_Audit_Insert @ActorUserId, N'UserSettings.ProfileUpdated', N'Users', @UserId, NULL, NULL, NULL, NULL, NULL, NULL;
    EXEC dbo.sp_UserSettings_Profile_Get @UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserSettings_Security_Get
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
           u.PasswordChangedOnUtc,
           COALESCE(u.IsMfaEnabled, 0) AS IsMfaEnabled,
           COALESCE(u.AccessFailedCount, 0) AS AccessFailedCount,
           u.LockoutEndUtc,
           u.LastLoginOnUtc,
           lastLogin.IpAddress AS LastLoginIpAddress,
           lastLogin.UserAgent AS LastLoginUserAgent
    FROM dbo.Users u
    OUTER APPLY (
        SELECT TOP (1) l.IpAddress, l.UserAgent
        FROM dbo.LoginActivityLogs l
        WHERE l.UserId = u.UserId
          AND l.LoginStatus = N'Success'
        ORDER BY l.CreatedOnUtc DESC
    ) lastLogin
    WHERE u.UserId = @UserId
      AND COALESCE(u.IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserSettings_DisplayPreference_Get
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.UserDisplayPreferences WHERE UserId = @UserId)
    BEGIN
        INSERT INTO dbo.UserDisplayPreferences (UserId)
        VALUES (@UserId);
    END

    SELECT TOP (1) UserDisplayPreferenceId, UserId, DateFormat, TimeFormat, Theme, DefaultLandingPage, RowsPerPage, DefaultHotelIdsJson, CreatedOnUtc, ModifiedOnUtc, RowVersion
    FROM dbo.UserDisplayPreferences
    WHERE UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserSettings_DisplayPreference_Save
    @UserId UNIQUEIDENTIFIER,
    @DateFormat NVARCHAR(20),
    @TimeFormat NVARCHAR(20),
    @Theme NVARCHAR(20),
    @DefaultLandingPage NVARCHAR(100) = NULL,
    @RowsPerPage INT = 20,
    @DefaultHotelIdsJson NVARCHAR(MAX) = NULL,
    @RowVersion VARBINARY(8) = NULL,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @RowsPerPage = CASE WHEN @RowsPerPage BETWEEN 1 AND 100 THEN @RowsPerPage ELSE 20 END;
    SET @DefaultHotelIdsJson = CASE WHEN ISJSON(@DefaultHotelIdsJson) = 1 THEN @DefaultHotelIdsJson ELSE NULL END;

    IF EXISTS (SELECT 1 FROM dbo.UserDisplayPreferences WHERE UserId = @UserId)
    BEGIN
        IF @RowVersion IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.UserDisplayPreferences WHERE UserId = @UserId AND RowVersion = @RowVersion)
            THROW 51020, 'Display preferences were changed by another request.', 1;

        UPDATE dbo.UserDisplayPreferences
        SET DateFormat = @DateFormat,
            TimeFormat = @TimeFormat,
            Theme = @Theme,
            DefaultLandingPage = @DefaultLandingPage,
            RowsPerPage = @RowsPerPage,
            DefaultHotelIdsJson = @DefaultHotelIdsJson,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE UserId = @UserId;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.UserDisplayPreferences (UserId, DateFormat, TimeFormat, Theme, DefaultLandingPage, RowsPerPage, DefaultHotelIdsJson, ModifiedOnUtc)
        VALUES (@UserId, @DateFormat, @TimeFormat, @Theme, @DefaultLandingPage, @RowsPerPage, @DefaultHotelIdsJson, SYSUTCDATETIME());
    END

    EXEC dbo.sp_IdentityAccess_Audit_Insert @ActorUserId, N'UserSettings.PreferencesUpdated', N'UserDisplayPreferences', @UserId, NULL, NULL, NULL, NULL, NULL, NULL;
    EXEC dbo.sp_UserSettings_DisplayPreference_Get @UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserSettings_ContactVerification_Create
    @UserId UNIQUEIDENTIFIER,
    @ContactType NVARCHAR(20),
    @PendingValue NVARCHAR(320),
    @PendingNormalizedValue NVARCHAR(320),
    @VerificationHash NVARCHAR(500),
    @DeliveryChannel NVARCHAR(20),
    @Purpose NVARCHAR(80) = N'UserSettingsContactChange',
    @ExpiresOnUtc DATETIME2(7),
    @MaxAttempts INT = 5,
    @RequestedFromIp NVARCHAR(100) = NULL,
    @RequestedUserAgent NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.PendingContactVerifications
    SET Status = N'Cancelled',
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE UserId = @UserId
      AND ContactType = @ContactType
      AND Status = N'Pending';

    DECLARE @Id UNIQUEIDENTIFIER = NEWID();
    INSERT INTO dbo.PendingContactVerifications
    (
        PendingContactVerificationId, UserId, ContactType, PendingValue, PendingNormalizedValue,
        VerificationHash, DeliveryChannel, Purpose, Status, ExpiresOnUtc, MaxAttempts,
        RequestedFromIp, RequestedUserAgent
    )
    VALUES
    (
        @Id, @UserId, @ContactType, @PendingValue, @PendingNormalizedValue,
        @VerificationHash, @DeliveryChannel, @Purpose, N'Pending', @ExpiresOnUtc, @MaxAttempts,
        @RequestedFromIp, @RequestedUserAgent
    );

    DECLARE @AuditAction NVARCHAR(100) =
        CASE WHEN @ContactType = N'Email' THEN N'UserSettings.EmailChangeRequested' ELSE N'UserSettings.MobileChangeRequested' END;

    EXEC dbo.sp_IdentityAccess_Audit_Insert
        @UserId,
        @AuditAction,
        N'PendingContactVerifications',
        @Id,
        NULL,
        NULL,
        @RequestedFromIp,
        @RequestedUserAgent,
        NULL,
        NULL;

    SELECT TOP (1) *
    FROM dbo.PendingContactVerifications
    WHERE PendingContactVerificationId = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserSettings_ContactVerification_Get
    @VerificationId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) *
    FROM dbo.PendingContactVerifications
    WHERE PendingContactVerificationId = @VerificationId
      AND UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserSettings_ContactVerification_Cancel
    @VerificationId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.PendingContactVerifications
    SET Status = N'Cancelled',
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE PendingContactVerificationId = @VerificationId
      AND UserId = @UserId
      AND Status = N'Pending';
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserSettings_ContactVerification_Verify
    @VerificationId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @IsVerified BIT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @ContactType NVARCHAR(20);
    DECLARE @PendingValue NVARCHAR(320);
    DECLARE @PendingNormalizedValue NVARCHAR(320);
    DECLARE @Status NVARCHAR(20);
    DECLARE @ExpiresOnUtc DATETIME2(7);
    DECLARE @AttemptCount INT;
    DECLARE @MaxAttempts INT;
    DECLARE @NowUtc DATETIME2(7) = SYSUTCDATETIME();

    SELECT TOP (1)
           @ContactType = ContactType,
           @PendingValue = PendingValue,
           @PendingNormalizedValue = PendingNormalizedValue,
           @Status = Status,
           @ExpiresOnUtc = ExpiresOnUtc,
           @AttemptCount = AttemptCount,
           @MaxAttempts = MaxAttempts
    FROM dbo.PendingContactVerifications WITH (UPDLOCK, ROWLOCK)
    WHERE PendingContactVerificationId = @VerificationId
      AND UserId = @UserId;

    IF @ContactType IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        RETURN;
    END

    IF @Status <> N'Pending'
       OR @ExpiresOnUtc <= @NowUtc
       OR @AttemptCount >= @MaxAttempts
    BEGIN
        UPDATE dbo.PendingContactVerifications
        SET Status = CASE
                WHEN @ExpiresOnUtc <= @NowUtc THEN N'Expired'
                WHEN @AttemptCount >= @MaxAttempts THEN N'Failed'
                ELSE Status
            END,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE PendingContactVerificationId = @VerificationId
          AND UserId = @UserId
          AND Status = N'Pending'
          AND (@ExpiresOnUtc <= @NowUtc OR @AttemptCount >= @MaxAttempts);

        COMMIT TRANSACTION;
        THROW 51024, 'Pending contact verification is no longer active.', 1;
    END

    IF @IsVerified = 0
    BEGIN
        UPDATE dbo.PendingContactVerifications
        SET AttemptCount = AttemptCount + 1,
            Status = CASE WHEN AttemptCount + 1 >= MaxAttempts THEN N'Failed' ELSE Status END,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE PendingContactVerificationId = @VerificationId
          AND UserId = @UserId;

        COMMIT TRANSACTION;
        SELECT TOP (1) *
        FROM dbo.PendingContactVerifications
        WHERE PendingContactVerificationId = @VerificationId
          AND UserId = @UserId;
        RETURN;
    END

    IF @ContactType = N'Email'
    BEGIN
        IF EXISTS (
            SELECT 1
            FROM dbo.Users
            WHERE UserId <> @UserId
              AND COALESCE(IsDeleted, 0) = 0
              AND UPPER(Email) = @PendingNormalizedValue
        )
            THROW 51021, 'Email is already used by another active account.', 1;

        UPDATE dbo.Users
        SET Email = @PendingValue,
            NormalizedEmail = @PendingNormalizedValue,
            EmailConfirmed = 1,
            ModifiedBy = @UserId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE UserId = @UserId;
    END
    ELSE
    BEGIN
        IF EXISTS (
            SELECT 1
            FROM dbo.Users
            WHERE UserId <> @UserId
              AND COALESCE(IsDeleted, 0) = 0
              AND REPLACE(COALESCE(MobileNumber, N''), N'+', N'') = @PendingNormalizedValue
        )
            THROW 51022, 'Mobile number is already used by another active account.', 1;

        UPDATE dbo.Users
        SET MobileNumber = @PendingValue,
            MobileConfirmed = 1,
            Phone = @PendingValue,
            ModifiedBy = @UserId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE UserId = @UserId;
    END

    UPDATE dbo.PendingContactVerifications
    SET Status = N'Verified',
        VerifiedOnUtc = SYSUTCDATETIME(),
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE PendingContactVerificationId = @VerificationId
      AND UserId = @UserId;

    DECLARE @VerifiedAuditAction NVARCHAR(100) =
        CASE WHEN @ContactType = N'Email' THEN N'UserSettings.EmailVerified' ELSE N'UserSettings.MobileVerified' END;

    EXEC dbo.sp_IdentityAccess_Audit_Insert
        @UserId,
        @VerifiedAuditAction,
        N'Users',
        @UserId,
        NULL,
        NULL,
        NULL,
        NULL,
        NULL,
        NULL;

    COMMIT TRANSACTION;

    SELECT TOP (1) *
    FROM dbo.PendingContactVerifications
    WHERE PendingContactVerificationId = @VerificationId
      AND UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserSettings_LoginActivity_ListMine
    @UserId UNIQUEIDENTIFIER,
    @Status NVARCHAR(30) = NULL,
    @FromDate DATETIME2(7) = NULL,
    @ToDate DATETIME2(7) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    SELECT l.Id, l.UserId, l.LoginType, l.LoginIdentifier, l.IpAddress, l.UserAgent, l.DeviceId,
           l.LoginStatus, l.FailureReason, l.CreatedOnUtc, COUNT(*) OVER () AS TotalCount
    FROM dbo.LoginActivityLogs l
    WHERE l.UserId = @UserId
      AND (@Status IS NULL OR l.LoginStatus = @Status)
      AND (@FromDate IS NULL OR l.CreatedOnUtc >= @FromDate)
      AND (@ToDate IS NULL OR l.CreatedOnUtc < @ToDate)
    ORDER BY l.CreatedOnUtc DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserSettings_UserSessions_ListMine
    @UserId UNIQUEIDENTIFIER,
    @Status NVARCHAR(20) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    SELECT s.SessionId, s.UserId, s.SessionType, s.IpAddress, s.UserAgent, s.DeviceId,
           s.StartedOnUtc, s.LastActivityOnUtc, s.ExpiresOnUtc, s.RevokedOnUtc,
           s.RevokeReason, s.Status, COUNT(*) OVER () AS TotalCount
    FROM dbo.UserSessions s
    WHERE s.UserId = @UserId
      AND (@Status IS NULL OR s.Status = @Status)
    ORDER BY COALESCE(s.LastActivityOnUtc, s.StartedOnUtc) DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_UserSettings_UserSession_RevokeMine
    @UserId UNIQUEIDENTIFIER,
    @SessionId UNIQUEIDENTIFIER,
    @Reason NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.UserSessions
    SET RevokedOnUtc = SYSUTCDATETIME(),
        RevokeReason = @Reason,
        Status = N'Revoked'
    WHERE UserId = @UserId
      AND SessionId = @SessionId
      AND Status = N'Active';

    IF @@ROWCOUNT = 0
        THROW 51023, 'Session was not found or is not active.', 1;

    EXEC dbo.sp_IdentityAccess_Audit_Insert @UserId, N'UserSettings.SessionRevoked', N'UserSessions', @SessionId, NULL, NULL, NULL, NULL, NULL, NULL;
END
GO
