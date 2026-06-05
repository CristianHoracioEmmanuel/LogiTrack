namespace LogiTrack.Domain.Identity;
using LogiTrack.SharedKernel.Base;
public sealed class Permission : BaseEntity {
    public string Code{get;private set;}=string.Empty;
    public string Description{get;private set;}=string.Empty;
    public string Module{get;private set;}=string.Empty;
    private Permission(){}
    public static Permission Create(string code,string description,string module)=>new(){Id=Guid.NewGuid(),Code=code,Description=description,Module=module};
    public static class Codes{
        public const string OrdersRead="orders:read";public const string OrdersWrite="orders:write";public const string OrdersCancel="orders:cancel";
        public const string InventoryRead="inventory:read";public const string InventoryAdjust="inventory:adjust";
        public const string CustomersRead="customers:read";public const string CustomersWrite="customers:write";
        public const string BillingRead="billing:read";public const string BillingWrite="billing:write";public const string BillingVoid="billing:void";
        public const string ShipmentsRead="shipments:read";public const string ShipmentsWrite="shipments:write";
        public const string UsersRead="users:read";public const string UsersWrite="users:write";public const string ReportsView="reports:view";
    }
}