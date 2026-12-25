namespace UserManagementApp.Services;

public interface IEmailService
{
    Task QueueConfirmationEmailAsync(string recipientEmail, string confirmationLink);
}
