namespace Diagnostics.Shared.AuthDto
{
    // Клас для рэгістрацыі новага карыстальніка
    public class RegisterDto
    {
        public string Login { get; set; } = null!;
        public string Password { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public string RoleName { get; set; } = string.Empty;
    }

    // Клас для ўваходу (Login)
    public class LoginDto
    {
        public string Login { get; set; } = null!;
        public string Password { get; set; } = null!;
    }

    // Гэты аб'ект пойдзе па сетцы на дэсктоп
    public class AuthResponseDto
    {
        public long UserId { get; set; }
        public string Login { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public string RoleName { get; set; } = null!;
        public string Token { get; set; } = string.Empty;
    }
}
