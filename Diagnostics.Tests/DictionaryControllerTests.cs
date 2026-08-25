using Diagnostics.Controllers;
using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace Diagnostics.Tests.Controllers
{
    public class DictionaryControllerTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly DictionaryController _controller;

        public DictionaryControllerTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _controller = new DictionaryController(_unitOfWorkMock.Object);
        }

        [Fact]
        public async Task GetSpecies_ReturnsOkWithList()
        {
            // Arrange
            var species = new List<Species> { new Species { Id = 1, Name = "Cat" } };
            _unitOfWorkMock.Setup(x => x.GetAllSpeciesAsync()).ReturnsAsync(species);

            // Act
            var result = await _controller.GetSpecies();

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().BeEquivalentTo(new[] { new { Id = 1, Name = "Cat" } });
        }

        [Fact]
        public async Task GetAvailableTests_ReturnsOkWithList()
        {
            // Arrange
            var tests = new List<Test> { new Test { Id = 1, TestName = "Glucose", UnitOfMeasure = "mmol/l" } };
            _unitOfWorkMock.Setup(x => x.GetAllAvailableTestsAsync()).ReturnsAsync(tests);

            // Act
            var result = await _controller.GetAvailableTests();

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().BeEquivalentTo(new[] { new { Id = 1, TestName = "Glucose", UnitOfMeasure = "mmol/l" } });
        }
    }
}