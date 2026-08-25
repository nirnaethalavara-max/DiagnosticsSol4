using Diagnostics.Shared.Models;

namespace Diagnostics.Services
{
    public interface IJwtTokenGenerator
    {
        string GenerateToken(User user);
    }

}
