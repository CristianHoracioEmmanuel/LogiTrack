namespace LogiTrack.Api.Options;

public sealed class OpenTelemetryOptions
{
    public const string SectionName = "OpenTelemetry";
    public string ServiceName { get; init; } = "LogiTrack.Api";
    public string ServiceVersion { get; init; } = "1.0.0";
    public string? OtlpEndpoint { get; init; }
    public bool EnableConsoleExporter { get; init; } = false;
    public double SamplingRatio { get; init; } = 1.0;
}
