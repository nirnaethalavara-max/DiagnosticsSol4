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
    public class ManagementControllerTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly ManagementController _controller;

        public ManagementControllerTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _controller = new ManagementController(_unitOfWorkMock.Object);
        }

        [Fact]
        public async Task GetAuditLogs_ReturnsOkWithLogs()
        {
            // Arrange
            var logs = new List<AuditLog>
            {
                new AuditLog { Id = 1, UserId = 1, User = new User { FullName = "Doc" }, ActionType = "Add" }
            };
            _unitOfWorkMock.Setup(x => x.AuditLogs.GetAllWithDetailsAsync()).ReturnsAsync(logs);

            // Act
            var result = await _controller.GetAuditLogs();

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            var dtoList = okResult.Value.Should().BeAssignableTo<IEnumerable<object>>().Subject;
            dtoList.Should().HaveCount(1);
        }
    }
}