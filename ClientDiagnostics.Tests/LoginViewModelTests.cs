using ClientDiagnostics.Services;
using ClientDiagnostics.ViewModels;
using Moq;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace ClientDiagnostics.Tests.ViewModels
{
    public class LoginViewModelTests
    {
        private readonly Mock<IAuthService> _authServiceMock;
        private readonly Mock<INavigationService> _navServiceMock;
        private readonly Mock<IDialogService> _dialogServiceMock;
        private readonly LoginViewModel _viewModel;

        public LoginViewModelTests()
        {
            _authServiceMock = new Mock<IAuthService>();
            _navServiceMock = new Mock<INavigationService>();
            _dialogServiceMock = new Mock<IDialogService>();
            _viewModel = new LoginViewModel(
                _authServiceMock.Object,
                _navServiceMock.Object,
                _dialogServiceMock.Object);
        }

        [Fact]
        public void OpenRegisterCommand_ShouldNavigateToRegister()
        {
            // Act
            _viewModel.OpenRegisterCommand.Execute(null);

            // Assert
            _navServiceMock.Verify(x => x.NavigateTo<RegisterViewModel>(), Times.Once);
        }

        [Fact]
        public void CanLogin_ShouldReturnFalseWhenUsernameEmptyOrLoading()
        {
            // Arrange
            _viewModel.Username = "";
            _viewModel.IsLoading = false;

            // Act & Assert
            _viewModel.LoginCommand.CanExecute(null).Should().BeFalse();

            _viewModel.Username = "user";
            _viewModel.IsLoading = true;
            _viewModel.LoginCommand.CanExecute(null).Should().BeFalse();

            _viewModel.Username = "user";
            _viewModel.IsLoading = false;
            _viewModel.LoginCommand.CanExecute(null).Should().BeTrue();
        }

        [Fact]
        public async Task LoginAsync_ValidCredentials_ShouldNavigateToPatientsList()
        {
            // Arrange
            _viewModel.Username = "test";
            var passwordProviderMock = new Mock<IPasswordProvider>();
            passwordProviderMock.Setup(x => x.GetPassword()).Returns("pass");
            _authServiceMock.Setup(x => x.LoginAsync("test", "pass")).ReturnsAsync(true);

            // Act
            await _viewModel.LoginCommand.ExecuteAsync(passwordProviderMock.Object);

            // Assert
            _navServiceMock.Verify(x => x.NavigateTo<PatientsListViewModel>(), Times.Once);
            passwordProviderMock.Verify(x => x.Clear(), Times.Once);
            _dialogServiceMock.Verify(x => x.ShowWarning(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task LoginAsync_InvalidCredentials_ShouldShowWarning()
        {
            // Arrange
            _viewModel.Username = "test";
            var passwordProviderMock = new Mock<IPasswordProvider>();
            passwordProviderMock.Setup(x => x.GetPassword()).Returns("pass");
            _authServiceMock.Setup(x => x.LoginAsync("test", "pass")).ReturnsAsync(false);

            // Act
            await _viewModel.LoginCommand.ExecuteAsync(passwordProviderMock.Object);

            // Assert
            _navServiceMock.Verify(x => x.NavigateTo<PatientsListViewModel>(), Times.Never);
            _dialogServiceMock.Verify(x => x.ShowWarning("Няправільны лагін або пароль!", "Памылка ўваходу"), Times.Once);
        }

        [Fact]
        public async Task LoginAsync_Exception_ShouldShowError()
        {
            // Arrange
            _viewModel.Username = "test";
            var passwordProviderMock = new Mock<IPasswordProvider>();
            passwordProviderMock.Setup(x => x.GetPassword()).Returns("pass");
            _authServiceMock.Setup(x => x.LoginAsync("test", "pass")).ThrowsAsync(new System.Exception("Network error"));

            // Act
            await _viewModel.LoginCommand.ExecuteAsync(passwordProviderMock.Object);

            // Assert
            _dialogServiceMock.Verify(x => x.ShowError("Network error", "Памылка сеткі"), Times.Once);
        }
    }
}