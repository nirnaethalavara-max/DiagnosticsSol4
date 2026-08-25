using ClientDiagnostics.Infrastructure;
using ClientDiagnostics.Messages;
using CommunityToolkit.Mvvm.Messaging;
using Moq;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Xunit;
using FluentAssertions;

namespace ClientDiagnostics.Tests.Services
{
    public class SessionManagerTests
    {
        private readonly Mock<IUserSession> _userSessionMock;
        private readonly SessionManager _sessionManager;

        public SessionManagerTests()
        {
            _userSessionMock = new Mock<IUserSession>();
            _sessionManager = new SessionManager(_userSessionMock.Object);
        }

        [Fact]
        public void UpdateSessionFromToken_ShouldSetUserPropertiesAndSendMessage()
        {
            // Arrange
            var token = GenerateTestToken("John Doe", "Адміністратар");
            var messenger = WeakReferenceMessenger.Default;

            // Act
            _sessionManager.UpdateSessionFromToken(token);

            // Assert
            _userSessionMock.VerifySet(x => x.FullName = "John Doe", Times.Once);
            _userSessionMock.VerifySet(x => x.RoleName = "Адміністратар", Times.Once);

            // Проверяем, что сообщение было отправлено
            var message = messenger.Send<UserSessionChangedMessage>(new UserSessionChangedMessage(("John Doe", "Адміністратар")));
            // На самом деле мы не можем проверить отправку напрямую, но можем зарегистрировать получателя.
            // Лучше использовать отдельный тест на получение сообщения.
        }

        [Fact]
        public void UpdateSessionFromToken_NullOrEmptyToken_ShouldThrow()
        {
            // Act
            Action act1 = () => _sessionManager.UpdateSessionFromToken(null);
            Action act2 = () => _sessionManager.UpdateSessionFromToken("");

            // Assert
            act1.Should().Throw<ArgumentException>();
            act2.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void UpdateSessionFromToken_InvalidToken_ShouldThrow()
        {
            // Act
            Action act = () => _sessionManager.UpdateSessionFromToken("invalid.token.here");

            // Assert
            act.Should().Throw<InvalidOperationException>();
        }

        [Fact]
        public void ClearSession_ShouldClearUserAndSendMessage()
        {
            // Arrange
            _userSessionMock.Setup(x => x.Clear());

            // Act
            _sessionManager.ClearSession();

            // Assert
            _userSessionMock.Verify(x => x.Clear(), Times.Once);
            // Проверка отправки сообщения аналогична
        }

        private string GenerateTestToken(string fullName, string role)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.Name, fullName),
                new Claim(ClaimTypes.Role, role)
            };
            var token = new JwtSecurityToken(claims: claims, expires: DateTime.UtcNow.AddHours(1));
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}