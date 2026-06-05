namespace LogiTrack.Application.Features.Webhooks;
public interface IWebhookPublisher
{
    Task PublishAsync(Guid tenantId, string eventType, object data, CancellationToken ct = default);
}
public static class WebhookEventTypes
{
    public const string OrderConfirmed = "order.confirmed";
    public const string OrderDelivered = "order.delivered";
    public const string InvoiceGenerated = "invoice.generated";
    public const string ShipmentDelivered = "shipment.delivered";
}
