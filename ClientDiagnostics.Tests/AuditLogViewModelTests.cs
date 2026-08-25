using ClientDiagnostics.Infrastructure;
using ClientDiagnostics.Services;
using ClientDiagnostics.ViewModels;
using Moq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace ClientDiagnostics.Tests.ViewModels
{
    public class AuditLogViewModelTests
    {
        private readonly Mock<IAuditApi> _auditApiMock;
        private readonly Mock<IDialogService> _dialogServiceMock;
        private readonly Mock<INavigationService> _navServiceMock;
        private readonly AuditLogViewModel _viewModel;

        public AuditLogViewModelTests()
        {
            _auditApiMock = new Mock<IAuditApi>();
            _dialogServiceMock = new Mock<IDialogService>();
            _navServiceMock = new Mock<INavigationService>();
            _viewModel = new AuditLogViewModel(
                _auditApiMock.Object,
                _dialogServiceMock.Object,
                _navServiceMock.Object);
        }

        [Fact]
        public async Task Constructor_ShouldLoadLogs()
        {
            // Arrange
            var logs = new List<AuditLogDto> { new AuditLogDto { Id = 1, DoctorName = "Doc" } };
            _auditApiMock.Setup(x => x.GetAuditLogsAsync()).ReturnsAsync(logs);

            // Act
            var viewModel = new AuditLogViewModel(
                _auditApiMock.Object,
                _dialogServiceMock.Object,
                _navServiceMock.Object);

            // Чакаем загрузкі
            await Task.Delay(100);

            // Assert
            viewModel.Logs.Should().HaveCount(1);
            viewModel.Logs[0].DoctorName.Should().Be("Doc");
        }

        [Fact]
        public void GoBackCommand_ShouldNavigateBack()
        {
            // Act
            _viewModel.GoBackCommand.Execute(null);

            // Assert
            _navServiceMock.Verify(x => x.GoBack(), Times.Once);
        }

        [Fact]
        public async Task RefreshLogsCommand_ShouldReloadLogs()
        {
            // Arrange
            var logs = new List<AuditLogDto> { new AuditLogDto { Id = 2 } };
            _auditApiMock.Setup(x => x.GetAuditLogsAsync()).ReturnsAsync(logs);

            // Act
            await _viewModel.RefreshLogsCommand.ExecuteAsync(null);

            // Assert
            _viewModel.Logs.Should().HaveCount(1);
            _viewModel.Logs[0].Id.Should().Be(2);
        }
    }
}