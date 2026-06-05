namespace LogiTrack.Domain.Identity;
using LogiTrack.Domain.Identity.Events;
using LogiTrack.SharedKernel.Base;
using LogiTrack.SharedKernel.Exceptions;
public sealed class User : AggregateRoot, ITenantScoped {
    private const int MaxFailed=5;
    private static readonly TimeSpan LockDur=TimeSpan.FromMinutes(15);
    private readonly List<Role> _roles=[];
    public Guid TenantId{get;private set;}
    public string Email{get;private set;}=string.Empty;
    public string PasswordHash{get;private set;}=string.Empty;
    public string FirstName{get;private set;}=string.Empty;
    public string LastName{get;private set;}=string.Empty;
    public bool IsActive{get;private set;}
    public bool EmailConfirmed{get;private set;}
    public DateTime? LastLoginAt{get;private set;}
    public int FailedLoginAttempts{get;private set;}
    public DateTime? LockedUntil{get;private set;}
    public IReadOnlyList<Role> Roles=>_roles.AsReadOnly();
    public string FullName=>$"{FirstName} {LastName}".Trim();
    public bool IsLocked=>LockedUntil.HasValue&&LockedUntil>DateTime.UtcNow;
    private User(){}
    public static User Create(Guid tenantId,string email,string passwordHash,string firstName,string lastName){
        if(tenantId==Guid.Empty)throw new ArgumentException("TenantId required.",nameof(tenantId));
        if(string.IsNullOrWhiteSpace(email))throw new ArgumentException("Email required.",nameof(email));
        if(string.IsNullOrWhiteSpace(passwordHash))throw new ArgumentException("PasswordHash required.",nameof(passwordHash));
        if(string.IsNullOrWhiteSpace(firstName))throw new ArgumentException("FirstName required.",nameof(firstName));
        var u=new User{Id=Guid.NewGuid(),TenantId=tenantId,Email=email.Trim().ToLowerInvariant(),
            PasswordHash=passwordHash,FirstName=firstName.Trim(),LastName=lastName?.Trim()??string.Empty,IsActive=true};
        u.RaiseDomainEvent(new UserCreatedEvent(u.Id,u.TenantId,u.Email));
        return u;
    }
    public void AssignRole(Role role){
        if(!IsActive)throw new DomainException("User.NotActive","Cannot assign role to inactive user.");
        if(!_roles.Any(r=>r.Id==role.Id)){_roles.Add(role);RaiseDomainEvent(new UserRoleAssignedEvent(Id,TenantId,role.Name));}
    }
    public void RemoveRole(Guid roleId){var r=_roles.FirstOrDefault(r=>r.Id==roleId);if(r is not null)_roles.Remove(r);}
    public bool VerifyPassword(string password){
        if(IsLocked)throw new DomainException("User.Locked",$"Account locked until {LockedUntil:yyyy-MM-dd HH:mm} UTC.");
        var ok=BCrypt.Net.BCrypt.Verify(password,PasswordHash);
        if(ok){FailedLoginAttempts=0;LockedUntil=null;LastLoginAt=DateTime.UtcNow;}
        else{FailedLoginAttempts++;if(FailedLoginAttempts>=MaxFailed)LockedUntil=DateTime.UtcNow.Add(LockDur);}
        return ok;
    }
    public void ChangePassword(string hash){if(string.IsNullOrWhiteSpace(hash))throw new ArgumentException("Required.",nameof(hash));PasswordHash=hash;}
    public void ConfirmEmail()=>EmailConfirmed=true;
    public void Deactivate(){IsActive=false;RaiseDomainEvent(new UserDeactivatedEvent(Id,TenantId));}
    public void Reactivate(){IsActive=true;FailedLoginAttempts=0;LockedUntil=null;}
    public void UpdateProfile(string fn,string ln){
        if(!IsActive)throw new DomainException("User.NotActive","Cannot update inactive user.");
        FirstName=fn.Trim();LastName=ln?.Trim()??string.Empty;
    }
    public IReadOnlySet<string> GetEffectivePermissions()=>_roles.SelectMany(r=>r.Permissions).Select(p=>p.Code).ToHashSet();
    public bool HasPermission(string code)=>GetEffectivePermissions().Contains(code);
}