namespace PeerToPeerLending.Core;

public enum ResultErrorKind
{
    Validation,
    Conflict,
    NotFound
}

public sealed record ResultError(ResultErrorKind Kind, string Message);

public sealed record Result<T>(bool IsSuccess, T? Value, ResultError? Error)
{
    public static Result<T> Success(T value) => new(true, value, null);

    public static Result<T> Failure(ResultErrorKind kind, string message) =>
        new(false, default, new ResultError(kind, message));
}
