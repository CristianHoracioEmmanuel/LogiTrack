namespace LogiTrack.Domain.Inventory;
using LogiTrack.Domain.Inventory.Events;
using LogiTrack.SharedKernel.Base;
using LogiTrack.SharedKernel.Exceptions;
public sealed class StockItem : AggregateRoot, ITenantScoped {
    private readonly List<StockReservation> _reservations=[];
    public Guid TenantId{get;private set;}
    public Guid ProductId{get;private set;}
    public Guid WarehouseId{get;private set;}
    public decimal PhysicalQuantity{get;private set;}
    public decimal ReservedQuantity{get;private set;}
    public decimal MinimumStockLevel{get;private set;}
    public string Location{get;private set;}=string.Empty;
    public decimal AvailableQuantity=>PhysicalQuantity-ReservedQuantity;
    public IReadOnlyList<StockReservation> Reservations=>_reservations.AsReadOnly();
    private StockItem(){}
    public static StockItem Create(Guid tenantId,Guid productId,Guid warehouseId,decimal init=0,decimal min=0){
        if(init<0)throw new ArgumentException("Negative initial quantity.",nameof(init));
        return new StockItem{Id=Guid.NewGuid(),TenantId=tenantId,ProductId=productId,WarehouseId=warehouseId,PhysicalQuantity=init,MinimumStockLevel=min};
    }
    public void Adjust(decimal qty,string reason){
        if(string.IsNullOrWhiteSpace(reason))throw new ArgumentException("Reason required.",nameof(reason));
        var nq=PhysicalQuantity+qty;
        if(nq<0)throw new DomainException("Stock.NegativePhysical","Adjustment would result in negative physical stock.");
        if(nq-ReservedQuantity<0)throw new DomainException("Stock.InsufficientForReservations","Adjustment would make available stock negative.");
        PhysicalQuantity=nq;
        RaiseDomainEvent(new StockAdjustedEvent(Id,TenantId,ProductId,qty,reason,PhysicalQuantity));
        CheckAlert();
    }
    public void Reserve(Guid orderId,decimal qty){
        if(qty<=0)throw new ArgumentException("Quantity must be positive.",nameof(qty));
        if(AvailableQuantity<qty)throw new DomainException("Stock.Insufficient",$"Insufficient available stock. Available: {AvailableQuantity}, Requested: {qty}.");
        if(_reservations.Any(r=>r.OrderId==orderId&&!r.IsReleased))throw new DomainException("Stock.AlreadyReserved",$"Stock already reserved for order {orderId}.");
        var r=StockReservation.Create(Id,orderId,qty);_reservations.Add(r);ReservedQuantity+=qty;
        RaiseDomainEvent(new StockReservedEvent(Id,TenantId,ProductId,orderId,qty));
        CheckAlert();
    }
    public void Release(Guid orderId){
        var r=_reservations.FirstOrDefault(r=>r.OrderId==orderId&&!r.IsReleased)
            ??throw new DomainException("Stock.ReservationNotFound",$"No active reservation for order {orderId}.");
        r.Release();ReservedQuantity-=r.Quantity;if(ReservedQuantity<0)ReservedQuantity=0;
        RaiseDomainEvent(new StockReleasedEvent(Id,TenantId,ProductId,orderId,r.Quantity));
    }
    public void SetMinimumLevel(decimal l){if(l<0)throw new ArgumentException("Cannot be negative.",nameof(l));MinimumStockLevel=l;}
    private void CheckAlert(){if(MinimumStockLevel>0&&AvailableQuantity<=MinimumStockLevel)RaiseDomainEvent(new StockBreakAlertEvent(Id,TenantId,ProductId,AvailableQuantity,MinimumStockLevel));}
}