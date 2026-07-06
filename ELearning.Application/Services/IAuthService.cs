using ELearning.Application.DTOs.Auth;

namespace ELearning.Application.Services;

public interface IAuthService
{
    Task<AuthResponseDto?> LoginAsync(LoginDto dto);
    Task<AuthResponseDto?> RegisterAsync(RegisterDto dto);
    Task<bool> ValidateTokenAsync(string token);
    Task<AuthResponseDto?> ImpersonateAsync(Guid userId, string? currentUserRole, string? currentUserOrgId);
    Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto);
    Task<bool> ResetPasswordAsync(ResetPasswordDto dto);
}
