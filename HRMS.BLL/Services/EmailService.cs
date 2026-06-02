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

        public bool SendEmail(string toEmail, string subject, string body)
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
                    int.Parse(_configuration["EmailSettings:Port"]);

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
                    IsBodyHtml = false
                };

                message.To.Add(toEmail);

                smtp.Send(message);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Email Error: {ex.Message}");
                return false;
            }
        }
    }
}