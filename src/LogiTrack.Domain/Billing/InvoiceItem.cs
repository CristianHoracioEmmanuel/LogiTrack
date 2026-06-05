namespace LogiTrack.Domain.Billing;
using LogiTrack.Domain.Common;
using LogiTrack.SharedKernel.Base;

public sealed class InvoiceItem : BaseEntity
{
    public Guid InvoiceId { get; private set; }
    public Guid? ProductId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal Quantity { get; private set; }
    public Money UnitPrice { get; private set; } = Money.Zero;
    public Money TotalPrice => UnitPrice.Multiply(Quantity);
    private InvoiceItem() { }
    internal static InvoiceItem Create(Guid invoiceId, Guid? productId, string description, decimal quantity, Money unitPrice) =>
        new() { Id = Guid.NewGuid(), InvoiceId = invoiceId, ProductId = productId, Description = description.Trim(), Quantity = quantity, UnitPrice = unitPrice };
}
