using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;

namespace HRMS.BLL.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // =========================
        // General Email
        // =========================
        public bool SendEmail(
            string toEmail,
            string subject,
            string body,
            bool isHtml = false)
        {
            try
            {
                string fromEmail =
                    _configuration["EmailSettings:Email"];

                string password =
                    _configuration["EmailSettings:Password"];

                string host =
                    _configuration["EmailSettings:Host"];

                int port =
                    int.Parse(
                        _configuration["EmailSettings:Port"]);

                using var smtp = new SmtpClient(host)
                {
                    Port = port,
                    Credentials = new NetworkCredential(
                        fromEmail,
                        password),
                    EnableSsl = true
                };

                using var message = new MailMessage
                {
                    From = new MailAddress(fromEmail),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = isHtml
                };

                message.To.Add(toEmail);

                smtp.Send(message);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Email Error: {ex.Message}");

                return false;
            }
        }


        // =========================
        // Password Reset Email
        // =========================
        public async Task<bool> SendPasswordResetEmailAsync(
            string toEmail,
            string employeeName,
            string resetLink)
        {
            string subject = "HRMS - Password Reset Request";

            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Password Reset</title>
</head>
<body style=""font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #f4f6f9; margin: 0; padding: 20px;"">
    <table align=""center"" border=""0"" cellpadding=""0"" cellspacing=""0"" width=""100%"" style=""max-width: 600px; background-color: #ffffff; border-radius: 8px; overflow: hidden; box-shadow: 0 4px 6px rgba(0,0,0,0.1);"">
        <tr>
            <td style=""background-color: #0d6efd; padding: 25px; text-align: center; color: #ffffff;"">
                <h2 style=""margin: 0; font-size: 24px;"">HRMS Password Reset</h2>
            </td>
        </tr>
        <tr>
            <td style=""padding: 30px; color: #333333; font-size: 15px; line-height: 1.6;"">
                <p style=""margin-top: 0;"">Hello <strong>{employeeName}</strong>,</p>
                <p>We received a request to reset your password for your HRMS account.</p>
                <p>Please click the button below to set a new password:</p>
                <div style=""text-align: center; margin: 30px 0;"">
                    <a href=""{resetLink}"" target=""_blank"" style=""background-color: #0d6efd; color: #ffffff; padding: 12px 28px; text-decoration: none; font-size: 16px; font-weight: bold; border-radius: 5px; display: inline-block;"">Reset My Password</a>
                </div>
                <p style=""margin-bottom: 5px;"">If the button above does not work, copy and paste this link into your browser:</p>
                <p style=""word-break: break-all; background-color: #f8f9fa; padding: 12px; border-radius: 4px; font-size: 13px; color: #0d6efd; margin: 0;"">
                    <a href=""{resetLink}"" target=""_blank"" style=""color: #0d6efd;"">{resetLink}</a>
                </p>
                <p style=""color: #6c757d; font-size: 13px; margin-top: 25px;"">
                    <strong>Note:</strong> This link is valid for 30 minutes and can only be used once.
                </p>
                <p style=""color: #6c757d; font-size: 13px;"">
                    If you did not make this request, you can safely ignore this email.
                </p>
                <hr style=""border: none; border-top: 1px solid #e9ecef; margin: 25px 0;"" />
                <p style=""color: #6c757d; font-size: 13px; margin-bottom: 0;"">
                    Best regards,<br />
                    <strong>HRMS Team</strong>
                </p>
            </td>
        </tr>
    </table>
</body>
</html>";

            return await Task.Run(() =>
                SendEmail(
                    toEmail,
                    subject,
                    body,
                    isHtml: true));
        }
    }
}