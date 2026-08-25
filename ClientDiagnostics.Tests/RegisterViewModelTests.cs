using ClientDiagnostics.Services;
using ClientDiagnostics.ViewModels;
using Moq;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace ClientDiagnostics.Tests.ViewModels
{
    public class RegisterViewModelTests
    {
        private readonly Mock<IAuthService> _authServiceMock;
        private readonly Mock<INavigationService> _navServiceMock;
        private readonly Mock<IDialogService> _dialogServiceMock;
        private readonly RegisterViewModel _viewModel;

        public RegisterViewModelTests()
        {
            _authServiceMock = new Mock<IAuthService>();
            _navServiceMock = new Mock<INavigationService>();
            _dialogServiceMock = new Mock<IDialogService>();
            _viewModel = new RegisterViewModel(
                _authServiceMock.Object,
                _navServiceMock.Object,
                _dialogServiceMock.Object);
        }

        [Fact]
        public void BackToLoginCommand_ShouldNavigateBack()
        {
            // Act
            _viewModel.BackToLoginCommand.Execute(null);

            // Assert
            _navServiceMock.Verify(x => x.GoBack(), Times.Once);
        }

        [Fact]
        public void CanRegister_ShouldReturnFalseWhenFieldsEmptyOrLoading()
        {
            _viewModel.Username = "";
            _viewModel.FullName = "";
            _viewModel.IsLoading = false;
            _viewModel.RegisterCommand.CanExecute(null).Should().BeFalse();

            _viewModel.Username = "user";
            _viewModel.FullName = "Name";
            _viewModel.IsLoading = true;
            _viewModel.RegisterCommand.CanExecute(null).Should().BeFalse();

            _viewModel.Username = "user";
            _viewModel.FullName = "Name";
            _viewModel.IsLoading = false;
            _viewModel.RegisterCommand.CanExecute(null).Should().BeTrue();
        }

        [Fact]
        public async Task RegisterAsync_Success_ShouldShowSuccessAndNavigateToLogin()
        {
            // Arrange
            _viewModel.Username = "user";
            _viewModel.FullName = "Full Name";
            var passwordProviderMock = new Mock<IPasswordProvider>();
            passwordProviderMock.Setup(x => x.GetPassword()).Returns("pass");
            _authServiceMock.Setup(x => x.RegisterAsync("user", "pass", "Full Name")).ReturnsAsync(true);

            // Act
            await _viewModel.RegisterCommand.ExecuteAsync(passwordProviderMock.Object);

            // Assert
            _dialogServiceMock.Verify(x => x.ShowWarning("Рэгістрацыя паспяховая! Роля 'Доктар' прысвоена аўтаматычна.", "Поспех"), Times.Once);
            _navServiceMock.Verify(x => x.NavigateTo<LoginViewModel>(It.IsAny<System.Action<LoginViewModel>>()), Times.Once);
            passwordProviderMock.Verify(x => x.Clear(), Times.Once);
        }

        [Fact]
        public async Task RegisterAsync_Failure_ShouldShowError()
        {
            // Arrange
            _viewModel.Username = "user";
            _viewModel.FullName = "Full Name";
            var passwordProviderMock = new Mock<IPasswordProvider>();
            passwordProviderMock.Setup(x => x.GetPassword()).Returns("pass");
            _authServiceMock.Setup(x => x.RegisterAsync("user", "pass", "Full Name")).ReturnsAsync(false);

            // Act
            await _viewModel.RegisterCommand.ExecuteAsync(passwordProviderMock.Object);

            // Assert
            _dialogServiceMock.Verify(x => x.ShowError("Не ўдалося зарэгістравацца. Магчыма, гэты лагін ужо заняты альбо сервер недаступны.", "Памылка"), Times.Once);
        }
    }
}