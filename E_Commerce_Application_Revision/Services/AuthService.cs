using System.IdentityModel.Tokens.Jwt;
using System.Net.Mail;
using System.Security.Claims;
using System.Text;
using E_Commerce_Application_Revision.DTOs.Auth;
using E_Commerce_Application_Revision.Interfaces.Repositories;
using E_Commerce_Application_Revision.Interfaces.Services;
using E_Commerce_Application_Revision.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace E_Commerce_Application_Revision.Services;

public class AuthService(
    IUserRepository userRepository,
    IPasswordHasher<User> passwordHasher,
    IConfiguration configuration) : IAuthService
{
    private const string InvalidCredentialsMessage = "Invalid email or password.";

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request)
    {
        ValidateRegistration(request);

        var email = NormalizeEmail(request.Email);
        if (await userRepository.EmailExistsAsync(email))
        {
            throw new InvalidOperationException("An account with this email already exists.");
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
                ? null
                : request.PhoneNumber.Trim(),
            Role = "Customer",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        await userRepository.AddAsync(user);
        await userRepository.SaveChangesAsync();

        return CreateAuthResponse(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
        {
            throw new UnauthorizedAccessException(InvalidCredentialsMessage);
        }

        var user = await userRepository.GetByEmailAsync(NormalizeEmail(request.Email));
        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedAccessException(InvalidCredentialsMessage);
        }

        var verificationResult = passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password);

        if (verificationResult == PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedAccessException(InvalidCredentialsMessage);
        }

        return CreateAuthResponse(user);
    }

    public async Task<UserResponseDto?> GetCurrentUserAsync(int userId)
    {
        var user = await userRepository.GetByIdAsync(userId);
        return user is null ? null : MapToResponse(user);
    }

    private AuthResponseDto CreateAuthResponse(User user)
    {
        var (token, expiresAt) = GenerateToken(user);

        return new AuthResponseDto
        {
            Token = token,
            TokenType = "Bearer",
            ExpiresAt = expiresAt,
            User = MapToResponse(user)
        };
    }

    private (string Token, DateTime ExpiresAt) GenerateToken(User user)
    {
        var secretKey = configuration["Jwt:SecretKey"];
        var issuer = configuration["Jwt:Issuer"];
        var audience = configuration["Jwt:Audience"];
        var expiryMinutesValue = configuration["Jwt:ExpiryMinutes"];

        if (string.IsNullOrWhiteSpace(secretKey)
            || secretKey.Length < 32
            || string.IsNullOrWhiteSpace(issuer)
            || string.IsNullOrWhiteSpace(audience)
            || !double.TryParse(expiryMinutesValue, out var expiryMinutes)
            || expiryMinutes <= 0)
        {
            throw new InvalidOperationException(
                "JWT configuration is missing or invalid. Configure Jwt:SecretKey, Jwt:Issuer, Jwt:Audience, and Jwt:ExpiryMinutes.");
        }

        var expiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Email, user.Email),
            new("role", user.Role)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    private static void ValidateRegistration(RegisterRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            throw new ArgumentException("Full name is required.", nameof(request.FullName));
        }

        if (request.FullName.Trim().Length > 150)
        {
            throw new ArgumentException("Full name cannot exceed 150 characters.", nameof(request.FullName));
        }

        if (!IsValidEmail(request.Email))
        {
            throw new ArgumentException("A valid email address is required.", nameof(request.Email));
        }

        if (string.IsNullOrEmpty(request.Password) || request.Password.Length < 8)
        {
            throw new ArgumentException(
                "Password must be at least 8 characters long.",
                nameof(request.Password));
        }

        if (request.Password != request.ConfirmPassword)
        {
            throw new ArgumentException("Passwords do not match.", nameof(request.ConfirmPassword));
        }

        if (!request.Password.Any(char.IsUpper)
            || !request.Password.Any(char.IsLower)
            || !request.Password.Any(char.IsDigit)
            || !request.Password.Any(character => !char.IsLetterOrDigit(character)))
        {
            throw new ArgumentException(
                "Password must contain uppercase, lowercase, numeric, and special characters.",
                nameof(request.Password));
        }

        if (request.PhoneNumber?.Trim().Length > 20)
        {
            throw new ArgumentException(
                "Phone number cannot exceed 20 characters.",
                nameof(request.PhoneNumber));
        }
    }

    private static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        try
        {
            var address = new MailAddress(email.Trim());
            return string.Equals(address.Address, email.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToUpperInvariant();
    }

    private static UserResponseDto MapToResponse(User user)
    {
        return new UserResponseDto
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role
        };
    }
}
