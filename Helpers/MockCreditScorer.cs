namespace LoanVerse.Helpers;

public static class MockCreditScorer
{
    public static int CalculateCibilScore(
        decimal monthlyIncome,
        decimal existingObligations,
        string panNumber)
    {
        var score = 680;

        if (monthlyIncome >= 100000m) score += 70;
        else if (monthlyIncome >= 60000m) score += 45;
        else if (monthlyIncome >= 30000m) score += 20;
        else score -= 20;

        if (monthlyIncome > 0)
        {
            var obligationRatio = existingObligations / monthlyIncome;
            if (obligationRatio == 0m) score += 40;
            else if (obligationRatio <= 0.30m) score += 20;
            else if (obligationRatio <= 0.50m) score -= 20;
            else score -= 60;
        }

        var panOffset = Math.Abs(panNumber.Sum(c => (int)c) % 31) - 15;
        score += panOffset;

        return Math.Clamp(score, 300, 900);
    }

    public static string? MaskAadhaar(string? aadhaarNumber)
    {
        if (string.IsNullOrWhiteSpace(aadhaarNumber))
        {
            return null;
        }

        var trimmed = aadhaarNumber.Trim();
        if (trimmed.Length < 4)
        {
            return "XXXX";
        }

        return $"XXXX-XXXX-{trimmed[^4..]}";
    }
}
