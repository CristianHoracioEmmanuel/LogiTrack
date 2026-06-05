namespace LogiTrack.SharedKernel.Exceptions;

public class DomainException : Exception
{
    public string Code { get; }
    public DomainException(string code, string message) : base(message) { Code = code; }
    public DomainException(string code, string message, Exception inner) : base(message, inner) { Code = code; }
}

public class NotFoundException : DomainException
{
    public NotFoundException(string entityName, object entityId)
        : base($"{entityName}.NotFound", $"{entityName} with ID '{entityId}' was not found.") { }
    public NotFoundException(string code, string message) : base(code, message) { }
}

public class ConflictException : DomainException
{
    public ConflictException(string code, string message) : base(code, message) { }
}

public class ForbiddenException : DomainException
{
    public ForbiddenException(string code = "Access.Forbidden", string message = "You do not have permission to perform this action.")
        : base(code, message) { }
}

public class ValidationException : DomainException
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }
    public ValidationException(IDictionary<string, string[]> errors)
        : base("Validation.Failed", "One or more validation errors occurred.")
    {
        Errors = errors.AsReadOnly();
    }
}
