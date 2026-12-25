using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using UserManagementApp.Data;
using UserManagementApp.Models;

namespace UserManagementApp.Pages;

[Authorize]
public class IndexModel(AppDbContext context) : PageModel
{
    [BindProperty]
    public List<int> SelectedIds { get; set; } = new();

    public IList<User> Users { get; private set; } = new List<User>();

    public async Task OnGetAsync()
    {
        Users = await context.Users
            .AsNoTracking()
            .OrderByDescending(user => user.LastLoginTime.HasValue)
            .ThenByDescending(user => user.LastLoginTime)
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostBlockAsync()
    {
        if (SelectedIds.Count == 0)
        {
            TempData["StatusMessage"] = "Select at least one user to block.";
            return RedirectToPage("/Index");
        }

        var users = await context.Users
            .Where(user => SelectedIds.Contains(user.Id))
            .ToListAsync();

        foreach (var user in users)
        {
            user.IsBlocked = true;
        }

        await context.SaveChangesAsync();

        if (IsCurrentUserSelected(users))
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToPage("/Login");
        }

        TempData["StatusMessage"] = $"Blocked {users.Count} user(s).";
        return RedirectToPage("/Index");
    }

    public async Task<IActionResult> OnPostUnblockAsync()
    {
        var users = await context.Users
            .Where(user => SelectedIds.Contains(user.Id))
            .ToListAsync();

        foreach (var user in users)
        {
            user.IsBlocked = false;
        }

        await context.SaveChangesAsync();
        TempData["StatusMessage"] = users.Count == 0
            ? "Select at least one user to unblock."
            : $"Unblocked {users.Count} user(s).";
        return RedirectToPage("/Index");
    }

    public async Task<IActionResult> OnPostDeleteAsync()
    {
        var users = await context.Users
            .Where(user => SelectedIds.Contains(user.Id))
            .ToListAsync();
        var deletedCurrentUser = IsCurrentUserSelected(users);

        context.Users.RemoveRange(users);
        await context.SaveChangesAsync();

        if (deletedCurrentUser)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToPage("/Login");
        }

        TempData["StatusMessage"] = users.Count == 0
            ? "Select at least one user to delete."
            : $"Deleted {users.Count} user(s).";
        return RedirectToPage("/Index");
    }

    public async Task<IActionResult> OnPostDeleteUnverifiedAsync()
    {
        var users = await context.Users
            .Where(user => !user.IsEmailConfirmed)
            .ToListAsync();
        var deletedCurrentUser = IsCurrentUserSelected(users);

        context.Users.RemoveRange(users);
        await context.SaveChangesAsync();

        if (deletedCurrentUser)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToPage("/Login");
        }

        TempData["StatusMessage"] = $"Deleted {users.Count} unverified user(s).";
        return RedirectToPage("/Index");
    }

    private bool IsCurrentUserSelected(IEnumerable<User> users)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdClaim, out var currentUserId)
            && users.Any(user => user.Id == currentUserId);
    }
}
