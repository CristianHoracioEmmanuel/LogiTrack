namespace LogiTrack.Domain.Inventory;
using LogiTrack.Domain.Common;
using LogiTrack.SharedKernel.Base;
using LogiTrack.SharedKernel.Exceptions;
public sealed class Product : AuditableEntity, ITenantScoped {
    public Guid TenantId{get;private set;}
    public string SKU{get;private set;}=string.Empty;
    public string Name{get;private set;}=string.Empty;
    public string? Description{get;private set;}
    public string? Category{get;private set;}
    public string Unit{get;private set;}="EA";
    public Money UnitPrice{get;private set;}=Money.Zero;
    public decimal Weight{get;private set;}
    public bool IsActive{get;private set;}
    public bool TrackInventory{get;private set;}=true;
    private Product(){}
    public static Product Create(Guid tenantId,string sku,string name,Money unitPrice,string unit="EA"){
        if(string.IsNullOrWhiteSpace(sku))throw new ArgumentException("SKU required.",nameof(sku));
        if(string.IsNullOrWhiteSpace(name))throw new ArgumentException("Name required.",nameof(name));
        return new Product{Id=Guid.NewGuid(),TenantId=tenantId,SKU=sku.Trim().ToUpperInvariant(),Name=name.Trim(),UnitPrice=unitPrice,Unit=unit,IsActive=true};
    }
    public void UpdatePrice(Money p){if(p.IsZero())throw new DomainException("Product.InvalidPrice","Price cannot be zero.");UnitPrice=p;}
    public void Deactivate()=>IsActive=false;
}