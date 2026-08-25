using Diagnostics.Controllers;
using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace Diagnostics.Tests.Controllers
{
    public class AdminReferenceControllerTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly AdminReferenceController _controller;

        public AdminReferenceControllerTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _controller = new AdminReferenceController(_unitOfWorkMock.Object);
        }
        [Fact]
        public async Task GetAll_ValidEntity_ReturnsOk()
        {
            // Arrange
            var species = new List<Species> { new Species { Id = 1, Name = "Cat" } };

            // Наладжваем Moq так, каб ён перахапіў любы дынамічны выклік GetAllAsync
            // і вярнуў наш спіс, ігнаруючы Castle.Proxies адрозненні тыпаў
            _unitOfWorkMock
                .As<IUnitOfWork>()
                .Setup(x => x.GetAllAsync<Species>())
                .ReturnsAsync(species);

            // Act
            var result = await _controller.GetAll("Species");

            // Assert
            // Прыводзім вынік да ContentResult
            var contentResult = result.Should().BeOfType<ContentResult>().Subject;

            // Правяраем, што JSON унутры утрымлівае нашы дадзеныя (замест пустой уласцівасці StatusCode)
            contentResult.Content.Should().Contain("Cat");
            contentResult.ContentType.Should().Be("application/json");
        }


        [Fact]
        public async Task GetAll_InvalidEntity_ReturnsBadRequest()
        {
            // Act
            var result = await _controller.GetAll("Invalid");

            // Assert
            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task CreateEntity_Valid_ReturnsCreated()
        {
            // Arrange
            var json = JsonDocument.Parse("{\"Id\":0,\"Name\":\"Dog\"}").RootElement;
            _unitOfWorkMock.Setup(x => x.AddGenericAsync(It.IsAny<Species>())).Returns(Task.CompletedTask);
            _unitOfWorkMock.Setup(x => x.CompleteAsync()).ReturnsAsync(1);

            // Act
            var result = await _controller.CreateEntity("Species", json);

            // Assert
            var createdResult = result.Should().BeOfType<ObjectResult>().Subject;
            createdResult.StatusCode.Should().Be(201);
        }

        [Fact]
        public async Task UpdateEntity_Valid_ReturnsOk()
        {
            // Arrange
            var json = JsonDocument.Parse("{\"Id\":1,\"Name\":\"Dog\"}").RootElement;
            _unitOfWorkMock.Setup(x => x.UpdateGeneric(It.IsAny<Species>()));
            _unitOfWorkMock.Setup(x => x.CompleteAsync()).ReturnsAsync(1);

            // Act
            var result = await _controller.UpdateEntity("Species", json);

            // Assert
            result.Should().BeOfType<OkObjectResult>();
        }

       
        [Fact]
        public async Task DeleteEntity_Valid_ReturnsOk()
        {
            // Arrange
            long testId = 3;
            var fakeSpecies = new Species { Id = testId, Name = "Dog" };

            // 1. Наладжваем пошук: калі кантролер шукае сутнасць па ID, вяртаем фэйкавую сабаку
            // Добавили <Species> перед круглыми скобками!
            _unitOfWorkMock
                .Setup(x => x.GetByIdGenericAsync<Species>(testId))
                .ReturnsAsync(fakeSpecies);


            // 2. Наладжваем выдаленне і захаванне ў БД
            _unitOfWorkMock.Setup(x => x.RemoveGeneric(It.IsAny<Species>()));
            _unitOfWorkMock.Setup(x => x.CompleteAsync()).ReturnsAsync(1);

            // Act
            var result = await _controller.DeleteEntity("Species", testId);

            // Assert
            // Тэст паспяхова пройдзе, бо знойдзе сутнасць і верне статус 200 OK
            result.Should().BeOfType<OkObjectResult>();
        }

    }
}