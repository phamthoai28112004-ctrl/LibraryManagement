namespace Library.Api.Common;

/// <summary>Một lỗi trả về client; <c>Field</c> (camelCase) có giá trị khi lỗi gắn với một trường của form.</summary>
public record ApiErrorItem(string? Field, string Message);

public class ApiResponse<T>
{
    public bool Success { get; init; }
    public string? Message { get; init; }
    public T? Data { get; init; }
    public IReadOnlyList<ApiErrorItem>? Errors { get; init; }
}

public static class ApiResponse
{
    public static ApiResponse<T> Ok<T>(T data, string? message = null)
        => new() { Success = true, Message = message, Data = data };

    public static ApiResponse<object> Ok(string? message = null)
        => new() { Success = true, Message = message };

    public static ApiResponse<object> Fail(string message, IReadOnlyList<ApiErrorItem>? errors = null)
        => new() { Success = false, Message = message, Errors = errors };
}
