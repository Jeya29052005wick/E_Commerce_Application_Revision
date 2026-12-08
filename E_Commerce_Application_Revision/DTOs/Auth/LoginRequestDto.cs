namespace E_Commerce_Application_Revision.DTOs.Auth;

public class LoginRequestDto
{
    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
