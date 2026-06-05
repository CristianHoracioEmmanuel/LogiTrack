namespace LogiTrack.Infrastructure.Services;
using LogiTrack.Application.Contracts;
using Microsoft.Extensions.Logging;

internal sealed class SmtpEmailService : IEmailService
{
    private readonly ILogger<SmtpEmailService> _logger;
    public SmtpEmailService(ILogger<SmtpEmailService> logger) => _logger = logger;

    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        _logger.LogInformation("EMAIL → To: {To} | Subject: {Subject}", message.To, message.Subject);
        return Task.CompletedTask;
    }

    public Task SendBulkAsync(IEnumerable<EmailMessage> messages, CancellationToken ct = default)
    {
        foreach (var m in messages) _logger.LogInformation("EMAIL BULK → To: {To} | Subject: {Subject}", m.To, m.Subject);
        return Task.CompletedTask;
    }
}
