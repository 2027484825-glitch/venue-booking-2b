namespace SM.Application.Common;

public class ServiceResult
{
    public bool IsSuccess { get; }
    public string? Error { get; }
    public string? Message { get; }

    protected ServiceResult(bool isSuccess, string? error, string? message)
    {
        IsSuccess = isSuccess;
        Error = error;
        Message = message;
    }

    public static ServiceResult Success(string? message = null) => new(true, null, message);

    public static ServiceResult Failure(string error) => new(false, error, null);
}

public sealed class ServiceResult<T> : ServiceResult
{
    public T? Data { get; }

    private ServiceResult(bool isSuccess, T? data, string? error, string? message)
        : base(isSuccess, error, message)
    {
        Data = data;
    }

    public static ServiceResult<T> Success(T data, string? message = null) => new(true, data, null, message);

    public new static ServiceResult<T> Failure(string error) => new(false, default, error, null);
}
