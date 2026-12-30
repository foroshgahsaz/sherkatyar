using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Data;

namespace Modiresho.Web.Auth;

public sealed class LoginService(
    ModireshoDbContext db,
    IHttpContextAccessor httpContextAccessor,
    HttpContextAuthenticationStateProvider authenticationStateProvider)
{
    public async Task<(bool Success, string? Error)> SignInAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        var normalized = username.Trim().ToLowerInvariant();
        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username.ToLower() == normalized && u.IsActive, cancellationToken);

        if (user is null || !PasswordHasher.Verify(password, user.PasswordHash))
        {
            return (false, "نام کاربری یا رمز عبور نادرست است.");
        }

        var principal = AuthClaims.CreatePrincipal(user);
        var http = httpContextAccessor.HttpContext;
        if (http is null)
        {
            return (false, "خطای داخلی احراز هویت.");
        }

        await http.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(14),
            });

        authenticationStateProvider.NotifyChanged();
        return (true, null);
    }

    public async Task SignOutAsync()
    {
        var http = httpContextAccessor.HttpContext;
        if (http is not null)
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            authenticationStateProvider.NotifyChanged();
        }
    }
}