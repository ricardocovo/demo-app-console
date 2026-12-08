namespace LittleLeagueSoccer.Console.Core.Api;

public enum ApiErrorKind
{
    NotFound,
    Http,
    Network,
    Timeout,
    InvalidResponse
}

public sealed record ApiError(ApiErrorKind Kind, string Message, int? StatusCode = null);

public sealed record ApiResult<T>
{
    private ApiResult(T? value, ApiError? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }
    public ApiError? Error { get; }
    public bool IsSuccess => Error is null;

    public static ApiResult<T> Success(T value) => new(value, null);
    public static ApiResult<T> Failure(ApiError error) => new(default, error);
}
