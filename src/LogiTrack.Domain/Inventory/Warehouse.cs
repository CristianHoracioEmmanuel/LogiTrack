namespace LogiTrack.Domain.Inventory;
using LogiTrack.Domain.Common;
using LogiTrack.SharedKernel.Base;
public sealed class Warehouse : AuditableEntity, ITenantScoped {
    public Guid TenantId{get;private set;}
    public string Code{get;private set;}=string.Empty;
    public string Name{get;private set;}=string.Empty;
    public Address? Address{get;private set;}
    public bool IsActive{get;private set;}
    private Warehouse(){}
    public static Warehouse Create(Guid tenantId,string code,string name)=>
        new(){Id=Guid.NewGuid(),TenantId=tenantId,Code=code.Trim().ToUpperInvariant(),Name=name.Trim(),IsActive=true};
}