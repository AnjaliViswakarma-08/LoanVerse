namespace LoanVerse.Services.Interfaces;

public interface IEmailService
{
    Task SendEmailAsync(string toEmail, string subject, string htmlBody);

    Task SendNotificationEmailAsync(
        string? toEmail,
        string recipientName,
        string subject,
        string heading,
        string message,
        string? statusLabel = null,
        IEnumerable<(string Label, string Value)>? details = null,
        string? footnote = null);

    Task SendOtpEmailAsync(
        string toEmail,
        string recipientName,
        string otpCode,
        int expiryMinutes);

    Task NotifyAdminsAsync(
        string subject,
        string heading,
        string message,
        string? statusLabel = null,
        IEnumerable<(string Label, string Value)>? details = null);
}
