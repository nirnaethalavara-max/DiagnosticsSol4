using System.Security.Claims;
using Diagnostics.Services;
using Diagnostics.Shared.AuthDto;
using Diagnostics.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Diagnostics.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // Шлях у браўзеры будзе: api/auth
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        // Dependency Injection аўтаматычна перадасць сюды сэрвіс
        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        // =====================================================
        // 1. РЭГІСТРАЦЫЯ (POST api/auth/register)
        // =====================================================
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            // Выклікаем асінхронны сэрвіс і атрымліваем картэж (bool, string)
            var (isSuccess, message) = await _authService.RegisterAsync(dto);

            if (!isSuccess)
            {
                // Калі лагін заняты — вяртаем REST-код 400 Bad Request
                return BadRequest(new { message });
            }

            // Калі ўсё добра — вяртаем REST-код 200 OK
            return Ok(new { message });
        }

        // =====================================================
        // 2. ЎВАХОД / ЛАГІН (POST api/auth/login)
        // =====================================================
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            // Проста выклікаем сэрвіс і чакаем гатовы вынік з токенам
            AuthResponseDto? responseDto = await _authService.LoginAsync(dto);

            if (responseDto == null)
            {
                return Unauthorized("Няправільны лагін або пароль!");
            }

            // Калі ўсё добра — аддаем гатовы DTO
            return Ok(responseDto);
        }


    }
}
