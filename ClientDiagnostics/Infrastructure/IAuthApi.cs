using System.Threading.Tasks;
using Refit;
using Diagnostics.Shared.AuthDto; // Ваша прастора назваў з сервера!

namespace ClientDiagnostics.Infrastructure;

public interface IAuthApi
{
    [Post("/api/auth/login")]
    Task<AuthResponseDto> LoginAsync([Body] LoginDto request);

    [Post("/api/auth/register")]
    Task RegisterAsync([Body] RegisterDto request);
}
