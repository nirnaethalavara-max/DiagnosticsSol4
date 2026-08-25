using ClientDiagnostics.Infrastructure;
using ClientDiagnostics.Services;
using Diagnostics.Shared.AuthDto;
using Microsoft.Extensions.Logging;
using Moq;
using Refit;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;
using System.Net.Http;

namespace ClientDiagnostics.Tests.Services
{
    public class PatientServiceTests
    {
        private readonly Mock<IPatientsApi> _patientsApiMock;
        private readonly Mock<ILogger<PatientService>> _loggerMock;
        private readonly PatientService _patientService;

        public PatientServiceTests()
        {
            _patientsApiMock = new Mock<IPatientsApi>();
            _loggerMock = new Mock<ILogger<PatientService>>();
            _patientService = new PatientService(_patientsApiMock.Object, _loggerMock.Object);
        }

        [Fact]
        public async Task GetPatientsLookupAsync_ShouldReturnListOnSuccess()
        {
            // Arrange
            var expected = new List<PatientLookupDto> { new PatientLookupDto { CardNumber = "1" } };
            _patientsApiMock.Setup(x => x.GetPatientsLookupAsync()).ReturnsAsync(expected);

            // Act
            var result = await _patientService.GetPatientsLookupAsync();

            // Assert
            result.Should().BeEquivalentTo(expected);
        }

        [Fact]
        public async Task GetPatientsLookupAsync_ApiException_ShouldReturnNull()
        {
            // Arrange
            var httpResponse = new HttpResponseMessage(System.Net.HttpStatusCode.InternalServerError);
            var apiException = await ApiException.Create(
                new HttpRequestMessage(),
                HttpMethod.Get,
                httpResponse,
                new RefitSettings()
            );

            _patientsApiMock
                .Setup(x => x.GetPatientsLookupAsync())
                .ThrowsAsync(apiException);

            // Act
            var result = await _patientService.GetPatientsLookupAsync();

            // Assert
            result.Should().BeNull();
        }


        [Fact]
        public async Task DeletePatientAsync_ShouldReturnTrueOnSuccess()
        {
            // Arrange
            _patientsApiMock.Setup(x => x.DeletePatientAsync("1")).Returns(Task.CompletedTask);

            // Act
            var result = await _patientService.DeletePatientAsync("1");

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public async Task DeletePatientAsync_Exception_ShouldReturnFalse()
        {
            // Arrange
            _patientsApiMock.Setup(x => x.DeletePatientAsync("1")).ThrowsAsync(new System.Exception());

            // Act
            var result = await _patientService.DeletePatientAsync("1");

            // Assert
            result.Should().BeFalse();
        }
    }
}