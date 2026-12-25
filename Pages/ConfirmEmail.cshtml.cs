using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using UserManagementApp.Data;

namespace UserManagementApp.Pages;

public class ConfirmEmailModel : PageModel
{
    private readonly AppDbContext _context;

    public ConfirmEmailModel(AppDbContext context)
    {
        _context = context;
    }

    public bool IsSuccessful { get; private set; }

    public string Message { get; private set; } = string.Empty;

    public async Task OnGetAsync(string? email, string? token)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
        {
            SetInvalidLinkMessage();
            return;
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(
            candidate => candidate.Email == normalizedEmail &&
                         candidate.EmailConfirmationToken == token);

        if (user is null)
        {
            SetInvalidLinkMessage();
            return;
        }

        user.IsEmailConfirmed = true;
        user.EmailConfirmationToken = null;
        await _context.SaveChangesAsync();

        IsSuccessful = true;
        Message = "Your email address has been confirmed successfully.";
    }

    private void SetInvalidLinkMessage()
    {
        IsSuccessful = false;
        Message = "This confirmation link is invalid or has expired.";
    }
}
