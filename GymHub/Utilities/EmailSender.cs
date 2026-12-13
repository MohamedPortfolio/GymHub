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
        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var senderEmail = _config["EmailSettings:Email"];
            var password = _config["EmailSettings:Password"];
            var client = new SmtpClient("smtp.gmail.com", 587)
            {
                EnableSsl = true,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(senderEmail, password)
            };
            var message = new MailMessage(from: senderEmail,
            to: email, subject, htmlMessage)
            {
                IsBodyHtml = true
                // your emails contain HTML links
            };
            return client.SendMailAsync(message);
        }
    }

}