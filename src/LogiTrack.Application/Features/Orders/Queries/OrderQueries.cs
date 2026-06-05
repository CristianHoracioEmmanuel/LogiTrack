namespace LogiTrack.Application.Features.Orders.Queries;
using LogiTrack.Application.Contracts;
using LogiTrack.Domain.Orders;
using LogiTrack.SharedKernel.Common;
using LogiTrack.SharedKernel.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

public sealed record GetOrdersQuery(PaginationParams Pagination, OrderStatus? Status = null, Guid? CustomerId = null) : IRequest<PagedList<OrderSummaryDto>>;
public sealed record OrderSummaryDto(Guid Id, string OrderNumber, string Status, decimal TotalAmount, string Currency, DateTime CreatedAt, DateTime? ConfirmedAt, DateTime? DeliveredAt);
public sealed record GetOrderByIdQuery(Guid OrderId) : IRequest<OrderDetailDto>;
public sealed record OrderDetailDto(Guid Id, string OrderNumber, string Status, Guid CustomerId, decimal TotalAmount, string Currency, List<OrderItemDto> Items, string? Notes, DateTime CreatedAt, DateTime? ConfirmedAt, DateTime? DeliveredAt, string? CancellationReason);
public sealed record OrderItemDto(Guid ProductId, string SKU, string ProductName, decimal Quantity, decimal UnitPrice, decimal TotalPrice, string Currency);

public sealed class GetOrdersQueryHandler : IRequestHandler<GetOrdersQuery, PagedList<OrderSummaryDto>>
{
    private readonly IQueryDbContext _db;
    private readonly ICurrentTenant _tenant;
    public GetOrdersQueryHandler(IQueryDbContext db, ICurrentTenant t) { _db = db; _tenant = t; }
    public async Task<PagedList<OrderSummaryDto>> Handle(GetOrdersQuery request, CancellationToken ct)
    {
        var tenantId = _tenant.TenantId!.Value;
        var query = _db.Orders.AsNoTracking().Where(o => o.TenantId == tenantId && !o.IsDeleted);
        if (request.Status.HasValue) query = query.Where(o => o.Status == request.Status.Value);
        if (request.CustomerId.HasValue) query = query.Where(o => o.CustomerId == request.CustomerId.Value);
        var total = await query.CountAsync(ct);
        var orders = await query.OrderByDescending(o => o.CreatedAt).Skip(request.Pagination.Skip).Take(request.Pagination.Take).Include(o => o.Items).ToListAsync(ct);
        var items = orders.Select(o => new OrderSummaryDto(o.Id, o.OrderNumber, o.Status.ToString(), o.TotalAmount.Amount, o.TotalAmount.Currency, o.CreatedAt, o.ConfirmedAt, o.DeliveredAt)).ToList();
        return PagedList<OrderSummaryDto>.Create(items, total, request.Pagination);
    }
}

public sealed class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, OrderDetailDto>
{
    private readonly IQueryDbContext _db;
    private readonly ICurrentTenant _tenant;
    public GetOrderByIdQueryHandler(IQueryDbContext db, ICurrentTenant t) { _db = db; _tenant = t; }
    public async Task<OrderDetailDto> Handle(GetOrderByIdQuery request, CancellationToken ct)
    {
        var tenantId = _tenant.TenantId!.Value;
        var order = await _db.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == request.OrderId && o.TenantId == tenantId && !o.IsDeleted, ct) ?? throw new NotFoundException("Order", request.OrderId);
        return new OrderDetailDto(order.Id, order.OrderNumber, order.Status.ToString(), order.CustomerId, order.TotalAmount.Amount, order.TotalAmount.Currency,
            order.Items.Select(i => new OrderItemDto(i.ProductId, i.ProductSKU, i.ProductName, i.Quantity, i.UnitPrice.Amount, i.TotalPrice.Amount, i.UnitPrice.Currency)).ToList(),
            order.Notes, order.CreatedAt, order.ConfirmedAt, order.DeliveredAt, order.CancellationReason);
    }
}
