namespace LogiTrack.Infrastructure.Options;
using System.ComponentModel.DataAnnotations;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";
    [Required] public string ConnectionString { get; init; } = string.Empty;
    public bool EnableDetailedErrors { get; init; } = false;
    public bool EnableSensitiveDataLogging { get; init; } = false;
    public int MaxRetryCount { get; init; } = 3;
    public int MaxRetryDelaySeconds { get; init; } = 5;
    public int CommandTimeout { get; init; } = 30;
}
