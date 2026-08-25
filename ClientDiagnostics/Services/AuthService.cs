using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using ClientDiagnostics.Infrastructure;
using Diagnostics.Shared.AuthDto;
using Refit;
using System.Security.Claims;
using Microsoft.Extensions.Logging;

namespace ClientDiagnostics.Services
{
    public class AuthService : IAuthService
    {
        private readonly IAuthApi _authApi;
        private readonly ITokenStorage _tokenStorage;
        private readonly ISessionManager _sessionManager; // новый
        private readonly IUserSession _userSession;        // может остаться, но лучше тоже через интерфейс
        private readonly ILogger<AuthService> _logger;

        public AuthService(IAuthApi authApi,
                    ITokenStorage tokenStorage,
                    ISessionManager sessionManager,
                    IUserSession userSession,
                    ILogger<AuthService> logger) // дадаём
        {
            _authApi = authApi;
            _tokenStorage = tokenStorage;
            _sessionManager = sessionManager;
            _userSession = userSession;
            _logger = logger;
        }

        public async Task<bool> LoginAsync(string login, string password)
        {
            try
            {
                _logger.LogInformation("Спроба ўваходу карыстальніка {Login}", login);
                var response = await _authApi.LoginAsync(new LoginDto { Login = login, Password = password });

                if (!string.IsNullOrEmpty(response.Token))
                {
                    _tokenStorage.SaveToken(response.Token);
                    _sessionManager.UpdateSessionFromToken(response.Token);
                    _userSession.Username = login;
                    _logger.LogInformation("Карыстальнік {Login} паспяхова ўвайшоў", login);
                    return true;
                }
                _logger.LogWarning("Пусты токен для {Login}", login);
                return false;
            }
            catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning(ex, "Няўдалая аўтэнтыфікацыя для {Login}", login);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Памылка пры ўваходзе {Login}", login);
                return false;
            }
        }


        public async Task<bool> RegisterAsync(string login, string password, string fullName)
        {
            try
            {
                // Збіраем DTO, які цалкам супадае з серверным чаканнем
                var registerDto = new RegisterDto
                {
                    Login = login,
                    Password = password,
                    FullName = fullName,
                    RoleName = string.Empty // Сервер сам паставіць ролю Доктара (ID = 3)
                };

                // Адпраўляем на сервер праз Refit
                await _authApi.RegisterAsync(registerDto);
                return true;
            }
            catch (Exception)
            {
                // Калі карыстальнік ужо існуе (сервер вярнуў 400 Bad Request) ці няма сеткі
                return false;
            }
        }



    }
}
