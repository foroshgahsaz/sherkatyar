using System.Security.Claims;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Auth;

internal static class AdminManagementAuthorization
{
    public static bool IsAdminManager(ClaimsPrincipal? user)
    {
        var roleValue = user?.FindFirstValue(AuthClaims.Role);
        return roleValue is not null
            && Enum.TryParse<AppRole>(roleValue, out var role)
            && role is AppRole.Admin or AppRole.Hr or AppRole.Developer;
    }
}