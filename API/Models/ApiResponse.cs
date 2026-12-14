using System.Text.Json.Serialization;

namespace API.Models;

public class ApiResponse<T>
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("data")]
    public T? Data { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("error_code")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ErrorCode { get; set; }

    public static ApiResponse<T> Ok(T data, string message = "Операция выполнена успешно") =>
        new() { Success = true, Data = data, Message = message};

    public static ApiResponse<T> Fail(string message, string errorCode = "ERROR") =>
        new() { Success = false, Data = default, Message = message, ErrorCode = errorCode};  
}