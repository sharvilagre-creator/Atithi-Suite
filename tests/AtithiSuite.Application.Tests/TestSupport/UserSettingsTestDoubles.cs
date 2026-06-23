using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Tests.TestSupport;

internal static class UserSettingsTestPaths
{
    public static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Unable to locate repository root.");
    }

    public static string Source(params string[] parts) => Path.Combine([RepoRoot(), .. parts]);
}

internal static class UserSettingsRecordFactory
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid SessionId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid HotelId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid OtherHotelId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    public static UserSettingsProfileRecord Profile() => new()
    {
        UserId = UserId,
        FullName = "Admin User",
        UserName = "admin",
        Email = "admin@example.com",
        EmailConfirmed = true,
        MobileNumber = "+919876543210",
        MobileConfirmed = true,
        UserType = "SuperAdmin",
        RoleNames = "Admin",
        RoleCodes = "SUPER_ADMIN",
        PrimaryHotelName = "Atithi Grand",
        DepartmentName = "Administration",
        Designation = "Administrator",
        RowVersion = [1, 2, 3, 4]
    };

    public static UserSettingsSecurityRecord Security() => new()
    {
        PasswordChangedOnUtc = new DateTime(2026, 6, 10, 8, 30, 0, DateTimeKind.Utc),
        LastLoginOnUtc = new DateTime(2026, 6, 14, 7, 35, 0, DateTimeKind.Utc),
        LastLoginIpAddress = "103.10.20.30",
        LastLoginUserAgent = "Mozilla/5.0 Chrome",
        AccessFailedCount = 0,
        IsMfaEnabled = false
    };

    public static UserDisplayPreferenceRecord Preference() => new()
    {
        UserDisplayPreferenceId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
        UserId = UserId,
        DateFormat = "dd-MM-yyyy",
        TimeFormat = "24-hour",
        Theme = "System",
        DefaultLandingPage = "AdminDashboard",
        RowsPerPage = 20,
        DefaultHotelIdsJson = "[\"aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa\"]",
        RowVersion = [5, 6, 7, 8]
    };
}

internal sealed class RecordingUserSettingsRepository : IUserSettingsRepository
{
    public UserSettingsProfileRecord Profile { get; set; } = UserSettingsRecordFactory.Profile();
    public UserSettingsSecurityRecord Security { get; set; } = UserSettingsRecordFactory.Security();
    public UserDisplayPreferenceRecord Preference { get; set; } = UserSettingsRecordFactory.Preference();
    public UserSettingsProfileUpdateCommand? LastProfileUpdate { get; private set; }
    public UserDisplayPreferenceSaveCommand? LastPreferenceSave { get; private set; }
    public ContactVerificationCreateCommand? LastContactVerificationCreate { get; private set; }
    public ContactVerificationVerifyCommand? LastContactVerificationVerify { get; private set; }
    public Guid? LastRevokedSessionId { get; private set; }
    public string? LastRevokeReason { get; private set; }

    public Task<UserSettingsProfileRecord?> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<UserSettingsProfileRecord?>(Profile.UserId == userId ? Profile : null);

    public Task<UserSettingsProfileRecord?> UpdateProfileAsync(UserSettingsProfileUpdateCommand command, CancellationToken cancellationToken = default)
    {
        LastProfileUpdate = command;
        Profile.FullName = command.FullName;
        Profile.ProfileImageUrl = command.ProfileImageUrl;
        return Task.FromResult<UserSettingsProfileRecord?>(Profile);
    }

    public Task<UserSettingsSecurityRecord?> GetSecurityAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<UserSettingsSecurityRecord?>(Profile.UserId == userId ? Security : null);

    public Task<UserDisplayPreferenceRecord?> GetDisplayPreferenceAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<UserDisplayPreferenceRecord?>(Preference.UserId == userId ? Preference : null);

    public Task<UserDisplayPreferenceRecord> SaveDisplayPreferenceAsync(UserDisplayPreferenceSaveCommand command, CancellationToken cancellationToken = default)
    {
        LastPreferenceSave = command;
        Preference.DateFormat = command.DateFormat;
        Preference.TimeFormat = command.TimeFormat;
        Preference.Theme = command.Theme;
        Preference.DefaultLandingPage = command.DefaultLandingPage;
        Preference.RowsPerPage = command.RowsPerPage;
        Preference.DefaultHotelIdsJson = command.DefaultHotelIdsJson;
        return Task.FromResult(Preference);
    }

    public Task<ContactVerificationRecord> CreateContactVerificationAsync(ContactVerificationCreateCommand command, CancellationToken cancellationToken = default)
    {
        LastContactVerificationCreate = command;
        return Task.FromResult(new ContactVerificationRecord
        {
            PendingContactVerificationId = Guid.Parse("55555555-5555-5555-5555-555555555555"),
            UserId = command.UserId,
            ContactType = command.ContactType,
            PendingValue = command.PendingValue,
            PendingNormalizedValue = command.PendingNormalizedValue,
            VerificationHash = command.VerificationHash,
            DeliveryChannel = command.DeliveryChannel,
            ExpiresOnUtc = command.ExpiresOnUtc,
            MaxAttempts = command.MaxAttempts,
            CreatedOnUtc = DateTime.UtcNow
        });
    }

    public Task<ContactVerificationRecord?> GetContactVerificationAsync(Guid verificationId, Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<ContactVerificationRecord?>(new ContactVerificationRecord
        {
            PendingContactVerificationId = verificationId,
            UserId = userId,
            ContactType = "Email",
            PendingValue = "new@example.com",
            PendingNormalizedValue = "NEW@EXAMPLE.COM",
            VerificationHash = new string('0', 64),
            DeliveryChannel = "Email",
            ExpiresOnUtc = DateTime.UtcNow.AddMinutes(10)
        });

    public Task CancelContactVerificationAsync(Guid verificationId, Guid userId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<ContactVerificationRecord?> VerifyContactVerificationAsync(ContactVerificationVerifyCommand command, CancellationToken cancellationToken = default)
    {
        LastContactVerificationVerify = command;
        return Task.FromResult<ContactVerificationRecord?>(new ContactVerificationRecord
        {
            PendingContactVerificationId = command.VerificationId,
            UserId = command.UserId,
            ContactType = "Email",
            PendingValue = "new@example.com",
            PendingNormalizedValue = "NEW@EXAMPLE.COM",
            VerificationHash = new string('0', 64),
            DeliveryChannel = "Email",
            Status = command.IsVerified ? "Verified" : "Pending",
            ExpiresOnUtc = DateTime.UtcNow.AddMinutes(10),
            VerifiedOnUtc = command.IsVerified ? DateTime.UtcNow : null
        });
    }

    public Task<IdentityPagedResult<UserSettingsLoginActivityRecord>> ListLoginActivityAsync(UserSettingsActivityListCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult(new IdentityPagedResult<UserSettingsLoginActivityRecord>
        {
            Items =
            [
                new UserSettingsLoginActivityRecord
                {
                    Id = Guid.Parse("66666666-6666-6666-6666-666666666666"),
                    UserId = command.UserId,
                    LoginType = "StaffPassword",
                    LoginStatus = command.Status ?? "Success",
                    IpAddress = "103.10.20.30",
                    CreatedOnUtc = DateTime.UtcNow,
                    TotalCount = 1
                }
            ],
            TotalCount = 1
        });

    public Task<IdentityPagedResult<UserSettingsSessionRecord>> ListSessionsAsync(UserSettingsSessionListCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult(new IdentityPagedResult<UserSettingsSessionRecord>
        {
            Items =
            [
                new UserSettingsSessionRecord
                {
                    SessionId = UserSettingsRecordFactory.SessionId,
                    UserId = command.UserId,
                    SessionType = "AdminWeb",
                    Status = command.Status ?? "Active",
                    StartedOnUtc = DateTime.UtcNow.AddHours(-1),
                    TotalCount = 1
                }
            ],
            TotalCount = 1
        });

    public Task RevokeSessionAsync(Guid userId, Guid sessionId, string? reason, CancellationToken cancellationToken = default)
    {
        LastRevokedSessionId = sessionId;
        LastRevokeReason = reason;
        return Task.CompletedTask;
    }
}
