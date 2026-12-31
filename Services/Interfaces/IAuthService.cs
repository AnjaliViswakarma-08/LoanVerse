using LoanVerse.DTOs.Auth;

namespace LoanVerse.Services.Interfaces;

public interface IAuthService
{
    Task<AuthResponseDto> CustomerLoginAsync(LoginRequestDto request);

    Task<AuthResponseDto> EmployeeLoginAsync(LoginRequestDto request);

    AuthResponseDto RefreshToken(RefreshTokenRequestDto request);

    bool Logout(RefreshTokenRequestDto request);

    Task<string?> ForgotPasswordAsync(ForgotPasswordDto request);

    Task<bool> VerifyOtpAsync(VerifyOtpDto request);

    Task ResetPasswordAsync(ResetPasswordDto request);
}
