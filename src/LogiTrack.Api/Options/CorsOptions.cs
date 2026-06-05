namespace LogiTrack.Api.Options;

public sealed class CorsOptions
{
    public const string SectionName = "Cors";
    public const string PolicyName = "LogiTrackCorsPolicy";
    public string[] AllowedOrigins { get; init; } = [];
    public string[] AllowedMethods { get; init; } = ["GET","POST","PUT","PATCH","DELETE","OPTIONS"];
    public string[] AllowedHeaders { get; init; } = ["Authorization","Content-Type","X-Tenant-Id","X-Idempotency-Key","X-Correlation-Id"];
    public bool AllowCredentials { get; init; } = true;
    public int PreflightMaxAgeSeconds { get; init; } = 3600;
}
