using System.Net;
using System.Text;

namespace LoanVerse.Helpers;

public static class EmailTemplateBuilder
{
    public static string BuildNotificationEmail(
        string recipientName,
        string heading,
        string message,
        string? statusLabel = null,
        IEnumerable<(string Label, string Value)>? details = null,
        string? footnote = null)
    {
        var safeName = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(recipientName) ? "there" : recipientName);
        var safeHeading = WebUtility.HtmlEncode(heading);
        var safeMessage = WebUtility.HtmlEncode(message);

        var statusHtml = string.IsNullOrWhiteSpace(statusLabel)
            ? string.Empty
            : $@"
                <div style=""margin: 0 0 18px 0;"">
                    <span style=""display:inline-block; background:#e6f0e3; color:#416a4e; border:1px solid #b8d3b3; padding:5px 14px; border-radius:999px; font-size:12px; font-weight:700; letter-spacing:0.3px;"">
                        {WebUtility.HtmlEncode(statusLabel)}
                    </span>
                </div>";

        var detailsHtml = string.Empty;
        if (details is not null)
        {
            var rows = new StringBuilder();
            foreach (var (label, value) in details)
            {
                if (string.IsNullOrWhiteSpace(value)) continue;
                rows.Append($@"
                    <tr>
                        <td style=""padding:8px 0; border-bottom:1px solid #ede6d6; color:#6b766b; font-size:13px; font-weight:600;"">
                            {WebUtility.HtmlEncode(label)}
                        </td>
                        <td style=""padding:8px 0; border-bottom:1px solid #ede6d6; color:#263a2e; font-size:13px; font-weight:700; text-align:right;"">
                            {WebUtility.HtmlEncode(value)}
                        </td>
                    </tr>");
            }

            if (rows.Length > 0)
            {
                detailsHtml = $@"
                    <table width=""100%"" cellpadding=""0"" cellspacing=""0"" role=""presentation"" style=""margin:18px 0; background:#f6f1e6; border:1px solid #e3dac7; border-radius:10px; padding:6px 16px;"">
                        {rows}
                    </table>";
            }
        }

        var footerNoteHtml = string.IsNullOrWhiteSpace(footnote)
            ? "You can sign in to your LoanVerse dashboard anytime to view full details."
            : WebUtility.HtmlEncode(footnote);

        var bodyContent = $@"
            {statusHtml}
            <h1 style=""margin:0 0 12px 0; color:#1f3026; font-size:21px; font-weight:700; line-height:1.3;"">
                {safeHeading}
            </h1>
            <p style=""margin:0 0 14px 0; color:#354c3d; font-size:14.5px; line-height:1.6;"">
                Hi {safeName},
            </p>
            <p style=""margin:0 0 14px 0; color:#354c3d; font-size:14.5px; line-height:1.6;"">
                {safeMessage}
            </p>
            {detailsHtml}
            <p style=""margin:18px 0 0 0; color:#6b766b; font-size:13px; line-height:1.55;"">
                {footerNoteHtml}
            </p>";

        return WrapLayout(heading, bodyContent);
    }

    public static string BuildOtpEmail(
        string recipientName,
        string otpCode,
        int expiryMinutes)
    {
        var safeName = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(recipientName) ? "there" : recipientName);
        var safeOtp = WebUtility.HtmlEncode(otpCode);

        var bodyContent = $@"
            <div style=""margin: 0 0 16px 0;"">
                <span style=""display:inline-block; background:#f7edda; color:#8a5a18; border:1px solid #e4cfa3; padding:5px 14px; border-radius:999px; font-size:12px; font-weight:700; letter-spacing:0.3px;"">
                    Password Reset Verification
                </span>
            </div>
            <h1 style=""margin:0 0 12px 0; color:#1f3026; font-size:21px; font-weight:700; line-height:1.3;"">
                Your One-Time Password (OTP)
            </h1>
            <p style=""margin:0 0 16px 0; color:#354c3d; font-size:14.5px; line-height:1.6;"">
                Hi {safeName},
            </p>
            <p style=""margin:0 0 18px 0; color:#354c3d; font-size:14.5px; line-height:1.6;"">
                Use the verification code below to reset your LoanVerse password. This code is valid for <strong>{expiryMinutes} minutes</strong>.
            </p>
            <table width=""100%"" cellpadding=""0"" cellspacing=""0"" role=""presentation"" style=""margin:18px 0;"">
                <tr>
                    <td align=""center"" style=""background:#e6f0e3; border:1px dashed #528261; border-radius:12px; padding:22px 16px;"">
                        <div style=""font-family:'Courier New', Courier, monospace; font-size:32px; font-weight:800; letter-spacing:10px; color:#1f3026;"">
                            {safeOtp}
                        </div>
                    </td>
                </tr>
            </table>
            <p style=""margin:18px 0 0 0; color:#6b766b; font-size:13px; line-height:1.55;"">
                For your security, do not share this OTP with anyone. If you did not request a password reset, you can safely ignore this email.
            </p>";

        return WrapLayout("LoanVerse OTP Verification", bodyContent);
    }

    private static string WrapLayout(string title, string bodyContent)
    {
        var safeTitle = WebUtility.HtmlEncode(title);

        return $@"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"" />
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />
    <title>{safeTitle}</title>
</head>
<body style=""margin:0; padding:0; background-color:#f6f1e6; font-family:'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, Arial, sans-serif; color:#263a2e;"">
    <table width=""100%"" cellpadding=""0"" cellspacing=""0"" role=""presentation"" style=""background-color:#f6f1e6; padding:32px 16px;"">
        <tr>
            <td align=""center"">
                <table width=""100%"" cellpadding=""0"" cellspacing=""0"" role=""presentation"" style=""max-width:580px; background-color:#fdfbf6; border:1px solid #e3dac7; border-radius:16px; overflow:hidden; box-shadow:0 6px 20px rgba(38,58,46,0.08);"">
                    <!-- Header Banner (Light Sage Green & Beige) -->
                    <tr>
                        <td style=""background:linear-gradient(135deg, #e4eee0 0%, #d4e4d0 100%); border-bottom:1px solid #c5dac0; padding:22px 28px;"">
                            <table cellpadding=""0"" cellspacing=""0"" role=""presentation"">
                                <tr>
                                    <td style=""width:36px; height:36px; background-color:#528261; color:#fdfbf6; border-radius:9px; text-align:center; vertical-align:middle; font-weight:800; font-size:14px;"">
                                        LV
                                    </td>
                                    <td style=""padding-left:11px; color:#1f3026; font-size:19px; font-weight:800; letter-spacing:-0.3px;"">
                                        LoanVerse
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>
                    <!-- Body -->
                    <tr>
                        <td style=""padding:30px 28px;"">
                            {bodyContent}
                        </td>
                    </tr>
                    <!-- Minimal Footer -->
                    <tr>
                        <td style=""background-color:#efe8d8; border-top:1px solid #e3dac7; padding:16px 28px; text-align:center; color:#6b766b; font-size:12px;"">
                            © 2026 LoanVerse · Digital Loan Origination<br />
                            <span style=""color:#8e9688;"">This is an automated message — please do not reply directly.</span>
                        </td>
                    </tr>
                </table>
            </td>
        </tr>
    </table>
</body>
</html>";
    }
}
