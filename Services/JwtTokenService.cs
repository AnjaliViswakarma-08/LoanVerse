using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using LoanVerse.Constants;
using LoanVerse.DTOs.Auth;
using LoanVerse.Services.Interfaces;
using LoanVerse.Settings;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LoanVerse.Services;

public class JwtTokenService : IJwtTokenService
{
    private readonly JwtSettings _jwtSettings;
    private readonly RefreshTokenStore _refreshTokenStore;

    public JwtTokenService(
        IOptions<JwtSettings> jwtSettings,
        RefreshTokenStore refreshTokenStore)
    {
        _jwtSettings = jwtSettings.Value;
        _refreshTokenStore = refreshTokenStore;
    }

    public AuthResponseDto GenerateTokens(
        int subjectId,
        int? customerId,
        int? employeeId,
        string fullName,
        string email,
        string role)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(_jwtSettings.AccessTokenExpiryMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, subjectId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, fullName),
            new(ClaimTypes.Email, email),
            new(ClaimTypes.Role, role)
        };

        if (customerId.HasValue)
        {
            claims.Add(new Claim("customerId", customerId.Value.ToString()));
        }

        if (employeeId.HasValue)
        {
            claims.Add(new Claim("employeeId", employeeId.Value.ToString()));
        }

        var keyBytes = Encoding.UTF8.GetBytes(_jwtSettings.Key);
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(keyBytes),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        _refreshTokenStore.Save(new RefreshTokenEntry(
            refreshToken,
            subjectId,
            customerId,
            employeeId,
            fullName,
            email,
            role,
            now.AddDays(_jwtSettings.RefreshTokenExpiryDays)));

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = expiresAt,
            UserOrEmployeeId = subjectId,
            CustomerId = customerId,
            EmployeeId = employeeId,
            FullName = fullName,
            Email = email,
            Role = role,
            RedirectUrl = GetDashboardRedirectUrl(role)
        };
    }

    public string GetDashboardRedirectUrl(string role)
    {
        return role switch
        {
            EmployeeRoles.Admin => "/admin/dashboard",
            EmployeeRoles.LoanOfficer => "/officer/dashboard",
            _ => "/customer/dashboard"
        };
    }
}
