namespace LogiTrack.Domain.Webhooks;
using LogiTrack.SharedKernel.Base;

public sealed class WebhookDelivery : BaseEntity
{
    public Guid SubscriptionId { get; private set; }
    public Guid TenantId { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public int StatusCode { get; private set; }
    public string? ResponseBody { get; private set; }
    public bool IsSuccess { get; private set; }
    public int AttemptNumber { get; private set; }
    public TimeSpan Duration { get; private set; }
    public DateTime AttemptedAt { get; private set; }
    public string? ErrorMessage { get; private set; }

    private WebhookDelivery() { }

    public static WebhookDelivery CreateSuccess(Guid subscriptionId, Guid tenantId, string eventType, string payload, int statusCode, string? responseBody, int attempt, TimeSpan duration) =>
        new() { Id = Guid.NewGuid(), SubscriptionId = subscriptionId, TenantId = tenantId, EventType = eventType, Payload = payload, StatusCode = statusCode,
            ResponseBody = responseBody?[..Math.Min(responseBody.Length, 2000)], IsSuccess = true, AttemptNumber = attempt, Duration = duration, AttemptedAt = DateTime.UtcNow };

    public static WebhookDelivery CreateFailure(Guid subscriptionId, Guid tenantId, string eventType, string payload, int statusCode, string errorMessage, int attempt, TimeSpan duration) =>
        new() { Id = Guid.NewGuid(), SubscriptionId = subscriptionId, TenantId = tenantId, EventType = eventType, Payload = payload, StatusCode = statusCode,
            ErrorMessage = errorMessage[..Math.Min(errorMessage.Length, 500)], IsSuccess = false, AttemptNumber = attempt, Duration = duration, AttemptedAt = DateTime.UtcNow };
}
