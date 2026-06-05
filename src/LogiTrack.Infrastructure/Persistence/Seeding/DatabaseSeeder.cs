namespace LogiTrack.Infrastructure.Persistence.Seeding;
using LogiTrack.Domain.Identity;
using LogiTrack.Domain.Tenants;
using LogiTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

public sealed class DatabaseSeeder
{
    private readonly LogiTrackDbContext _db;
    private readonly ILogger<DatabaseSeeder> _logger;
    public DatabaseSeeder(LogiTrackDbContext db, ILogger<DatabaseSeeder> logger) { _db = db; _logger = logger; }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await SeedPermissions(ct);
        await SeedRoles(ct);
        await SeedPlatformTenant(ct);
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Database seeding completed.");
    }

    private async Task SeedPermissions(CancellationToken ct)
    {
        if (await _db.Permissions.AnyAsync(ct)) return;
        var perms = new[]
        {
            Permission.Create(Permission.Codes.OrdersRead, "View orders", "Orders"),
            Permission.Create(Permission.Codes.OrdersWrite, "Manage orders", "Orders"),
            Permission.Create(Permission.Codes.OrdersCancel, "Cancel orders", "Orders"),
            Permission.Create(Permission.Codes.InventoryRead, "View inventory", "Inventory"),
            Permission.Create(Permission.Codes.InventoryAdjust, "Adjust stock", "Inventory"),
            Permission.Create(Permission.Codes.CustomersRead, "View customers", "Customers"),
            Permission.Create(Permission.Codes.CustomersWrite, "Manage customers", "Customers"),
            Permission.Create(Permission.Codes.BillingRead, "View invoices", "Billing"),
            Permission.Create(Permission.Codes.BillingWrite, "Manage invoices", "Billing"),
            Permission.Create(Permission.Codes.BillingVoid, "Void invoices", "Billing"),
            Permission.Create(Permission.Codes.ShipmentsRead, "View shipments", "Shipments"),
            Permission.Create(Permission.Codes.ShipmentsWrite, "Manage shipments", "Shipments"),
            Permission.Create(Permission.Codes.UsersRead, "View users", "Users"),
            Permission.Create(Permission.Codes.UsersWrite, "Manage users", "Users"),
            Permission.Create(Permission.Codes.ReportsView, "View reports", "Reports"),
        };
        await _db.Permissions.AddRangeAsync(perms, ct);
    }

    private async Task SeedRoles(CancellationToken ct)
    {
        if (await _db.Roles.AnyAsync(ct)) return;
        var all = await _db.Permissions.ToListAsync(ct);
        var admin = Role.CreateSystemRole(Role.SystemRoles.TenantAdmin, "Full tenant access");
        foreach (var p in all) admin.AddPermission(p);
        var platform = Role.CreateSystemRole(Role.SystemRoles.PlatformAdmin, "Platform administration");
        foreach (var p in all) platform.AddPermission(p);
        await _db.Roles.AddRangeAsync([admin, platform], ct);
    }

    private async Task SeedPlatformTenant(CancellationToken ct)
    {
        if (await _db.Tenants.AnyAsync(ct)) return;
        var tenant = Tenant.Create("LogiTrack Platform", "platform", "admin@logitrack.io", "Platform Admin", TenantPlan.Enterprise);
        await _db.Tenants.AddAsync(tenant, ct);
        var role = await _db.Roles.FirstAsync(r => r.Name == Role.SystemRoles.PlatformAdmin, ct);
        var user = User.Create(tenant.Id, "admin@logitrack.io", BCrypt.Net.BCrypt.HashPassword("Admin@12345!"), "Platform", "Admin");
        user.AssignRole(role);
        user.ConfirmEmail();
        await _db.Users.AddAsync(user, ct);
    }
}
