using E_Commerce_Application_Revision.DTOs.Auth;

namespace E_Commerce_Application_Revision.Interfaces.Services;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request);

    Task<AuthResponseDto> LoginAsync(LoginRequestDto request);

    Task<UserResponseDto?> GetCurrentUserAsync(int userId);
}
