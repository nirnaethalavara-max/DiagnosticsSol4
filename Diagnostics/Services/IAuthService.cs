using Diagnostics.Shared.AuthDto;
using Diagnostics.Shared.Models;

namespace Diagnostics.Services
{
    public interface IAuthService
    {
        // Метад вяртае праўду (true), калі рэгістрацыя паспяховая, альбо памылку ў выглядзе тэксту
        Task<(bool IsSuccess, string Message)> RegisterAsync(RegisterDto dto);

        // Метад вяртае аб'ект карыстальніка, калі лагін/пароль правільныя, і null, калі не
        Task<AuthResponseDto?> LoginAsync(LoginDto dto);
    }
}
