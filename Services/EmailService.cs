using System.Text.Encodings.Web;
using System.Threading.Channels;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace UserManagementApp.Services;

public sealed class EmailService : BackgroundService, IEmailService
{
    private readonly Channel<QueuedEmail> _emailQueue =
        Channel.CreateUnbounded<QueuedEmail>();
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public Task QueueConfirmationEmailAsync(string recipientEmail, string confirmationLink)
    {
        QueueEmail(
            recipientEmail,
            confirmationLink,
            "Confirm your email address",
            "Please confirm your email address by following this link:",
            "Confirm email address");

        return Task.CompletedTask;
    }

    public Task QueuePasswordResetEmailAsync(string recipientEmail, string resetLink)
    {
        QueueEmail(
            recipientEmail,
            resetLink,
            "Reset your password",
            "Reset your password by following this link:",
            "Reset password");

        return Task.CompletedTask;
    }

    private void QueueEmail(string recipientEmail, string link, string subject, string message, string linkText)
    {
        if (!_emailQueue.Writer.TryWrite(new QueuedEmail(recipientEmail, link, subject, message, linkText)))
        {
            _logger.LogError("Unable to queue an email message for {RecipientEmail}.", recipientEmail);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in _emailQueue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await SendEmailAsync(email, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to send an email message to {RecipientEmail}.", email.RecipientEmail);
            }
        }
    }

    private async Task SendEmailAsync(QueuedEmail email, CancellationToken cancellationToken)
    {
        var smtp = _configuration.GetSection("Smtp");
        var host = smtp["Host"];
        var port = smtp.GetValue<int>("Port");
        var username = smtp["Username"];
        var password = smtp["Password"];
        var fromEmail = smtp["FromEmail"];
        var fromName = smtp["FromName"];

        if (string.IsNullOrWhiteSpace(host) || port <= 0 ||
            string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(fromEmail) || string.IsNullOrWhiteSpace(fromName))
        {
            throw new InvalidOperationException("SMTP settings are incomplete. Configure the Smtp section.");
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(fromName, fromEmail));
        message.To.Add(MailboxAddress.Parse(email.RecipientEmail));
        message.Subject = email.Subject;

        var safeLink = HtmlEncoder.Default.Encode(email.Link);
        var safeMessage = HtmlEncoder.Default.Encode(email.Message);
        var safeLinkText = HtmlEncoder.Default.Encode(email.LinkText);
        var body = new BodyBuilder
        {
            HtmlBody = $"<p>{safeMessage}</p><p><a href=\"{safeLink}\">{safeLinkText}</a></p>",
            TextBody = $"{email.Message}\n{email.Link}"
        };
        message.Body = body.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(host, port, SecureSocketOptions.Auto, cancellationToken);
        await client.AuthenticateAsync(username, password, cancellationToken);
        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }

    private sealed record QueuedEmail(
        string RecipientEmail,
        string Link,
        string Subject,
        string Message,
        string LinkText);
}
