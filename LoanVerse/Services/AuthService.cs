using System.Security.Cryptography;
using System.Text;
using LoanVerse.Constants;
using LoanVerse.DTOs.Auth;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Services.Interfaces;
using LoanVerse.Settings;
using Microsoft.Extensions.Options;

namespace LoanVerse.Services;

public class AuthService : IAuthService
{
    private const int OtpExpiryMinutes = 5;
    private const int MaxOtpFailedAttempts = 5;
    private const int LockoutMinutes = 15;
    private const string UsedOtpMarker = "USED";
    private static readonly byte[] OtpKeyDerivationInfo =
        Encoding.UTF8.GetBytes("LoanVerse.Otp.HmacSha256.v1");

    private readonly IAuthRepository _authRepository;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IEmailService _emailService;
    private readonly RefreshTokenStore _refreshTokenStore;
    private readonly byte[] _otpHmacKey;

    public AuthService(
        IAuthRepository authRepository,
        IJwtTokenService jwtTokenService,
        IEmailService emailService,
        RefreshTokenStore refreshTokenStore,
        IOptions<JwtSettings> jwtOptions)
    {
        _authRepository = authRepository;
        _jwtTokenService = jwtTokenService;
        _emailService = emailService;
        _refreshTokenStore = refreshTokenStore;

        var jwtKey = jwtOptions.Value.Key;
        if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key must be configured and at least 32 characters long.");
        }

        // Derive a separate purpose-specific 256-bit key for OTP HMAC hashing.
        _otpHmacKey = HKDF.DeriveKey(
            HashAlgorithmName.SHA256,
            Encoding.UTF8.GetBytes(jwtKey),
            outputLength: 32,
            salt: null,
            info: OtpKeyDerivationInfo);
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

        string otpCode;

        await using (var tx = await _authRepository.BeginTransactionAsync())
        {
            // Serialize concurrent OTP requests/checks for this user.
            await _authRepository.LockUserForOtpAsync(user.UserId);

            var now = DateTime.UtcNow;
            var latestOtp = await _authRepository.GetLatestOtpForUserForUpdateAsync(user.UserId);

            if (latestOtp is not null &&
                latestOtp.LockedUntil.HasValue &&
                latestOtp.LockedUntil.Value > now)
            {
                // Preserve active lockout and return silently to avoid email enumeration.
                await tx.CommitAsync();
                return null;
            }

            var carriedAttempts = 0;
            if (latestOtp is not null &&
                !(latestOtp.LockedUntil.HasValue && latestOtp.LockedUntil.Value <= now) &&
                latestOtp.OtpCode != UsedOtpMarker)
            {
                // Resending an OTP must not reset accumulated failed attempts.
                carriedAttempts = latestOtp.FailedAttempts;
            }

            otpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

            var otp = new Otp
            {
                UserId = user.UserId,
                OtpCode = ComputeOtpHash(user.UserId, otpCode),
                GeneratedAt = now,
                FailedAttempts = carriedAttempts,
                LockedUntil = null
            };

            await _authRepository.AddOtpAsync(otp);
            await _authRepository.SaveChangesAsync();
            await tx.CommitAsync();
        }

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

        await using var tx = await _authRepository.BeginTransactionAsync();
        await _authRepository.LockUserForOtpAsync(user.UserId);

        var otp = await _authRepository.GetLatestOtpForUserForUpdateAsync(user.UserId);
        if (otp is null)
        {
            await tx.CommitAsync();
            return false;
        }

        ValidateOtpState(otp);

        if (!VerifyOtpHash(user.UserId, request.OtpCode, otp.OtpCode))
        {
            await RecordFailedOtpAttemptAsync(otp);
            await tx.CommitAsync();
            return false;
        }

        await tx.CommitAsync();
        return true;
    }

    public async Task ResetPasswordAsync(ResetPasswordDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var initialUser = await _authRepository.GetUserByEmailAsync(email);

        if (initialUser is null)
        {
            throw new UnauthorizedAccessException("Invalid email or OTP.");
        }

        await using var tx = await _authRepository.BeginTransactionAsync();
        await _authRepository.LockUserForOtpAsync(initialUser.UserId);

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

        if (!VerifyOtpHash(user.UserId, request.OtpCode, otp.OtpCode))
        {
            await RecordFailedOtpAttemptAsync(otp);
            await tx.CommitAsync();
            throw new UnauthorizedAccessException("Invalid OTP code.");
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

        // Invalidate the used OTP immediately so it cannot be reused.
        otp.OtpCode = UsedOtpMarker;
        otp.GeneratedAt = DateTime.UtcNow.AddMinutes(-(OtpExpiryMinutes + 1));
        otp.FailedAttempts = 0;
        otp.LockedUntil = null;

        await _authRepository.SaveChangesAsync();
        await tx.CommitAsync();
    }

    private static void ValidateOtpState(Otp otp)
    {
        var now = DateTime.UtcNow;

        if (otp.LockedUntil.HasValue && otp.LockedUntil.Value > now)
        {
            throw new InvalidOperationException(
                $"OTP verification is locked until {otp.LockedUntil.Value:u} due to too many failed attempts.");
        }

        if (otp.OtpCode == UsedOtpMarker)
        {
            throw new InvalidOperationException(
                "OTP has already been used. Please request a new one.");
        }

        if (otp.GeneratedAt.AddMinutes(OtpExpiryMinutes) < now)
        {
            throw new InvalidOperationException(
                "OTP has expired. Please request a new one.");
        }
    }

    private string ComputeOtpHash(int userId, string otpCode)
    {
        var payload = Encoding.UTF8.GetBytes($"{userId}:{otpCode.Trim()}");
        var hashBytes = HMACSHA256.HashData(_otpHmacKey, payload);
        return Convert.ToHexStringLower(hashBytes);
    }

    private bool VerifyOtpHash(int userId, string submittedOtp, string storedOtpValue)
    {
        // Reject legacy plaintext OTPs and non-HMAC values safely without clearing lockouts.
        if (storedOtpValue.Length != 64)
        {
            return false;
        }

        byte[] storedHashBytes;
        try
        {
            storedHashBytes = Convert.FromHexString(storedOtpValue);
        }
        catch (FormatException)
        {
            return false;
        }

        var payload = Encoding.UTF8.GetBytes($"{userId}:{submittedOtp.Trim()}");
        var computedHashBytes = HMACSHA256.HashData(_otpHmacKey, payload);
        return CryptographicOperations.FixedTimeEquals(computedHashBytes, storedHashBytes);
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
