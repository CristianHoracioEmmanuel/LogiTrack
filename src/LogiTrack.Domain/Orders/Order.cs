namespace LogiTrack.Domain.Orders;
using LogiTrack.Domain.Common;
using LogiTrack.Domain.Orders.Events;
using LogiTrack.SharedKernel.Base;
using LogiTrack.SharedKernel.Exceptions;
public sealed class Order : AggregateRoot, ITenantScoped {
    private static readonly Dictionary<OrderStatus,HashSet<OrderStatus>> Trans=new(){
        [OrderStatus.Draft]=[OrderStatus.Pending,OrderStatus.Cancelled],
        [OrderStatus.Pending]=[OrderStatus.Confirmed,OrderStatus.Cancelled],
        [OrderStatus.Confirmed]=[OrderStatus.InProgress,OrderStatus.Cancelled],
        [OrderStatus.InProgress]=[OrderStatus.Ready,OrderStatus.Cancelled],
        [OrderStatus.Ready]=[OrderStatus.Dispatched,OrderStatus.Cancelled],
        [OrderStatus.Dispatched]=[OrderStatus.InTransit],
        [OrderStatus.InTransit]=[OrderStatus.Delivered],
        [OrderStatus.Delivered]=[],[OrderStatus.Cancelled]=[]};
    private readonly List<OrderItem> _items=[];
    public Guid TenantId{get;private set;}
    public string OrderNumber{get;private set;}=string.Empty;
    public Guid CustomerId{get;private set;}
    public OrderStatus Status{get;private set;}
    public Address? ShippingAddress{get;private set;}
    public string? Notes{get;private set;}
    public DateTime? ConfirmedAt{get;private set;}
    public DateTime? DispatchedAt{get;private set;}
    public DateTime? DeliveredAt{get;private set;}
    public DateTime? CancelledAt{get;private set;}
    public string? CancellationReason{get;private set;}
    public string? IdempotencyKey{get;private set;}
    public IReadOnlyList<OrderItem> Items=>_items.AsReadOnly();
    public Money TotalAmount=>_items.Aggregate(Money.Zero,(s,i)=>s.Add(i.TotalPrice));
    private Order(){}
    public static Order Create(Guid tenantId,string orderNumber,Guid customerId,Address? addr=null,string? notes=null,string? idempKey=null){
        if(tenantId==Guid.Empty)throw new ArgumentException("TenantId required.",nameof(tenantId));
        if(string.IsNullOrWhiteSpace(orderNumber))throw new ArgumentException("OrderNumber required.",nameof(orderNumber));
        if(customerId==Guid.Empty)throw new ArgumentException("CustomerId required.",nameof(customerId));
        var o=new Order{Id=Guid.NewGuid(),TenantId=tenantId,OrderNumber=orderNumber,CustomerId=customerId,
            Status=OrderStatus.Draft,ShippingAddress=addr,Notes=notes?.Trim(),IdempotencyKey=idempKey};
        o.RaiseDomainEvent(new OrderCreatedEvent(o.Id,o.TenantId,o.OrderNumber,o.CustomerId));
        return o;
    }
    public void AddItem(Guid productId,string sku,string name,decimal qty,Money price){
        EnsureEditable();
        if(_items.Any(i=>i.ProductId==productId))throw new DomainException("Order.DuplicateProduct",$"Product {sku} already in order.");
        if(qty<=0)throw new DomainException("Order.InvalidQuantity","Quantity must be positive.");
        _items.Add(OrderItem.Create(Id,productId,sku,name,qty,price));
    }
    public void RemoveItem(Guid productId){
        EnsureEditable();
        var i=_items.FirstOrDefault(i=>i.ProductId==productId)??throw new NotFoundException("OrderItem",productId);
        _items.Remove(i);
    }
    public void Submit(){
        EnsureTransition(OrderStatus.Pending);
        if(!_items.Any())throw new DomainException("Order.Empty","Cannot submit empty order.");
        Status=OrderStatus.Pending;
    }
    public void Confirm(){
        EnsureTransition(OrderStatus.Confirmed);
        ConfirmedAt=DateTime.UtcNow;Status=OrderStatus.Confirmed;
        RaiseDomainEvent(new OrderConfirmedEvent(Id,TenantId,OrderNumber,CustomerId));
    }
    public void StartProcessing(){EnsureTransition(OrderStatus.InProgress);Status=OrderStatus.InProgress;}
    public void MarkReady(){EnsureTransition(OrderStatus.Ready);Status=OrderStatus.Ready;}
    public void Dispatch(){
        EnsureTransition(OrderStatus.Dispatched);DispatchedAt=DateTime.UtcNow;Status=OrderStatus.Dispatched;
        RaiseDomainEvent(new OrderDispatchedEvent(Id,TenantId,OrderNumber));
    }
    public void StartTransit(){EnsureTransition(OrderStatus.InTransit);Status=OrderStatus.InTransit;}
    public void Deliver(){
        EnsureTransition(OrderStatus.Delivered);DeliveredAt=DateTime.UtcNow;Status=OrderStatus.Delivered;
        RaiseDomainEvent(new OrderDeliveredEvent(Id,TenantId,OrderNumber,CustomerId,TotalAmount));
    }
    public void Cancel(string reason){
        if(string.IsNullOrWhiteSpace(reason))throw new ArgumentException("Reason required.",nameof(reason));
        EnsureTransition(OrderStatus.Cancelled);
        CancelledAt=DateTime.UtcNow;CancellationReason=reason.Trim();
        var wasConfirmed=Status>=OrderStatus.Confirmed;
        Status=OrderStatus.Cancelled;
        RaiseDomainEvent(new OrderCancelledEvent(Id,TenantId,OrderNumber,wasConfirmed,reason));
    }
    private void EnsureTransition(OrderStatus target){
        if(!Trans.TryGetValue(Status,out var valid)||!valid.Contains(target))
            throw new DomainException("Order.InvalidTransition",$"Cannot transition from {Status} to {target}.");
    }
    private void EnsureEditable(){
        if(Status!=OrderStatus.Draft)throw new DomainException("Order.NotEditable",$"Order not editable in status {Status}.");
    }
}