namespace LogiTrack.Domain.Billing;
using LogiTrack.Domain.Billing.Events;
using LogiTrack.Domain.Common;
using LogiTrack.SharedKernel.Base;
using LogiTrack.SharedKernel.Exceptions;

public sealed class Invoice : AggregateRoot, ITenantScoped
{
    private readonly List<InvoiceItem> _items = [];
    public Guid TenantId { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid CustomerId { get; private set; }
    public string InvoiceNumber { get; private set; } = string.Empty;
    public InvoiceStatus Status { get; private set; }
    public DateTime IssuedAt { get; private set; }
    public DateTime DueDate { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public string Currency { get; private set; } = "USD";
    public decimal TaxRate { get; private set; }
    public string? Notes { get; private set; }
    public IReadOnlyList<InvoiceItem> Items => _items.AsReadOnly();
    public Money Subtotal => _items.Aggregate(Money.Zero, (s, i) => s.Add(i.TotalPrice));
    public Money TaxAmount => Subtotal.Multiply(TaxRate);
    public Money TotalAmount => Subtotal.Add(TaxAmount);

    private Invoice() { }

    public static Invoice Create(Guid tenantId, Guid orderId, Guid customerId, string invoiceNumber, DateTime dueDate, decimal taxRate = 0m, string currency = "USD")
    {
        if (taxRate < 0 || taxRate > 1) throw new ArgumentException("Tax rate must be between 0 and 1.", nameof(taxRate));
        return new Invoice { Id = Guid.NewGuid(), TenantId = tenantId, OrderId = orderId, CustomerId = customerId,
            InvoiceNumber = invoiceNumber, Status = InvoiceStatus.Draft, IssuedAt = DateTime.UtcNow, DueDate = dueDate, TaxRate = taxRate, Currency = currency };
    }

    public void AddItem(Guid? productId, string description, decimal quantity, Money unitPrice)
    {
        EnsureModifiable(); _items.Add(InvoiceItem.Create(Id, productId, description, quantity, unitPrice));
    }

    public void Issue()
    {
        EnsureModifiable();
        if (!_items.Any()) throw new DomainException("Invoice.Empty", "Cannot issue an invoice with no items.");
        Status = InvoiceStatus.Issued;
        RaiseDomainEvent(new InvoiceGeneratedEvent(Id, TenantId, OrderId, CustomerId, InvoiceNumber, TotalAmount));
    }

    public void MarkAsPaid(DateTime? paidAt = null)
    {
        if (Status != InvoiceStatus.Issued && Status != InvoiceStatus.Overdue)
            throw new DomainException("Invoice.CannotPay", $"Cannot mark invoice as paid in status {Status}.");
        Status = InvoiceStatus.Paid; PaidAt = paidAt ?? DateTime.UtcNow;
        RaiseDomainEvent(new InvoicePaidEvent(Id, TenantId, InvoiceNumber, TotalAmount));
    }

    public void MarkAsOverdue()
    {
        if (Status != InvoiceStatus.Issued) throw new DomainException("Invoice.CannotMarkOverdue", "Only issued invoices can be marked as overdue.");
        Status = InvoiceStatus.Overdue;
    }

    public void Void(string reason)
    {
        if (Status == InvoiceStatus.Paid) throw new DomainException("Invoice.CannotVoidPaid", "Cannot void a paid invoice.");
        if (Status == InvoiceStatus.Void) throw new DomainException("Invoice.AlreadyVoid", "Invoice is already void.");
        Status = InvoiceStatus.Void; Notes = $"VOID: {reason}";
        RaiseDomainEvent(new InvoiceVoidedEvent(Id, TenantId, InvoiceNumber));
    }

    private void EnsureModifiable()
    {
        if (Status != InvoiceStatus.Draft) throw new DomainException("Invoice.NotModifiable", $"Invoice cannot be modified in status {Status}.");
    }
}
