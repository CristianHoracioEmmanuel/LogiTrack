namespace LogiTrack.Application.Contracts;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
    DateTimeOffset UtcNowOffset { get; }
    DateOnly Today { get; }
}
