namespace LogiTrack.Domain.Webhooks;
using LogiTrack.SharedKernel.Base;

public sealed class WebhookSubscription : AuditableEntity, ITenantScoped
{
    private readonly List<string> _eventTypes = [];
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Url { get; private set; } = string.Empty;
    public string Secret { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public int MaxRetries { get; private set; } = 5;
    public IReadOnlyList<string> EventTypes => _eventTypes.AsReadOnly();

    private WebhookSubscription() { }

    public static WebhookSubscription Create(Guid tenantId, string name, string url, IEnumerable<string> eventTypes, int maxRetries = 5)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != "https" && uri.Scheme != "http"))
            throw new ArgumentException("Webhook URL must be a valid HTTP/HTTPS URL.", nameof(url));
        var secretBytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
        var secret = Convert.ToBase64String(secretBytes);
        var sub = new WebhookSubscription { Id = Guid.NewGuid(), TenantId = tenantId, Name = name.Trim(), Url = url.Trim(), Secret = secret, IsActive = true, MaxRetries = maxRetries };
        sub._eventTypes.AddRange(eventTypes.Distinct());
        return sub;
    }

    public bool ListensTo(string eventType) => _eventTypes.Contains("*") || _eventTypes.Contains(eventType);
    public void AddEventType(string eventType) { if (!_eventTypes.Contains(eventType)) _eventTypes.Add(eventType); }
    public void RemoveEventType(string eventType) => _eventTypes.Remove(eventType);
    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
