using System.Net;
using System.Net.Mail;
using LoanVerse.Constants;
using LoanVerse.Helpers;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Services.Interfaces;
using LoanVerse.Settings;
using Microsoft.Extensions.Options;

namespace LoanVerse.Services;

public class SmtpEmailService : IEmailService
{
    private readonly SmtpSettings _settings;
    private readonly IAdminRepository _adminRepository;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(
        IOptions<SmtpSettings> settings,
        IAdminRepository adminRepository,
        ILogger<SmtpEmailService> logger)
    {
        _settings = settings.Value;
        _adminRepository = adminRepository;
        _logger = logger;
    }

    public async Task SendEmailAsync(string toEmail, string subject, string htmlBody)
    {
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_settings.Host) ||
            string.IsNullOrWhiteSpace(_settings.Username) ||
            string.IsNullOrWhiteSpace(_settings.Password))
        {
            _logger.LogWarning(
                "SMTP credentials are not configured in User Secrets. Skipping email '{Subject}' to {Recipient}.",
                subject,
                toEmail);
            return;
        }

        var fromAddress = string.IsNullOrWhiteSpace(_settings.FromEmail)
            ? _settings.Username
            : _settings.FromEmail;

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(fromAddress, _settings.FromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };

            message.To.Add(toEmail.Trim());

            using var client = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.EnableSsl,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(_settings.Username, _settings.Password),
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Timeout = 15000
            };

            await client.SendMailAsync(message);
            _logger.LogInformation("Email '{Subject}' sent successfully to {Recipient}.", subject, toEmail);
        }
        catch (Exception ex)
        {
            // Never fail the main loan workflow if SMTP is temporarily unreachable.
            _logger.LogError(ex, "Failed to send email '{Subject}' to {Recipient}.", subject, toEmail);
        }
    }

    public async Task SendNotificationEmailAsync(
        string? toEmail,
        string recipientName,
        string subject,
        string heading,
        string message,
        string? statusLabel = null,
        IEnumerable<(string Label, string Value)>? details = null,
        string? footnote = null)
    {
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            return;
        }

        var html = EmailTemplateBuilder.BuildNotificationEmail(
            recipientName,
            heading,
            message,
            statusLabel,
            details,
            footnote);

        await SendEmailAsync(toEmail, subject, html);
    }

    public async Task SendOtpEmailAsync(
        string toEmail,
        string recipientName,
        string otpCode,
        int expiryMinutes)
    {
        var html = EmailTemplateBuilder.BuildOtpEmail(
            recipientName,
            otpCode,
            expiryMinutes);

        await SendEmailAsync(
            toEmail,
            "LoanVerse — Password Reset OTP",
            html);
    }

    public async Task NotifyAdminsAsync(
        string subject,
        string heading,
        string message,
        string? statusLabel = null,
        IEnumerable<(string Label, string Value)>? details = null)
    {
        try
        {
            var admins = await _adminRepository.GetAllEmployeesAsync(EmployeeRoles.Admin);
            var activeAdmins = admins
                .Where(a =>
                    a.AccountStatus == EmployeeAccountStatuses.Active &&
                    !string.IsNullOrWhiteSpace(a.Email))
                .ToList();

            foreach (var admin in activeAdmins)
            {
                await SendNotificationEmailAsync(
                    admin.Email,
                    admin.FullName,
                    subject,
                    heading,
                    message,
                    statusLabel,
                    details,
                    "Sign in to the Admin Console to review and take action.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send admin notification email '{Subject}'.", subject);
        }
    }
}
