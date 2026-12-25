using System.ComponentModel.DataAnnotations;

namespace UserManagementApp.Models;

public class User
{
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    public bool IsEmailConfirmed { get; set; }

    public bool IsBlocked { get; set; }

    public string? EmailConfirmationToken { get; set; }

    public DateTime RegistrationTime { get; set; } = DateTime.UtcNow;

    public DateTime? LastLoginTime { get; set; }
}
