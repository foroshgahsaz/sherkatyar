using System.Security.Claims;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Auth;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor)
{
    public bool IsAuthenticated =>
        httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    public string? Username =>
        httpContextAccessor.HttpContext?.User.Identity?.Name;

    public string? DisplayName =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(AuthClaims.DisplayName);

    public AppRole? Role
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirstValue(AuthClaims.Role);
            return value is not null && Enum.TryParse<AppRole>(value, out var role) ? role : null;
        }
    }

    public int? UserId
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirstValue(AuthClaims.UserId);
            return int.TryParse(value, out var id) ? id : null;
        }
    }

    public int? EmployeeId
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirstValue(AuthClaims.EmployeeId);
            return int.TryParse(value, out var id) ? id : null;
        }
    }

    /// <summary>مدیرعامل، مدیر واحد، HR، ادمین، توسعه‌دهنده</summary>
    public bool IsLeadership =>
        Role is AppRole.ChiefExecutive or AppRole.UnitManager or AppRole.Hr or AppRole.Admin or AppRole.Developer;

    public bool IsDeveloperOrAdmin => Role is AppRole.Admin or AppRole.Developer;

    public bool SeesCompanyWideLists =>
        Role is AppRole.Admin or AppRole.Developer or AppRole.Hr or AppRole.ChiefExecutive
            or AppRole.UnitManager or AppRole.Supervisor;

    public bool CanApproveWorkflow(LeaveWorkflowStatus status) =>
        Role switch
        {
            AppRole.Supervisor => status == LeaveWorkflowStatus.PendingSupervisor,
            AppRole.Hr => status == LeaveWorkflowStatus.PendingHr,
            AppRole.UnitManager => status == LeaveWorkflowStatus.PendingUnitManager,
            AppRole.ChiefExecutive => status == LeaveWorkflowStatus.PendingChiefExecutive,
            AppRole.Admin or AppRole.Developer => true,
            _ => false,
        };

    public bool CanManageAdmin => Role is AppRole.Admin or AppRole.Hr or AppRole.Developer;

    public bool CanManageKanbanBoard => Role is AppRole.Admin or AppRole.Developer or AppRole.UnitManager;

    public bool CanViewDocument(DocumentAccessLevel level) =>
        Role switch
        {
            AppRole.Admin or AppRole.Developer or AppRole.Hr or AppRole.ChiefExecutive or AppRole.UnitManager => true,
            AppRole.Employee or AppRole.Supervisor => level is DocumentAccessLevel.AllStaff or DocumentAccessLevel.SelfOnly,
            _ => false,
        };
}