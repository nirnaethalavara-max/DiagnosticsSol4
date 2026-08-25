using Diagnostics.Controllers;
using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Services;
using Diagnostics.Shared.AuthDto;
using Diagnostics.Shared.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace Diagnostics.Tests.Controllers
{
    public class PatientsControllerTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly PatientManagementService _patientService; // рэальны сэрвіс
        private readonly PatientsController _controller;

        public PatientsControllerTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            // Ствараем рэальны сэрвіс з замоканым UnitOfWork
            _patientService = new PatientManagementService(_unitOfWorkMock.Object);
            _controller = new PatientsController(_unitOfWorkMock.Object, _patientService);

            // Макуем HttpContext з карыстальнікам
            var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("id", "1")
            }));
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };
        }

        [Fact]
        public async Task GetPatientsLookup_ReturnsOkWithList()
        {
            // Arrange
            var patients = new List<PatientLookupDto> { new PatientLookupDto { CardNumber = "1" } };
            _unitOfWorkMock.Setup(x => x.TestResults.GetUniquePatientsAsync()).ReturnsAsync(patients);

            // Act
            var result = await _controller.GetPatientsLookup();

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().BeEquivalentTo(patients);
        }

        [Fact]
        public async Task GetHistory_ReturnsOkWithHistory()
        {
            // Arrange
            var cardNumber = "123";
            var history = new List<TestResult>
            {
                new TestResult { Id = 1, TestId = 1, ResultValue = 10, TestDate = "2024-01-01" }
            };
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(cardNumber)).ReturnsAsync(history);

            // Act
            var result = await _controller.GetHistory(cardNumber);

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            var dtoList = okResult.Value.Should().BeAssignableTo<IEnumerable<TestResultDto>>().Subject;
            dtoList.Should().HaveCount(1);
        }

        [Fact]
        public async Task Delete_ValidCard_ReturnsOk()
        {
            // Arrange
            var cardNumber = "123";
            var records = new List<TestResult> { new TestResult { CardNumber = cardNumber } };
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(cardNumber)).ReturnsAsync(records);

            // Act
            var result = await _controller.Delete(cardNumber);

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().BeEquivalentTo(new { message = "Пацыент і ўсе яго аналізы паспяхова выдалены." });
            _unitOfWorkMock.Verify(x => x.TestResults.RemoveRange(records), Times.Once);
            _unitOfWorkMock.Verify(x => x.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task Delete_NotFound_ReturnsNotFound()
        {
            // Arrange
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync("123")).ReturnsAsync((IEnumerable<TestResult>)null);

            // Act
            var result = await _controller.Delete("123");

            // Assert
            result.Should().BeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public async Task CreatePatient_ValidDto_ReturnsCreated()
        {
            // Arrange
            var dto = new CreatePatientWithTestsDto
            {
                CardNumber = "1",
                PatientName = "Test",
                SpeciesId = 1,
                SelectedTests = new List<TestItemDto>()
            };
            // Наладжваем UnitOfWork, каб вяртаў пусты спіс пры праверцы існавання
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(dto.CardNumber))
                .ReturnsAsync((IEnumerable<TestResult>)null);
            _unitOfWorkMock.Setup(x => x.CompleteAsync()).ReturnsAsync(1);

            // Act
            var result = await _controller.CreatePatient(dto);

            // Assert
            var createdResult = result.Should().BeOfType<ObjectResult>().Subject;
            createdResult.StatusCode.Should().Be(201);
            // Правяраем, што AddAsync быў выкліканы (хоць бы адзін раз)
            _unitOfWorkMock.Verify(x => x.TestResults.AddAsync(It.IsAny<TestResult>()), Times.AtLeastOnce);
            _unitOfWorkMock.Verify(x => x.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task CreatePatient_InvalidDto_ReturnsBadRequest()
        {
            // Arrange
            var dto = new CreatePatientWithTestsDto { CardNumber = "" };

            // Act
            var result = await _controller.CreatePatient(dto);

            // Assert
            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task CreatePatient_ExistingCard_ReturnsBadRequest()
        {
            // Arrange
            var dto = new CreatePatientWithTestsDto { CardNumber = "1" };
            var existing = new List<TestResult> { new TestResult { CardNumber = "1" } };
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(dto.CardNumber))
                .ReturnsAsync(existing);

            // Act
            var result = await _controller.CreatePatient(dto);

            // Assert
            var badResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badResult.Value.Should().BeEquivalentTo(new { message = $"Пацыент з нумарам карткі {dto.CardNumber} ужо існуе." });
        }

        [Fact]
        public async Task UpdatePatient_Valid_ReturnsOk()
        {
            // Arrange
            var cardNumber = "1";
            var dto = new PatientUpdateDto
            {
                PatientName = "New",
                SpeciesId = 1,
                SelectedTests = new List<TestItemDto>()
            };
            // Наладжваем UnitOfWork, каб вяртаў існуючыя запісы для гэтай карткі
            var existingRecords = new List<TestResult>
            {
                new TestResult { Id = 1, CardNumber = cardNumber, TestId = 1, ResultValue = 5 }
            };
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(cardNumber))
                .ReturnsAsync(existingRecords);
            _unitOfWorkMock.Setup(x => x.CompleteAsync()).ReturnsAsync(1);

            // Act
            var result = await _controller.UpdatePatient(cardNumber, dto);

            // Assert
            result.Should().BeOfType<OkObjectResult>();
            _unitOfWorkMock.Verify(x => x.CompleteAsync(), Times.Once);
            // Правяраем, што метад RemoveRange быў выкліканы (бо ўсе запісы выдаляюцца, бо SelectedTests пусты)
            _unitOfWorkMock.Verify(x => x.TestResults.RemoveRange(It.IsAny<IEnumerable<TestResult>>()), Times.Once);
        }

        [Fact]
        public async Task UpdatePatient_NotFound_ReturnsNotFound()
        {
            // Arrange
            var cardNumber = "1";
            var dto = new PatientUpdateDto();
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(cardNumber))
                .ReturnsAsync((IEnumerable<TestResult>)null);

            // Act
            var result = await _controller.UpdatePatient(cardNumber, dto);

            // Assert
            result.Should().BeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public async Task CheckCardNumberExists_ReturnsTrueIfExists()
        {
            // Arrange
            var cardNumber = "1";
            var records = new List<TestResult> { new TestResult { CardNumber = cardNumber } };
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(cardNumber)).ReturnsAsync(records);

            // Act
            var result = await _controller.CheckCardNumberExists(cardNumber);

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().Be(true);
        }

        [Fact]
        public async Task CheckCardNumberExists_ReturnsFalseIfNotExists()
        {
            // Arrange
            var cardNumber = "1";
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(cardNumber))
                .ReturnsAsync((IEnumerable<TestResult>)null);

            // Act
            var result = await _controller.CheckCardNumberExists(cardNumber);

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().Be(false);
        }

        [Fact]
        public async Task GetAdminStats_ReturnsOkWithVisits()
        {
            // Arrange
            var visits = new List<PatientLookupDto> { new PatientLookupDto { CardNumber = "1", TestDate = DateTime.Today } };
            _unitOfWorkMock.Setup(x => x.TestResults.GetVisitsForLastMonthAsync(It.IsAny<string>())).ReturnsAsync(visits);

            // Act
            var result = await _controller.GetAdminStats();

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().BeEquivalentTo(visits);
        }

        [Fact]
        public async Task DeleteSingleRecord_Valid_ReturnsOk()
        {
            // Arrange
            long id = 1;
            var record = new TestResult { Id = id };
            _unitOfWorkMock.Setup(x => x.TestResults.GetByIdAsync(id)).ReturnsAsync(record);

            // Act
            var result = await _controller.DeleteSingleRecord(id);

            // Assert
            result.Should().BeOfType<OkObjectResult>();
            _unitOfWorkMock.Verify(x => x.TestResults.RemoveRange(It.Is<IEnumerable<TestResult>>(r => r.Contains(record))), Times.Once);
            _unitOfWorkMock.Verify(x => x.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task DeleteSingleRecord_NotFound_ReturnsNotFound()
        {
            // Arrange
            _unitOfWorkMock.Setup(x => x.TestResults.GetByIdAsync(1)).ReturnsAsync((TestResult)null);

            // Act
            var result = await _controller.DeleteSingleRecord(1);

            // Assert
            result.Should().BeOfType<NotFoundObjectResult>();
        }
    }
}