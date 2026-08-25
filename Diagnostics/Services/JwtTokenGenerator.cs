using Diagnostics.Services;
using Diagnostics.Shared.AuthDto;
using Diagnostics.Shared.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly JwtOptions _options;

    // Праз канструктар атрымліваем моцна тыпізаваныя налады
    public JwtTokenGenerator(IOptions<JwtOptions> options)
    {
        _options = options.Value;

        if (string.IsNullOrEmpty(_options.SecretKey) || _options.SecretKey.Length < 32)
        {
            throw new InvalidOperationException("JWT SecretKey is missing or too short (min 32 chars).");
        }
    }

    public string GenerateToken(User user)
    {
        // ВЯРТАЕМ СТАРЫЯ НАЗВЫ КЛЕЙМАЎ, ЯКІЯ ЧАКАЕ WPF-КЛІЕНТ:
        var claims = new List<Claim>
    {
        new Claim("id", user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Login),
        new Claim(ClaimTypes.Role, user.Role.Name)
    };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: DateTime.Now.AddHours(_options.ExpiryHours), // Вяртаем лакальны час, каб пазбегнуць канфліктаў з гадзіннікамі кліента
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

}
