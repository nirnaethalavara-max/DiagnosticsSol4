using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Services;
using Diagnostics.Shared.AuthDto;
using Diagnostics.Shared.Models;
using Moq;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace Diagnostics.Tests.Services
{
    public class PatientManagementServiceTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly PatientManagementService _service;

        public PatientManagementServiceTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _service = new PatientManagementService(_unitOfWorkMock.Object);
        }

        [Fact]
        public async Task CreatePatient_NewPatient_AddsRecords()
        {
            // Arrange
            var dto = new CreatePatientWithTestsDto
            {
                CardNumber = "1",
                PatientName = "Test",
                SpeciesId = 1,
                SelectedTests = new List<TestItemDto>
                {
                    new TestItemDto { TestId = 1, ResultValue = 10 },
                    new TestItemDto { TestId = 2, ResultValue = 20 }
                }
            };
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(dto.CardNumber))
                .ReturnsAsync((IEnumerable<TestResult>)null);

            // Act
            await _service.CreatePatientAsync(dto, 1);

            // Assert
            _unitOfWorkMock.Verify(x => x.TestResults.AddAsync(It.IsAny<TestResult>()), Times.Exactly(2));
            _unitOfWorkMock.Verify(x => x.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task CreatePatient_ExistingCard_ThrowsInvalidOperation()
        {
            // Arrange
            var dto = new CreatePatientWithTestsDto { CardNumber = "1" };
            var existing = new List<TestResult> { new TestResult { CardNumber = "1" } };
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(dto.CardNumber)).ReturnsAsync(existing);

            // Act
            var act = () => _service.CreatePatientAsync(dto, 1);

            // Assert
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage($"Пацыент з нумарам карткі {dto.CardNumber} ужо існуе.");
        }

        [Fact]
        public async Task UpdatePatient_Existing_UpdatesRecords()
        {
            // Arrange
            var cardNumber = "1";
            var existingRecords = new List<TestResult>
            {
                new TestResult { Id = 1, CardNumber = cardNumber, TestId = 1, ResultValue = 5 },
                new TestResult { Id = 2, CardNumber = cardNumber, TestId = 2, ResultValue = 6 }
            };
            var dto = new PatientUpdateDto
            {
                PatientName = "New Name",
                SpeciesId = 2,
                SelectedTests = new List<TestItemDto>
                {
                    new TestItemDto { TestId = 1, ResultValue = 10 }, // update
                    new TestItemDto { TestId = 3, ResultValue = 30 }  // new
                }
            };
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(cardNumber))
                .ReturnsAsync(existingRecords);

            // Act
            await _service.UpdatePatientAsync(cardNumber, dto);

            // Assert
            // Павінен выдаліць запіс з TestId = 2 (не ўваходзіць у dto)
            _unitOfWorkMock.Verify(x => x.TestResults.RemoveRange(It.Is<IEnumerable<TestResult>>(r => r.Any(rr => rr.TestId == 2))), Times.Once);
            // Дадаць новы TestId = 3
            _unitOfWorkMock.Verify(x => x.TestResults.AddAsync(It.Is<TestResult>(r => r.TestId == 3)), Times.Once);
            // Абнавіць запіс з TestId = 1
            _unitOfWorkMock.Verify(x => x.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task UpdatePatient_NotFound_ThrowsInvalidOperation()
        {
            // Arrange
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync("1"))
                .ReturnsAsync((IEnumerable<TestResult>)null);

            // Act
            var act = () => _service.UpdatePatientAsync("1", new PatientUpdateDto());

            // Assert
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("Пацыент з такой карткай не знойдзены для рэдагавання.");
        }
    }
}