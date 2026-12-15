using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DesktopApp.Services;

/// <summary>
/// Стандартная обертка ответа от Web API.
/// </summary>
public class ApiEnvelope<T>
{
    [JsonPropertyName("success")] public bool Success { get; set; }
    [JsonPropertyName("data")] public T? Data { get; set; }
    [JsonPropertyName("message")] public string Message { get; set; } = string.Empty;
    [JsonPropertyName("error_code")] public string? ErrorCode { get; set; }
}

/// <summary>
/// Профиль авторизованного пользователя.
/// </summary>
public class UserProfileDto
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("full_name")] public string FullName { get; set; } = string.Empty;
    [JsonPropertyName("role")] public string Role { get; set; } = string.Empty;
    [JsonPropertyName("role_name")] public string RoleName { get; set; } = string.Empty;
    [JsonPropertyName("workshop_id")] public int? WorkshopId { get; set; }
    [JsonPropertyName("workshop_name")] public string? WorkshopName { get; set; }
}

/// <summary>
/// Ответ сервера при успешной аутентификации (JWT-токен и данные профиля).
/// </summary>
public class LoginResponseDto
{
    [JsonPropertyName("access_token")] public string AccessToken { get; set; } = string.Empty;
    [JsonPropertyName("user")] public UserProfileDto User { get; set; } = new();
}

/// <summary>
/// Элемент списка оборудования (станка).
/// </summary>
public class EquipmentItemDto
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("inventoryNumber")] public string InventoryNumber { get; set; } = string.Empty;
    [JsonPropertyName("equipmentName")] public string EquipmentName { get; set; } = string.Empty;
    [JsonPropertyName("equipmentModel")] public string EquipmentModel { get; set; } = string.Empty;
    [JsonPropertyName("status")] public string Status { get; set; } = string.Empty;
    [JsonPropertyName("workshop_name")] public string WorkshopName { get; set; } = string.Empty;
    public override string ToString() => $"{InventoryNumber} — {EquipmentName}";
}

/// <summary>
/// Запись из журнала изменений статуса оборудования.
/// </summary>
public class StatusHistoryDto
{
    [JsonPropertyName("oldStatus")] public string? OldStatus { get; set; }
    [JsonPropertyName("newStatus")] public string NewStatus { get; set; } = string.Empty;
    [JsonPropertyName("changedAt")] public DateTime ChangedAt { get; set; }
}

/// <summary>
/// Детальная карточка оборудования вместе с историей статусов и ремонтов.
/// </summary>
public class EquipmentDetailsDto
{
    [JsonPropertyName("equipment")] public EquipmentItemDto Equipment { get; set; } = new();
    [JsonPropertyName("status_history")] public List<StatusHistoryDto> StatusHistory { get; set; } = [];
    [JsonPropertyName("work_orders")] public List<WorkOrderItemDto> WorkOrders { get; set; } = [];
}

/// <summary>
/// Запись из графика планово-предупредительного ТО.
/// </summary>
public class ScheduleItemDto
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("equipment_name")] public string EquipmentName { get; set; } = string.Empty;
    [JsonPropertyName("mro_type_name")] public string MroTypeName { get; set; } = string.Empty;
    [JsonPropertyName("plannedDate")] public DateTime PlannedDate { get; set; }
    [JsonPropertyName("status")] public string Status { get; set; } = string.Empty;
    [JsonPropertyName("brigade_name")] public string? BrigadeName { get; set; }
    [JsonPropertyName("is_overdue")] public bool IsOverdue { get; set; }
    [JsonPropertyName("is_upcoming")] public bool IsUpcoming { get; set; }
    public string AlertLabel => IsOverdue ? "ПРОСРОЧЕНО" : (IsUpcoming ? "СКОРО ТО" : "В графике");
}

/// <summary>
/// Справочный элемент ремонтной бригады.
/// </summary>
public class BrigadeItemDto
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("code")] public string Code { get; set; } = string.Empty;
    [JsonPropertyName("brigadeName")] public string BrigadeName { get; set; } = string.Empty;
    [JsonPropertyName("specialization")] public string Specialization { get; set; } = string.Empty;
    public override string ToString() => $"{BrigadeName} ({Specialization})";
}

/// <summary>
/// Складская позиция материала или запчасти.
/// </summary>
public class MaterialItemDto
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("article")] public string Article { get; set; } = string.Empty;
    [JsonPropertyName("materialName")] public string MaterialName { get; set; } = string.Empty;
    [JsonPropertyName("unit")] public string Unit { get; set; } = string.Empty;
    [JsonPropertyName("stockQuantity")] public decimal StockQuantity { get; set; }
    [JsonPropertyName("minQuantity")] public decimal MinQuantity { get; set; }
    [JsonPropertyName("storageLocation")] public string StorageLocation { get; set; } = string.Empty;
    [JsonPropertyName("unitPrice")] public decimal UnitPrice { get; set; }
    [JsonPropertyName("is_low_stock")] public bool IsLowStock { get; set; }
    public string StockStatusText => IsLowStock ? "ДЕФИЦИТ" : "В норме";
    public override string ToString() => $"{Article} — {MaterialName} (остаток: {StockQuantity} {Unit})";
}

/// <summary>
/// Элемент списка заявок на ремонт.
/// </summary>
public class WorkOrderItemDto
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("orderNumber")] public string OrderNumber { get; set; } = string.Empty;
    [JsonPropertyName("equipment_name")] public string EquipmentName { get; set; } = string.Empty;
    [JsonPropertyName("orderType")] public string OrderType { get; set; } = string.Empty;
    [JsonPropertyName("priority")] public string Priority { get; set; } = string.Empty;
    [JsonPropertyName("status")] public string Status { get; set; } = string.Empty;
    [JsonPropertyName("brigade_name")] public string? BrigadeName { get; set; }
    [JsonPropertyName("plannedStart")] public DateTime PlannedStart { get; set; }
    [JsonPropertyName("plannedEnd")] public DateTime PlannedEnd { get; set; }
}

/// <summary>
/// Модель полезных данных для создания новой заявки на ремонт.
/// </summary>
public class CreateOrderPayload
{
    public int EquipmentId { get; set; }
    public string OrderType { get; set; } = "текущая";
    public string Priority { get; set; } = "средний";
    public string Description { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
    public DateTime PlannedStart { get; set; } = DateTime.Now.AddHours(1);
    public DateTime PlannedEnd { get; set; } = DateTime.Now.AddHours(5);
    public int? BrigadeId { get; set; }
}

/// <summary>
/// Обертка для постраничного списка записей.
/// </summary>
public class PagedResult<T>
{
    [JsonPropertyName("total")] public int Total { get; set; }
    [JsonPropertyName("items")] public List<T> Items { get; set; } = [];
}

/// <summary>
/// Сводные показатели (KPI) для главной панели мониторинга.
/// </summary>
public class DashboardSummaryDto
{
    [JsonPropertyName("total_equipment")] public int TotalEquipment { get; set; }
    [JsonPropertyName("in_repair_equipment")] public int InRepairEquipment { get; set; }
    [JsonPropertyName("active_orders")] public int ActiveOrders { get; set; }
    [JsonPropertyName("overdue_orders")] public int OverduOrders { get; set; }
    [JsonPropertyName("total_downtime_hours")] public decimal TotalDowntimeHours { get; set; }
}
/// <summary>
/// Клиент для взаимодействия с REST API ИС «ТОиР-Проф» и сохранения локальных черновиков в офлайн-режиме.
/// </summary>
public class ApiClient
{
    private readonly HttpClient _http;

    // Путь к локальному JSON-файлу черновика заявки на случай потери связи с сервером
    private static readonly string DraftFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ToirProf",
        "draft_work_order.json"
    );

    public UserProfileDto? CurrentUser { get; private set; }
    public string? LastPassword { get; private set; }
    public bool IsOffline { get; private set; }

    public ApiClient(string baseUrl = "http://localhost:5050")
    {
        _http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(10) };
    }

    /// <summary>
    /// Выполняет вход по Email и паролю, сохраняя Bearer-токен в заголовках HttpClient.
    /// </summary>
    public async Task<(bool Ok, string Message)> LoginAsync(string Email, string Password)
    {
        try
        {
            var resp = await _http.PostAsJsonAsync("api/auth/login", new { Email, Password });
            var env = await resp.Content.ReadFromJsonAsync<ApiEnvelope<LoginResponseDto>>();

            if (!resp.IsSuccessStatusCode || env == null || !env.Success || env.Data == null)
                return (false, env?.Message ?? "Ошибка авторизации");

            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", env.Data.AccessToken);
            CurrentUser = env.Data.User;
            LastPassword = Password;
            IsOffline = false;
            return (true, "Ok");
        }
        catch (Exception ex)
        {
            IsOffline = true;
            return (false, $"Сервер недоступен: {ex.Message}");
        }
    }

    /// <summary>
    /// Очищает токен авторизации и данные текущего пользователя при выходе.
    /// </summary>
    public void LogOut()
    {
        _http.DefaultRequestHeaders.Authorization = null;
        CurrentUser = null;
        LastPassword = null;
    }

    /// <summary>
    /// Запрашивает оперативную сводку (KPI) для главной страницы.
    /// </summary>
    public async Task<DashboardSummaryDto?> GetSummaryAsync()
    {
        try
        {
            var env = await _http.GetFromJsonAsync<ApiEnvelope<DashboardSummaryDto>>("/api/analytics/dashboard-summary");
            IsOffline = false;
            return env?.Data;
        }
        catch
        {
            IsOffline = true;
            return null;
        }
    }

    /// <summary>
    /// Загружает список оборудования с поддержкой поиска и фильтрации по статусу.
    /// </summary>
    public async Task<List<EquipmentItemDto>> GetEquipmentAsync(string? search = null, string? status = null)
    {
        try
        {
            var url = $"/api/equipment?pageSize=100&search={Uri.EscapeDataString(search ?? "")}&status={Uri.EscapeDataString(status ?? "")}";
            var env = await _http.GetFromJsonAsync<ApiEnvelope<PagedResult<EquipmentItemDto>>>(url);
            IsOffline = false;
            return env?.Data?.Items ?? [];
        }
        catch
        {
            IsOffline = true;
            return [];
        }
    }

    /// <summary>
    /// Загружает список ремонтных заявок с поддержкой поиска и фильтрации по статусу.
    /// </summary>
    public async Task<List<WorkOrderItemDto>> GetWorkerOrdersAsync(string? search = null, string? status = null)
    {
        try
        {
            var url = $"/api/work-orders?pageSize=100&search={Uri.EscapeDataString(search ?? "")}&status={Uri.EscapeDataString(status ?? "")}";
            var env = await _http.GetFromJsonAsync<ApiEnvelope<PagedResult<WorkOrderItemDto>>>(url);
            IsOffline = false;
            return env?.Data?.Items ?? [];
        }
        catch
        {
            IsOffline = true;
            return [];
        }
    }

    /// <summary>
    /// Создает новую заявку на сервере; при отсутствии сети сохраняет ее в локальный черновик.
    /// </summary>
    public async Task<(bool Ok, string Message)> CreateWorkOrderAsync(CreateOrderPayload payload)
    {
        try
        {
            var resp = await _http.PostAsJsonAsync("/api/work-orders", payload);
            var env = await resp.Content.ReadFromJsonAsync<ApiEnvelope<object>>();
            IsOffline = false;

            if (!resp.IsSuccessStatusCode)
                return (false, env?.Message ?? "Ошибка создания заявки");

            DeleteDraft();
            return (true, "Заявка успешно создана");
        }
        catch (HttpRequestException)
        {
            IsOffline = true;
            await SaveDraftAsync(payload);
            return (false, "Нет связи с сервером! Заявка сохранена в локальный черновик");
        }
    }

    /// <summary>
    /// Окончательно закрывает заявку и запускает пересчет времени простоя оборудования.
    /// </summary>
    public async Task<(bool Ok, string Message)> CloseWorkOrderAsync(int id)
    {
        try
        {
            var resp = await _http.PostAsync($"/api/work-orders/{id}/close", null);
            var env = await resp.Content.ReadFromJsonAsync<ApiEnvelope<object>>();
            return (resp.IsSuccessStatusCode, env?.Message ?? "Выполнено");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    /// <summary>
    /// Получает подробную карточку станка с историей статусов и ремонтов.
    /// </summary>
    public async Task<EquipmentDetailsDto?> GetEquipmentDetailsAsync(int Id)
    {
        try
        {
            var env = await _http.GetFromJsonAsync<ApiEnvelope<EquipmentDetailsDto>>($"/api/equipment/{Id}");
            return env?.Data;
        }
        catch { return null; }
    }

    /// <summary>
    /// Загружает график планового технического обслуживания.
    /// </summary>
    public async Task<List<ScheduleItemDto>> GetScheduleAsync()
    {
        try
        {
            var env = await _http.GetFromJsonAsync<ApiEnvelope<List<ScheduleItemDto>>>("/api/schedule");
            return env?.Data ?? [];
        }
        catch { return []; }
    }

    /// <summary>
    /// Загружает справочник ремонтных бригад.
    /// </summary>
    public async Task<List<BrigadeItemDto>> GetBrigadeAsync()
    {
        try
        {
            var env = await _http.GetFromJsonAsync<ApiEnvelope<List<BrigadeItemDto>>>("/api/brigades");
            return env?.Data ?? [];
        }
        catch { return []; }
    }

    /// <summary>
    /// Загружает перечень материалов и их текущие остатки на складе.
    /// </summary>
    public async Task<List<MaterialItemDto>> GetMaterialsAsync()
    {
        try
        {
            var env = await _http.GetFromJsonAsync<ApiEnvelope<List<MaterialItemDto>>>("/api/materials");
            return env?.Data ?? [];
        }
        catch { return []; }
    }

    /// <summary>
    /// Формирует заявку на ремонт на основании записи из графика планового ТО.
    /// </summary>
    public async Task<(bool Ok, string Message)> CreateOrderFromScheduleAsync(int scheduleId)
    {
        try
        {
            var resp = await _http.PostAsync($"/api/schedule/{scheduleId}/create-order", null);
            var env = await resp.Content.ReadFromJsonAsync<ApiEnvelope<object>>();
            return (resp.IsSuccessStatusCode, env?.Message ?? "Заявка создана из графика");
        }
        catch (Exception ex) { return (false, ex.Message); }
    }

    /// <summary>
    /// Назначает выбранную бригаду на указанную заявку.
    /// </summary>
    public async Task<(bool Ok, string Message)> AssignBrigadeAsync(int orderId, int brigadeId)
    {
        try
        {
            var resp = await _http.PostAsJsonAsync($"/api/work-orders/{orderId}/assign", new { brigadeId });
            var env = await resp.Content.ReadFromJsonAsync<ApiEnvelope<object>>();
            return (resp.IsSuccessStatusCode, env?.Message ?? "Бригада назначена");
        }
        catch (Exception ex) { return (false, ex.Message); }
    }

    /// <summary>
    /// Завершает работы по заявке с передачей отчета и списанием выбранного материала со склада.
    /// </summary>
    public async Task<(bool Ok, string Message)> CompleteWorkOrderAsync(int orderId, string report, int? materialId, decimal quantity)
    {
        try
        {
            object materials = (materialId.HasValue && quantity > 0)
                ? new[] { new { materialId = materialId.Value, quantity, comment = "Списано при закрытии работ" } }
                : Array.Empty<object>();

            var resp = await _http.PostAsJsonAsync($"/api/work-orders/{orderId}/complete", new { completionReport = report, materials });
            var env = await resp.Content.ReadFromJsonAsync<ApiEnvelope<object>>();
            return (resp.IsSuccessStatusCode, env?.Message ?? "Работы завершены");
        }
        catch (Exception ex) { return (false, ex.Message); }
    }

    /// <summary>
    /// Сохраняет черновик заявки в локальный JSON-файл в каталоге AppData пользователя.
    /// </summary>
    public async Task SaveDraftAsync(CreateOrderPayload payload)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DraftFilePath)!);
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(DraftFilePath, json);
    }

    /// <summary>
    /// Загружает сохраненный черновик заявки из локального файла, если он существует.
    /// </summary>
    public CreateOrderPayload? LoadDraft()
    {
        if (!File.Exists(DraftFilePath)) return null;
        var json = File.ReadAllText(DraftFilePath);
        return JsonSerializer.Deserialize<CreateOrderPayload>(json);
    }

    /// <summary>
    /// Удаляет файл локального черновика после успешной отправки заявки на сервер.
    /// 
    public void DeleteDraft()
    {
        if (File.Exists(DraftFilePath)) File.Delete(DraftFilePath);
    }
} 