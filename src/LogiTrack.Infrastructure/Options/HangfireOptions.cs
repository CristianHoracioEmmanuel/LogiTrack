namespace LogiTrack.Infrastructure.Options;

public sealed class HangfireOptions
{
    public const string SectionName = "Hangfire";
    public int WorkerCount { get; init; } = 10;
    public string[] DashboardAllowedRoles { get; init; } = ["PlatformAdmin"];
    public string DashboardPath { get; init; } = "/hangfire";
    public int SucceededJobsRetentionDays { get; init; } = 7;
    public int FailedJobsRetentionDays { get; init; } = 30;
}
