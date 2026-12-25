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
    private readonly Channel<ConfirmationEmail> _emailQueue =
        Channel.CreateUnbounded<ConfirmationEmail>();
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public Task QueueConfirmationEmailAsync(string recipientEmail, string confirmationLink)
    {
        if (!_emailQueue.Writer.TryWrite(new ConfirmationEmail(recipientEmail, confirmationLink)))
        {
            _logger.LogError("Unable to queue an email confirmation message for {RecipientEmail}.", recipientEmail);
        }

        return Task.CompletedTask;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in _emailQueue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await SendConfirmationEmailAsync(email, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to send an email confirmation message to {RecipientEmail}.", email.RecipientEmail);
            }
        }
    }

    private async Task SendConfirmationEmailAsync(ConfirmationEmail email, CancellationToken cancellationToken)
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
        message.Subject = "Confirm your email address";

        var safeConfirmationLink = HtmlEncoder.Default.Encode(email.ConfirmationLink);
        var body = new BodyBuilder
        {
            HtmlBody = $"<p>Please confirm your email address by following this link:</p><p><a href=\"{safeConfirmationLink}\">Confirm email address</a></p>",
            TextBody = $"Please confirm your email address by following this link:\n{email.ConfirmationLink}"
        };
        message.Body = body.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(host, port, SecureSocketOptions.Auto, cancellationToken);
        await client.AuthenticateAsync(username, password, cancellationToken);
        await client.SendAsync(FormatOptions.Default, new SendRequest(message), cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }

    private sealed record ConfirmationEmail(string RecipientEmail, string ConfirmationLink);
}
