using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Data;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Auth;

public sealed class LoginService
{
    public static async Task<(AppUser? User, string? Error)> ValidateCredentialsAsync(
        ModireshoDbContext db,
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        var normalized = username.Trim().ToLowerInvariant();
        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username.ToLower() == normalized && u.IsActive, cancellationToken);

        if (user is null || !PasswordHasher.Verify(password, user.PasswordHash))
        {
            return (null, "نام کاربری یا رمز عبور نادرست است.");
        }

        return (user, null);
    }
}