using System;
using System.Collections.Generic;
using DesktopApp.Services;
using Xunit;

namespace DesktopApp.Tests;

/// <summary>
/// Модульные тесты (xUnit) бизнес-логики расчётов и валидации ремонтных заявок.
/// </summary>
public class WorkOrderTests : IDisposable
{
    private DateTime _baseReferenceTime;
    private List<MaterialCostItem> _materialsBuffer;

    /// <summary>
    /// Инициализация чистого состояния перед каждым тестом (SetUp).
    /// </summary>
    public WorkOrderTests()
    {
        _baseReferenceTime = new DateTime(2027, 3, 10, 9, 0, 0);
        _materialsBuffer = new List<MaterialCostItem>();
    }

    /// <summary>
    /// Сброс состояния после завершения каждого теста (TearDown).
    /// </summary>
    public void Dispose()
    {
        _materialsBuffer.Clear();
    }

    /// <summary>
    /// Тест №1а: Расчёт времени простоя для корректных дат и обработка null-значений.
    /// </summary>
    [Fact]
    public void CalculateDownTimeHours_ValidAndNullDates_ReturnsExpectedHours()
    {
        // Arrange
        var start = _baseReferenceTime;
        var end = _baseReferenceTime.AddHours(4).AddMinutes(30);

        // Act
        var validHours = WorkOrderCalculator.CalculateDownTimeHours(start, end);
        var nullStartHours = WorkOrderCalculator.CalculateDownTimeHours(null, end);
        var nullEndHours = WorkOrderCalculator.CalculateDownTimeHours(start, null);

        // Assert
        Assert.Equal(4.50m, validHours);
        Assert.Equal(0m, nullStartHours);
        Assert.Equal(0m, nullEndHours);
    }

    /// <summary>
    /// Тест №1б: Расчёт времени простоя при дате окончания раньше даты начала.
    /// </summary>
    [Fact]
    public void CalculateDownTimeHours_EndBeforeStart_ThrowsArgumentException()
    {
        // Arrange
        var start = _baseReferenceTime.AddHours(5);
        var end = _baseReferenceTime;

        // Act
        var exception = Record.Exception(() => WorkOrderCalculator.CalculateDownTimeHours(start, end));

        // Assert
        Assert.NotNull(exception);
        Assert.IsType<ArgumentException>(exception);
        Assert.Contains("не может быть раньше", exception.Message);
    }

    /// <summary>
    /// Тест №2а: Валидация полностью корректной заявки и проверка отсутствия обязательных полей.
    /// </summary>
    [Fact]
    public void ValidateWorkOrder_ValidAndMissingRequiredFields_ReturnsExpectedValidationResult()
    {
        // Arrange
        var validOrder = new WorkOrderValidationInput(
            EquipmentId: 1,
            OrderType: "плановая",
            Description: "Плановое техническое обслуживание ТО-1",
            FailureReason: null,
            PlannedStart: _baseReferenceTime.AddHours(1),
            PlannedEnd: _baseReferenceTime.AddHours(5)
        );
        var missingEquipmentOrder = validOrder with { EquipmentId = null };
        var emptyDescriptionOrder = validOrder with { Description = "   " };

        // Act
        var validResult = WorkOrderCalculator.ValidateWorkOrder(validOrder, _baseReferenceTime);
        var missingEqResult = WorkOrderCalculator.ValidateWorkOrder(missingEquipmentOrder, _baseReferenceTime);
        var emptyDescResult = WorkOrderCalculator.ValidateWorkOrder(emptyDescriptionOrder, _baseReferenceTime);

        // Assert
        Assert.True(validResult.IsValid);
        Assert.Equal(string.Empty, validResult.ErrorMessage);
        Assert.False(missingEqResult.IsValid);
        Assert.Contains("оборудование", missingEqResult.ErrorMessage);
        Assert.False(emptyDescResult.IsValid);
        Assert.Contains("описание", emptyDescResult.ErrorMessage);
    }

    /// <summary>
    /// Тест №2б: Валидация аварийной заявки без причины отказа и проверка некорректных плановых дат.
    /// </summary>
    [Fact]
    public void ValidateWorkOrder_EmergencyWithoutReasonAndInvalidDates_ReturnsValidationErrors()
    {
        // Arrange
        var emergencyNoReason = new WorkOrderValidationInput(
            EquipmentId: 2,
            OrderType: "аварийная",
            Description: "Внезапная остановка главного привода",
            FailureReason: null,
            PlannedStart: _baseReferenceTime.AddHours(1),
            PlannedEnd: _baseReferenceTime.AddHours(3)
        );
        var endBeforeStartOrder = emergencyNoReason with
        {
            FailureReason = "Обрыв ремня",
            PlannedStart = _baseReferenceTime.AddHours(4),
            PlannedEnd = _baseReferenceTime.AddHours(2)
        };
        var startInPastOrder = emergencyNoReason with
        {
            FailureReason = "Обрыв ремня",
            PlannedStart = _baseReferenceTime.AddHours(-2),
            PlannedEnd = _baseReferenceTime.AddHours(2)
        };

        // Act
        var emergencyResult = WorkOrderCalculator.ValidateWorkOrder(emergencyNoReason, _baseReferenceTime);
        var endBeforeStartResult = WorkOrderCalculator.ValidateWorkOrder(endBeforeStartOrder, _baseReferenceTime);
        var pastStartResult = WorkOrderCalculator.ValidateWorkOrder(startInPastOrder, _baseReferenceTime);

        // Assert
        Assert.False(emergencyResult.IsValid);
        Assert.Equal("Причина обязательна для аварийных заявок", emergencyResult.ErrorMessage);
        Assert.False(endBeforeStartResult.IsValid);
        Assert.Contains("позже планового начала", endBeforeStartResult.ErrorMessage);
        Assert.False(pastStartResult.IsValid);
        Assert.Contains("в прошлом", pastStartResult.ErrorMessage);
    }

    /// <summary>
    /// Тест №3: Расчёт стоимости материалов (несколько позиций = 7300.00, пустой список, нулевое и отрицательное количество).
    /// </summary>
    [Fact]
    public void CalculateTotalMaterialCost_MultipleEmptyZeroAndNegativeItems_ReturnsAccurateTotalOrThrows()
    {
        // Arrange
        _materialsBuffer.AddRange(new[]
        {
            new MaterialCostItem("Подшипник 6-205", 2m, 850.00m),
            new MaterialCostItem("Ремень приводной", 4m, 1200.00m),
            new MaterialCostItem("Фильтр и масло", 1m, 800.00m),
            new MaterialCostItem("Шайба стопорная (нулевой расход)", 0m, 500.00m)
        });
        var emptyList = new List<MaterialCostItem>();
        var negativeQtyList = new List<MaterialCostItem> { new("Подшипник 6-205", -1m, 850.00m) };
        var negativePriceList = new List<MaterialCostItem> { new("Подшипник 6-205", 1m, -100.00m) };

        // Act
        var totalCost = WorkOrderCalculator.CalculateTotalMaterialCost(_materialsBuffer);
        var emptyCost = WorkOrderCalculator.CalculateTotalMaterialCost(emptyList);
        var qtyEx = Record.Exception(() => WorkOrderCalculator.CalculateTotalMaterialCost(negativeQtyList));
        var priceEx = Record.Exception(() => WorkOrderCalculator.CalculateTotalMaterialCost(negativePriceList));

        // Assert
        Assert.Equal(7300.00m, totalCost);
        Assert.Equal(0m, emptyCost);
        Assert.IsType<ArgumentOutOfRangeException>(qtyEx);
        Assert.IsType<ArgumentOutOfRangeException>(priceEx);
    }
}
