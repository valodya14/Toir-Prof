using System;
using System.Collections.Generic;
using DesktopApp.Services;
using Xunit;

namespace DesktopApp.Tests;

/// <summary>
/// Модульные тесты (xUnit) для проверки бизнес-логики расчетов и валидации ремонтных заявок в калькуляторе WorkOrderCalculator.
/// </summary>
public class WorkOrderTests
{
    /// <summary>
    /// Проверяет корректность расчета длительности простоя оборудования в часах при валидном интервале дат (4.5 часа).
    /// </summary>
    [Fact]
    public void Test1_CalculateDowntimeHours_ValidDates_ReturnsExactHours()
    {
        // Подготовка входных данных (интервал с 09:00 до 13:30)
        var start = new DateTime(2027, 3, 10, 9, 0, 0);
        var end = new DateTime(2027, 3, 10, 13, 30, 0);

        // Выполнение тестируемого метода
        var result = WorkOrderCalculator.CalculateDownTimeHours(start, end);

        // Проверка точного совпадения результата
        Assert.Equal(4.50m, result);
    }

    /// <summary>
    /// Проверяет выброс исключения ArgumentException, если дата окончания ремонта раньше даты начала.
    /// </summary>
    [Fact]
    public void Test2_CalculateDowntimeHours_EndBeforeStart_ThrowsArgumentException()
    {
        var start = new DateTime(2027, 3, 10, 14, 0, 0);
        var end = new DateTime(2027, 3, 10, 10, 0, 0);

        Assert.Throws<ArgumentException>(() => WorkOrderCalculator.CalculateDownTimeHours(start, end));
    }

    /// <summary>
    /// Проверяет, что валидация отклоняет аварийную заявку без указанной причины отказа.
    /// </summary>
    [Fact]
    public void Test3_ValidateWorkOrder_EmergencyWithoutFailureReason_ReturnsInvalid()
    {
        // Создание аварийной заявки с пустым полем FailureReason
        var input = new WorkOrderValidationInput(
            EquipmentId: 1,
            OrderType: "аварийная",
            Description: "Остановка шпинделя",
            FailureReason: null,
            PlannedStart: new DateTime(2027, 3, 10, 10, 0, 0),
            PlannedEnd: new DateTime(2027, 3, 10, 14, 0, 0)
        );

        var (isValid, error) = WorkOrderCalculator.ValidateWorkOrder(input);

        // Ожидается отрицательный результат проверки и упоминание причины отказа в тексте ошибки
        Assert.False(isValid);
        Assert.Contains("причина отказа", error);
    }

    /// <summary>
    /// Проверяет правильность подсчета суммарной стоимости списанных материалов (2*850 + 4*1200 + 1*800 = 7300).
    /// </summary>
    [Fact]
    public void Test4_CalculateTotalMaterialCost_ValidList_Returns7300()
    {
        var materials = new List<MaterialCostItem>
        {
            new("Подшипник 6-205", 2m, 850.00m),
            new("Ремень приводной", 4m, 1200.00m),
            new("Фильтр и масло", 1m, 800.00m)
        };

        var total = WorkOrderCalculator.CalculateTotalMaterialCost(materials);

        Assert.Equal(7300.00m, total);
    }

    /// <summary>
    /// Проверяет выброс исключения ArgumentOutOfRangeException при попытке рассчитать стоимость с отрицательным количеством материала.
    /// </summary>
    [Fact]
    public void Test5_CalculateTotalMaterialCost_NegativeQuantity_ThrowsException()
    {
        var materials = new List<MaterialCostItem>
        {
            new("Подшипник 6-205", -1m, 850.00m)
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => WorkOrderCalculator.CalculateTotalMaterialCost(materials));
    }
}
