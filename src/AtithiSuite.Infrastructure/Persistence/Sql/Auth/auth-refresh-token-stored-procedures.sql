CREATE OR ALTER PROCEDURE dbo.sp_Auth_Users_GetByEmail
    @Email NVARCHAR(254)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @NormalizedEmail NVARCHAR(254) = LOWER(LTRIM(RTRIM(@Email)));

    SELECT TOP (1)
        UserId,
        FirstName,
        LastName,
        Email,
        PasswordHash,
        Phone,
        IsActive,
        CreatedOnUtc AS CreatedAt
    FROM dbo.Users
    WHERE LOWER(Email) = @NormalizedEmail
      AND ISNULL(IsDeleted, 0) = 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Auth_Users_GetById
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        UserId,
        FirstName,
        LastName,
        Email,
        PasswordHash,
        Phone,
        IsActive,
        CreatedOnUtc AS CreatedAt
    FROM dbo.Users
    WHERE UserId = @UserId
      AND ISNULL(IsDeleted, 0) = 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Auth_Users_Save
    @UserId UNIQUEIDENTIFIER,
    @FirstName NVARCHAR(100),
    @LastName NVARCHAR(100) = NULL,
    @Email NVARCHAR(254),
    @PasswordHash NVARCHAR(MAX),
    @Phone NVARCHAR(30) = NULL,
    @IsActive BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FullName NVARCHAR(150) =
        NULLIF(LTRIM(RTRIM(CONCAT(COALESCE(@FirstName, N''), N' ', COALESCE(@LastName, N'')))), N'');
    DECLARE @Status NVARCHAR(20) = CASE WHEN @IsActive = 1 THEN N'Active' ELSE N'Inactive' END;

    DECLARE @Saved TABLE (UserId UNIQUEIDENTIFIER NOT NULL);

    INSERT INTO @Saved (UserId)
    EXEC dbo.sp_IdentityAccess_User_Save
        @UserId = @UserId,
        @UserType = N'User',
        @UserName = @Email,
        @Email = @Email,
        @MobileNumber = @Phone,
        @PasswordHash = @PasswordHash,
        @FullName = @FullName,
        @FirstName = @FirstName,
        @LastName = @LastName,
        @IsMfaEnabled = 0,
        @Status = @Status,
        @ActorUserId = NULL;

    SELECT TOP (1) UserId FROM @Saved;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Auth_Users_GetRoles
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.RoleId,
        r.RoleName
    FROM dbo.UserRoles ur
    INNER JOIN dbo.Roles r ON r.RoleId = ur.RoleId
    WHERE ur.UserId = @UserId
      AND COALESCE(ur.Status, N'Active') = N'Active'
      AND COALESCE(r.Status, N'Active') = N'Active'
      AND ISNULL(r.IsDeleted, 0) = 0
    ORDER BY r.RoleName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Auth_UserRoles_Assign
    @UserId UNIQUEIDENTIFIER,
    @RoleId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.UserRoles WHERE UserId = @UserId AND RoleId = @RoleId)
    BEGIN
        UPDATE dbo.UserRoles
        SET Status = N'Active',
            AssignedOnUtc = COALESCE(AssignedOnUtc, SYSUTCDATETIME())
        WHERE UserId = @UserId
          AND RoleId = @RoleId;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.UserRoles (UserId, RoleId, AssignedOnUtc, Status)
        VALUES (@UserId, @RoleId, SYSUTCDATETIME(), N'Active');
    END
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Auth_Users_Deactivate
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Users
    SET IsActive = 0,
        Status = N'Inactive',
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE UserId = @UserId
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Auth_RefreshTokens_GetByToken
    @Token NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @UserId UNIQUEIDENTIFIER = NULL;

    SELECT TOP (1)
        RefreshTokenId,
        UserId,
        Token,
        ExpiresOnUtc AS ExpiresAt,
        CreatedOnUtc AS CreatedAt,
        RevokedOnUtc AS RevokedAt,
        ReplacedBy
    INTO #Token
    FROM dbo.RefreshTokens
    WHERE Token = @Token
       OR TokenHash = @Token
    ORDER BY CreatedOnUtc DESC;

    SELECT @UserId = UserId FROM #Token;

    SELECT
        RefreshTokenId,
        UserId,
        Token,
        ExpiresAt,
        CreatedAt,
        RevokedAt,
        ReplacedBy
    FROM #Token;

    SELECT TOP (1)
        UserId,
        FirstName,
        LastName,
        Email,
        PasswordHash,
        Phone,
        IsActive,
        CreatedOnUtc AS CreatedAt
    FROM dbo.Users
    WHERE UserId = @UserId
      AND ISNULL(IsDeleted, 0) = 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Auth_RefreshTokens_Create
    @RefreshTokenId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @Token NVARCHAR(500),
    @ExpiresAt DATETIME2(7),
    @CreatedAt DATETIME2(7) = NULL,
    @RevokedAt DATETIME2(7) = NULL,
    @ReplacedBy NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @RefreshTokenId IS NULL OR @RefreshTokenId = '00000000-0000-0000-0000-000000000000'
        SET @RefreshTokenId = NEWID();

    INSERT INTO dbo.RefreshTokens
    (
        RefreshTokenId,
        UserId,
        Token,
        TokenHash,
        ExpiresOnUtc,
        CreatedOnUtc,
        RevokedOnUtc,
        ReplacedBy
    )
    VALUES
    (
        @RefreshTokenId,
        @UserId,
        @Token,
        @Token,
        @ExpiresAt,
        COALESCE(@CreatedAt, SYSUTCDATETIME()),
        @RevokedAt,
        @ReplacedBy
    );

    SELECT @RefreshTokenId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Auth_RefreshTokens_Revoke
    @Token NVARCHAR(500),
    @ReplacedBy NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.RefreshTokens
    SET RevokedOnUtc = COALESCE(RevokedOnUtc, SYSUTCDATETIME()),
        ReplacedBy = COALESCE(@ReplacedBy, ReplacedBy),
        ReplacedByTokenHash = COALESCE(@ReplacedBy, ReplacedByTokenHash)
    WHERE Token = @Token
       OR TokenHash = @Token;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Auth_RefreshTokens_RevokeAllForUser
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.RefreshTokens
    SET RevokedOnUtc = COALESCE(RevokedOnUtc, SYSUTCDATETIME())
    WHERE UserId = @UserId
      AND RevokedOnUtc IS NULL;
END;
GO
