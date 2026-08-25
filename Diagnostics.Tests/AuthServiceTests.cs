using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Services;
using Diagnostics.Shared.AuthDto;
using Diagnostics.Shared.Models;
using Moq;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace Diagnostics.Tests.Services
{
    public class AuthServiceTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<IJwtTokenGenerator> _jwtTokenGeneratorMock;
        private readonly AuthService _authService;

        public AuthServiceTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _jwtTokenGeneratorMock = new Mock<IJwtTokenGenerator>();
            _authService = new AuthService(_unitOfWorkMock.Object, _jwtTokenGeneratorMock.Object); 

        }

        [Fact]
        public async Task Register_NewUser_ReturnsSuccess()
        {
            // Arrange
            var dto = new RegisterDto { Login = "new", Password = "pass", FullName = "New User" };
            _unitOfWorkMock.Setup(x => x.Users.ExistsAsync(dto.Login)).ReturnsAsync(false);

            // Act
            var (isSuccess, message) = await _authService.RegisterAsync(dto);

            // Assert
            isSuccess.Should().BeTrue();
            message.Should().Be("Рэгістрацыя прайшла паспяхова!");
            _unitOfWorkMock.Verify(x => x.Users.Add(It.IsAny<User>()), Times.Once);
            _unitOfWorkMock.Verify(x => x.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task Register_ExistingUser_ReturnsFailure()
        {
            // Arrange
            var dto = new RegisterDto { Login = "existing" };
            _unitOfWorkMock.Setup(x => x.Users.ExistsAsync(dto.Login)).ReturnsAsync(true);

            // Act
            var (isSuccess, message) = await _authService.RegisterAsync(dto);

            // Assert
            isSuccess.Should().BeFalse();
            message.Should().Be("Карыстальнік з такім лагінам ужо існуе!");
        }

        [Fact]
        public async Task Login_ValidCredentials_ReturnsResponse()
        {
            // Arrange
            var loginDto = new LoginDto { Login = "test", Password = "password" };

            // Генерируем валидный хэш BCrypt для пароля "password"
            string validBCryptHash = BCrypt.Net.BCrypt.HashPassword("password");

            // ВЫПРАВЛЕНО: Создаем фейковый объект Role, чтобы не было NullReferenceException внутри сервиса!
            var fakeRole = new Role { Id = 1, Name = "Admin" };
            var user = new User
            {
                Id = 1,
                Login = "test",
                PasswordHash = validBCryptHash,
                FullName = "Иван Иванов",
                Role = fakeRole // Привязали роль к пользователю
            };

            // Настройка репозитория пользователей (используем только реально существующий метод)
            _unitOfWorkMock
                .Setup(x => x.Users.GetByLoginWithRoleAsync(It.IsAny<string>()))
                .ReturnsAsync(user);

            // Настраиваем генератор токенов, чтобы он возвращал строку, а не null
            _jwtTokenGeneratorMock
                .Setup(x => x.GenerateToken(It.IsAny<User>()))
                .Returns("fake-jwt-token");

            // Act
            var result = await _authService.LoginAsync(loginDto);

            // Assert
            result.Should().NotBeNull();
            result.Token.Should().NotBeNullOrEmpty();
            result.FullName.Should().Be(user.FullName);
        }







        [Fact]
        public async Task Login_InvalidPassword_ReturnsNull()
        {
            // Arrange
            var loginDto = new LoginDto { Login = "test", Password = "wrong" };
            var user = new User { Login = "test", PasswordHash = BCrypt.Net.BCrypt.HashPassword("pass") };
            _unitOfWorkMock.Setup(x => x.Users.GetByLoginWithRoleAsync(loginDto.Login)).ReturnsAsync(user);

            // Act
            var result = await _authService.LoginAsync(loginDto);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task Login_UserNotFound_ReturnsNull()
        {
            // Arrange
            _unitOfWorkMock.Setup(x => x.Users.GetByLoginWithRoleAsync(It.IsAny<string>())).ReturnsAsync((User)null);

            // Act
            var result = await _authService.LoginAsync(new LoginDto { Login = "unknown" });

            // Assert
            result.Should().BeNull();
        }
    }
}