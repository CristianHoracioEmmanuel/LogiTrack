namespace LogiTrack.Infrastructure.Options;
using System.ComponentModel.DataAnnotations;

public sealed class RedisOptions
{
    public const string SectionName = "Redis";
    [Required] public string ConnectionString { get; init; } = string.Empty;
    public string InstanceName { get; init; } = "logitrack:";
    public int DefaultExpiryMinutes { get; init; } = 60;
}
