namespace LogiTrack.Application.Features.Orders.EventHandlers;
using LogiTrack.Application.Contracts;
using LogiTrack.Application.Features.Billing.Commands;
using LogiTrack.Application.Features.Webhooks;
using LogiTrack.Domain.Orders.Events;
using LogiTrack.Domain.Shipments;
using MediatR;
using Microsoft.Extensions.Logging;

public sealed class OrderConfirmedHandler : INotificationHandler<OrderConfirmedEvent>
{
    private readonly IEmailService _email;
    private readonly IWebhookPublisher _webhooks;
    public OrderConfirmedHandler(IEmailService email, IWebhookPublisher webhooks) { _email = email; _webhooks = webhooks; }
    public async Task Handle(OrderConfirmedEvent n, CancellationToken ct)
    {
        await _email.SendAsync(new EmailMessage("ops@logitrack.io", $"Order {n.OrderNumber} Confirmed", $"<p>Order {n.OrderNumber} confirmed.</p>"), ct);
        await _webhooks.PublishAsync(n.TenantId, WebhookEventTypes.OrderConfirmed, new { n.OrderId, n.OrderNumber, n.CustomerId }, ct);
    }
}

public sealed class OrderDeliveredHandler : INotificationHandler<OrderDeliveredEvent>
{
    private readonly IMediator _mediator;
    private readonly IWebhookPublisher _webhooks;
    public OrderDeliveredHandler(IMediator m, IWebhookPublisher w) { _mediator = m; _webhooks = w; }
    public async Task Handle(OrderDeliveredEvent n, CancellationToken ct)
    {
        await _mediator.Send(new GenerateInvoiceCommand(n.OrderId, n.TenantId, DateTime.UtcNow.AddDays(30)), ct);
        await _webhooks.PublishAsync(n.TenantId, WebhookEventTypes.OrderDelivered, new { n.OrderId, n.OrderNumber, n.CustomerId, Amount = n.TotalAmount.Amount }, ct);
    }
}

public sealed class OrderDispatchedHandler : INotificationHandler<OrderDispatchedEvent>
{
    private readonly IShipmentRepository _shipments;
    private readonly ILogger<OrderDispatchedHandler> _logger;
    public OrderDispatchedHandler(IShipmentRepository s, ILogger<OrderDispatchedHandler> l) { _shipments = s; _logger = l; }
    public async Task Handle(OrderDispatchedEvent n, CancellationToken ct)
    {
        var existing = await _shipments.GetByOrderIdAsync(n.OrderId, ct);
        if (existing is not null) return;
        var shipment = Shipment.Create(n.TenantId, n.OrderId, $"PENDING-{n.OrderId.ToString()[..8].ToUpperInvariant()}", "TBD", null);
        await _shipments.AddAsync(shipment, ct);
        await _shipments.SaveChangesAsync(ct);
        _logger.LogInformation("Shipment auto-created for order {OrderNumber}", n.OrderNumber);
    }
}
