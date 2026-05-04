using AtithiSuite.Core.Entities;

namespace AtithiSuite.Application.Services;

public interface IJwtService
{
    string GenerateJwtToken(User user, IList<string> roles);
    string GenerateRefreshToken();
}
