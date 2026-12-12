using System.Net;
using System.Net.Mail;
using System.Text;
using EnglishLearning.Application.Features.Auth;
using EnglishLearning.Application.Features.Auth.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EnglishLearning.Infrastructure.Authentication
{
    public sealed class GmailEmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<GmailEmailService> _logger;

        public GmailEmailService(
            IConfiguration configuration,
            ILogger<GmailEmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public void EnsureConfigured()
        {
            _ = GetSmtpSettings();
        }

        public async Task SendPasswordResetCodeAsync(string email, string otp)
        {
            var settings = GetSmtpSettings();

            using var message = new MailMessage
            {
                From = new MailAddress(settings.FromEmail, settings.FromName),
                Subject = "Mã xác thực đặt lại mật khẩu - English Edu",
                SubjectEncoding = Encoding.UTF8,
                BodyEncoding = Encoding.UTF8,
                IsBodyHtml = true,
                Body = $"""
                    <div style="font-family:Arial,sans-serif;color:#29211f;max-width:560px;margin:0 auto;line-height:1.6">
                      <h2 style="color:#d7190c">Đặt lại mật khẩu English Edu</h2>
                      <p>Chúng tôi nhận được yêu cầu đặt lại mật khẩu cho tài khoản của bạn.</p>
                      <p>Mã xác thực của bạn:</p>
                      <p style="font-size:30px;font-weight:bold;letter-spacing:8px;color:#d7190c">{otp}</p>
                      <p>Mã có hiệu lực trong <strong>5 phút</strong>. Không chia sẻ mã này với bất kỳ ai.</p>
                      <p>Nếu bạn không yêu cầu đặt lại mật khẩu, hãy bỏ qua email này.</p>
                      <hr style="border:0;border-top:1px solid #eee;margin:24px 0">
                      <p style="font-size:12px;color:#756965">English Edu</p>
                    </div>
                    """
            };
            message.To.Add(new MailAddress(email));

            using var client = new SmtpClient(settings.Host, settings.Port)
            {
                EnableSsl = true,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(
                    settings.Username,
                    settings.Password.Replace(" ", string.Empty, StringComparison.Ordinal))
            };

            try
            {
                await client.SendMailAsync(message);
            }
            catch (SmtpException exception)
            {
                _logger.LogError(exception, "Could not deliver a password reset email.");
                throw new EmailDeliveryException(
                    "Không thể gửi email xác thực vào lúc này. Vui lòng thử lại sau.",
                    exception);
            }
        }

        private SmtpSettings GetSmtpSettings()
        {
            var host = _configuration["Email:Smtp:Host"] ?? "smtp.gmail.com";
            var portValue = _configuration["Email:Smtp:Port"] ?? "587";
            var username = _configuration["Email:Smtp:Username"];
            var password = _configuration["Email:Smtp:Password"];
            var fromEmail = _configuration["Email:FromEmail"] ?? username;
            var fromName = _configuration["Email:FromName"] ?? "English Edu";

            if (string.IsNullOrWhiteSpace(host) ||
                !int.TryParse(portValue, out var port) ||
                port is < 1 or > 65535 ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(fromEmail))
            {
                throw new EmailDeliveryException(
                    "SMTP chưa được cấu hình. Hãy thiết lập Email:Smtp:Username và Email:Smtp:Password.");
            }

            try
            {
                _ = new MailAddress(fromEmail);
            }
            catch (FormatException exception)
            {
                throw new EmailDeliveryException(
                    "Email gửi đi trong cấu hình SMTP không hợp lệ.",
                    exception);
            }

            return new SmtpSettings(host, port, username, password, fromEmail, fromName);
        }

        private sealed record SmtpSettings(
            string Host,
            int Port,
            string Username,
            string Password,
            string FromEmail,
            string FromName);
    }
}
