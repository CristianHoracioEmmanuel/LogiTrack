namespace LogiTrack.Infrastructure.BackgroundJobs;
using Hangfire;
using LogiTrack.Application.Contracts;
using LogiTrack.Domain.Billing;
using LogiTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

public sealed class InvoiceReminderJob
{
    private readonly LogiTrackDbContext _db;
    private readonly IEmailService _emailService;
    private readonly ILogger<InvoiceReminderJob> _logger;
    private readonly int _gracePeriodDays;
    private readonly int _reminderDaysBefore;

    public InvoiceReminderJob(LogiTrackDbContext db, IEmailService emailService, ILogger<InvoiceReminderJob> logger, IConfiguration config)
    { _db = db; _emailService = emailService; _logger = logger; _gracePeriodDays = config.GetValue("Billing:GracePeriodDays", 0); _reminderDaysBefore = config.GetValue("Billing:ReminderDaysBefore", 3); }

    [DisableConcurrentExecution(300)]
    public async Task RunAsync(CancellationToken ct = default)
    {
        var today = DateTime.UtcNow.Date;
        var overdueThreshold = today.AddDays(-_gracePeriodDays);
        var toMark = await _db.Invoices.Where(i => i.Status == InvoiceStatus.Issued && i.DueDate.Date < overdueThreshold).ToListAsync(ct);
        foreach (var inv in toMark) { inv.MarkAsOverdue(); _logger.LogInformation("Invoice {Number} marked overdue", inv.InvoiceNumber); }
        if (toMark.Any()) { await _db.SaveChangesAsync(ct); _logger.LogInformation("{Count} invoices marked overdue", toMark.Count); }

        var reminderDate = today.AddDays(_reminderDaysBefore);
        var dueInvoices = await _db.Invoices.Include(i => i.Items).Where(i => i.Status == InvoiceStatus.Issued && i.DueDate.Date == reminderDate).ToListAsync(ct);
        if (!dueInvoices.Any()) return;
        var customerIds = dueInvoices.Select(i => i.CustomerId).Distinct().ToList();
        var customers = await _db.Customers.Where(c => customerIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, ct);
        foreach (var inv in dueInvoices)
        {
            if (!customers.TryGetValue(inv.CustomerId, out var cust)) continue;
            var total = inv.Items.Sum(x => x.Quantity * x.UnitPrice.Amount);
            await _emailService.SendAsync(new EmailMessage(cust.ContactEmail, $"Payment Reminder — Invoice {inv.InvoiceNumber}",
                $"<p>Invoice <strong>{inv.InvoiceNumber}</strong> for <strong>{total:F2} {inv.Currency}</strong> is due on <strong>{inv.DueDate:MMMM dd, yyyy}</strong>.</p>"), ct);
        }
    }
}
