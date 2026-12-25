using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using UserManagementApp.Data;

namespace UserManagementApp.Middleware;

public class UserValidationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AppDbContext dbContext)
    {
        var path = context.Request.Path.Value;
        if (context.User.Identity?.IsAuthenticated != true ||
            IsExcludedPath(path))
        {
            await next(context);
            return;
        }

        var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var user = int.TryParse(userIdClaim, NumberStyles.Integer, CultureInfo.InvariantCulture, out var userId)
            ? await dbContext.Users.AsNoTracking().FirstOrDefaultAsync(user => user.Id == userId)
            : null;

        if (user is null || user.IsBlocked)
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            context.Response.Redirect("/Login");
            return;
        }

        await next(context);
    }

    private static bool IsExcludedPath(string? path) =>
        string.Equals(path, "/Login", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(path, "/Register", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(path, "/ConfirmEmail", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(path, "/Logout", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(path, "/Error", StringComparison.OrdinalIgnoreCase);
}
