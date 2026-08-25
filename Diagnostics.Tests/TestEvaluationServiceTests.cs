using Diagnostics.Shared.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace Diagnostics.Tests.Services
{
    public class TestEvaluationServiceTests
    {
        private DiagnosticsContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<DiagnosticsContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new DiagnosticsContext(options);
        }

        [Fact]
        public async Task EvaluateBatch_AssignsNormAndCondition()
        {
            // Arrange
            using var context = CreateContext();
            var species = new Species { Id = 1, Name = "Cat" };
            var test = new Test { Id = 1, TestName = "Glucose", UnitOfMeasure = "mmol/l" };
            var norm = new TestNorm { TestId = 1, SpeciesId = 1, NormMin = 3.0, NormMax = 5.0 };
            var state = new State { Id = 1, Name = "Hyperglycemia" };
            var interpretation = new TestInterpretation
            {
                TestId = 1,
                SpeciesId = 1,
                NormId = 1,
                InterpretationName = "Падвышаны",
                ResultingStateId = 1
            };
            context.Species.Add(species);
            context.Tests.Add(test);
            context.TestNorms.Add(norm);
            context.States.Add(state);
            context.TestInterpretations.Add(interpretation);
            await context.SaveChangesAsync();

            var service = new TestEvaluationService(context);

            var results = new List<TestResult>
            {
                new TestResult { TestId = 1, SpeciesId = 1, ResultValue = 4.0 },
                new TestResult { TestId = 1, SpeciesId = 1, ResultValue = 6.0 }
            };

            // Act
            await service.EvaluateBatchAsync(results);

            // Assert
            results[0].ConditionName.Should().Be("Норма");
            results[0].StatusId.Should().Be(0);
            results[1].ConditionName.Should().Be("Hyperglycemia");
            results[1].StatusId.Should().Be(1);
        }

        [Fact]
        public async Task GetDeviations_ReturnsOnlyDeviations()
        {
            // Arrange
            using var context = CreateContext();
            var species = new Species { Id = 1, Name = "Cat" };
            var test = new Test { Id = 1, TestName = "Glucose", UnitOfMeasure = "mmol/l" };
            var norm = new TestNorm { TestId = 1, SpeciesId = 1, NormMin = 3.0, NormMax = 5.0 };
            var state = new State { Id = 1, Name = "Hyper" };
            var interpretation = new TestInterpretation
            {
                TestId = 1,
                SpeciesId = 1,
                NormId = 1,
                InterpretationName = "Падвышаны",
                ResultingStateId = 1
            };
            context.Species.Add(species);
            context.Tests.Add(test);
            context.TestNorms.Add(norm);
            context.States.Add(state);
            context.TestInterpretations.Add(interpretation);
            await context.SaveChangesAsync();

            var service = new TestEvaluationService(context);
            var results = new List<TestResult>
            {
                new TestResult { TestId = 1, SpeciesId = 1, ResultValue = 4.0 }, // normal
                new TestResult { TestId = 1, SpeciesId = 1, ResultValue = 6.0 }  // deviation
            };

            // Act
            var deviations = await service.GetDeviationsAsync(results);

            // Assert
            deviations.Should().HaveCount(1);
            deviations[0].Result.ResultValue.Should().Be(6.0);
            deviations[0].Interpretation.InterpretationName.Should().Be("Падвышаны");
        }
    }
}