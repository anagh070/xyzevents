namespace EventManagement.Application.Common;

public class ServiceResult<T>
{
    public bool IsSuccess { get; }
    public T? Data { get; }
    public string? ErrorMessage { get; }
    public int StatusCode { get; }

    private ServiceResult(bool isSuccess, T? data, string? errorMessage, int statusCode)
    {
        IsSuccess = isSuccess;
        Data = data;
        ErrorMessage = errorMessage;
        StatusCode = statusCode;
    }

    public static ServiceResult<T> Ok(T data) => new(true, data, null, 200);
    public static ServiceResult<T> Created(T data) => new(true, data, null, 201);
    public static ServiceResult<T> Fail(string message, int statusCode = 400) => new(false, default, message, statusCode);
    public static ServiceResult<T> NotFound(string message) => new(false, default, message, 404);
    public static ServiceResult<T> Forbidden(string message) => new(false, default, message, 403);
    public static ServiceResult<T> Unauthorized(string message) => new(false, default, message, 401);
    public static ServiceResult<T> Conflict(string message) => new(false, default, message, 409);
}
