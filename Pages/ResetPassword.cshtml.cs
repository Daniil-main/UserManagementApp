using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using UserManagementApp.Data;
using UserManagementApp.Models;

namespace UserManagementApp.Pages;

public class ResetPasswordModel : PageModel
{
    private readonly AppDbContext _context;
    private readonly PasswordHasher<User> _passwordHasher = new();

    public ResetPasswordModel(AppDbContext context)
    {
        _context = context;
    }

    [BindProperty(SupportsGet = true)]
    public string Email { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true)]
    public string Token { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "Enter your new password.")]
    [MinLength(1, ErrorMessage = "The password must contain at least one character.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Token))
        {
            ModelState.AddModelError(string.Empty, "This password reset link is invalid or has expired.");
            return Page();
        }

        var normalizedEmail = Email.Trim().ToLowerInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(candidate => candidate.Email == normalizedEmail);
        var now = DateTime.UtcNow;

        if (user is null ||
            user.IsBlocked ||
            user.PasswordResetToken is null ||
            user.PasswordResetToken != Token ||
            user.PasswordResetTokenExpiry is not DateTime expiry ||
            expiry <= now)
        {
            ModelState.AddModelError(string.Empty, "This password reset link is invalid or has expired.");
            return Page();
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, NewPassword);
        user.PasswordResetToken = null;
        user.PasswordResetTokenExpiry = null;
        await _context.SaveChangesAsync();

        TempData["StatusMessage"] = "Your password has been updated successfully.";
        return RedirectToPage("/Login");
    }
}
