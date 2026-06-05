namespace LogiTrack.SharedKernel.Common;

public sealed class Result<T>
{
    private readonly T? _value;

    private Result(T value) { _value = value; IsSuccess = true; Error = Error.None; }
    private Result(Error error) { _value = default; IsSuccess = false; Error = error; }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error Error { get; }

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException($"Cannot access Value of a failed result. Error: {Error}");

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Failure(Error error) => new(error);

    public static implicit operator Result<T>(T value) => Success(value);
    public static implicit operator Result<T>(Error error) => Failure(error);

    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<Error, TResult> onFailure)
        => IsSuccess ? onSuccess(_value!) : onFailure(Error);

    public override string ToString() => IsSuccess ? $"Success({_value})" : $"Failure({Error})";
}

public sealed class Result
{
    private Result() => IsSuccess = true;
    private Result(Error error) { IsSuccess = false; Error = error; }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error Error { get; } = Error.None;

    private static readonly Result _success = new();
    public static Result Success() => _success;
    public static Result Failure(Error error) => new(error);
    public static implicit operator Result(Error error) => Failure(error);

    public TResult Match<TResult>(Func<TResult> onSuccess, Func<Error, TResult> onFailure)
        => IsSuccess ? onSuccess() : onFailure(Error);
}
