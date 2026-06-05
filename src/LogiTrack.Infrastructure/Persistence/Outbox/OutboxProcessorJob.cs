namespace LogiTrack.Infrastructure.Persistence.Outbox;
using System.Text.Json;
using Hangfire;
using LogiTrack.SharedKernel.Abstractions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

public sealed class OutboxProcessorJob
{
    private const int BatchSize = 50;
    private const int MaxRetries = 5;
    private readonly LogiTrack.Infrastructure.Persistence.LogiTrackDbContext _db;
    private readonly IPublisher _publisher;
    private readonly ILogger<OutboxProcessorJob> _logger;
    public OutboxProcessorJob(LogiTrack.Infrastructure.Persistence.LogiTrackDbContext db, IPublisher publisher, ILogger<OutboxProcessorJob> logger) { _db = db; _publisher = publisher; _logger = logger; }

    [DisableConcurrentExecution(30)]
    [AutomaticRetry(Attempts = 0)]
    public async Task ProcessAsync(CancellationToken ct = default)
    {
        var messages = await _db.OutboxMessages.Where(m => m.ProcessedAt == null && m.RetryCount < MaxRetries).OrderBy(m => m.CreatedAt).Take(BatchSize).ToListAsync(ct);
        if (messages.Count == 0) return;
        foreach (var msg in messages)
        {
            try
            {
                var type = Type.GetType(msg.Type);
                if (type is null) { msg.Error = $"Unknown type: {msg.Type}"; msg.ProcessedAt = DateTime.UtcNow; continue; }
                if (JsonSerializer.Deserialize(msg.Content, type) is IDomainEvent de) { await _publisher.Publish(de, ct); msg.ProcessedAt = DateTime.UtcNow; msg.Error = null; }
            }
            catch (Exception ex) { msg.RetryCount++; msg.Error = ex.Message; _logger.LogError(ex, "Outbox message {Id} failed", msg.Id); }
        }
        await _db.SaveChangesAsync(ct);
    }
}
