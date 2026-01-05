using FluentAssertions;
using HospitalManagement.Application.DTOs;
using HospitalManagement.Web;
using Microsoft.AspNetCore.Mvc.Testing;
using Newtonsoft.Json;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace HospitalManagement.IntegrationTests.Controllers
{
    public class AuthControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public AuthControllerTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
        }

        [Fact]
        public async Task Login_WithValidCredentials_ShouldReturnToken()
        {
            // Arrange
            var loginDto = new LoginDto
            {
                Email = "james.wilson@example.com",
                Password = "Patient@123"
            };

            var content = new StringContent(JsonConvert.SerializeObject(loginDto), Encoding.UTF8, "application/json");

            // Act
            var response = await _client.PostAsync("/api/Auth/login", content);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var responseContent = await response.Content.ReadAsStringAsync();
            var loginResponse = JsonConvert.DeserializeObject<LoginResponseDto>(responseContent);

            loginResponse.Should().NotBeNull();
            loginResponse.Token.Should().NotBeNullOrEmpty();
            loginResponse.RefreshToken.Should().NotBeNullOrEmpty();
            loginResponse.UserType.Should().Be(1); // Patient
            loginResponse.Email.Should().Be("james.wilson@example.com");
        }

        [Fact]
        public async Task Login_WithInvalidCredentials_ShouldReturnUnauthorized()
        {
            // Arrange
            var loginDto = new LoginDto
            {
                Email = "james.wilson@example.com",
                Password = "WrongPassword"
            };

            var content = new StringContent(JsonConvert.SerializeObject(loginDto), Encoding.UTF8, "application/json");

            // Act
            var response = await _client.PostAsync("/api/Auth/login", content);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Register_WithValidData_ShouldCreateNewUser()
        {
            // Arrange
            var registerDto = new RegisterDto
            {
                Name = "New Patient",
                Email = "new.patient@example.com",
                Password = "Password123",
                ConfirmPassword = "Password123",
                Phone = "9876543210",
                Gender = "M",
                Address = "123 Test Street",
                BirthDate = "1990-01-01"
            };

            var content = new StringContent(JsonConvert.SerializeObject(registerDto), Encoding.UTF8, "application/json");

            // Act
            var response = await _client.PostAsync("/api/Auth/register", content);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            // Check if the user can now login
            var loginDto = new LoginDto
            {
                Email = registerDto.Email,
                Password = registerDto.Password
            };

            var loginContent = new StringContent(JsonConvert.SerializeObject(loginDto), Encoding.UTF8, "application/json");
            var loginResponse = await _client.PostAsync("/api/Auth/login", loginContent);

            loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Register_WithExistingEmail_ShouldReturnBadRequest()
        {
            // Arrange
            var registerDto = new RegisterDto
            {
                Name = "Duplicate Email",
                Email = "james.wilson@example.com", // Existing email
                Password = "Password123",
                ConfirmPassword = "Password123",
                Phone = "9876543210",
                Gender = "M",
                Address = "123 Test Street",
                BirthDate = "1990-01-01"
            };

            var content = new StringContent(JsonConvert.SerializeObject(registerDto), Encoding.UTF8, "application/json");

            // Act
            var response = await _client.PostAsync("/api/Auth/register", content);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task EmailExists_WithExistingEmail_ShouldReturnTrue()
        {
            // Arrange
            var email = "james.wilson@example.com"; // Existing email

            // Act
            var response = await _client.GetAsync($"/api/Auth/email-exists?email={email}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var result = JsonConvert.DeserializeObject<bool>(await response.Content.ReadAsStringAsync());
            result.Should().BeTrue();
        }

        [Fact]
        public async Task EmailExists_WithNonExistingEmail_ShouldReturnFalse()
        {
            // Arrange
            var email = "nonexisting@example.com"; // Non-existing email

            // Act
            var response = await _client.GetAsync($"/api/Auth/email-exists?email={email}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var result = JsonConvert.DeserializeObject<bool>(await response.Content.ReadAsStringAsync());
            result.Should().BeFalse();
        }
    }
}