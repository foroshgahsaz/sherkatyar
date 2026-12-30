using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Data;

public sealed class ModireshoDbContext(DbContextOptions<ModireshoDbContext> options) : DbContext(options)
{
    public DbSet<OrganizationalUnit> OrganizationalUnits => Set<OrganizationalUnit>();

    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<LeaveTypeDefinition> LeaveTypes => Set<LeaveTypeDefinition>();

    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

    public DbSet<PettyCashFund> PettyCashFunds => Set<PettyCashFund>();

    public DbSet<PettyCashExpense> PettyCashExpenses => Set<PettyCashExpense>();

    public DbSet<PettyCashExpenseLine> PettyCashExpenseLines => Set<PettyCashExpenseLine>();

    public DbSet<AssetCategory> AssetCategories => Set<AssetCategory>();

    public DbSet<AssetItem> Assets => Set<AssetItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LeaveRequest>(entity =>
        {
            entity.ToTable("leave_requests");
            entity.Property(e => e.EmployeeName).HasMaxLength(200);
            entity.Property(e => e.LeaveType).HasMaxLength(80);
            entity.Property(e => e.FromDateShamsi).HasMaxLength(16);
            entity.Property(e => e.ToDateShamsi).HasMaxLength(16);
            entity.Property(e => e.Subject).HasMaxLength(500);
            entity.Property(e => e.AvatarLetter).HasMaxLength(8);
            entity.Property(e => e.AvatarColor).HasMaxLength(16);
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
    }
}