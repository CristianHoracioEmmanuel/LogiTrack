namespace LogiTrack.Domain.Inventory;
using LogiTrack.SharedKernel.Base;
public sealed class StockReservation : BaseEntity {
    public Guid StockItemId{get;private set;}
    public Guid OrderId{get;private set;}
    public decimal Quantity{get;private set;}
    public DateTime ReservedAt{get;private set;}
    public DateTime? ReleasedAt{get;private set;}
    public bool IsReleased{get;private set;}
    private StockReservation(){}
    internal static StockReservation Create(Guid sid,Guid oid,decimal qty)=>
        new(){Id=Guid.NewGuid(),StockItemId=sid,OrderId=oid,Quantity=qty,ReservedAt=DateTime.UtcNow};
    internal void Release(){IsReleased=true;ReleasedAt=DateTime.UtcNow;}
}