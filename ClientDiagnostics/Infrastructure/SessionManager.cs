using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using CommunityToolkit.Mvvm.Messaging; // Дадаем для працы з мэсэнджарам
using ClientDiagnostics.Messages;       // Дадаем спасылку на наша паведамленне

namespace ClientDiagnostics.Infrastructure
{
    public class SessionManager : ISessionManager
    {
        private readonly IUserSession _userSession;

        public SessionManager(IUserSession userSession)
        {
            _userSession = userSession;
        }

        public void UpdateSessionFromToken(string token)
        {
            if (string.IsNullOrEmpty(token))
                throw new ArgumentException("Token cannot be null or empty.", nameof(token));

            try
            {
                var handler = new JwtSecurityTokenHandler();
                var jwtToken = handler.ReadJwtToken(token);

                // Извлекаем claims
                var nameClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value;
                var roleClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value;

                // Обновляем сессию
                _userSession.FullName = nameClaim ?? "Лекар клінікі";
                _userSession.RoleName = roleClaim ?? string.Empty;

                // ============================================================
                // АДПРАЎЛЯЕМ СІГНАЛ ПРА ПАСПЯХОВЫ ЎВАХОД/АЎТАЛАГІН!
                // ============================================================
                WeakReferenceMessenger.Default.Send(new UserSessionChangedMessage((_userSession.FullName, _userSession.RoleName)));
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Не удалось распарсить токен.", ex);
            }
        }

        public void ClearSession()
        {
            _userSession.Clear();

            // ============================================================
            // АДПРАЎЛЯЕМ СІГНАЛ АЧЫСТКІ ПРЫ ВЫХАДЗЕ З СІСТЭМЫ!
            // ============================================================
            WeakReferenceMessenger.Default.Send(new UserSessionChangedMessage((string.Empty, string.Empty)));
        }
    }
}
