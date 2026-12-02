using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace AccessoriesStore.Data.Services.Implementations
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<EmailSettings> options, ILogger<EmailService> logger)
        {
            _settings = options.Value;
            _logger = logger;
        }

        public async Task SendAsync(string toEmail, string toName, string subject, string htmlBody)
        {
            if (!_settings.Enabled)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_settings.UserName) || string.IsNullOrWhiteSpace(_settings.Password))
            {
                _logger.LogWarning("Email is enabled but UserName or Password is missing. No email was sent.");
                return;
            }

            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_settings.FromName, _settings.UserName));
                message.To.Add(new MailboxAddress(toName, toEmail));
                message.Subject = subject;

                var body = new BodyBuilder();
                body.HtmlBody = htmlBody;
                body.TextBody = "Thank you for your order. Please open this email in a mail app that shows HTML to see the details.";
                message.Body = body.ToMessageBody();

                using (var client = new SmtpClient())
                {
                    await client.ConnectAsync(_settings.Host, _settings.Port, SecureSocketOptions.StartTls);
                    await client.AuthenticateAsync(_settings.UserName, _settings.Password);
                    await client.SendAsync(message);
                    await client.DisconnectAsync(true);
                }
            }
            catch (Exception ex)
            {
                // the order is already saved, so we only write the problem to the log
                _logger.LogError(ex, "Could not send an email to {Email}", toEmail);
            }
        }
    }
}
