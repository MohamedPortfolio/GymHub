using Microsoft.AspNetCore.Identity.UI.Services;
using System.Net;
using System.Net.Mail;

namespace GymHub.Utilities
{
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _config;

        public EmailSender(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var senderEmail = _config["EmailSettings:Email"];
            var password = _config["EmailSettings:Password"];
            var host = _config["EmailSettings:Host"];
            var port = _config.GetValue<int?>("EmailSettings:Port") ?? 587;

            if (string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Email settings are not configured. Set EmailSettings:Email and EmailSettings:Password in user secrets or environment variables.");
            }

            using var message = new MailMessage(senderEmail, email, subject, htmlMessage)
            {
                IsBodyHtml = true
            };

            using var client = new SmtpClient(
                string.IsNullOrWhiteSpace(host) ? "smtp.gmail.com" : host,
                port)
            {
                EnableSsl = true,
                UseDefaultCredentials = false,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Timeout = 15000,
                Credentials = new NetworkCredential(senderEmail, password)
            };

            await client.SendMailAsync(message);
        }
    }
}
