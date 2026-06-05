namespace LogiTrack.Domain.Tenants;
using LogiTrack.Domain.Tenants.Events;
using LogiTrack.SharedKernel.Base;
using LogiTrack.SharedKernel.Exceptions;
public sealed class Tenant : AggregateRoot {
    private static readonly Dictionary<TenantPlan,(int U,int O)> Limits=new(){
        [TenantPlan.Free]=(3,50),[TenantPlan.Starter]=(5,500),
        [TenantPlan.Professional]=(25,5000),[TenantPlan.Enterprise]=(int.MaxValue,int.MaxValue)};
    public string Name{get;private set;}=string.Empty;
    public string Identifier{get;private set;}=string.Empty;
    public TenantStatus Status{get;private set;}
    public TenantPlan Plan{get;private set;}
    public string ContactEmail{get;private set;}=string.Empty;
    public string ContactName{get;private set;}=string.Empty;
    public int MaxUsers{get;private set;}
    public int MaxOrdersPerMonth{get;private set;}
    public DateTime? SuspendedAt{get;private set;}
    public string? SuspensionReason{get;private set;}
    private Tenant(){}
    public static Tenant Create(string name,string identifier,string contactEmail,string contactName,TenantPlan plan=TenantPlan.Free){
        if(string.IsNullOrWhiteSpace(name))throw new ArgumentException("Name required.",nameof(name));
        if(string.IsNullOrWhiteSpace(identifier))throw new ArgumentException("Identifier required.",nameof(identifier));
        if(!System.Text.RegularExpressions.Regex.IsMatch(identifier,@"^[a-z0-9][a-z0-9\-]{1,48}[a-z0-9]$"))
            throw new DomainException("Tenant.InvalidIdentifier","Identifier must be lowercase alphanumeric with hyphens.");
        var l=Limits[plan];
        var t=new Tenant{Id=Guid.NewGuid(),Name=name.Trim(),Identifier=identifier.Trim().ToLowerInvariant(),
            ContactEmail=contactEmail.Trim().ToLowerInvariant(),ContactName=contactName.Trim(),
            Status=TenantStatus.Active,Plan=plan,MaxUsers=l.U,MaxOrdersPerMonth=l.O};
        t.RaiseDomainEvent(new TenantCreatedEvent(t.Id,t.Name,t.Identifier));
        return t;
    }
    public void UpdatePlan(TenantPlan p){
        if(Status!=TenantStatus.Active)throw new DomainException("Tenant.NotActive","Cannot change plan.");
        var l=Limits[p];Plan=p;MaxUsers=l.U;MaxOrdersPerMonth=l.O;
    }
    public void Suspend(string r){
        if(Status==TenantStatus.Cancelled)throw new DomainException("Tenant.AlreadyCancelled","");
        if(Status==TenantStatus.Suspended)throw new DomainException("Tenant.AlreadySuspended","");
        Status=TenantStatus.Suspended;SuspendedAt=DateTime.UtcNow;SuspensionReason=r;
        RaiseDomainEvent(new TenantSuspendedEvent(Id,r));
    }
    public void Reactivate(){
        if(Status!=TenantStatus.Suspended)throw new DomainException("Tenant.NotSuspended","");
        Status=TenantStatus.Active;SuspendedAt=null;SuspensionReason=null;
    }
    public void Cancel(){
        if(Status==TenantStatus.Cancelled)throw new DomainException("Tenant.AlreadyCancelled","");
        Status=TenantStatus.Cancelled;RaiseDomainEvent(new TenantCancelledEvent(Id));
    }
}