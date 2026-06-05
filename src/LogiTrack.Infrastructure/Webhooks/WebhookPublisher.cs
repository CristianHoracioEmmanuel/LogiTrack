namespace LogiTrack.Infrastructure.Webhooks;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LogiTrack.Application.Features.Webhooks;
using LogiTrack.Domain.Webhooks;
using LogiTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

public sealed class WebhookPublisher : IWebhookPublisher
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = false };
    private readonly LogiTrackDbContext _db;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<WebhookPublisher> _logger;
    public WebhookPublisher(LogiTrackDbContext db, IHttpClientFactory f, ILogger<WebhookPublisher> logger) { _db = db; _httpClientFactory = f; _logger = logger; }

    public async Task PublishAsync(Guid tenantId, string eventType, object data, CancellationToken ct = default)
    {
        var subs = await _db.Set<WebhookSubscription>().Where(s => s.TenantId == tenantId && s.IsActive).ToListAsync(ct);
        var active = subs.Where(s => s.ListensTo(eventType)).ToList();
        if (!active.Any()) return;
        var payload = JsonSerializer.Serialize(new { eventType, tenantId, timestamp = DateTime.UtcNow, data }, JsonOpts);
        foreach (var sub in active) await DeliverAsync(sub, eventType, payload, 1, ct);
    }

    private async Task DeliverAsync(WebhookSubscription sub, string eventType, string payload, int attempt, CancellationToken ct)
    {
        var sig = ComputeSignature(sub.Secret, payload);
        var sw = Stopwatch.StartNew();
        try
        {
            using var client = _httpClientFactory.CreateClient("webhooks");
            using var req = new HttpRequestMessage(HttpMethod.Post, sub.Url) { Content = new StringContent(payload, Encoding.UTF8, "application/json") };
            req.Headers.Add("X-LogiTrack-Signature", $"sha256={sig}");
            req.Headers.Add("X-LogiTrack-Event", eventType);
            var resp = await client.SendAsync(req, ct);
            sw.Stop();
            var body = await resp.Content.ReadAsStringAsync(ct);
            var delivery = resp.IsSuccessStatusCode
                ? WebhookDelivery.CreateSuccess(sub.Id, sub.TenantId, eventType, payload, (int)resp.StatusCode, body, attempt, sw.Elapsed)
                : WebhookDelivery.CreateFailure(sub.Id, sub.TenantId, eventType, payload, (int)resp.StatusCode, $"HTTP {(int)resp.StatusCode}", attempt, sw.Elapsed);
            await _db.Set<WebhookDelivery>().AddAsync(delivery, ct);
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            sw.Stop();
            var d = WebhookDelivery.CreateFailure(sub.Id, sub.TenantId, eventType, payload, 0, ex.Message, attempt, sw.Elapsed);
            await _db.Set<WebhookDelivery>().AddAsync(d, ct);
            await _db.SaveChangesAsync(ct);
            _logger.LogError(ex, "Webhook delivery failed for {Url}", sub.Url);
        }
    }

    private static string ComputeSignature(string secret, string payload)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
