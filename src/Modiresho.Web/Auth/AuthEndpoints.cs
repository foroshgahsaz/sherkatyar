using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Data;

namespace Modiresho.Web.Auth;

internal static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/auth/login", (Delegate)LoginAsync).AllowAnonymous().DisableAntiforgery();
        app.MapGet("/auth/logout", (Delegate)LogoutAsync).RequireAuthorization();
    }

    private static async Task<IResult> LoginAsync(
        HttpContext http,
        ModireshoDbContext db,
        string username,
        string password,
        string? returnUrl)
    {
        var safeReturn = ReturnUrlValidator.Normalize(returnUrl);
        var (user, _) = await LoginService.ValidateCredentialsAsync(db, username, password, http.RequestAborted);
        if (user is null)
        {
            var query = $"?error=1&ReturnUrl={Uri.EscapeDataString(safeReturn)}";
            return Results.Redirect($"/login{query}");
        }

        await SignInAsync(http, user);
        return Results.Redirect(safeReturn);
    }

    private static async Task<IResult> LogoutAsync(HttpContext http)
    {
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Results.Redirect("/login");
    }

    internal static async Task SignInAsync(HttpContext http, Data.Entities.AppUser user)
    {
        var principal = AuthClaims.CreatePrincipal(user);
        await http.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(14),
            });
    }
}