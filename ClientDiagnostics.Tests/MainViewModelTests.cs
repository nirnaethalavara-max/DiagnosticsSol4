using ClientDiagnostics.Infrastructure;
using ClientDiagnostics.Messages;
using ClientDiagnostics.Services;
using ClientDiagnostics.ViewModels;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace ClientDiagnostics.Tests.ViewModels
{
    public class MainViewModelTests
    {
        private readonly Mock<ITokenStorage> _tokenStorageMock;
        private readonly Mock<IUserSession> _userSessionMock;
        private readonly Mock<ISessionManager> _sessionManagerMock;
        private readonly Mock<INavigationService> _navServiceMock;
        private readonly Mock<IApplicationState> _appStateMock;
        private readonly Mock<ILogger<MainViewModel>> _loggerMock;

        public MainViewModelTests()
        {
            _tokenStorageMock = new Mock<ITokenStorage>();
            _userSessionMock = new Mock<IUserSession>();
            _sessionManagerMock = new Mock<ISessionManager>();
            _navServiceMock = new Mock<INavigationService>();
            _appStateMock = new Mock<IApplicationState>();
            _loggerMock = new Mock<ILogger<MainViewModel>>();

            // Setup appState properties
            _appStateMock.SetupProperty(x => x.CurrentViewModel, null);
            _appStateMock.SetupProperty(x => x.IsHeaderVisible, true);
        }

        [Fact]
        public void Constructor_AutoLogin_WithValidToken_ShouldNavigateToPatientsList()
        {
            // Arrange
            var token = GenerateValidToken();
            _tokenStorageMock.Setup(x => x.GetToken()).Returns(token);
            _userSessionMock.SetupProperty(x => x.FullName, "John");
            _userSessionMock.SetupProperty(x => x.RoleName, "Адміністратар");

            // Act
            var vm = new MainViewModel(
                _tokenStorageMock.Object,
                _userSessionMock.Object,
                _sessionManagerMock.Object,
                _navServiceMock.Object,
                _appStateMock.Object,
                _loggerMock.Object);

            // Assert
            _navServiceMock.Verify(x => x.NavigateTo<PatientsListViewModel>(), Times.AtLeastOnce);
            _navServiceMock.Verify(x => x.NavigateTo<LoginViewModel>(), Times.Never);
            _sessionManagerMock.Verify(x => x.UpdateSessionFromToken(token), Times.Once);
        }

        [Fact]
        public void Constructor_AutoLogin_WithExpiredToken_ShouldClearAndNavigateToLogin()
        {
            // Arrange
            var token = GenerateExpiredToken();
            _tokenStorageMock.Setup(x => x.GetToken()).Returns(token);

            // Act
            var vm = new MainViewModel(
                _tokenStorageMock.Object,
                _userSessionMock.Object,
                _sessionManagerMock.Object,
                _navServiceMock.Object,
                _appStateMock.Object,
                _loggerMock.Object);

            // Assert
            _tokenStorageMock.Verify(x => x.ClearToken(), Times.Once);
            _sessionManagerMock.Verify(x => x.ClearSession(), Times.Once);
            // Дапускаем, што навігацыя можа быць выклікана больш за адзін раз (з-за ўнутраных паведамленняў)
            _navServiceMock.Verify(x => x.NavigateTo<LoginViewModel>(), Times.AtLeastOnce);
        }

        [Fact]
        public void Constructor_AutoLogin_WithNoToken_ShouldNavigateToLogin()
        {
            // Arrange
            _tokenStorageMock.Setup(x => x.GetToken()).Returns((string)null);

            // Act
            var vm = new MainViewModel(
                _tokenStorageMock.Object,
                _userSessionMock.Object,
                _sessionManagerMock.Object,
                _navServiceMock.Object,
                _appStateMock.Object,
                _loggerMock.Object);

            // Assert
            _navServiceMock.Verify(x => x.NavigateTo<LoginViewModel>(), Times.Once);
            _sessionManagerMock.Verify(x => x.UpdateSessionFromToken(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void Receive_UserSessionChangedMessage_ShouldUpdateUserProperties()
        {
            // Arrange
            var vm = new MainViewModel(
                _tokenStorageMock.Object,
                _userSessionMock.Object,
                _sessionManagerMock.Object,
                _navServiceMock.Object,
                _appStateMock.Object,
                _loggerMock.Object);

            // Act
            var message = new UserSessionChangedMessage(("Jane", "Галоўны ўрач"));
            vm.Receive(message);

            // Assert
            vm.CurrentUserName.Should().Be("Jane");
            vm.CurrentUserRole.Should().Be("Галоўны ўрач");
            vm.IsAdminOrHeadDoctor.Should().BeTrue();
            vm.IsAdmin.Should().BeFalse(); // не Адміністратар
        }

        [Fact]
        public void Receive_ForceLogoutMessage_ShouldClearAndNavigateToLogin()
        {
            // Arrange
            var vm = new MainViewModel(
                _tokenStorageMock.Object,
                _userSessionMock.Object,
                _sessionManagerMock.Object,
                _navServiceMock.Object,
                _appStateMock.Object,
                _loggerMock.Object);

            // Act
            var message = new ForceLogoutMessage("Token expired");
            vm.Receive(message);

            // Assert
            _tokenStorageMock.Verify(x => x.ClearToken(), Times.Once);
            _sessionManagerMock.Verify(x => x.ClearSession(), Times.Once);
            _navServiceMock.Verify(x => x.NavigateTo<LoginViewModel>(), Times.AtLeastOnce);
            vm.CurrentUserName.Should().BeEmpty();
            vm.CurrentUserRole.Should().BeEmpty();
        }

        [Fact]
        public void LogoutCommand_ShouldClearAndNavigateToLogin()
        {
            // Arrange
            var vm = new MainViewModel(
                _tokenStorageMock.Object,
                _userSessionMock.Object,
                _sessionManagerMock.Object,
                _navServiceMock.Object,
                _appStateMock.Object,
                _loggerMock.Object);

            // Act
            vm.LogoutCommand.Execute(null);

            // Assert
            _tokenStorageMock.Verify(x => x.ClearToken(), Times.Once);
            _sessionManagerMock.Verify(x => x.ClearSession(), Times.Once);
            _navServiceMock.Verify(x => x.NavigateTo<LoginViewModel>(), Times.AtLeastOnce);
        }

        [Fact]
        public void NavigateAdminCommand_ShouldNavigateToAdmin()
        {
            // Arrange
            var vm = new MainViewModel(
                _tokenStorageMock.Object,
                _userSessionMock.Object,
                _sessionManagerMock.Object,
                _navServiceMock.Object,
                _appStateMock.Object,
                _loggerMock.Object);

            // Act
            vm.NavigateAdminCommand.Execute(null);

            // Assert
            _navServiceMock.Verify(x => x.NavigateTo<AdminViewModel>(), Times.Once);
        }

        [Fact]
        public void NavigateAuditLogsCommand_ShouldNavigateToAuditLogs()
        {
            // Arrange
            var vm = new MainViewModel(
                _tokenStorageMock.Object,
                _userSessionMock.Object,
                _sessionManagerMock.Object,
                _navServiceMock.Object,
                _appStateMock.Object,
                _loggerMock.Object);

            // Act
            vm.NavigateAuditLogsCommand.Execute(null);

            // Assert
            _navServiceMock.Verify(x => x.NavigateTo<AuditLogViewModel>(), Times.Once);
        }

        // Дапаможныя метады для стварэння токенаў
        private string GenerateValidToken()
        {
            var claims = new[] { new Claim(ClaimTypes.Name, "John"), new Claim(ClaimTypes.Role, "Адміністратар") };
            var token = new JwtSecurityToken(claims: claims, expires: DateTime.UtcNow.AddHours(1));
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private string GenerateExpiredToken()
        {
            var claims = new[] { new Claim(ClaimTypes.Name, "John") };
            var token = new JwtSecurityToken(claims: claims, expires: DateTime.UtcNow.AddHours(-1));
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}