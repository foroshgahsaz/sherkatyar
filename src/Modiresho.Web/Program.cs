using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting.WindowsServices;
using Microsoft.FluentUI.AspNetCore.Components;
using Modiresho.Web.Auth;
using Modiresho.Web.Components;
using Modiresho.Web.Data;
using Modiresho.Web.Services;
using Modiresho.Web.Workspace;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = WindowsServiceHelpers.IsWindowsService()
        ? AppContext.BaseDirectory
        : Directory.GetCurrentDirectory(),
});

if (OperatingSystem.IsWindows())
{
    builder.Host.UseWindowsService(options => options.ServiceName = "Sherkatyar");
}

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        if (builder.Environment.IsDevelopment())
        {
            options.DetailedErrors = true;
        }
    });

builder.Services.AddFluentUIComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuthenticationStateProvider, HttpContextAuthenticationStateProvider>();
builder.Services.AddScoped<HttpContextAuthenticationStateProvider>(sp =>
    (HttpContextAuthenticationStateProvider)sp.GetRequiredService<AuthenticationStateProvider>());

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
    });
builder.Services.AddAuthorization();

var provider = builder.Configuration["Database:Provider"] ?? "Sqlite";
var connectionString = builder.Configuration.GetConnectionString("Modiresho")
    ?? (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase)
        ? "Server=.;Database=Modiresho;Trusted_Connection=True;TrustServerCertificate=True"
        : "Data Source=modiresho.db");

builder.Services.AddDbContext<ModireshoDbContext>(options =>
{
    if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlServer(connectionString);
    }
    else
    {
        options.UseSqlite(connectionString);
    }
});

builder.Services.AddScoped<CurrentUserService>();
builder.Services.AddScoped<WorkspaceService>();
builder.Services.AddScoped<LeaveWorkflowService>();
builder.Services.AddScoped<NewRequestService>();
builder.Services.AddScoped<FileStorageService>();
builder.Services.AddScoped<LeaveQuotaService>();
builder.Services.AddScoped<AssetDomainService>();
builder.Services.AddScoped<PettyCashLedgerService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<AdminManagementService>();
builder.Services.AddScoped<KanbanService>();
builder.Services.AddSingleton<QrCodeService>();
builder.Services.Configure<BackupOptions>(builder.Configuration.GetSection(BackupOptions.SectionName));
builder.Services.AddSingleton<BackupService>();
builder.Services.AddScoped<AssetImportService>();
builder.Services.AddHostedService<PeriodicBackupBackgroundService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ModireshoDbContext>();
    await db.Database.EnsureCreatedAsync();
    await DatabaseSchemaPatcher.ApplyAsync(db);
    await DatabaseSeeder.SeedAsync(db);
    var assets = scope.ServiceProvider.GetRequiredService<AssetDomainService>();
    await assets.RefreshBookValuesAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseAuthentication();
app.UseAuthorization();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapAuthEndpoints();
app.MapBackupEndpoints();

app.MapGet("/api/files/{id:int}", async (int id, FileStorageService files, CancellationToken ct) =>
{
    var opened = await files.OpenAsync(id, ct);
    if (opened is null)
    {
        return Results.NotFound();
    }

    return Results.File(opened.Value.Stream, opened.Value.ContentType ?? "application/octet-stream", opened.Value.FileName);
}).RequireAuthorization();

app.MapGet("/api/reports/leave-balances.csv", async (ReportService reports, CancellationToken ct) =>
{
    var bytes = await reports.LeaveBalancesCsvAsync(ct);
    return Results.File(bytes, "text/csv; charset=utf-8", "leave-balances.csv");
}).RequireAuthorization();

app.MapGet("/api/reports/assets.csv", async (ReportService reports, CancellationToken ct) =>
{
    var bytes = await reports.AssetsCsvAsync(ct);
    return Results.File(bytes, "text/csv; charset=utf-8", "assets.csv");
}).RequireAuthorization();

app.MapGet("/api/reports/petty-cash.csv", async (ReportService reports, CancellationToken ct) =>
{
    var bytes = await reports.PettyCashCsvAsync(ct);
    return Results.File(bytes, "text/csv; charset=utf-8", "petty-cash.csv");
}).RequireAuthorization();

app.MapGet("/api/assets/{id:int}/qr.png", async (int id, ModireshoDbContext db, QrCodeService qr, CancellationToken ct) =>
{
    var asset = await db.Assets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, ct);
    if (asset is null)
    {
        return Results.NotFound();
    }

    var payload = $"MODIRESHO:ASSET:{asset.AssetCode}";
    var png = qr.CreatePng(payload);
    return Results.File(png, "image/png");
}).RequireAuthorization();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();