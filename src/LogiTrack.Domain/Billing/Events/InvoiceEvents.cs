namespace LogiTrack.Domain.Billing.Events;
using LogiTrack.Domain.Common;

public sealed record InvoiceGeneratedEvent(Guid InvoiceId, Guid TenantId, Guid OrderId, Guid CustomerId, string InvoiceNumber, Money TotalAmount) : DomainEvent;
public sealed record InvoicePaidEvent(Guid InvoiceId, Guid TenantId, string InvoiceNumber, Money Amount) : DomainEvent;
public sealed record InvoiceVoidedEvent(Guid InvoiceId, Guid TenantId, string InvoiceNumber) : DomainEvent;
