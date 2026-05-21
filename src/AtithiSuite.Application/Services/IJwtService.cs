using AtithiSuite.Core.Entities;

namespace AtithiSuite.Application.Services;

public interface IJwtService
{
    string GenerateJwtToken(User user, IList<string> roles, IEnumerable<string>? permissions = null, string? userType = null, Guid? customerAccountId = null);
    string GenerateRefreshToken();
}
