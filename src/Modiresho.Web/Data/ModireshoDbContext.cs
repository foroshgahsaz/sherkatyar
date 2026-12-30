using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Data;

public sealed class ModireshoDbContext(DbContextOptions<ModireshoDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();

    public DbSet<OrganizationalUnit> OrganizationalUnits => Set<OrganizationalUnit>();

    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<EmploymentContract> EmploymentContracts => Set<EmploymentContract>();

    public DbSet<EmployeeDocument> EmployeeDocuments => Set<EmployeeDocument>();

    public DbSet<LeaveTypeDefinition> LeaveTypes => Set<LeaveTypeDefinition>();

    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();

    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

    public DbSet<TeamLeaveDay> TeamLeaveDays => Set<TeamLeaveDay>();

    public DbSet<PettyCashFund> PettyCashFunds => Set<PettyCashFund>();

    public DbSet<PettyCashExpense> PettyCashExpenses => Set<PettyCashExpense>();

    public DbSet<PettyCashExpenseLine> PettyCashExpenseLines => Set<PettyCashExpenseLine>();

    public DbSet<PettyCashFundTransaction> PettyCashFundTransactions => Set<PettyCashFundTransaction>();

    public DbSet<AssetCategory> AssetCategories => Set<AssetCategory>();

    public DbSet<AssetItem> Assets => Set<AssetItem>();

    public DbSet<AssetMovement> AssetMovements => Set<AssetMovement>();

    public DbSet<AssetRepairRecord> AssetRepairs => Set<AssetRepairRecord>();

    public DbSet<AssetDocument> AssetDocuments => Set<AssetDocument>();

    public DbSet<AssetInventorySession> AssetInventorySessions => Set<AssetInventorySession>();

    public DbSet<AssetInventoryLine> AssetInventoryLines => Set<AssetInventoryLine>();

    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();

    public DbSet<KanbanBoard> KanbanBoards => Set<KanbanBoard>();

    public DbSet<KanbanColumn> KanbanColumns => Set<KanbanColumn>();

    public DbSet<KanbanTask> KanbanTasks => Set<KanbanTask>();

    public DbSet<KanbanTaskAttachment> KanbanTaskAttachments => Set<KanbanTaskAttachment>();

    public DbSet<WorkspaceSidebarFolder> WorkspaceSidebarFolders => Set<WorkspaceSidebarFolder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("app_users");
            entity.HasIndex(u => u.Username).IsUnique();
        });

        modelBuilder.Entity<LeaveRequest>(entity =>
        {
            entity.ToTable("leave_requests");
            entity.Property(e => e.EmployeeName).HasMaxLength(200);
            entity.Property(e => e.LeaveType).HasMaxLength(80);
            entity.Property(e => e.FromDateShamsi).HasMaxLength(16);
            entity.Property(e => e.ToDateShamsi).HasMaxLength(16);
            entity.Property(e => e.Subject).HasMaxLength(500);
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.ToTable("employees");
            entity.HasIndex(e => e.PersonnelCode).IsUnique();
            entity.Property(e => e.PersonnelCode).HasMaxLength(32);
            entity.Property(e => e.FullName).HasMaxLength(200);
        });

        modelBuilder.Entity<PettyCashExpense>(entity =>
        {
            entity.ToTable("petty_cash_expenses");
            entity.HasMany(e => e.Lines).WithOne().HasForeignKey(l => l.PettyCashExpenseId);
        });

        modelBuilder.Entity<AssetItem>(entity =>
        {
            entity.ToTable("assets");
            entity.HasIndex(a => a.AssetCode).IsUnique();
            entity.Property(a => a.AssetCode).HasMaxLength(64);
        });

        modelBuilder.Entity<AssetInventorySession>(entity =>
        {
            entity.HasMany(s => s.Lines).WithOne().HasForeignKey(l => l.SessionId);
        });

        modelBuilder.Entity<LeaveBalance>(entity =>
        {
            entity.HasIndex(b => new { b.EmployeeId, b.LeaveTypeId, b.YearShamsi }).IsUnique();
        });

        modelBuilder.Entity<KanbanBoard>(entity =>
        {
            entity.ToTable("kanban_boards");
            entity.HasMany(b => b.Columns).WithOne(c => c.Board).HasForeignKey(c => c.BoardId);
        });

        modelBuilder.Entity<KanbanColumn>(entity => entity.ToTable("kanban_columns"));
        modelBuilder.Entity<KanbanTask>(entity => entity.ToTable("kanban_tasks"));
        modelBuilder.Entity<KanbanTaskAttachment>(entity => entity.ToTable("kanban_task_attachments"));

        modelBuilder.Entity<WorkspaceSidebarFolder>(entity =>
        {
            entity.ToTable("workspace_sidebar_folders");
            entity.Property(f => f.Title).HasMaxLength(120);
        });
    }
}