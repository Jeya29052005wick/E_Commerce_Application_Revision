using System.IdentityModel.Tokens.Jwt;
using E_Commerce_Application_Revision.DTOs.Auth;
using E_Commerce_Application_Revision.Interfaces.Repositories;
using E_Commerce_Application_Revision.Models;
using E_Commerce_Application_Revision.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Moq;

namespace E_Commerce_Application_Revision.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> userRepository = new();
    private readonly IPasswordHasher<User> passwordHasher = new PasswordHasher<User>();
    private readonly IConfiguration configuration;
    private readonly AuthService service;

    public AuthServiceTests()
    {
        configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "development-only-secret-key-at-least-32-chars",
                ["Jwt:Issuer"] = "ECommerceApplication",
                ["Jwt:Audience"] = "ECommerceClients",
                ["Jwt:ExpiryMinutes"] = "60"
            })
            .Build();

        service = new AuthService(
            userRepository.Object,
            passwordHasher,
            configuration);
    }

    [Fact]
    public async Task RegisterAsync_WithValidData_CreatesCustomerWithHashedPassword()
    {
        userRepository
            .Setup(repository => repository.EmailExistsAsync("USER@EXAMPLE.COM"))
            .ReturnsAsync(false);
        userRepository
            .Setup(repository => repository.AddAsync(It.IsAny<User>()))
            .Callback<User>(user => user.UserId = 1)
            .Returns(Task.CompletedTask);
        userRepository
            .Setup(repository => repository.SaveChangesAsync())
            .ReturnsAsync(1);

        var result = await service.RegisterAsync(ValidRegistrationRequest());

        var createdUser = userRepository.Invocations
            .Single(invocation => invocation.Method.Name == nameof(IUserRepository.AddAsync))
            .Arguments[0] as User;

        Assert.NotNull(createdUser);
        Assert.Equal("Customer", createdUser.Role);
        Assert.NotEqual("Password1!", createdUser.PasswordHash);
        Assert.Equal(
            PasswordVerificationResult.Success,
            passwordHasher.VerifyHashedPassword(createdUser, createdUser.PasswordHash, "Password1!"));
        Assert.Equal("Customer", result.User.Role);
    }

    [Fact]
    public async Task RegisterAsync_WithDuplicateEmail_ThrowsConflictException()
    {
        userRepository
            .Setup(repository => repository.EmailExistsAsync("USER@EXAMPLE.COM"))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.RegisterAsync(
            ValidRegistrationRequest()));
    }

    [Fact]
    public async Task RegisterAsync_WithMismatchedPasswords_ThrowsValidationException()
    {
        var request = ValidRegistrationRequest();
        request.ConfirmPassword = "Different1!";

        await Assert.ThrowsAsync<ArgumentException>(() => service.RegisterAsync(request));
    }

    [Fact]
    public async Task RegisterAsync_WithInvalidRegistrationData_ThrowsValidationException()
    {
        var request = ValidRegistrationRequest();
        request.Email = "not-an-email";

        await Assert.ThrowsAsync<ArgumentException>(() => service.RegisterAsync(request));
    }

    [Fact]
    public async Task RegisterAsync_IgnoresAnyAttemptToSelectAdminRole()
    {
        userRepository
            .Setup(repository => repository.EmailExistsAsync("USER@EXAMPLE.COM"))
            .ReturnsAsync(false);
        userRepository
            .Setup(repository => repository.AddAsync(It.IsAny<User>()))
            .Returns(Task.CompletedTask);
        userRepository
            .Setup(repository => repository.SaveChangesAsync())
            .ReturnsAsync(1);

        var request = ValidRegistrationRequest();
        var result = await service.RegisterAsync(request);

        Assert.Equal("Customer", result.User.Role);
        userRepository.Verify(repository => repository.AddAsync(
            It.Is<User>(user => user.Role == "Customer")), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsAuthResponse()
    {
        var user = ExistingUser();
        user.PasswordHash = passwordHasher.HashPassword(user, "Password1!");
        userRepository
            .Setup(repository => repository.GetByEmailAsync("USER@EXAMPLE.COM"))
            .ReturnsAsync(user);

        var result = await service.LoginAsync(new LoginRequestDto
        {
            Email = "user@example.com",
            Password = "Password1!"
        });

        Assert.False(string.IsNullOrWhiteSpace(result.Token));
        Assert.Equal("Bearer", result.TokenType);
        Assert.Equal(user.UserId, result.User.UserId);
    }

    [Fact]
    public async Task LoginAsync_WithIncorrectPassword_ThrowsGenericUnauthorizedException()
    {
        var user = ExistingUser();
        user.PasswordHash = passwordHasher.HashPassword(user, "Password1!");
        userRepository
            .Setup(repository => repository.GetByEmailAsync("USER@EXAMPLE.COM"))
            .ReturnsAsync(user);

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(
            new LoginRequestDto { Email = "user@example.com", Password = "Wrong1!Password" }));

        Assert.Equal("Invalid email or password.", exception.Message);
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_ThrowsSameGenericUnauthorizedException()
    {
        userRepository
            .Setup(repository => repository.GetByEmailAsync("UNKNOWN@EXAMPLE.COM"))
            .ReturnsAsync((User?)null);

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(
            new LoginRequestDto { Email = "unknown@example.com", Password = "Password1!" }));

        Assert.Equal("Invalid email or password.", exception.Message);
    }

    [Fact]
    public async Task LoginAsync_WithInactiveUser_ThrowsGenericUnauthorizedException()
    {
        var user = ExistingUser();
        user.IsActive = false;
        user.PasswordHash = passwordHasher.HashPassword(user, "Password1!");
        userRepository
            .Setup(repository => repository.GetByEmailAsync("USER@EXAMPLE.COM"))
            .ReturnsAsync(user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(
            new LoginRequestDto { Email = "user@example.com", Password = "Password1!" }));
    }

    [Fact]
    public async Task LoginAsync_TokenContainsUserIdentityAndRoleClaims()
    {
        var user = ExistingUser();
        user.PasswordHash = passwordHasher.HashPassword(user, "Password1!");
        userRepository
            .Setup(repository => repository.GetByEmailAsync("USER@EXAMPLE.COM"))
            .ReturnsAsync(user);

        var result = await service.LoginAsync(new LoginRequestDto
        {
            Email = "user@example.com",
            Password = "Password1!"
        });
        var token = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);

        Assert.Contains(token.Claims, claim => claim.Type == "sub" && claim.Value == "7");
        Assert.Contains(token.Claims, claim => claim.Type == "email" && claim.Value == "USER@EXAMPLE.COM");
        Assert.Contains(token.Claims, claim => claim.Type == "role" && claim.Value == "Customer");
    }

    private static RegisterRequestDto ValidRegistrationRequest()
    {
        return new RegisterRequestDto
        {
            FullName = "Test User",
            Email = "user@example.com",
            Password = "Password1!",
            ConfirmPassword = "Password1!",
            PhoneNumber = "5551234567"
        };
    }

    private static User ExistingUser()
    {
        return new User
        {
            UserId = 7,
            FullName = "Test User",
            Email = "USER@EXAMPLE.COM",
            Role = "Customer",
            IsActive = true
        };
    }
}
