using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using UserManagementApp.Data;
using UserManagementApp.Models;
using UserManagementApp.Services;

namespace UserManagementApp.Pages;

public class RegisterModel : PageModel
{
    private readonly AppDbContext _context;
    private readonly IEmailService _emailService;

    public RegisterModel(AppDbContext context, IEmailService emailService)
    {
        _context = context;
        _emailService = emailService;
    }

    [BindProperty]
    [Required(ErrorMessage = "Enter your name.")]
    public string Name { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "Enter your email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "Enter your password.")]
    [MinLength(1, ErrorMessage = "The password must contain at least one character.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = new User
        {
            Name = Name,
            Email = Email.Trim().ToLowerInvariant(),
            IsEmailConfirmed = false,
            IsBlocked = false,
            EmailConfirmationToken = Guid.NewGuid().ToString("N"),
            RegistrationTime = DateTime.UtcNow
        };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, Password);

        _context.Users.Add(user);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException postgresException &&
            postgresException.SqlState == "23505")
        {
            ModelState.AddModelError(nameof(Email), "This email address is already registered.");
            return Page();
        }

        var confirmationLink = Url.PageLink(
            "/ConfirmEmail",
            values: new { email = user.Email, token = user.EmailConfirmationToken })
            ?? throw new InvalidOperationException("The email confirmation URL could not be generated.");

        await _emailService.QueueConfirmationEmailAsync(user.Email, confirmationLink);

        TempData["SuccessMessage"] = "Registration was successful. A confirmation email will be sent to the address provided.";
        return RedirectToPage();
    }
}
