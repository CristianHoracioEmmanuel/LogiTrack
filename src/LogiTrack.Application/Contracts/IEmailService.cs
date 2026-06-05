namespace LogiTrack.Application.Contracts;

public sealed record EmailMessage(
    string To, string Subject, string HtmlBody,
    string? PlainTextBody = null,
    IReadOnlyList<string>? CC = null,
    string? ReplyTo = null);

public interface IEmailService
{
    Task SendAsync(EmailMessage message, CancellationToken ct = default);
    Task SendBulkAsync(IEnumerable<EmailMessage> messages, CancellationToken ct = default);
}
