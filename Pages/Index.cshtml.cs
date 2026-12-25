using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using UserManagementApp.Data;
using UserManagementApp.Models;

namespace UserManagementApp.Pages;

[Authorize]
public class IndexModel(AppDbContext context) : PageModel
{
    public IList<User> Users { get; private set; } = new List<User>();

    public async Task OnGetAsync()
    {
        Users = await context.Users
            .AsNoTracking()
            .OrderByDescending(user => user.LastLoginTime.HasValue)
            .ThenByDescending(user => user.LastLoginTime)
            .ToListAsync();
    }
}
