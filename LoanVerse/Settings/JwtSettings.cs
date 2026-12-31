namespace LoanVerse.Settings;

public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;

    public string Issuer { get; set; } = "LoanVerse";

    public string Audience { get; set; } = "LoanVerseClients";

    public int AccessTokenExpiryMinutes { get; set; } = 60;

    public int RefreshTokenExpiryDays { get; set; } = 7;
}
