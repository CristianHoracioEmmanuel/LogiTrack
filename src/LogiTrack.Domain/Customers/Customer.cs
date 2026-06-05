namespace LogiTrack.Domain.Customers;
using LogiTrack.Domain.Common;
using LogiTrack.Domain.Customers.Events;
using LogiTrack.SharedKernel.Base;
using LogiTrack.SharedKernel.Exceptions;
public sealed class Customer : AggregateRoot, ITenantScoped {
    public Guid TenantId{get;private set;}
    public string Code{get;private set;}=string.Empty;
    public string Name{get;private set;}=string.Empty;
    public string ContactEmail{get;private set;}=string.Empty;
    public string? ContactPhone{get;private set;}
    public string? ContactName{get;private set;}
    public Address? BillingAddress{get;private set;}
    public Address? ShippingAddress{get;private set;}
    public Money CreditLimit{get;private set;}=Money.Zero;
    public bool IsActive{get;private set;}
    public string? TaxId{get;private set;}
    public string? Notes{get;private set;}
    private Customer(){}
    public static Customer Create(Guid tenantId,string code,string name,string contactEmail){
        if(tenantId==Guid.Empty)throw new ArgumentException("TenantId required.",nameof(tenantId));
        if(string.IsNullOrWhiteSpace(name))throw new ArgumentException("Name required.",nameof(name));
        if(string.IsNullOrWhiteSpace(contactEmail))throw new ArgumentException("Email required.",nameof(contactEmail));
        var c=new Customer{Id=Guid.NewGuid(),TenantId=tenantId,Code=code.Trim().ToUpperInvariant(),
            Name=name.Trim(),ContactEmail=contactEmail.Trim().ToLowerInvariant(),CreditLimit=Money.Zero,IsActive=true};
        c.RaiseDomainEvent(new CustomerCreatedEvent(c.Id,c.TenantId,c.Name));
        return c;
    }
    public void Update(string name,string email,string? contactName,string? phone){
        if(!IsActive)throw new DomainException("Customer.NotActive","Cannot update inactive customer.");
        Name=name.Trim();ContactEmail=email.Trim().ToLowerInvariant();ContactName=contactName?.Trim();ContactPhone=phone?.Trim();
    }
    public void SetBillingAddress(Address a)=>BillingAddress=a;
    public void SetShippingAddress(Address a)=>ShippingAddress=a;
    public void SetCreditLimit(Money m)=>CreditLimit=m;
    public void Archive(){IsActive=false;RaiseDomainEvent(new CustomerArchivedEvent(Id,TenantId));}
}