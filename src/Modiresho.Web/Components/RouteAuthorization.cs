using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using ComponentRouteData = Microsoft.AspNetCore.Components.RouteData;

namespace Modiresho.Web.Components;

internal static class RouteAuthorization
{
    public static bool AllowsAnonymous(ComponentRouteData routeData) =>
        routeData.PageType?.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any() == true;
}