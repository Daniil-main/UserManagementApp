using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using UserManagementApp.Data;
using UserManagementApp.Services;

namespace UserManagementApp.Pages;

public class ForgotPasswordModel : PageModel
{
    private readonly AppDbContext _context;
    private readonly IEmailService _emailService;

    public ForgotPasswordModel(AppDbContext context, IEmailService emailService)
    {
        _context = context;
        _emailService = emailService;
    }

    [BindProperty]
    [Required(ErrorMessage = "Enter your email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        TempData["StatusMessage"] = "If an account with this email exists, a password reset link has been sent.";

        var normalizedEmail = Email.Trim().ToLowerInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(candidate => candidate.Email == normalizedEmail);

        if (user is not null && !user.IsBlocked)
        {
            user.PasswordResetToken = Guid.NewGuid().ToString("N");
            user.PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(1);
            await _context.SaveChangesAsync();

            var resetLink = Url.PageLink(
                "/ResetPassword",
                values: new { email = user.Email, token = user.PasswordResetToken })
                ?? throw new InvalidOperationException("The password reset URL could not be generated.");

            await _emailService.QueuePasswordResetEmailAsync(user.Email, resetLink);
        }

        return Page();
    }
}
