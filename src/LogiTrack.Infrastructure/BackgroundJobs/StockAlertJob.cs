namespace LogiTrack.Infrastructure.BackgroundJobs;
using Hangfire;
using LogiTrack.Application.Contracts;
using LogiTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

public sealed class StockAlertJob
{
    private readonly LogiTrackDbContext _db;
    private readonly IEmailService _emailService;
    private readonly ILogger<StockAlertJob> _logger;

    public StockAlertJob(LogiTrackDbContext db, IEmailService emailService, ILogger<StockAlertJob> logger)
    { _db = db; _emailService = emailService; _logger = logger; }

    [DisableConcurrentExecution(60)]
    public async Task CheckStockLevelsAsync(CancellationToken ct = default)
    {
        var critical = await _db.StockItems.AsNoTracking().Where(s => s.MinimumStockLevel > 0 && (s.PhysicalQuantity - s.ReservedQuantity) <= s.MinimumStockLevel).ToListAsync(ct);
        foreach (var item in critical)
            _logger.LogWarning("Stock break alert: ProductId {ProductId}, Available {Available}, Min {Min}", item.ProductId, item.AvailableQuantity, item.MinimumStockLevel);
    }
}
