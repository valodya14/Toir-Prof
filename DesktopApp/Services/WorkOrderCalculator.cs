using System;
using System.Collections;
using System.Collections.Generic;

namespace DesktopApp.Services;

/// <summary>
/// Позиция списанного материала для расчета стоимости (наименование, количество, цена за единицу).
/// </summary>
public record MaterialCostItem(string Name, decimal Quantity, decimal UnitPrice);

/// <summary>
/// Входные данные заявки на ремонт для предварительной валидации перед отправкой на сервер.
/// </summary>
public record WorkOrderValidationInput(
    int? EquipmentId,
    string? OrderType,
    string? Description,
    string? FailureReason,
    DateTime? PlannedStart,
    DateTime? PlannedEnd
);

/// <summary>
/// Вспомогательный калькулятор для расчета времени простоя, стоимости материалов и проверки корректности заявок.
/// </summary>
public static class WorkOrderCalculator
{
    /// <summary>
    /// Вычисляет длительность простоя оборудования в часах с округлением до двух знаков после запятой.
    /// </summary>
    public static decimal CalculateDownTimeHours(DateTime? start, DateTime? end)
    {
        if (!start.HasValue || !end.HasValue)
            return 0m;

        // Проверка корректности хронологии дат
        if (end.Value < start.Value)
            throw new ArgumentException("Дата окончания не может быть раньше даты начала", nameof(end));

        var hours = (decimal)(end.Value - start.Value).TotalHours;
        return Math.Round(hours, 2);
    }

    /// <summary>
    /// Проверяет заполненность обязательных полей и соблюдение бизнес-правил при создании заявки.
    /// </summary>
    public static (bool IsValid, string ErrorMessage) ValidateWorkOrder(WorkOrderValidationInput input, DateTime? currentTime = null)
    {
        var now = currentTime ?? DateTime.Now;

        if (!input.EquipmentId.HasValue || input.EquipmentId <= 0)
            return (false, "Не выбрано оборудование");

        if (string.IsNullOrWhiteSpace(input.OrderType))
            return (false, "Не указан тип заявки");

        if (string.IsNullOrWhiteSpace(input.Description))
            return (false, "Не заполнено описание работ");

        if (input.OrderType == "аварийная" && string.IsNullOrWhiteSpace(input.FailureReason))
            return (false, "Причина обязательна для аварийных заявок");

        if (!input.PlannedStart.HasValue || !input.PlannedEnd.HasValue)
            return (false, "Не указаны плановые даты");

        if (input.PlannedStart.Value < now.AddMinutes(-1))
            return (false, "Плановое начало не может быть в прошлом");

        if (input.PlannedEnd <= input.PlannedStart)
            return (false, "Плановое окончание работы должно быть позже планового начала");

        return (true, string.Empty);
    }

    /// <summary>
    /// Рассчитывает общую стоимость списка материалов с проверкой на неотрицательные значения количества и цены.
    /// </summary>
    public static decimal CalculateTotalMaterialCost(IEnumerable<MaterialCostItem>? materials)
    {
        if (materials == null)
            return 0m;

        decimal total = 0m;
        foreach (var item in materials)
        {
            if (item.Quantity < 0)
                throw new ArgumentOutOfRangeException(nameof(materials), "Количество материала не может быть отрицательным");

            if (item.UnitPrice < 0)
                throw new ArgumentOutOfRangeException(nameof(materials), "Цена материала не может быть отрицательной");

            total += item.Quantity * item.UnitPrice;
        }

        return Math.Round(total, 2);
    }
}
