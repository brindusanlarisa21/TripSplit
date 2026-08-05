using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using TripSplit.Service.Interfaces;

namespace TripSplit.Service.Services;

/// <summary>
/// Plain SMTP, so any provider works — Brevo, Resend, Gmail with an app
/// password. Configured through Email:* settings; when the host is not set,
/// messages are written to the log instead, which keeps local development
/// working without an account anywhere.
/// </summary>
public class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _config;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IConfiguration config, ILogger<SmtpEmailSender> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendAsync(string toEmail, string toName, string subject, string htmlBody)
    {
        var host = _config["Email:Host"];

        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogWarning(
                "Email not configured; would have sent to {Email} with subject {Subject}.\n{Body}",
                toEmail, subject, htmlBody);
            return;
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(
            _config["Email:FromName"] ?? "TripSplit",
            _config["Email:FromAddress"] ?? _config["Email:Username"]));
        message.To.Add(new MailboxAddress(toName, toEmail));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

        var port = int.TryParse(_config["Email:Port"], out var p) ? p : 587;

        using var client = new SmtpClient();
        // 465 is implicit TLS; 587 upgrades with STARTTLS.
        await client.ConnectAsync(host, port,
            port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls);

        var username = _config["Email:Username"];
        if (!string.IsNullOrWhiteSpace(username))
            await client.AuthenticateAsync(username, _config["Email:Password"]);

        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }
}
