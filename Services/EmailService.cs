using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Threading.Channels;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace UserManagementApp.Services;

public sealed class EmailService : BackgroundService, IEmailService
{
    private readonly Channel<QueuedEmail> _emailQueue =
        Channel.CreateUnbounded<QueuedEmail>();
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    public EmailService(
        IConfiguration configuration,
        ILogger<EmailService> logger,
        IHttpClientFactory httpClientFactory)
    {
        _configuration = configuration;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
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
        var resend = _configuration.GetSection("Resend");
        var apiKey = resend["ApiKey"];
        var configuredFromEmail = resend["FromEmail"];
        var fromEmail = string.IsNullOrWhiteSpace(configuredFromEmail)
            ? "onboarding@resend.dev"
            : configuredFromEmail;

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("Resend API key is missing. Configure Resend:ApiKey.");
        }

        var safeLink = HtmlEncoder.Default.Encode(email.Link);
        var safeMessage = HtmlEncoder.Default.Encode(email.Message);
        var safeLinkText = HtmlEncoder.Default.Encode(email.LinkText);
        var htmlBody = $"<p>{safeMessage}</p><p><a href=\"{safeLink}\">{safeLinkText}</a></p>";
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails")
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", apiKey) },
            Content = JsonContent.Create(new
            {
                from = fromEmail,
                to = new[] { email.RecipientEmail },
                subject = email.Subject,
                html = htmlBody
            })
        };
        using var response = await _httpClientFactory.CreateClient()
            .SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError(
                "Resend API returned status code {StatusCode} when sending an email to {RecipientEmail}: {ResponseBody}",
                response.StatusCode,
                email.RecipientEmail,
                responseBody);
        }
    }

    private sealed record QueuedEmail(
        string RecipientEmail,
        string Link,
        string Subject,
        string Message,
        string LinkText);
}
