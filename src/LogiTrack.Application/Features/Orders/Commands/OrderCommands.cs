namespace LogiTrack.Application.Features.Orders.Commands;
using LogiTrack.Application.Behaviors;
using LogiTrack.Application.Contracts;
using LogiTrack.Domain.Common;
using LogiTrack.Domain.Orders;
using LogiTrack.SharedKernel.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;

public sealed record OrderItemRequest(Guid ProductId, decimal Quantity);
public sealed record AddressRequest(string Street, string City, string State, string PostalCode, string CountryCode);
public sealed record CreateOrderCommand(Guid CustomerId, List<OrderItemRequest> Items, AddressRequest? ShippingAddress, string? Notes, string? IdempotencyKey) : IRequest<CreateOrderResult>, IIdempotentCommand, ITransactional;
public sealed record CreateOrderResult(Guid OrderId, string OrderNumber, decimal TotalAmount, string Currency, string Status);
public sealed record ConfirmOrderCommand(Guid OrderId) : IRequest<ConfirmOrderResult>, ITransactional;
public sealed record ConfirmOrderResult(Guid OrderId, string OrderNumber, string Status);
public sealed record CancelOrderCommand(Guid OrderId, string Reason) : IRequest<CancelOrderResult>, ITransactional;
public sealed record CancelOrderResult(Guid OrderId, string Status);
public sealed record UpdateOrderStatusCommand(Guid OrderId, string Status) : IRequest, ITransactional;

public sealed class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, CreateOrderResult>
{
    private readonly IOrderRepository _orders;
    private readonly ICustomerRepository _customers;
    private readonly IProductRepository _products;
    private readonly IOrderNumberGenerator _gen;
    private readonly ICurrentTenant _tenant;
    private readonly ILogger<CreateOrderCommandHandler> _logger;
    public CreateOrderCommandHandler(IOrderRepository o, ICustomerRepository c, IProductRepository p, IOrderNumberGenerator g, ICurrentTenant t, ILogger<CreateOrderCommandHandler> l)
    { _orders = o; _customers = c; _products = p; _gen = g; _tenant = t; _logger = l; }

    public async Task<CreateOrderResult> Handle(CreateOrderCommand request, CancellationToken ct)
    {
        var tenantId = _tenant.TenantId ?? throw new ForbiddenException("Auth.NoTenant", "No tenant context.");
        var customer = await _customers.GetByIdAsync(request.CustomerId, ct) ?? throw new NotFoundException("Customer", request.CustomerId);
        if (customer.TenantId != tenantId) throw new ForbiddenException();
        if (!customer.IsActive) throw new DomainException("Customer.Inactive", "Inactive customer.");
        var productIds = request.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _products.GetByIdsAsync(productIds, tenantId, ct);
        foreach (var item in request.Items)
        {
            if (!products.TryGetValue(item.ProductId, out var p)) throw new NotFoundException("Product", item.ProductId);
            if (!p.IsActive) throw new DomainException("Product.Inactive", $"Product '{p.SKU}' not available.");
        }
        Address? addr = request.ShippingAddress is null ? null : new Address(request.ShippingAddress.Street, request.ShippingAddress.City, request.ShippingAddress.State, request.ShippingAddress.PostalCode, request.ShippingAddress.CountryCode);
        var orderNumber = await _gen.GenerateAsync(tenantId, ct);
        var order = Order.Create(tenantId, orderNumber, request.CustomerId, addr, request.Notes, request.IdempotencyKey);
        foreach (var item in request.Items) { var p = products[item.ProductId]; order.AddItem(p.Id, p.SKU, p.Name, item.Quantity, p.UnitPrice); }
        order.Submit();
        await _orders.AddAsync(order, ct);
        await _orders.SaveChangesAsync(ct);
        return new CreateOrderResult(order.Id, order.OrderNumber, order.TotalAmount.Amount, order.TotalAmount.Currency, order.Status.ToString());
    }
}

public sealed class ConfirmOrderCommandHandler : IRequestHandler<ConfirmOrderCommand, ConfirmOrderResult>
{
    private readonly IOrderRepository _orders;
    private readonly IStockRepository _stock;
    private readonly ICurrentTenant _tenant;
    public ConfirmOrderCommandHandler(IOrderRepository o, IStockRepository s, ICurrentTenant t) { _orders = o; _stock = s; _tenant = t; }
    public async Task<ConfirmOrderResult> Handle(ConfirmOrderCommand request, CancellationToken ct)
    {
        var tenantId = _tenant.TenantId!.Value;
        var order = await _orders.GetByIdWithItemsAsync(request.OrderId, ct) ?? throw new NotFoundException("Order", request.OrderId);
        if (order.TenantId != tenantId) throw new ForbiddenException();
        var productIds = order.Items.Select(i => i.ProductId).ToList();
        var stockItems = await _stock.GetByProductIdsAsync(productIds, tenantId, ct);
        var insufficient = new List<string>();
        foreach (var item in order.Items)
        {
            var s = stockItems.FirstOrDefault(s => s.ProductId == item.ProductId);
            if (s is null || s.AvailableQuantity < item.Quantity) insufficient.Add($"{item.ProductSKU}: requested {item.Quantity}, available {s?.AvailableQuantity ?? 0}");
        }
        if (insufficient.Count > 0) throw new DomainException("Stock.InsufficientForOrder", $"Insufficient stock for: {string.Join("; ", insufficient)}");
        foreach (var item in order.Items) { var s = stockItems.First(s => s.ProductId == item.ProductId); s.Reserve(order.Id, item.Quantity); _stock.Update(s); }
        order.Confirm();
        _orders.Update(order);
        await _orders.SaveChangesAsync(ct);
        return new ConfirmOrderResult(order.Id, order.OrderNumber, order.Status.ToString());
    }
}

public sealed class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand, CancelOrderResult>
{
    private readonly IOrderRepository _orders;
    private readonly IStockRepository _stock;
    private readonly ICurrentTenant _tenant;
    public CancelOrderCommandHandler(IOrderRepository o, IStockRepository s, ICurrentTenant t) { _orders = o; _stock = s; _tenant = t; }
    public async Task<CancelOrderResult> Handle(CancelOrderCommand request, CancellationToken ct)
    {
        var tenantId = _tenant.TenantId!.Value;
        var order = await _orders.GetByIdWithItemsAsync(request.OrderId, ct) ?? throw new NotFoundException("Order", request.OrderId);
        if (order.TenantId != tenantId) throw new ForbiddenException();
        var wasConfirmed = order.Status >= OrderStatus.Confirmed;
        order.Cancel(request.Reason);
        if (wasConfirmed)
        {
            var productIds = order.Items.Select(i => i.ProductId).ToList();
            var stockItems = await _stock.GetByProductIdsAsync(productIds, tenantId, ct);
            foreach (var item in order.Items) { var s = stockItems.FirstOrDefault(s => s.ProductId == item.ProductId); if (s is not null) { s.Release(order.Id); _stock.Update(s); } }
        }
        _orders.Update(order);
        await _orders.SaveChangesAsync(ct);
        return new CancelOrderResult(order.Id, order.Status.ToString());
    }
}

public sealed class UpdateOrderStatusCommandHandler : IRequestHandler<UpdateOrderStatusCommand>
{
    private readonly IOrderRepository _orders;
    private readonly ICurrentTenant _tenant;
    public UpdateOrderStatusCommandHandler(IOrderRepository o, ICurrentTenant t) { _orders = o; _tenant = t; }
    public async Task Handle(UpdateOrderStatusCommand request, CancellationToken ct)
    {
        var order = await _orders.GetByIdAsync(request.OrderId, ct) ?? throw new NotFoundException("Order", request.OrderId);
        if (order.TenantId != _tenant.TenantId) throw new ForbiddenException();
        if (!Enum.TryParse<OrderStatus>(request.Status, true, out var s)) throw new DomainException("Order.InvalidStatus", $"Unknown: {request.Status}");
        switch (s)
        {
            case OrderStatus.InProgress: order.StartProcessing(); break;
            case OrderStatus.Ready: order.MarkReady(); break;
            case OrderStatus.Dispatched: order.Dispatch(); break;
            case OrderStatus.InTransit: order.StartTransit(); break;
            case OrderStatus.Delivered: order.Deliver(); break;
            default: throw new DomainException("Order.InvalidTransition", $"Cannot transition to {s} here.");
        }
        _orders.Update(order);
        await _orders.SaveChangesAsync(ct);
    }
}
