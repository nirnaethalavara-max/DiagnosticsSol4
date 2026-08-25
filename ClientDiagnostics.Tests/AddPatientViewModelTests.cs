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
    public class AddPatientViewModelTests
    {
        private readonly Mock<IPatientsApi> _patientsApiMock;
        private readonly Mock<IDictionaryApi> _dictionaryApiMock;
        private readonly Mock<IDialogService> _dialogServiceMock;
        private readonly AddPatientViewModel _viewModel;

        public AddPatientViewModelTests()
        {
            _patientsApiMock = new Mock<IPatientsApi>();
            _dictionaryApiMock = new Mock<IDictionaryApi>();
            _dialogServiceMock = new Mock<IDialogService>();
            _viewModel = new AddPatientViewModel(
                _patientsApiMock.Object,
                _dictionaryApiMock.Object,
                _dialogServiceMock.Object);
        }

        [Fact]
        public async Task InitializeAsync_NewPatient_ShouldGenerateCardNumber()
        {
            // Arrange
            var existingPatients = new List<PatientLookupDto>
            {
                new PatientLookupDto { CardNumber = "10" },
                new PatientLookupDto { CardNumber = "5" }
            };
            _patientsApiMock.Setup(x => x.GetPatientsLookupAsync()).ReturnsAsync(existingPatients);
            _dictionaryApiMock.Setup(x => x.GetSpeciesAsync()).ReturnsAsync(new List<SpeciesDto>());
            _dictionaryApiMock.Setup(x => x.GetAvailableTestsAsync()).ReturnsAsync(new List<TestDto>());

            bool onSaveCalled = false;
            bool onCancelCalled = false;

            // Act
            await _viewModel.InitializeAsync(() => onSaveCalled = true, () => onCancelCalled = true);

            // Assert
            _viewModel.CardNumber.Should().Be("11");
            _viewModel.IsEditMode.Should().BeFalse();
        }

        [Fact]
        public async Task InitializeAsync_EditMode_ShouldLoadPatientHistory()
        {
            // Arrange
            var existingPatient = new PatientLookupDto { CardNumber = "5", PatientName = "Old" };
            var history = new List<TestResultDto>
            {
                new TestResultDto { TestId = 1, ResultValue = 10, TestDate = "2024-01-01" }
            };
            _patientsApiMock.Setup(x => x.GetPatientHistoryAsync("5")).ReturnsAsync(history);
            _dictionaryApiMock.Setup(x => x.GetAvailableTestsAsync()).ReturnsAsync(new List<TestDto> { new TestDto { Id = 1, TestName = "Test" } });
            _dictionaryApiMock.Setup(x => x.GetSpeciesAsync()).ReturnsAsync(new List<SpeciesDto>());

            // Act
            await _viewModel.InitializeAsync(() => { }, () => { }, existingPatient);

            // Assert
            _viewModel.IsEditMode.Should().BeTrue();
            _viewModel.CardNumber.Should().Be("5");
            _viewModel.PatientName.Should().Be("Old");
            _viewModel.SelectedTests.Should().HaveCount(1);
        }

        [Fact]
        public async Task SaveCommand_NewPatient_ShouldCallCreateApi()
        {
            // Arrange
            _viewModel.CardNumber = "1";
            _viewModel.PatientName = "Test";
            _viewModel.SelectedSpecies = new SpeciesDto { Id = 1 };
            _viewModel.SelectedTests.Add(new TestEntry { SelectedTest = new TestDto { Id = 1 }, ResultValueString = "10" });
            bool onSaveCalled = false;
            await _viewModel.InitializeAsync(() => onSaveCalled = true, () => { });

            // Act
            await _viewModel.SaveCommand.ExecuteAsync(null);

            // Assert
            _patientsApiMock.Verify(x => x.CreatePatientAsync(It.IsAny<CreatePatientWithTestsDto>()), Times.Once);
            _dialogServiceMock.Verify(x => x.ShowWarning("Картка пацыента створана!", "Поспех"), Times.Once);
            onSaveCalled.Should().BeTrue();
        }

        [Fact]
        public void AddTestCommand_ShouldAddEmptyTest()
        {
            // Act
            _viewModel.AddTestCommand.Execute(null);

            // Assert
            _viewModel.SelectedTests.Should().HaveCount(2);
        }

        [Fact]
        public void RemoveTestCommand_ShouldRemoveTestIfMoreThanOne()
        {
            // Arrange
            _viewModel.AddTestCommand.Execute(null); // now 2 tests

            // Act
            _viewModel.RemoveTestCommand.Execute(_viewModel.SelectedTests.Last());

            // Assert
            _viewModel.SelectedTests.Should().HaveCount(1);
        }
    }
}