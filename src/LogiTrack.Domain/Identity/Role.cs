namespace LogiTrack.Domain.Identity;
using LogiTrack.SharedKernel.Base;
public sealed class Role : BaseEntity {
    private readonly List<Permission> _permissions=[];
    public string Name{get;private set;}=string.Empty;
    public string Description{get;private set;}=string.Empty;
    public bool IsSystem{get;private set;}
    public Guid? TenantId{get;private set;}
    public IReadOnlyList<Permission> Permissions=>_permissions.AsReadOnly();
    private Role(){}
    public static class SystemRoles{
        public const string PlatformAdmin="PlatformAdmin";
        public const string TenantAdmin="TenantAdmin";
        public const string OperationsManager="OperationsManager";
        public const string WarehouseStaff="WarehouseStaff";
        public const string BillingManager="BillingManager";
    }
    public static Role CreateSystemRole(string n,string d)=>new(){Id=Guid.NewGuid(),Name=n,Description=d,IsSystem=true};
    public static Role CreateTenantRole(Guid tid,string n,string d)=>new(){Id=Guid.NewGuid(),TenantId=tid,Name=n,Description=d};
    public void AddPermission(Permission p){if(!_permissions.Any(x=>x.Code==p.Code))_permissions.Add(p);}
    public void RemovePermission(string code)=>_permissions.RemoveAll(p=>p.Code==code);
}