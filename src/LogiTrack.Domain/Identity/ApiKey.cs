namespace LogiTrack.Domain.Identity;
using LogiTrack.SharedKernel.Base;
public sealed class ApiKey : AuditableEntity, ITenantScoped {
    private readonly List<string> _scopes=[];
    public Guid TenantId{get;private set;}
    public Guid CreatedByUserId{get;private set;}
    public string Name{get;private set;}=string.Empty;
    public string KeyPrefix{get;private set;}=string.Empty;
    public string KeyHash{get;private set;}=string.Empty;
    public bool IsActive{get;private set;}
    public DateTime? ExpiresAt{get;private set;}
    public DateTime? LastUsedAt{get;private set;}
    public IReadOnlyList<string> Scopes=>_scopes.AsReadOnly();
    private ApiKey(){}
    public static (ApiKey Entity,string RawKey) Create(Guid tenantId,Guid createdBy,string name,IEnumerable<string> scopes,DateTime? expiresAt=null){
        if(string.IsNullOrWhiteSpace(name))throw new ArgumentException("Name required.",nameof(name));
        var rb=System.Security.Cryptography.RandomNumberGenerator.GetBytes(30);
        var rp=Convert.ToBase64String(rb).Replace("+","a").Replace("/","b").Replace("=","")[..40];
        var raw=$"lt_live_{rp}";var hash=ComputeHashPublic(raw);
        var e=new ApiKey{Id=Guid.NewGuid(),TenantId=tenantId,CreatedByUserId=createdBy,
            Name=name.Trim(),KeyPrefix=raw[..12],KeyHash=hash,IsActive=true,ExpiresAt=expiresAt};
        e._scopes.AddRange(scopes.Distinct());return(e,raw);
    }
    public bool IsValid()=>IsActive&&!IsDeleted&&(ExpiresAt==null||ExpiresAt>DateTime.UtcNow);
    public void RecordUsage()=>LastUsedAt=DateTime.UtcNow;
    public void Revoke()=>IsActive=false;
    public static string ComputeHashPublic(string key){
        var b=System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key));
        return Convert.ToHexString(b).ToLowerInvariant();
    }
}