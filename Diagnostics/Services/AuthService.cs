using Microsoft.EntityFrameworkCore;
using Diagnostics.Shared.AuthDto;
using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Shared.Models;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Diagnostics.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUnitOfWork _unitOfWork;       
        private readonly IJwtTokenGenerator _jwtTokenGenerator;

        public AuthService(IUnitOfWork unitOfWork, IJwtTokenGenerator jwtTokenGenerator)
        {
            _unitOfWork = unitOfWork;
            _jwtTokenGenerator = jwtTokenGenerator; 
        }

        public async Task<(bool IsSuccess, string Message)> RegisterAsync(RegisterDto dto)
        {
            var userExists = await _unitOfWork.Users.ExistsAsync(dto.Login);
            if (userExists)
            {
                return (false, "Карыстальнік з такім лагінам ужо існуе!");
            }

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var newUser = new User
            {
                Login = dto.Login,
                PasswordHash = passwordHash,
                FullName = dto.FullName,
                RoleId = 3L // Роля 'Доктар' (long)
            };

            _unitOfWork.Users.Add(newUser);
            await _unitOfWork.CompleteAsync();

            return (true, "Рэгістрацыя прайшла паспяхова!");
        }

        public async Task<AuthResponseDto?> LoginAsync(LoginDto dto)
        {
            // 1. Шукаем карыстальніка
            var user = await _unitOfWork.Users.GetByLoginWithRoleAsync(dto.Login);
            if (user == null) return null;

            // 2. Правяраем пароль
            bool isPasswordValid = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);
            if (!isPasswordValid) return null;

            // 3. Дэлегуем генерацыю токена спецыялізаванаму сервісу
            var tokenString = _jwtTokenGenerator.GenerateToken(user);

            // 4. Вяртаем вынік
            return new AuthResponseDto
            {
                UserId = user.Id,
                Login = user.Login,
                FullName = user.FullName,
                RoleName = user.Role.Name,
                Token = tokenString
            };
        }
    }
}
