using ClientDiagnostics.Infrastructure;
using ClientDiagnostics.Services;
using Diagnostics.Shared.AuthDto;
using Microsoft.Extensions.Logging;
using Moq;
using Refit;
using System.Net;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;
using System.Net.Http;

namespace ClientDiagnostics.Tests.Services
{
    public class AuthServiceTests
    {
        private readonly Mock<IAuthApi> _authApiMock;
        private readonly Mock<ITokenStorage> _tokenStorageMock;
        private readonly Mock<ISessionManager> _sessionManagerMock;
        private readonly Mock<IUserSession> _userSessionMock;
        private readonly Mock<ILogger<AuthService>> _loggerMock;
        private readonly AuthService _authService;

        public AuthServiceTests()
        {
            _authApiMock = new Mock<IAuthApi>();
            _tokenStorageMock = new Mock<ITokenStorage>();
            _sessionManagerMock = new Mock<ISessionManager>();
            _userSessionMock = new Mock<IUserSession>();
            _loggerMock = new Mock<ILogger<AuthService>>();
            _authService = new AuthService(
                _authApiMock.Object,
                _tokenStorageMock.Object,
                _sessionManagerMock.Object,
                _userSessionMock.Object,
                _loggerMock.Object);
        }

        [Fact]
        public async Task LoginAsync_ValidCredentials_ShouldReturnTrueAndSaveToken()
        {
            // Arrange
            var login = "test";
            var password = "pass";
            var token = "jwt_token";
            var response = new AuthResponseDto { Token = token };

            _authApiMock
                .Setup(x => x.LoginAsync(It.Is<LoginDto>(d => d.Login == login && d.Password == password)))
                .ReturnsAsync(response);

            // Act
            var result = await _authService.LoginAsync(login, password);

            // Assert
            result.Should().BeTrue();
            _tokenStorageMock.Verify(x => x.SaveToken(token), Times.Once);
            _sessionManagerMock.Verify(x => x.UpdateSessionFromToken(token), Times.Once);
            _userSessionMock.VerifySet(x => x.Username = login, Times.Once);
        }

        [Fact]        
        public async Task LoginAsync_InvalidCredentials_ShouldReturnFalse()
        {
            // Arrange
            var httpResponse = new HttpResponseMessage(System.Net.HttpStatusCode.Unauthorized);
            var apiException = await ApiException.Create(
                new HttpRequestMessage(),
                HttpMethod.Post,
                httpResponse,
                new RefitSettings()
            );

            _authApiMock
                .Setup(x => x.LoginAsync(It.IsAny<LoginDto>()))
                .ThrowsAsync(apiException);

            // Act
            var result = await _authService.LoginAsync("bad", "bad");

            // Assert
            result.Should().BeFalse();
            _tokenStorageMock.Verify(x => x.SaveToken(It.IsAny<string>()), Times.Never);
        }


        [Fact]
        public async Task RegisterAsync_ValidData_ShouldReturnTrue()
        {
            // Arrange
            _authApiMock
                .Setup(x => x.RegisterAsync(It.IsAny<RegisterDto>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _authService.RegisterAsync("login", "pass", "Full Name");

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public async Task RegisterAsync_Exception_ShouldReturnFalse()
        {
            // Arrange
            _authApiMock
                .Setup(x => x.RegisterAsync(It.IsAny<RegisterDto>()))
                .ThrowsAsync(new System.Exception("Network error"));

            // Act
            var result = await _authService.RegisterAsync("login", "pass", "Full Name");

            // Assert
            result.Should().BeFalse();
        }
    }
}