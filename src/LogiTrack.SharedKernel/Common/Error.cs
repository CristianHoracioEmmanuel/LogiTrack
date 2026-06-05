namespace LogiTrack.SharedKernel.Common;

public sealed record Error(string Code, string Description, ErrorType Type)
{
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.None);

    public static Error NotFound(string code, string description) => new(code, description, ErrorType.NotFound);
    public static Error Validation(string code, string description) => new(code, description, ErrorType.Validation);
    public static Error Conflict(string code, string description) => new(code, description, ErrorType.Conflict);
    public static Error Unauthorized(string code, string description) => new(code, description, ErrorType.Unauthorized);
    public static Error Forbidden(string code, string description) => new(code, description, ErrorType.Forbidden);
    public static Error BusinessRule(string code, string description) => new(code, description, ErrorType.BusinessRule);
    public static Error External(string code, string description) => new(code, description, ErrorType.External);
    public static Error Internal(string code, string description) => new(code, description, ErrorType.Internal);
    public static Error Concurrency(string code, string description) => new(code, description, ErrorType.Concurrency);

    public override string ToString() => $"[{Type}] {Code}: {Description}";
}
