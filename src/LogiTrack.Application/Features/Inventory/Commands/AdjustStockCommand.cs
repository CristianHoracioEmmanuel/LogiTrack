namespace LogiTrack.Application.Features.Inventory.Commands;
using LogiTrack.Application.Behaviors;
using LogiTrack.Application.Contracts;
using LogiTrack.Domain.Inventory;
using MediatR;

public sealed record AdjustStockCommand(Guid ProductId, Guid WarehouseId, decimal Quantity, string Reason) : IRequest<AdjustStockResult>, ITransactional, IRetryOnConcurrency;
public sealed record AdjustStockResult(Guid StockItemId, decimal PhysicalQuantity, decimal ReservedQuantity, decimal AvailableQuantity);

public sealed class AdjustStockCommandHandler : IRequestHandler<AdjustStockCommand, AdjustStockResult>
{
    private readonly IStockItemRepository _stock;
    private readonly ICurrentTenant _tenant;
    public AdjustStockCommandHandler(IStockItemRepository s, ICurrentTenant t) { _stock = s; _tenant = t; }
    public async Task<AdjustStockResult> Handle(AdjustStockCommand request, CancellationToken ct)
    {
        var tenantId = _tenant.TenantId!.Value;
        var item = await _stock.GetByProductAndWarehouseAsync(request.ProductId, request.WarehouseId, tenantId, ct);
        if (item is null) { item = StockItem.Create(tenantId, request.ProductId, request.WarehouseId); await _stock.AddAsync(item, ct); }
        item.Adjust(request.Quantity, request.Reason);
        _stock.Update(item);
        await _stock.SaveChangesAsync(ct);
        return new AdjustStockResult(item.Id, item.PhysicalQuantity, item.ReservedQuantity, item.AvailableQuantity);
    }
}
