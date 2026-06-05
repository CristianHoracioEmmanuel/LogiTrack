namespace LogiTrack.Infrastructure.Options;
using System.ComponentModel.DataAnnotations;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    [Required][MinLength(32)] public string SecretKey { get; init; } = string.Empty;
    [Required] public string Issuer { get; init; } = string.Empty;
    [Required] public string Audience { get; init; } = string.Empty;
    [Range(5, 1440)] public int AccessTokenExpiryMinutes { get; init; } = 15;
    [Range(1, 90)] public int RefreshTokenExpiryDays { get; init; } = 7;
}
