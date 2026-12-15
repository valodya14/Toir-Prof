using System.Text.Json.Serialization;

namespace API.Models;

/// <summary>
/// Единая обертка для стандартизированных JSON-ответов Web API.
/// </summary>
/// <typeparam name="T">Тип полезных данных, возвращаемых в поле Data.</typeparam>
public class ApiResponse<T>
{
    /// <summary>
    /// Признак успешного выполнения операции.
    /// </summary>
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    /// <summary>
    /// Полезная нагрузка ответа (объект, список или null при ошибке).
    /// </summary>
    [JsonPropertyName("data")]
    public T? Data { get; set; }

    /// <summary>
    /// Человекочитаемое сообщение о результате операции или описание ошибки.
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Машиночитаемый код ошибки (не включается в JSON, если равен null).
    /// </summary>
    [JsonPropertyName("error_code")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ErrorCode { get; set; }

    /// <summary>
    /// Создает успешный ответ с переданными данными и необязательным сообщением.
    /// </summary>
    public static ApiResponse<T> Ok(T data, string message = "Операция выполнена успешно") =>
        new() { Success = true, Data = data, Message = message };

    /// <summary>
    /// Создает ответ об ошибке с текстом сообщения и кодом ошибки.
    /// </summary>
    public static ApiResponse<T> Fail(string message, string errorCode = "ERROR") =>
        new() { Success = false, Data = default, Message = message, ErrorCode = errorCode };
}
