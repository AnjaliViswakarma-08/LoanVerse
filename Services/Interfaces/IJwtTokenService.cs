using LoanVerse.DTOs.Auth;

namespace LoanVerse.Services.Interfaces;

public interface IJwtTokenService
{
    AuthResponseDto GenerateTokens(
        int subjectId,
        int? customerId,
        int? employeeId,
        string fullName,
        string email,
        string role);

    string GetDashboardRedirectUrl(string role);
}
