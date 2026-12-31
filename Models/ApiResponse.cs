namespace EmployeeManagement.Api.Models.Responses;

public class ApiResponse<T>
{
    public T? Data { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsSuccess { get; set; }
    public MessageType MessageType { get; set; }
    public int StatusCode { get; set; }

    private ApiResponse(
        T? data,
        string message,
        bool isSuccess,
        MessageType messageType,
        int statusCode)
    {
        Data = data;
        Message = message;
        IsSuccess = isSuccess;
        MessageType = messageType;
        StatusCode = statusCode;
    }

    public static ApiResponse<T> Success(
        T? data,
        string message = "Operation completed successfully.",
        int statusCode = 200)
    {
        return new ApiResponse<T>(
            data,
            message,
            true,
            MessageType.Success,
            statusCode);
    }

    public static ApiResponse<T> Warning(
        string message,
        T? data = default,
        int statusCode = 400)
    {
        return new ApiResponse<T>(
            data,
            message,
            false,
            MessageType.Warning,
            statusCode);
    }

    public static ApiResponse<T> Error(
        string message,
        T? data = default,
        int statusCode = 400)
    {
        return new ApiResponse<T>(
            data,
            message,
            false,
            MessageType.Error,
            statusCode);
    }
}


public enum MessageType
{
    Success,
    Warning,
    Error
}