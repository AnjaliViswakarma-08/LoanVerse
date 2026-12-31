using System.Security.Claims;

namespace LoanVerse.Helpers;

public static class ClaimsExtensions
{
    public static int? GetCustomerId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("customerId");
        return int.TryParse(raw, out var id) ? id : null;
    }

    public static int? GetEmployeeId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("employeeId");
        return int.TryParse(raw, out var id) ? id : null;
    }

    public static bool IsCustomerMismatch(this ClaimsPrincipal user, int targetCustomerId)
    {
        if (!user.IsInRole("Customer"))
        {
            return false;
        }

        var currentCustomerId = user.GetCustomerId();
        return !currentCustomerId.HasValue || currentCustomerId.Value != targetCustomerId;
    }

    public static bool IsOfficerMismatch(this ClaimsPrincipal user, int targetOfficerId)
    {
        if (!user.IsInRole("LoanOfficer"))
        {
            return false;
        }

        var currentEmployeeId = user.GetEmployeeId();
        return !currentEmployeeId.HasValue || currentEmployeeId.Value != targetOfficerId;
    }
}
