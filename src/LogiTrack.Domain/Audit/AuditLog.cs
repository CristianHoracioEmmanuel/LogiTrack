namespace LogiTrack.Domain.Audit;
using LogiTrack.SharedKernel.Base;
public sealed class AuditLog : BaseEntity {
    public Guid? TenantId{get;private set;}
    public Guid? UserId{get;private set;}
    public string UserEmail{get;private set;}=string.Empty;
    public string EntityName{get;private set;}=string.Empty;
    public Guid EntityId{get;private set;}
    public string Action{get;private set;}=string.Empty;
    public string? OldValues{get;private set;}
    public string? NewValues{get;private set;}
    public string? ChangedFields{get;private set;}
    public DateTime Timestamp{get;private set;}
    public string? IpAddress{get;private set;}
    public string? UserAgent{get;private set;}
    private AuditLog(){}
    public static AuditLog Create(Guid? tenantId,Guid? userId,string userEmail,string entityName,Guid entityId,string action,string? oldValues,string? newValues,string? changedFields,string? ip=null,string? ua=null)=>
        new(){Id=Guid.NewGuid(),TenantId=tenantId,UserId=userId,UserEmail=userEmail,EntityName=entityName,EntityId=entityId,Action=action,OldValues=oldValues,NewValues=newValues,ChangedFields=changedFields,Timestamp=DateTime.UtcNow,IpAddress=ip,UserAgent=ua};
}