using System.Security.Claims;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Auth;

public static class AuthClaims
{
    public const string UserId = "modiresho:user_id";
    public const string DisplayName = "modiresho:display_name";
    public const string Role = "modiresho:role";
    public const string EmployeeId = "modiresho:employee_id";

    public static ClaimsPrincipal CreatePrincipal(AppUser user) =>
        new(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(UserId, user.Id.ToString()),
            new Claim(DisplayName, user.DisplayName),
            new Claim(Role, user.Role.ToString()),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim(EmployeeId, user.EmployeeId?.ToString() ?? ""),
        ],
        authenticationType: "ModireshoCookie"));
}