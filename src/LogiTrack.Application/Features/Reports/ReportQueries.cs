namespace LogiTrack.Application.Features.Reports;
using LogiTrack.Application.Contracts;
using LogiTrack.Domain.Billing;
using LogiTrack.Domain.Orders;
using MediatR;
using Microsoft.EntityFrameworkCore;

public sealed record GetDashboardQuery : IRequest<DashboardDto>;
public sealed record DashboardDto(int OrdersThisMonth, int OrdersLastMonth, Dictionary<string,int> OrdersByStatus, int TotalProducts, int PendingInvoices, int OverdueInvoices);

public sealed class GetDashboardQueryHandler : IRequestHandler<GetDashboardQuery, DashboardDto>
{
    private readonly IQueryDbContext _db;
    private readonly ICurrentTenant _tenant;
    public GetDashboardQueryHandler(IQueryDbContext db, ICurrentTenant t) { _db = db; _tenant = t; }
    public async Task<DashboardDto> Handle(GetDashboardQuery request, CancellationToken ct)
    {
        var tid = _tenant.TenantId!.Value;
        var now = DateTime.UtcNow;
        var som = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var solm = som.AddMonths(-1);
        var byStatus = await _db.Orders.AsNoTracking().Where(o => o.TenantId == tid).GroupBy(o => o.Status).Select(g => new { Status = g.Key.ToString(), Count = g.Count() }).ToDictionaryAsync(x => x.Status, x => x.Count, ct);
        var thisMonth = await _db.Orders.AsNoTracking().CountAsync(o => o.TenantId == tid && o.CreatedAt >= som, ct);
        var lastMonth = await _db.Orders.AsNoTracking().CountAsync(o => o.TenantId == tid && o.CreatedAt >= solm && o.CreatedAt < som, ct);
        var products = await _db.Products.AsNoTracking().CountAsync(p => p.TenantId == tid && p.IsActive, ct);
        var pending = await _db.Invoices.AsNoTracking().CountAsync(i => i.TenantId == tid && i.Status == InvoiceStatus.Issued, ct);
        var overdue = await _db.Invoices.AsNoTracking().CountAsync(i => i.TenantId == tid && i.Status == InvoiceStatus.Overdue, ct);
        return new DashboardDto(thisMonth, lastMonth, byStatus, products, pending, overdue);
    }
}
