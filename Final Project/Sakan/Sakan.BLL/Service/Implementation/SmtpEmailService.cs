using Microsoft.Extensions.Options;
using Sakan.BLL.Options;
using Sakan.BLL.Service.Abstraction;
using System.Net;
using System.Net.Mail;

namespace Sakan.BLL.Service.Implementation
{
    // Sends mail through any SMTP server (Gmail by default, see EmailOptions).
    internal class SmtpEmailService : IEmailService
    {
        private readonly EmailOptions _options;

        public SmtpEmailService(IOptions<EmailOptions> options)
        {
            _options = options.Value;
        }

        public async Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(_options.UserName) || string.IsNullOrWhiteSpace(_options.Password))
                throw new InvalidOperationException("Email settings are missing. Set Email:UserName and Email:Password.");

            var from = MailAddress.TryCreate(_options.FromAddress, out _) ? _options.FromAddress : _options.UserName;

            using var message = new MailMessage
            {
                From = new MailAddress(from, _options.FromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(toEmail);

            // Google shows app passwords as "abcd efgh ijkl mnop"; the spaces must go.
            var password = _options.Password.Replace(" ", string.Empty);

            using var client = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Credentials = new NetworkCredential(_options.UserName, password)
            };

            await client.SendMailAsync(message, ct);
        }
    }
}
