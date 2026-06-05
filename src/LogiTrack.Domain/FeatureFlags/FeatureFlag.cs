namespace LogiTrack.Domain.FeatureFlags;
using LogiTrack.SharedKernel.Base;
public sealed class FeatureFlag : BaseEntity {
    public string Name{get;private set;}=string.Empty;
    public string Description{get;private set;}=string.Empty;
    public bool IsEnabled{get;private set;}
    public Guid? TenantId{get;private set;}
    private FeatureFlag(){}
    public static FeatureFlag CreateGlobal(string n,string d,bool e=false)=>new(){Id=Guid.NewGuid(),Name=n,Description=d,IsEnabled=e};
    public static FeatureFlag CreateForTenant(Guid tid,string n,bool e=true)=>new(){Id=Guid.NewGuid(),TenantId=tid,Name=n,IsEnabled=e};
    public void Enable()=>IsEnabled=true;
    public void Disable()=>IsEnabled=false;
    public static class Names{
        public const string BetaReports="beta-reports";
        public const string WebhooksV2="webhooks-v2";
        public const string BulkOperations="bulk-operations";
        public const string AdvancedInventory="advanced-inventory";
    }
}