using System;
using System.Collections.Generic;
using DesktopApp.Services;
using Xunit;

namespace DesktopApp.Tests;

public class WorkOrderTests
{
    [Fact]
    public void Test1_CalculateDowntimeHours_ValidDates_ReturnsExactHours()
    {
        var start = new DateTime(2027, 3, 10, 9, 0, 0);
        var end = new DateTime(2027, 3, 10, 13, 30, 0);

        var result = WorkOrderCalculator.CalculateDownTimeHours(start, end);

        Assert.Equal(4.50m, result);
    }

    [Fact]
    public void Test2_CalculateDowntimeHours_EndBeforeStart_ThrowsArgumentException()
    {
        var start = new DateTime(2027, 3, 10, 14, 0, 0);
        var end = new DateTime(2027, 3, 10, 10, 0, 0);

        Assert.Throws<ArgumentException>(() => WorkOrderCalculator.CalculateDownTimeHours(start, end));
    }

    [Fact]
    public void Test3_ValidateWorkOrder_EmergencyWithoutFailureReason_ReturnsInvalid()
    {
        var input = new WorkOrderValidationInput(
            EquipmentId: 1,
            OrderType: "аварийная",
            Description: "Остановка шпинделя",
            FailureReason: null,
            PlannedStart: new DateTime(2027, 3, 10, 10, 0, 0),
            PlannedEnd: new DateTime(2027, 3, 10, 14, 0, 0)
        );

        var (isValid, error) = WorkOrderCalculator.ValidateWorkOrder(input);

        Assert.False(isValid);
        Assert.Contains("причина отказа", error); 
    }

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
