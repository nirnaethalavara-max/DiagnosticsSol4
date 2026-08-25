using Diagnostics.Controllers;
using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Services;
using Diagnostics.Shared.AuthDto;
using Diagnostics.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace Diagnostics.Tests.Controllers
{
    public class DiagnosticControllerTests : IDisposable
    {
        private readonly DiagnosticsContext _context;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly TestEvaluationService _evaluationService;
        private readonly ServerDiagnosticService _diagnosticService;
        private readonly DiagnosticController _controller;

        public DiagnosticControllerTests()
        {
            // 1. Ствараем in-memory базу даных для TestEvaluationService
            var options = new DbContextOptionsBuilder<DiagnosticsContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            _context = new DiagnosticsContext(options);

            // 2. Сілкуем тэставыя даныя (нормы, інтэрпрэтацыі, станы, дыягназы)
            SeedDatabase();

            // 3. Ствараем рэальны TestEvaluationService з in-memory кантэкстам
            _evaluationService = new TestEvaluationService(_context);

            // 4. Мокаем IUnitOfWork (будзе вяртаць тэставыя вынікі)
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            // 5. Ствараем рэальны ServerDiagnosticService з замоканым UnitOfWork і рэальным EvaluationService
            _diagnosticService = new ServerDiagnosticService(_evaluationService, _unitOfWorkMock.Object);

            // 6. Ствараем кантролер
            _controller = new DiagnosticController(_diagnosticService);
        }

        private void SeedDatabase()
        {
            var species = new Species { Id = 1, Name = "Cat" };
            var test = new Test { Id = 1, TestName = "Glucose", UnitOfMeasure = "mmol/l" };
            var norm = new TestNorm { TestId = 1, SpeciesId = 1, NormMin = 3.0, NormMax = 5.0 };
            var state = new State { Id = 1, Name = "Hyperglycemia" };
            var diagnosis = new Diagnosis { Id = 1, Name = "Diabetes" };
            var interpretation = new TestInterpretation
            {
                TestId = 1,
                SpeciesId = 1,
                NormId = 1,
                InterpretationName = "Падвышаны",
                ResultingStateId = 1
            };

            _context.Species.Add(species);
            _context.Tests.Add(test);
            _context.TestNorms.Add(norm);
            _context.States.Add(state);
            _context.Diagnoses.Add(diagnosis);
            // Сувязь State–Diagnosis (многія да многіх) праз навігацыйную ўласцівасць
            state.Diagnoses.Add(diagnosis);
            _context.TestInterpretations.Add(interpretation);
            _context.SaveChanges();
        }

        public void Dispose()
        {
            _context.Dispose();
        }

        [Fact]
        public async Task Analyze_ValidRequest_ReturnsOkWithDiagnoses()
        {
            // Arrange
            var dto = new DiagnosticRequestDto { CardNumber = "123", SelectedRecordIds = new List<long> { 1 } };
            var testResults = new List<TestResult>
            {
                new TestResult { Id = 1, CardNumber = "123", TestId = 1, SpeciesId = 1, ResultValue = 6.0 } // падвышаны
            };
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(dto.CardNumber))
                .ReturnsAsync(testResults);

            // Act
            var result = await _controller.Analyze(dto);

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            var diagnoses = okResult.Value.Should().BeAssignableTo<IEnumerable<object>>().Subject;
            diagnoses.Should().HaveCount(1);
            var first = diagnoses.First();
            first.Should().BeEquivalentTo(new { Id = 1, Name = "Diabetes" });
        }

        [Fact]
        public async Task Analyze_InvalidRequest_ReturnsBadRequest()
        {
            // Arrange
            var dto = new DiagnosticRequestDto { CardNumber = null };

            // Act
            var result = await _controller.Analyze(dto);

            // Assert
            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task Analyze_ServiceThrowsInvalidOperation_ReturnsBadRequest()
        {
            // Arrange
            var dto = new DiagnosticRequestDto { CardNumber = "123" };
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(dto.CardNumber))
                .ReturnsAsync(new List<TestResult>());

            // Act
            var result = await _controller.Analyze(dto);

            // Assert
            var badResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badResult.Value.Should().BeEquivalentTo(new { message = "У пацыента з карткай 123 няма аналізаў для правядзення дыягностыкі." });
        }

        [Fact]
        public async Task Analyze_WithSelectedTests_ReturnsOk()
        {
            // Arrange
            var dto = new DiagnosticRequestDto
            {
                CardNumber = "123",
                SelectedRecordIds = new List<long> { 1, 2 }
            };
            var testResults = new List<TestResult>
            {
                new TestResult { Id = 1, CardNumber = "123", TestId = 1, SpeciesId = 1, ResultValue = 6.0 }, // падвышаны
                new TestResult { Id = 2, CardNumber = "123", TestId = 1, SpeciesId = 1, ResultValue = 4.0 }  // норма
            };
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(dto.CardNumber))
                .ReturnsAsync(testResults);

            // Act
            var result = await _controller.Analyze(dto);

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            var diagnoses = okResult.Value.Should().BeAssignableTo<IEnumerable<object>>().Subject;
            // Паколькі адзін тэст у норме, а другі падвышаны – будзе адзін дыягназ (Diabetes)
            diagnoses.Should().HaveCount(1);
        }
    }
}