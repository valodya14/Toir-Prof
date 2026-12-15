using API.Entities;
using API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers;

/// <summary>
/// Контроллер аналитики и сводных показателей по работе оборудования и ремонтных бригад.
/// </summary>
[Authorize]
[Route("api/analytics")]
public class AnalyticsController(DbRch2027FdbContext db) : BaseApiController
{
    /// <summary>
    /// Возвращает оперативную сводку (KPI) для главной панели мониторинга.
    /// </summary>
    [HttpGet("dashboard-summary")]
    public async Task<IActionResult> GetDashboardSummary()
    {
        var today = DateTime.Today;
        var equipments = await db.Equipments.ToListAsync();
        var orders = await db.WorkOrders.ToListAsync();
        var schedules = await db.ScheduleOfPlannedMros.ToListAsync();

        // Подсчет основных показателей по оборудованию и заявкам
        var totalEq = equipments.Count;
        var inRepair = equipments.Count(e => e.Status == "в ремонте");
        var activeOrders = orders.Count(w => w.Status != "закрыта" && w.Status != "отменена" && w.Status != "выполнена");
        var completedOrders = orders.Count(w => w.Status == "выполнена" || w.Status == "закрыта");
        var overdueOrders = orders.Count(w => w.PlannedEnd < DateTime.Now && w.Status != "выполнена" && w.Status != "закрыта" && w.Status != "отменена");
        var todayOrders = orders.Count(w => w.CreatedAt >= today);
        var totalDowntime = orders.Sum(w => w.DowntimeHours);

        // Расчет среднего времени выполнения заявок по фактическим датам начала и окончания
        var closedWithDates = orders.Where(w => w.ActualStart != null && w.ActualEnd != null).ToList();
        var avgHours = closedWithDates.Count > 0
            ? Math.Round(closedWithDates.Average(x => (x.ActualEnd!.Value - x.ActualStart!.Value).TotalHours), 1)
            : 0;

        // Расчет процента выполнения графика планового ТО
        var totalSched = schedules.Count;
        var doneSched = schedules.Count(s => s.Status == "выполнено");
        var mroCompletionRate = totalSched > 0 ? Math.Round((double)doneSched / totalSched * 100, 1) : 100.0;

        return Ok(ApiResponse<object>.Ok(new
        {
            total_equipment = totalEq,
            in_repair_equipment = inRepair,
            active_orders = activeOrders,
            completed_orders = completedOrders,
            overdue_orders = overdueOrders,
            today_orders = todayOrders,
            total_downtime_hours = totalDowntime,
            avg_completion_hours = avgHours,
            mro_completion_percent = mroCompletionRate
        }));
    }

    /// <summary>
    /// Формирует данные для графиков (распределение оборудования по статусам, заявок по цехам и типам).
    /// </summary>
    [HttpGet("charts")]
    public async Task<IActionResult> GetCharts([FromQuery] int? workshop_id, [FromQuery] string period = "month")
    {
        // Определение начальной даты выборки в зависимости от выбранного периода
        var fromDate = period switch
        {
            "day" => DateTime.Today,
            "week" => DateTime.Today.AddDays(-7),
            _ => DateTime.Today.AddMonths(-1)
        };

        var eqList = await db.Equipments.ToListAsync();
        var woList = await db.WorkOrders
            .Include(w => w.Equipment)
            .ThenInclude(e => e.Workshop)
            .Where(w => w.CreatedAt >= fromDate)
            .ToListAsync();

        // Фильтрация по конкретному цеху, если передан его идентификатор
        if (workshop_id.HasValue)
        {
            eqList = eqList.Where(e => e.WorkshopId == workshop_id.Value).ToList();
            woList = woList.Where(w => w.Equipment.WorkshopId == workshop_id.Value).ToList();
        }

        // Группировка данных для построения диаграмм
        var equipmentByStatus = eqList
            .GroupBy(e => e.Status)
            .Select(g => new { status = g.Key, count = g.Count() })
            .ToList();

        var ordersByWorkshop = woList
            .GroupBy(w => w.Equipment.Workshop.WorkshopName)
            .Select(g => new { workshop = g.Key, count = g.Count() })
            .ToList();

        var ordersByType = woList
            .GroupBy(w => w.OrderType)
            .Select(g => new { type = g.Key, count = g.Count() })
            .ToList();

        return Ok(ApiResponse<object>.Ok(new
        {
            equipment_by_status = equipmentByStatus,
            orders_by_workshop = ordersByWorkshop,
            orders_by_type = ordersByType
        }));
    }

    /// <summary>
    /// Возвращает динамику простоев, топ-5 проблемного оборудования и рейтинг эффективности бригад.
    /// </summary>
    [HttpGet("downtime-dynamics")]
    public async Task<IActionResult> GetDowntimeAndBrigades([FromQuery] DateTime? date_from, [FromQuery] DateTime? date_to)
    {
        var start = date_from ?? DateTime.Today.AddMonths(-3);
        var end = date_to ?? DateTime.Now;

        var orders = await db.WorkOrders
            .Include(w => w.Equipment)
            .Include(w => w.Brigade)
            .Where(w => w.CreatedAt >= start && w.CreatedAt <= end)
            .ToListAsync();

        // Ежедневная динамика часов простоя и количества заявок
        var dynamics = orders
            .GroupBy(w => w.CreatedAt.Date)
            .OrderBy(g => g.Key)
            .Select(g => new { date = g.Key.ToString("yyyy-MM-dd"), downtime_hours = g.Sum(x => x.DowntimeHours), orders_count = g.Count() })
            .ToList();

        // Топ-5 единиц оборудования с наибольшим суммарным временем простоя
        var topEquipment = orders
            .GroupBy(w => new { w.Equipment.InventoryNumber, w.Equipment.EquipmentName })
            .Select(g => new
            {
                equipment = $"{g.Key.EquipmentName} ({g.Key.InventoryNumber})",
                downtime_hours = g.Sum(x => x.DowntimeHours)
            })
            .OrderByDescending(x => x.downtime_hours)
            .Take(5)
            .ToList();

        // Рейтинг ремонтных бригад по числу завершенных заявок и среднему времени простоя
        var brigadeRating = orders
            .Where(w => w.Brigade != null)
            .GroupBy(w => w.Brigade!.BrigadeName)
            .Select(g => new
            {
                brigade_name = g.Key,
                completed_count = g.Count(x => x.Status == "выполнена" || x.Status == "закрыта"),
                avg_hours = Math.Round(g.Average(x => (double)x.DowntimeHours), 2)
            })
            .OrderByDescending(x => x.completed_count)
            .ToList();

        return Ok(ApiResponse<object>.Ok(new
        {
            dynamics,
            top_equipment_downtime = topEquipment,
            brigade_rating = brigadeRating
        }));
    }
}
