namespace LogiTrack.Domain.Orders;
using LogiTrack.Domain.Common;
using LogiTrack.SharedKernel.Base;
public sealed class OrderItem : BaseEntity {
    public Guid OrderId{get;private set;}
    public Guid ProductId{get;private set;}
    public string ProductSKU{get;private set;}=string.Empty;
    public string ProductName{get;private set;}=string.Empty;
    public decimal Quantity{get;private set;}
    public Money UnitPrice{get;private set;}=Money.Zero;
    public Money TotalPrice=>UnitPrice.Multiply(Quantity);
    private OrderItem(){}
    internal static OrderItem Create(Guid orderId,Guid productId,string sku,string name,decimal qty,Money price){
        if(qty<=0)throw new ArgumentException("Quantity must be positive.",nameof(qty));
        return new OrderItem{Id=Guid.NewGuid(),OrderId=orderId,ProductId=productId,ProductSKU=sku,ProductName=name,Quantity=qty,UnitPrice=price};
    }
}