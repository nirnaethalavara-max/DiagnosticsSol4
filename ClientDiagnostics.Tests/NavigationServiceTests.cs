using ClientDiagnostics.Services;
using ClientDiagnostics.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using FluentAssertions;

namespace ClientDiagnostics.Tests.Services
{
    public class NavigationServiceTests
    {
        private readonly Mock<IServiceProvider> _serviceProviderMock;
        private readonly Mock<IApplicationState> _appStateMock;
        private readonly Mock<ILogger<NavigationService>> _loggerMock;
        private readonly NavigationService _navigationService;

        public NavigationServiceTests()
        {
            _serviceProviderMock = new Mock<IServiceProvider>();
            _appStateMock = new Mock<IApplicationState>();
            _loggerMock = new Mock<ILogger<NavigationService>>();
            _navigationService = new NavigationService(
                _serviceProviderMock.Object,
                _appStateMock.Object,
                _loggerMock.Object);
        }

        [Fact]
        public void NavigateTo_ShouldSetCurrentViewModelAndUpdateHeader()
        {
            // Arrange
            var vm = new LoginViewModel(null, null, null);
            _serviceProviderMock.Setup(x => x.GetService(typeof(LoginViewModel))).Returns(vm);
            _appStateMock.SetupProperty(x => x.CurrentViewModel, null);
            _appStateMock.SetupProperty(x => x.IsHeaderVisible, true);

            // Act
            _navigationService.NavigateTo<LoginViewModel>();

            // Assert
            _appStateMock.Object.CurrentViewModel.Should().Be(vm);
            _appStateMock.Object.IsHeaderVisible.Should().BeFalse(); // LoginViewModel скрывает хедер
        }

        [Fact]
        public void NavigateTo_WithCallback_ShouldInvokeCallback()
        {
            // Arrange
            var vm = new PatientsListViewModel(null, null, null, null, null);
            _serviceProviderMock.Setup(x => x.GetService(typeof(PatientsListViewModel))).Returns(vm);
            _appStateMock.SetupProperty(x => x.CurrentViewModel);
            _appStateMock.SetupProperty(x => x.IsHeaderVisible);

            bool callbackInvoked = false;
            Action<PatientsListViewModel> callback = (v) => callbackInvoked = true;

            // Act
            _navigationService.NavigateTo(callback);

            // Assert
            callbackInvoked.Should().BeTrue();
            _appStateMock.Object.CurrentViewModel.Should().Be(vm);
        }

        [Fact]
        public void GoBack_ShouldRestorePreviousViewModel()
        {
            // Arrange
            var firstVm = new LoginViewModel(null, null, null);
            var secondVm = new RegisterViewModel(null, null, null);
            _serviceProviderMock.Setup(x => x.GetService(typeof(LoginViewModel))).Returns(firstVm);
            _serviceProviderMock.Setup(x => x.GetService(typeof(RegisterViewModel))).Returns(secondVm);

            _appStateMock.SetupProperty(x => x.CurrentViewModel);
            _appStateMock.SetupProperty(x => x.IsHeaderVisible);

            // Navigate to first, then second
            _navigationService.NavigateTo<LoginViewModel>();
            _navigationService.NavigateTo<RegisterViewModel>();

            // Act
            _navigationService.GoBack();

            // Assert
            _appStateMock.Object.CurrentViewModel.Should().Be(firstVm);
        }

        [Fact]
        public void GoBack_WhenHistoryEmpty_ShouldNotThrow()
        {
            // Arrange
            _appStateMock.SetupProperty(x => x.CurrentViewModel);
            _appStateMock.SetupProperty(x => x.IsHeaderVisible);

            // Act
            _navigationService.GoBack();

            // Assert - no exception
        }
    }
}