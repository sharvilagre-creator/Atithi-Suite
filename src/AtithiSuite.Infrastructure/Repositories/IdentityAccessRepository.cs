using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class IdentityAccessRepository : IIdentityAccessRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public IdentityAccessRepository(IDbConnectionFactory connectionFactory) => _connectionFactory = connectionFactory;

    public async Task<IdentityUserRecord?> GetUserByIdentifierAsync(string identifier, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<IdentityUserRecord>(Command(
            "dbo.sp_IdentityAccess_User_GetByIdentifier",
            new { Identifier = identifier },
            cancellationToken));
    }

    public async Task<IdentityUserRecord?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<IdentityUserRecord>(Command(
            "dbo.sp_IdentityAccess_User_GetById",
            new { UserId = userId },
            cancellationToken));
    }

    public async Task<IReadOnlyList<IdentityRoleRecord>> GetUserRolesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var rows = await connection.QueryAsync<IdentityRoleRecord>(Command(
            "dbo.sp_IdentityAccess_User_GetRoles",
            new { UserId = userId },
            cancellationToken));
        return rows.AsList();
    }

    public async Task<IReadOnlyList<IdentityPermissionRecord>> GetUserPermissionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var rows = await connection.QueryAsync<IdentityPermissionRecord>(Command(
            "dbo.sp_IdentityAccess_User_GetPermissions",
            new { UserId = userId },
            cancellationToken));
        return rows.AsList();
    }

    public async Task<bool> HasPermissionAsync(Guid userId, string permissionCode, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            """
            SELECT CAST(CASE WHEN EXISTS
            (
                SELECT 1
                FROM dbo.UserRoles ur
                JOIN dbo.Roles role ON role.RoleId = ur.RoleId
                JOIN dbo.RolePermissions rolePermission ON rolePermission.RoleId = role.RoleId AND rolePermission.CanAccess = 1
                JOIN dbo.Permissions permission ON permission.PermissionId = rolePermission.PermissionId
                WHERE ur.UserId = @UserId
                  AND COALESCE(ur.Status, 'Active') = 'Active'
                  AND COALESCE(role.Status, 'Active') = 'Active'
                  AND COALESCE(role.IsDeleted, 0) = 0
                  AND permission.Status = 'Active'
                  AND LOWER(permission.PermissionCode) = LOWER(@PermissionCode)
            )
            THEN 1 ELSE 0 END AS BIT);
            """,
            new { UserId = userId, PermissionCode = permissionCode },
            cancellationToken: cancellationToken));
    }

    public async Task<IdentityContextRecord?> GetContextAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var grid = await connection.QueryMultipleAsync(Command(
            "dbo.sp_IdentityAccess_Me_Get",
            new { UserId = userId },
            cancellationToken));

        var user = await grid.ReadSingleOrDefaultAsync<IdentityUserRecord>();
        if (user is null) return null;

        var roles = (await grid.ReadAsync<IdentityRoleRecord>()).AsList();
        var permissions = (await grid.ReadAsync<IdentityPermissionRecord>()).AsList();
        var hotels = (await grid.ReadAsync<IdentityHotelAccessRecord>()).AsList();
        var menus = (await grid.ReadAsync<MenuPermissionRecord>()).AsList();
        grid.Dispose();

        if (hotels.Count == 0 && !user.UserType.Equals("Customer", StringComparison.OrdinalIgnoreCase))
        {
            hotels = (await GetFallbackHotelAccessAsync(connection, cancellationToken)).AsList();
        }

        return new IdentityContextRecord
        {
            User = user,
            Roles = roles,
            Permissions = permissions,
            Hotels = hotels,
            Menus = menus
        };
    }

    public async Task RecordLoginActivityAsync(LoginActivityCreateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(Command("dbo.sp_IdentityAccess_LoginActivity_Insert", command, cancellationToken));
    }

    public async Task RecordFailedLoginAsync(Guid userId, int threshold, int lockoutMinutes, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(Command(
            "dbo.sp_IdentityAccess_User_RecordFailedLogin",
            new { UserId = userId, LockoutThreshold = threshold, LockoutMinutes = lockoutMinutes },
            cancellationToken));
    }

    public async Task RecordSuccessfulLoginAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(Command(
            "dbo.sp_IdentityAccess_User_RecordSuccessfulLogin",
            new { UserId = userId },
            cancellationToken));
    }

    public async Task<Guid> CreateRefreshTokenAsync(RefreshTokenCreateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleAsync<Guid>(Command("dbo.sp_IdentityAccess_RefreshToken_Create", command, cancellationToken));
    }

    public async Task<IdentityRefreshTokenRecord?> GetRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<IdentityRefreshTokenRecord>(Command(
            "dbo.sp_IdentityAccess_RefreshToken_Get",
            new { TokenHash = tokenHash },
            cancellationToken));
    }

    public async Task RevokeRefreshTokenAsync(string tokenHash, string? replacedByTokenHash = null, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(Command(
            "dbo.sp_IdentityAccess_RefreshToken_Revoke",
            new { TokenHash = tokenHash, ReplacedByTokenHash = replacedByTokenHash },
            cancellationToken));
    }

    public async Task RevokeAllRefreshTokensForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(Command(
            "dbo.sp_IdentityAccess_RefreshToken_RevokeAllForUser",
            new { UserId = userId },
            cancellationToken));
    }

    public async Task<StaffMfaChallengeCreateRecord> CreateStaffMfaChallengeAsync(StaffMfaChallengeCreateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleAsync<StaffMfaChallengeCreateRecord>(Command("dbo.sp_IdentityAccess_StaffMfaChallenge_Create", command, cancellationToken));
    }

    public async Task<StaffMfaChallengeRecord?> GetStaffMfaChallengeAsync(Guid mfaChallengeId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<StaffMfaChallengeRecord>(Command(
            "dbo.sp_IdentityAccess_StaffMfaChallenge_Get",
            new { MfaChallengeId = mfaChallengeId },
            cancellationToken));
    }

    public async Task MarkStaffMfaAttemptAsync(Guid mfaChallengeId, bool isVerified, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(Command(
            "dbo.sp_IdentityAccess_StaffMfaChallenge_MarkAttempt",
            new { MfaChallengeId = mfaChallengeId, IsVerified = isVerified },
            cancellationToken));
    }

    public async Task<Guid> CreateSessionAsync(UserSessionCreateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleAsync<Guid>(Command("dbo.sp_IdentityAccess_UserSession_Create", command, cancellationToken));
    }

    public async Task<bool> HasHotelAccessAsync(Guid userId, Guid hotelId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var hasExplicitAccess = await connection.QuerySingleAsync<bool>(Command(
            "dbo.sp_IdentityAccess_User_HasHotelAccess",
            new { UserId = userId, HotelId = hotelId },
            cancellationToken));

        if (hasExplicitAccess)
        {
            return true;
        }

        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            """
            SELECT CAST(CASE WHEN
                EXISTS (
                    SELECT 1
                    FROM dbo.Users u
                    WHERE u.UserId = @UserId
                      AND COALESCE(u.IsDeleted, 0) = 0
                      AND COALESCE(u.Status, 'Active') = 'Active'
                      AND COALESCE(u.UserType, 'Staff') IN ('SuperAdmin','HotelAdmin','Manager','Staff','ApiClient')
                )
                AND EXISTS (
                    SELECT 1
                    FROM dbo.Hotels h
                    WHERE h.HotelId = @HotelId
                      AND COALESCE(h.IsDeleted, 0) = 0
                      AND COALESCE(h.Status, 'Active') = 'Active'
                )
                AND NOT EXISTS (
                    SELECT 1
                    FROM dbo.HotelStaffAssignments hsa
                    WHERE hsa.HotelId = @HotelId
                      AND hsa.CanAccessHotel = 1
                      AND hsa.Status = 'Active'
                )
            THEN 1 ELSE 0 END AS BIT);
            """,
            new { UserId = userId, HotelId = hotelId },
            cancellationToken: cancellationToken));
    }

    private static Task<IEnumerable<IdentityHotelAccessRecord>> GetFallbackHotelAccessAsync(
        IDbConnection connection,
        CancellationToken cancellationToken) =>
        connection.QueryAsync<IdentityHotelAccessRecord>(new CommandDefinition(
            """
            SELECT
                h.HotelId,
                h.HotelName,
                CAST(CASE WHEN ROW_NUMBER() OVER (ORDER BY h.HotelName) = 1 THEN 1 ELSE 0 END AS BIT) AS IsPrimaryHotel,
                CAST(1 AS BIT) AS CanAccessHotel,
                CAST(NULL AS UNIQUEIDENTIFIER) AS DepartmentId,
                CAST(NULL AS NVARCHAR(150)) AS DepartmentName,
                CAST(NULL AS NVARCHAR(50)) AS EmployeeId,
                CAST('Unassigned Staff Access' AS NVARCHAR(100)) AS Designation
            FROM dbo.Hotels h
            WHERE COALESCE(h.IsDeleted, 0) = 0
              AND COALESCE(h.Status, 'Active') = 'Active'
              AND NOT EXISTS (
                  SELECT 1
                  FROM dbo.HotelStaffAssignments hsa
                  WHERE hsa.HotelId = h.HotelId
                    AND hsa.CanAccessHotel = 1
                    AND hsa.Status = 'Active'
              )
            ORDER BY h.HotelName;
            """,
            cancellationToken: cancellationToken));

    public async Task<IdentityPagedResult<SecurityUserListRecord>> ListUsersAsync(SecurityUserListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var rows = (await connection.QueryAsync<SecurityUserListRecord>(Command("dbo.sp_IdentityAccess_User_List", command, cancellationToken))).AsList();
        return Page(rows);
    }

    public async Task<SecurityUserDetailRecord?> GetSecurityUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var grid = await connection.QueryMultipleAsync(Command("dbo.sp_IdentityAccess_User_Get", new { UserId = userId }, cancellationToken));
        var user = await grid.ReadSingleOrDefaultAsync<IdentityUserRecord>();
        if (user is null) return null;

        return new SecurityUserDetailRecord
        {
            User = user,
            Roles = (await grid.ReadAsync<IdentityRoleRecord>()).AsList(),
            HotelAccess = (await grid.ReadAsync<HotelAccessRecord>()).AsList()
        };
    }

    public async Task<Guid> SaveUserAsync(SecurityUserSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleAsync<Guid>(Command("dbo.sp_IdentityAccess_User_Save", command, cancellationToken));
    }

    public async Task SetUserRolesAsync(Guid userId, IReadOnlyList<int> roleIds, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId);
        parameters.Add("Roles", ToIntTable(roleIds).AsTableValuedParameter("dbo.IntListType"));
        parameters.Add("ActorUserId", actorUserId);
        await connection.ExecuteAsync(Command("dbo.sp_IdentityAccess_User_SetRoles", parameters, cancellationToken));
    }

    public async Task SetUserStatusAsync(Guid userId, string status, Guid? actorUserId, string? reason = null, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(Command(
            "dbo.sp_IdentityAccess_User_SetStatus",
            new { UserId = userId, Status = status, ActorUserId = actorUserId, Reason = reason },
            cancellationToken));
    }

    public async Task<IReadOnlyList<SecurityRoleRecord>> ListRolesAsync(Guid? actorUserId = null, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var rows = await connection.QueryAsync<SecurityRoleRecord>(Command("dbo.sp_IdentityAccess_Role_List", new { ActorUserId = actorUserId }, cancellationToken));
        return rows.AsList();
    }

    public async Task<int> SaveRoleAsync(SecurityRoleSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleAsync<int>(Command("dbo.sp_IdentityAccess_Role_Save", command, cancellationToken));
    }

    public async Task<IReadOnlyList<IdentityPermissionRecord>> ListPermissionsAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var rows = await connection.QueryAsync<IdentityPermissionRecord>(Command("dbo.sp_IdentityAccess_Permission_List", cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<IReadOnlyList<RolePermissionRecord>> GetRolePermissionsAsync(int roleId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var rows = await connection.QueryAsync<RolePermissionRecord>(Command(
            "dbo.sp_IdentityAccess_RolePermissions_Get",
            new { RoleId = roleId },
            cancellationToken));
        return rows.AsList();
    }

    public async Task SetRolePermissionsAsync(int roleId, IReadOnlyList<RolePermissionSetRecord> permissions, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var parameters = new DynamicParameters();
        parameters.Add("RoleId", roleId);
        parameters.Add("Permissions", ToRolePermissionTable(permissions).AsTableValuedParameter("dbo.RolePermissionListType"));
        parameters.Add("ActorUserId", actorUserId);
        await connection.ExecuteAsync(Command("dbo.sp_IdentityAccess_RolePermissions_Set", parameters, cancellationToken));
    }

    public async Task<IReadOnlyList<MenuPermissionRecord>> ListMenusAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var rows = await connection.QueryAsync<MenuPermissionRecord>(Command("dbo.sp_IdentityAccess_Menu_List", cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<IReadOnlyList<MenuPermissionRecord>> GetRoleMenuPermissionsAsync(int roleId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var rows = await connection.QueryAsync<MenuPermissionRecord>(Command(
            "dbo.sp_IdentityAccess_RoleMenuPermissions_Get",
            new { RoleId = roleId },
            cancellationToken));
        return rows.AsList();
    }

    public async Task SetRoleMenuPermissionsAsync(int roleId, IReadOnlyList<MenuPermissionSetRecord> menus, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var parameters = new DynamicParameters();
        parameters.Add("RoleId", roleId);
        parameters.Add("Menus", ToMenuPermissionTable(menus).AsTableValuedParameter("dbo.MenuPermissionListType"));
        parameters.Add("ActorUserId", actorUserId);
        await connection.ExecuteAsync(Command("dbo.sp_IdentityAccess_RoleMenuPermissions_Set", parameters, cancellationToken));
    }

    public async Task<IReadOnlyList<HotelAccessRecord>> GetHotelAccessAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var rows = await connection.QueryAsync<HotelAccessRecord>(Command(
            "dbo.sp_IdentityAccess_User_GetHotelAccess",
            new { UserId = userId },
            cancellationToken));
        return rows.AsList();
    }

    public async Task SetHotelAccessAsync(Guid userId, IReadOnlyList<HotelAccessSetRecord> hotels, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId);
        parameters.Add("Hotels", ToHotelAccessTable(hotels).AsTableValuedParameter("dbo.HotelAccessListType"));
        parameters.Add("ActorUserId", actorUserId);
        await connection.ExecuteAsync(Command("dbo.sp_IdentityAccess_User_SetHotelAccess", parameters, cancellationToken));
    }

    public async Task<CustomerOtpCreateRecord> CreateCustomerOtpAsync(CustomerOtpCreateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleAsync<CustomerOtpCreateRecord>(Command("dbo.sp_IdentityAccess_CustomerOtp_Create", command, cancellationToken));
    }

    public async Task<CustomerOtpRecord?> GetCustomerOtpAsync(Guid otpRequestId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CustomerOtpRecord>(Command(
            "dbo.sp_IdentityAccess_CustomerOtp_Get",
            new { OtpRequestId = otpRequestId },
            cancellationToken));
    }

    public async Task MarkCustomerOtpAttemptAsync(Guid otpRequestId, bool isVerified, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(Command(
            "dbo.sp_IdentityAccess_CustomerOtp_MarkAttempt",
            new { OtpRequestId = otpRequestId, IsVerified = isVerified },
            cancellationToken));
    }

    public async Task<CustomerAccountRecord> GetOrCreateCustomerAccountAsync(string? mobileNumber, string? email, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleAsync<CustomerAccountRecord>(Command(
            "dbo.sp_IdentityAccess_CustomerAccount_GetOrCreate",
            new { MobileNumber = mobileNumber, Email = email },
            cancellationToken));
    }

    public async Task<PasswordResetCreateRecord> CreatePasswordResetAsync(PasswordResetCreateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleAsync<PasswordResetCreateRecord>(Command("dbo.sp_IdentityAccess_PasswordReset_Create", command, cancellationToken));
    }

    public async Task<PasswordResetTokenRecord?> GetPasswordResetAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<PasswordResetTokenRecord>(Command(
            "dbo.sp_IdentityAccess_PasswordReset_Get",
            new { TokenHash = tokenHash },
            cancellationToken));
    }

    public async Task UpdatePasswordAsync(PasswordUpdateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(Command("dbo.sp_IdentityAccess_Password_Update", command, cancellationToken));
    }

    public async Task<IdentityPagedResult<CustomerAccountRecord>> ListCustomerAccountsAsync(SecurityListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var rows = (await connection.QueryAsync<CustomerAccountRecord>(Command("dbo.sp_IdentityAccess_CustomerAccounts_List", command, cancellationToken))).AsList();
        return Page(rows);
    }

    public async Task<IdentityPagedResult<LoginActivityRecord>> ListLoginActivityAsync(LoginActivityListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var rows = (await connection.QueryAsync<LoginActivityRecord>(Command("dbo.sp_IdentityAccess_LoginActivity_List", command, cancellationToken))).AsList();
        return Page(rows);
    }

    public async Task<UserSessionRecord?> GetUserSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<UserSessionRecord>(Command(
            "dbo.sp_IdentityAccess_UserSession_Get",
            new { SessionId = sessionId },
            cancellationToken));
    }

    public async Task<IdentityPagedResult<UserSessionRecord>> ListUserSessionsAsync(UserSessionListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var rows = (await connection.QueryAsync<UserSessionRecord>(Command("dbo.sp_IdentityAccess_UserSessions_List", command, cancellationToken))).AsList();
        return Page(rows);
    }

    public async Task RevokeSessionAsync(Guid sessionId, string? reason, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(Command(
            "dbo.sp_IdentityAccess_UserSession_Revoke",
            new { SessionId = sessionId, Reason = reason, ActorUserId = actorUserId },
            cancellationToken));
    }

    public async Task<IdentityPagedResult<AuditLogRecord>> ListAuditLogsAsync(AuditLogListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var rows = (await connection.QueryAsync<AuditLogRecord>(Command("dbo.sp_IdentityAccess_Audit_List", command, cancellationToken))).AsList();
        return Page(rows);
    }

    private static CommandDefinition Command(string commandText, object? parameters = null, CancellationToken cancellationToken = default) =>
        new(commandText, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken);

    private static IdentityPagedResult<T> Page<T>(IReadOnlyList<T> rows)
    {
        var totalCount = 0;
        if (rows.Count > 0)
        {
            var property = typeof(T).GetProperty("TotalCount");
            if (property?.GetValue(rows[0]) is int value) totalCount = value;
        }

        return new IdentityPagedResult<T>
        {
            Items = rows,
            TotalCount = totalCount
        };
    }

    private static DataTable ToIntTable(IEnumerable<int> values)
    {
        var table = new DataTable();
        table.Columns.Add("Id", typeof(int));
        foreach (var value in values.Distinct()) table.Rows.Add(value);
        return table;
    }

    private static DataTable ToRolePermissionTable(IEnumerable<RolePermissionSetRecord> permissions)
    {
        var table = new DataTable();
        table.Columns.Add("PermissionId", typeof(Guid));
        table.Columns.Add("CanAccess", typeof(bool));
        foreach (var permission in permissions) table.Rows.Add(permission.PermissionId, permission.CanAccess);
        return table;
    }

    private static DataTable ToMenuPermissionTable(IEnumerable<MenuPermissionSetRecord> menus)
    {
        var table = new DataTable();
        table.Columns.Add("MenuId", typeof(Guid));
        table.Columns.Add("CanView", typeof(bool));
        table.Columns.Add("CanAdd", typeof(bool));
        table.Columns.Add("CanEdit", typeof(bool));
        table.Columns.Add("CanDelete", typeof(bool));
        table.Columns.Add("CanApprove", typeof(bool));
        table.Columns.Add("CanExport", typeof(bool));
        foreach (var menu in menus)
        {
            table.Rows.Add(menu.MenuId, menu.CanView, menu.CanAdd, menu.CanEdit, menu.CanDelete, menu.CanApprove, menu.CanExport);
        }

        return table;
    }

    private static DataTable ToHotelAccessTable(IEnumerable<HotelAccessSetRecord> hotels)
    {
        var table = new DataTable();
        table.Columns.Add("HotelId", typeof(Guid));
        table.Columns.Add("EmployeeId", typeof(string));
        table.Columns.Add("DepartmentId", typeof(Guid));
        table.Columns.Add("Designation", typeof(string));
        table.Columns.Add("CanAccessHotel", typeof(bool));
        table.Columns.Add("IsPrimaryHotel", typeof(bool));
        foreach (var hotel in hotels)
        {
            table.Rows.Add(
                hotel.HotelId,
                (object?)hotel.EmployeeId ?? DBNull.Value,
                (object?)hotel.DepartmentId ?? DBNull.Value,
                (object?)hotel.Designation ?? DBNull.Value,
                hotel.CanAccessHotel,
                hotel.IsPrimaryHotel);
        }

        return table;
    }
}
