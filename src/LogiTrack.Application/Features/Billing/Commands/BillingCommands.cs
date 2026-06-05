namespace LogiTrack.Application.Features.Billing.Commands;
using LogiTrack.Application.Behaviors;
using LogiTrack.Application.Contracts;
using LogiTrack.Domain.Billing;
using LogiTrack.SharedKernel.Exceptions;
using MediatR;

public sealed record GenerateInvoiceCommand(Guid OrderId, Guid TenantId, DateTime DueDate, decimal TaxRate = 0m) : IRequest<GenerateInvoiceResult>, ITransactional;
public sealed record GenerateInvoiceResult(Guid InvoiceId, string InvoiceNumber, decimal TotalAmount);
public sealed record MarkInvoicePaidCommand(Guid InvoiceId) : IRequest, ITransactional;

public sealed class GenerateInvoiceCommandHandler : IRequestHandler<GenerateInvoiceCommand, GenerateInvoiceResult>
{
    private readonly IOrderRepository _orders;
    private readonly IInvoiceRepository _invoices;
    private readonly IInvoiceNumberGenerator _gen;
    public GenerateInvoiceCommandHandler(IOrderRepository o, IInvoiceRepository i, IInvoiceNumberGenerator g) { _orders = o; _invoices = i; _gen = g; }
    public async Task<GenerateInvoiceResult> Handle(GenerateInvoiceCommand request, CancellationToken ct)
    {
        var order = await _orders.GetByIdWithItemsAsync(request.OrderId, ct) ?? throw new NotFoundException("Order", request.OrderId);
        var existing = await _invoices.GetByOrderIdAsync(request.OrderId, ct);
        if (existing is not null) return new GenerateInvoiceResult(existing.Id, existing.InvoiceNumber, existing.TotalAmount.Amount);
        var number = await _gen.GenerateAsync(request.TenantId, ct);
        var invoice = Invoice.Create(request.TenantId, order.Id, order.CustomerId, number, request.DueDate, request.TaxRate, order.TotalAmount.Currency);
        foreach (var item in order.Items) invoice.AddItem(item.ProductId, item.ProductName, item.Quantity, item.UnitPrice);
        invoice.Issue();
        await _invoices.AddAsync(invoice, ct);
        await _invoices.SaveChangesAsync(ct);
        return new GenerateInvoiceResult(invoice.Id, invoice.InvoiceNumber, invoice.TotalAmount.Amount);
    }
}

public sealed class MarkInvoicePaidCommandHandler : IRequestHandler<MarkInvoicePaidCommand>
{
    private readonly IInvoiceRepository _invoices;
    private readonly ICurrentTenant _tenant;
    public MarkInvoicePaidCommandHandler(IInvoiceRepository i, ICurrentTenant t) { _invoices = i; _tenant = t; }
    public async Task Handle(MarkInvoicePaidCommand request, CancellationToken ct)
    {
        var invoice = await _invoices.GetByIdAsync(request.InvoiceId, ct) ?? throw new NotFoundException("Invoice", request.InvoiceId);
        if (invoice.TenantId != _tenant.TenantId) throw new ForbiddenException();
        invoice.MarkAsPaid();
        await _invoices.SaveChangesAsync(ct);
    }
}
