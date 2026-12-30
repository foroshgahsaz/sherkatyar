using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Auth;

public static class RoleLabels
{
    public static string ToPersian(AppRole role) => role switch
    {
        AppRole.Admin => "مدیر سیستم",
        AppRole.Employee => "پرسنل",
        AppRole.Supervisor => "سرپرست",
        AppRole.Hr => "منابع انسانی",
        AppRole.UnitManager => "مدیر واحد",
        AppRole.ChiefExecutive => "مدیرعامل",
        AppRole.Developer => "توسعه‌دهنده",
        _ => role.ToString(),
    };
}