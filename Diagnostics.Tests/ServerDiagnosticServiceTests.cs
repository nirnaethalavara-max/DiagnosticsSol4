using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Services;
using Diagnostics.Shared.AuthDto;
using Diagnostics.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace Diagnostics.Tests.Services
{
    public class ServerDiagnosticServiceTests : IDisposable
    {
        private readonly DiagnosticsContext _context;
        private readonly TestEvaluationService _evaluationService;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly ServerDiagnosticService _service;

        public ServerDiagnosticServiceTests()
        {
            // 1. Ствараем in-memory базу даных для TestEvaluationService
            var options = new DbContextOptionsBuilder<DiagnosticsContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            _context = new DiagnosticsContext(options);

            // 2. Напаўняем тэставымі данымі
            SeedDatabase();

            // 3. Ствараем рэальны TestEvaluationService
            _evaluationService = new TestEvaluationService(_context);

            // 4. Мокаем IUnitOfWork
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            // 5. Ствараем рэальны ServerDiagnosticService
            _service = new ServerDiagnosticService(_evaluationService, _unitOfWorkMock.Object);
        }

        private void SeedDatabase()
        {
            // Віды
            var species1 = new Species { Id = 1, Name = "Cat" };
            var species2 = new Species { Id = 2, Name = "Dog" };
            _context.Species.AddRange(species1, species2);

            // Тэсты
            var test1 = new Test { Id = 1, TestName = "Glucose", UnitOfMeasure = "mmol/l" };
            var test2 = new Test { Id = 2, TestName = "Hemoglobin", UnitOfMeasure = "g/l" };
            _context.Tests.AddRange(test1, test2);

            // Нормы
            var norm1 = new TestNorm { Id = 1, TestId = 1, SpeciesId = 1, NormMin = 3.0, NormMax = 5.0 };
            var norm2 = new TestNorm { Id = 2, TestId = 2, SpeciesId = 1, NormMin = 120, NormMax = 160 };
            _context.TestNorms.AddRange(norm1, norm2);

            // Станы
            var state1 = new State { Id = 1, Name = "Hyperglycemia" };
            var state2 = new State { Id = 2, Name = "Anemia" };
            _context.States.AddRange(state1, state2);

            // Дыягназы
            var diagnosis1 = new Diagnosis { Id = 1, Name = "Diabetes" };
            var diagnosis2 = new Diagnosis { Id = 2, Name = "Iron Deficiency" };
            _context.Diagnoses.AddRange(diagnosis1, diagnosis2);

            // Сувязі State-Diagnosis
            state1.Diagnoses.Add(diagnosis1);
            state2.Diagnoses.Add(diagnosis2);

            // Інтэрпрэтацыі
            var interp1 = new TestInterpretation
            {
                Id = 1,
                TestId = 1,
                SpeciesId = 1,
                NormId = 1,
                InterpretationName = "Падвышаны",
                ResultingStateId = 1
            };
            var interp2 = new TestInterpretation
            {
                Id = 2,
                TestId = 2,
                SpeciesId = 1,
                NormId = 2,
                InterpretationName = "Паніжаны",
                ResultingStateId = 2
            };
            _context.TestInterpretations.AddRange(interp1, interp2);

            _context.SaveChanges();
        }

        public void Dispose()
        {
            _context.Dispose();
        }

        [Fact]
        public async Task GetDiagnosesForRequest_WithSelectedIds_UsesSelected()
        {
            // Arrange
            var cardNumber = "123";
            var dto = new DiagnosticRequestDto
            {
                CardNumber = cardNumber,
                SelectedRecordIds = new List<long> { 2 } // выбіраем толькі другі запіс
            };

            // Ствараем запісы: першы - падвышаны (дыягназ Diabetes), другі - паніжаны (дыягназ Iron Deficiency)
            var records = new List<TestResult>
            {
                new TestResult { Id = 1, CardNumber = cardNumber, TestId = 1, SpeciesId = 1, ResultValue = 6.0 }, // падвышаны
                new TestResult { Id = 2, CardNumber = cardNumber, TestId = 2, SpeciesId = 1, ResultValue = 100 } // паніжаны
            };

            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(cardNumber))
                .ReturnsAsync(records);

            // Act
            var diagnoses = await _service.GetDiagnosesForRequestAsync(dto);

            // Assert
            // Павінен вярнуцца толькі дыягназ ад другога запісу (Iron Deficiency)
            diagnoses.Should().HaveCount(1);
            diagnoses[0].Id.Should().Be(2);
            diagnoses[0].Name.Should().Be("Iron Deficiency");
        }

        [Fact]
        public async Task GetDiagnosesForRequest_NoSelected_UseLatestDate()
        {
            // Arrange
            var cardNumber = "123";
            var dto = new DiagnosticRequestDto { CardNumber = cardNumber };

            // Ствараем запісы з рознымі датамі:
            // Id=1 (пазнейшая дата) – падвышаны (Diabetes)
            // Id=2 (ранняя дата) – паніжаны (Iron Deficiency)
            var records = new List<TestResult>
            {
                new TestResult { Id = 1, CardNumber = cardNumber, TestId = 1, SpeciesId = 1, ResultValue = 6.0, TestDate = "2025-01-02" },
                new TestResult { Id = 2, CardNumber = cardNumber, TestId = 2, SpeciesId = 1, ResultValue = 100, TestDate = "2025-01-01" }
            };

            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(cardNumber))
                .ReturnsAsync(records);

            // Act
            var diagnoses = await _service.GetDiagnosesForRequestAsync(dto);

            // Assert
            // Павінен вярнуцца дыягназ ад запісу з найбольш позняй датай (Id=1) – Diabetes
            diagnoses.Should().HaveCount(1);
            diagnoses[0].Id.Should().Be(1);
            diagnoses[0].Name.Should().Be("Diabetes");
        }

        [Fact]
        public async Task GetDiagnosesForRequest_NoRecords_ThrowsInvalidOperation()
        {
            // Arrange
            var cardNumber = "123";
            var dto = new DiagnosticRequestDto { CardNumber = cardNumber };
            _unitOfWorkMock.Setup(x => x.TestResults.GetByCardNumberAsync(cardNumber))
                .ReturnsAsync(new List<TestResult>());

            // Act
            Func<Task> act = () => _service.GetDiagnosesForRequestAsync(dto);

            // Assert
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage($"У пацыента з карткай {cardNumber} няма аналізаў для правядзення дыягностыкі.");
        }

        [Fact]
        public async Task PerformDiagnostics_ReturnsIntersectionOfDiagnoses()
        {
            // Arrange
            // Ствараем запісы, якія будуць мець адхіленні:
            // Першы - падвышаны (Diabetes), другі - паніжаны (Iron Deficiency)
            // Перасячэнне - пустое, таму вернуцца ўсе дыягназы (абодва)
            var results = new List<TestResult>
            {
                new TestResult { Id = 1, CardNumber = "123", TestId = 1, SpeciesId = 1, ResultValue = 6.0 },
                new TestResult { Id = 2, CardNumber = "123", TestId = 2, SpeciesId = 1, ResultValue = 100 }
            };

            // Act
            var diagnoses = await _service.PerformDiagnosticsAsync(results);

            // Assert
            // Паколькі няма перасячэння, вяртаюцца ўсе унікальныя дыягназы
            diagnoses.Should().HaveCount(2);
            diagnoses.Select(d => d.Id).Should().BeEquivalentTo(new[] { 1, 2 });
        }

        [Fact]
        public async Task PerformDiagnostics_ReturnsIntersection_WhenCommonDiagnosisExists()
        {
            // Arrange
            // Бярэм існуючы дыягназ з Id=1 (створаны ў SeedDatabase)
            var existingDiagnosis = _context.Diagnoses.First(d => d.Id == 1);

            // Ствараем новы тэст "Cholesterol" з нормай, станам і інтэрпрэтацыяй
            var test3 = new Test { Id = 3, TestName = "Cholesterol", UnitOfMeasure = "mmol/l" };
            var norm3 = new TestNorm { TestId = 3, SpeciesId = 1, NormMin = 2.0, NormMax = 4.0 };
            var state3 = new State { Id = 3, Name = "Hypercholesterolemia" };
            // Прывязваем да таго ж дыягназу
            state3.Diagnoses.Add(existingDiagnosis);

            var interp3 = new TestInterpretation
            {
                TestId = 3,
                SpeciesId = 1,
                NormId = 3,
                InterpretationName = "Падвышаны",
                ResultingStateId = 3
            };

            _context.Tests.Add(test3);
            _context.TestNorms.Add(norm3);
            _context.States.Add(state3);
            _context.TestInterpretations.Add(interp3);
            await _context.SaveChangesAsync();

            // Падрыхтоўваем вынікі аналізаў: абодва падвышаныя
            var results = new List<TestResult>
    {
        new TestResult { Id = 1, CardNumber = "123", TestId = 1, SpeciesId = 1, ResultValue = 6.0 }, // Glucose падвышаны
        new TestResult { Id = 3, CardNumber = "123", TestId = 3, SpeciesId = 1, ResultValue = 5.0 } // Cholesterol падвышаны
    };

            // Act
            var diagnoses = await _service.PerformDiagnosticsAsync(results);

            // Assert
            // Павінна быць перасячэнне – толькі адзін дыягназ (Diabetes, Id=1)
            diagnoses.Should().HaveCount(1);
            diagnoses[0].Id.Should().Be(1);
            diagnoses[0].Name.Should().Be("Diabetes");
        }
    }
}