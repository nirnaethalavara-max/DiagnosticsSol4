using System;

namespace ClientDiagnostics.Infrastructure
{
    public interface ISessionManager
    {
        /// <summary>
        /// Обновляет данные сессии из JWT-токена.
        /// </summary>
        void UpdateSessionFromToken(string token);

        /// <summary>
        /// Очищает сессию (при выходе).
        /// </summary>
        void ClearSession();
    }
}