using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;

namespace Modiresho.Web.Components;

internal static class RouteAuthorization
{
    public static bool AllowsAnonymous(RouteData routeData) =>
        routeData.PageType?.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any() == true;
}