namespace LogiTrack.Domain.Inventory.Events;
using LogiTrack.Domain.Common;

public sealed record StockReservedEvent(Guid StockItemId, Guid TenantId, Guid ProductId, Guid OrderId, decimal Quantity) : DomainEvent;
public sealed record StockReleasedEvent(Guid StockItemId, Guid TenantId, Guid ProductId, Guid OrderId, decimal Quantity) : DomainEvent;
public sealed record StockAdjustedEvent(Guid StockItemId, Guid TenantId, Guid ProductId, decimal Delta, string Reason, decimal NewQuantity) : DomainEvent;
public sealed record StockBreakAlertEvent(Guid StockItemId, Guid TenantId, Guid ProductId, decimal CurrentAvailable, decimal MinimumLevel) : DomainEvent;
