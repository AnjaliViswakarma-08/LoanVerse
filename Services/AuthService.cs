using System.Security.Cryptography;
using LoanVerse.Constants;
using LoanVerse.DTOs.Auth;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Services.Interfaces;

namespace LoanVerse.Services;

public class AuthService : IAuthService
{
    private const int OtpExpiryMinutes = 5;
    private const int MaxOtpFailedAttempts = 5;
    private const int LockoutMinutes = 15;

    private readonly IAuthRepository _authRepository;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IEmailService _emailService;
    private readonly RefreshTokenStore _refreshTokenStore;

    public AuthService(
        IAuthRepository authRepository,
        IJwtTokenService jwtTokenService,
        IEmailService emailService,
        RefreshTokenStore refreshTokenStore)
    {
        _authRepository = authRepository;
        _jwtTokenService = jwtTokenService;
        _emailService = emailService;
        _refreshTokenStore = refreshTokenStore;
    }

    public async Task<AuthResponseDto> CustomerLoginAsync(LoginRequestDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _authRepository.GetUserByEmailAsync(email);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        return _jwtTokenService.GenerateTokens(
            subjectId: user.UserId,
            customerId: user.CustomerId,
            employeeId: null,
            fullName: user.Customer?.FullName ?? user.FullName,
            email: user.Email,
            role: "Customer");
    }

    public async Task<AuthResponseDto> EmployeeLoginAsync(LoginRequestDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var employee = await _authRepository.GetEmployeeByEmailAsync(email);

        if (employee is null ||
            !BCrypt.Net.BCrypt.Verify(request.Password, employee.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        if (employee.AccountStatus != EmployeeAccountStatuses.Active)
        {
            throw new InvalidOperationException(
                "This employee account is inactive. Please contact the administrator.");
        }

        return _jwtTokenService.GenerateTokens(
            subjectId: employee.EmployeeId,
            customerId: null,
            employeeId: employee.EmployeeId,
            fullName: employee.FullName,
            email: employee.Email,
            role: employee.Role);
    }

    public AuthResponseDto RefreshToken(RefreshTokenRequestDto request)
    {
        var entry = _refreshTokenStore.Get(request.RefreshToken);
        if (entry is null)
        {
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");
        }

        // Rotate refresh token on use so old token cannot be replayed.
        _refreshTokenStore.Revoke(request.RefreshToken);

        return _jwtTokenService.GenerateTokens(
            subjectId: entry.SubjectId,
            customerId: entry.CustomerId,
            employeeId: entry.EmployeeId,
            fullName: entry.FullName,
            email: entry.Email,
            role: entry.Role);
    }

    public bool Logout(RefreshTokenRequestDto request)
    {
        return _refreshTokenStore.Revoke(request.RefreshToken);
    }

    public async Task<string?> ForgotPasswordAsync(ForgotPasswordDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _authRepository.GetUserByEmailAsync(email);

        if (user is null)
        {
            // Return null silently so callers cannot enumerate registered emails.
            return null;
        }

        var otpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

        var otp = new Otp
        {
            UserId = user.UserId,
            OtpCode = otpCode,
            GeneratedAt = DateTime.UtcNow,
            FailedAttempts = 0,
            LockedUntil = null
        };

        await _authRepository.AddOtpAsync(otp);
        await _authRepository.SaveChangesAsync();

        await _emailService.SendOtpEmailAsync(
            user.Email,
            user.Customer?.FullName ?? user.FullName,
            otpCode,
            OtpExpiryMinutes);

        return otpCode;
    }

    public async Task<bool> VerifyOtpAsync(VerifyOtpDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _authRepository.GetUserByEmailAsync(email);

        if (user is null)
        {
            return false;
        }

        var otp = await _authRepository.GetLatestOtpForUserForUpdateAsync(user.UserId);
        if (otp is null)
        {
            return false;
        }

        ValidateOtpState(otp);

        if (otp.OtpCode != request.OtpCode.Trim())
        {
            await RecordFailedOtpAttemptAsync(otp);
            return false;
        }

        return true;
    }

    public async Task ResetPasswordAsync(ResetPasswordDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _authRepository.GetUserByEmailForUpdateAsync(email);

        if (user is null)
        {
            throw new UnauthorizedAccessException("Invalid email or OTP.");
        }

        var otp = await _authRepository.GetLatestOtpForUserForUpdateAsync(user.UserId);
        if (otp is null)
        {
            throw new UnauthorizedAccessException("Invalid email or OTP.");
        }

        ValidateOtpState(otp);

        if (otp.OtpCode != request.OtpCode.Trim())
        {
            await RecordFailedOtpAttemptAsync(otp);
            throw new UnauthorizedAccessException("Invalid OTP code.");
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

        // Expire the used OTP immediately so it cannot be reused.
        otp.GeneratedAt = DateTime.UtcNow.AddMinutes(-(OtpExpiryMinutes + 1));

        await _authRepository.SaveChangesAsync();
    }

    private static void ValidateOtpState(Otp otp)
    {
        var now = DateTime.UtcNow;

        if (otp.LockedUntil.HasValue && otp.LockedUntil.Value > now)
        {
            throw new InvalidOperationException(
                $"OTP verification is locked until {otp.LockedUntil.Value:u} due to too many failed attempts.");
        }

        if (otp.GeneratedAt.AddMinutes(OtpExpiryMinutes) < now)
        {
            throw new InvalidOperationException(
                "OTP has expired. Please request a new one.");
        }
    }

    private async Task RecordFailedOtpAttemptAsync(Otp otp)
    {
        otp.FailedAttempts++;

        if (otp.FailedAttempts >= MaxOtpFailedAttempts)
        {
            otp.LockedUntil = DateTime.UtcNow.AddMinutes(LockoutMinutes);
        }

        await _authRepository.SaveChangesAsync();
    }
}
