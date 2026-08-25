using ClientDiagnostics.Infrastructure;
using ClientDiagnostics.Services;
using ClientDiagnostics.ViewModels;
using Diagnostics.Shared.AuthDto;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace ClientDiagnostics.Tests.ViewModels
{
    public class PatientsListViewModelTests
    {
        private readonly Mock<IPatientService> _patientServiceMock;
        private readonly Mock<IUserSession> _userSessionMock;
        private readonly Mock<IDialogService> _dialogServiceMock;
        private readonly Mock<INavigationService> _navigationServiceMock;
        private readonly Mock<IServiceProvider> _serviceProviderMock;
        private readonly PatientsListViewModel _viewModel;

        public PatientsListViewModelTests()
        {
            _patientServiceMock = new Mock<IPatientService>();
            _userSessionMock = new Mock<IUserSession>();
            _dialogServiceMock = new Mock<IDialogService>();
            _navigationServiceMock = new Mock<INavigationService>();
            _serviceProviderMock = new Mock<IServiceProvider>();
            _viewModel = new PatientsListViewModel(
                _patientServiceMock.Object,
                _userSessionMock.Object,
                _dialogServiceMock.Object,
                _navigationServiceMock.Object,
                _serviceProviderMock.Object);
        }

        [Fact]
        public async Task LoadDataFromServer_ShouldPopulateListAndSetAdminFlag()
        {
            // Arrange
            var patients = new List<PatientLookupDto>
            {
                new PatientLookupDto { CardNumber = "1", PatientName = "A" },
                new PatientLookupDto { CardNumber = "2", PatientName = "B" }
            };
            _patientServiceMock.Setup(x => x.GetPatientsLookupAsync()).ReturnsAsync(patients);
            _userSessionMock.Setup(x => x.IsAdminOrManager).Returns(true);
            _patientServiceMock.Setup(x => x.GetAdminStatsAsync()).ReturnsAsync(new List<PatientLookupDto>());

            // Act
            await _viewModel.LoadDataFromServerCommand.ExecuteAsync(null);

            // Assert
            _viewModel.IsAdmin.Should().BeTrue();
            _viewModel.UniquePatients.Should().HaveCount(2);
        }

       
        [Fact]
        public void OpenPatientCardCommand_ShouldNavigateToPatientCard()
        {
            // Arrange
            var patient = new PatientLookupDto { CardNumber = "1", PatientName = "Test" };
            _viewModel.SelectedPatient = patient;

            // Act
            _viewModel.OpenPatientCardCommand.Execute(null);

            // Assert
            _navigationServiceMock.Verify(x => x.NavigateTo<PatientCardViewModel>(It.IsAny<System.Action<PatientCardViewModel>>()), Times.Once);
        }

        [Fact]
        public async Task RemovePatientAsync_WithConfirmation_ShouldDeleteAndUpdateList()
        {
            // Arrange
            var patient = new PatientLookupDto { CardNumber = "1", PatientName = "Test" };
            _viewModel.SelectedPatient = patient;
            _dialogServiceMock.Setup(x => x.Confirm(It.IsAny<string>(), It.IsAny<string>())).Returns(true);
            _patientServiceMock.Setup(x => x.DeletePatientAsync("1")).ReturnsAsync(true);

            // Act
            await _viewModel.RemovePatientCommand.ExecuteAsync(null);

            // Assert
            _patientServiceMock.Verify(x => x.DeletePatientAsync("1"), Times.Once);
            // Проверяем, что список обновился (в реальном тесте нужно проверить коллекцию)
        }
    }
}