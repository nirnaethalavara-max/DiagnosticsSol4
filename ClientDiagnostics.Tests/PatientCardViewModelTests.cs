using ClientDiagnostics.Infrastructure;
using ClientDiagnostics.Services;
using ClientDiagnostics.ViewModels;
using Diagnostics.Shared.AuthDto;
using Moq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace ClientDiagnostics.Tests.ViewModels
{
    public class PatientCardViewModelTests
    {
        private readonly Mock<IPatientsApi> _patientsApiMock;
        private readonly Mock<IDiagnosticApi> _diagnosticApiMock;
        private readonly Mock<IDialogService> _dialogServiceMock;
        private readonly Mock<INavigationService> _navigationServiceMock;
        private readonly PatientCardViewModel _viewModel;

        public PatientCardViewModelTests()
        {
            _patientsApiMock = new Mock<IPatientsApi>();
            _diagnosticApiMock = new Mock<IDiagnosticApi>();
            _dialogServiceMock = new Mock<IDialogService>();
            _navigationServiceMock = new Mock<INavigationService>();
            _viewModel = new PatientCardViewModel(
                _patientsApiMock.Object,
                _diagnosticApiMock.Object,
                _dialogServiceMock.Object,
                _navigationServiceMock.Object);
        }

        [Fact]
        public async Task InitializeAsync_ShouldLoadHistory()
        {
            // Arrange
            var history = new List<TestResultDto>
            {
                new TestResultDto { Id = 1, TestName = "Test1", ResultValue = 5 },
                new TestResultDto { Id = 2, TestName = "Test2", ResultValue = 10 }
            };
            _patientsApiMock.Setup(x => x.GetPatientHistoryAsync("123")).ReturnsAsync(history);

            // Act
            await _viewModel.InitializeAsync("123", "Patient", () => { });

            // Assert
            _viewModel.TestHistory.Should().HaveCount(2);
            _viewModel.PatientName.Should().Be("Patient");
        }

        [Fact]
        public async Task DeleteSelectedTest_WithConfirmation_ShouldRemoveTest()
        {
            // Arrange
            var history = new List<TestResultDto>
            {
                new TestResultDto { Id = 1, TestName = "Test1" }
            };
            _patientsApiMock.Setup(x => x.GetPatientHistoryAsync("123")).ReturnsAsync(history);
            await _viewModel.InitializeAsync("123", "Patient", () => { });
            _viewModel.SelectedTest = _viewModel.TestHistory[0];
            _dialogServiceMock.Setup(x => x.Confirm(It.IsAny<string>(), It.IsAny<string>())).Returns(true);
            _patientsApiMock.Setup(x => x.DeleteSingleRecordAsync(1)).Returns(Task.CompletedTask);

            // Act
            await _viewModel.DeleteSelectedTestCommand.ExecuteAsync(null);

            // Assert
            _patientsApiMock.Verify(x => x.DeleteSingleRecordAsync(1), Times.Once);
            _viewModel.TestHistory.Should().BeEmpty();
        }

        [Fact]
        public async Task RunAutoDiagnostics_ShouldCallDiagnosticApi()
        {
            // Arrange
            var history = new List<TestResultDto> { new TestResultDto { Id = 1 } };
            _patientsApiMock.Setup(x => x.GetPatientHistoryAsync("123")).ReturnsAsync(history);
            await _viewModel.InitializeAsync("123", "Patient", () => { });
            _diagnosticApiMock.Setup(x => x.AnalyzeAsync(It.IsAny<DiagnosticRequestDto>()))
                .ReturnsAsync(new List<DiagnosisDto> { new DiagnosisDto { Name = "Flu" } });

            // Act
            await _viewModel.RunAutoDiagnosticsCommand.ExecuteAsync(null);

            // Assert
            _diagnosticApiMock.Verify(x => x.AnalyzeAsync(It.Is<DiagnosticRequestDto>(d => d.CardNumber == "123")), Times.Once);
            _dialogServiceMock.Verify(x => x.ShowWarning(It.Is<string>(s => s.Contains("Flu")), "Вынік дыягностыкі"), Times.Once);
        }
    }
}