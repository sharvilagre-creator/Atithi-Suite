namespace AtithiSuite.Application.DTOs.Auth;

public class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime? RefreshTokenExpiresOnUtc { get; set; }
    public UserDto User { get; set; } = null!;
    public bool MfaRequired { get; set; }
    public Guid? MfaChallengeId { get; set; }
    public DateTime? MfaExpiresOnUtc { get; set; }
    public string? DevelopmentMfaCode { get; set; }
}

public class UserDto
{
    public Guid UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public string UserType { get; set; } = string.Empty;
    public IList<string> Roles { get; set; } = new List<string>();
    public IList<string> RoleCodes { get; set; } = new List<string>();
    public IList<string> Permissions { get; set; } = new List<string>();
    public IList<UserHotelDto> Hotels { get; set; } = new List<UserHotelDto>();
    public IList<UserMenuDto> Menus { get; set; } = new List<UserMenuDto>();
}

public class UserHotelDto
{
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public bool IsPrimaryHotel { get; set; }
    public bool CanAccessHotel { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string? EmployeeId { get; set; }
    public string? Designation { get; set; }
}

public class UserMenuDto
{
    public Guid MenuId { get; set; }
    public Guid? ParentMenuId { get; set; }
    public string MenuCode { get; set; } = string.Empty;
    public string MenuName { get; set; } = string.Empty;
    public string? RoutePath { get; set; }
    public string? Icon { get; set; }
    public string? ModuleName { get; set; }
    public int DisplayOrder { get; set; }
    public bool CanView { get; set; }
    public bool CanAdd { get; set; }
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
    public bool CanApprove { get; set; }
    public bool CanExport { get; set; }
    public IList<UserMenuDto> Children { get; set; } = new List<UserMenuDto>();
}
