using CoFarmer.Entities;
using CoFarmer.Models.Auth;

namespace CoFarmer.Interfaces;

public record AuthResult(
    bool Succeeded,
    string? ErrorMessage = null,
    string? ErrorField = null,
    User? User = null,
    Guid? DefaultProjectId = null);

public interface IAuthService
{
    Task<AuthResult> ValidateLoginAsync(LoginRequestDto dto);
    Task<AuthResult> RegisterUserAsync(RegisterRequestDto dto);
}