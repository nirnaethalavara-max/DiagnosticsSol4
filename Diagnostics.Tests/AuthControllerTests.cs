using Diagnostics.Controllers;
using Diagnostics.Services;
using Diagnostics.Shared.AuthDto;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace Diagnostics.Tests.Controllers
{
    public class AuthControllerTests
    {
        private readonly Mock<IAuthService> _authServiceMock;
        private readonly AuthController _controller;

        public AuthControllerTests()
        {
            _authServiceMock = new Mock<IAuthService>();
            _controller = new AuthController(_authServiceMock.Object);
        }

        [Fact]
        public async Task Register_ValidUser_ReturnsOk()
        {
            // Arrange
            var dto = new RegisterDto { Login = "test", Password = "pass", FullName = "Test User" };
            _authServiceMock
                .Setup(x => x.RegisterAsync(dto))
                .ReturnsAsync((true, "Success"));

            // Act
            var result = await _controller.Register(dto);

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().BeEquivalentTo(new { message = "Success" });
        }

        [Fact]
        public async Task Register_ExistingUser_ReturnsBadRequest()
        {
            // Arrange
            var dto = new RegisterDto { Login = "existing" };
            _authServiceMock
                .Setup(x => x.RegisterAsync(dto))
                .ReturnsAsync((false, "User already exists"));

            // Act
            var result = await _controller.Register(dto);

            // Assert
            var badResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badResult.Value.Should().BeEquivalentTo(new { message = "User already exists" });
        }

        [Fact]
        public async Task Login_ValidCredentials_ReturnsOkWithToken()
        {
            // Arrange
            var dto = new LoginDto { Login = "test", Password = "pass" };
            var response = new AuthResponseDto { Token = "jwt_token", FullName = "Test" };
            _authServiceMock.Setup(x => x.LoginAsync(dto)).ReturnsAsync(response);

            // Act
            var result = await _controller.Login(dto);

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().Be(response);
        }

        [Fact]
        public async Task Login_InvalidCredentials_ReturnsUnauthorized()
        {
            // Arrange
            var dto = new LoginDto { Login = "test", Password = "wrong" };
            _authServiceMock.Setup(x => x.LoginAsync(dto)).ReturnsAsync((AuthResponseDto)null);

            // Act
            var result = await _controller.Login(dto);

            // Assert
            result.Should().BeOfType<UnauthorizedObjectResult>();
        }
    }
}