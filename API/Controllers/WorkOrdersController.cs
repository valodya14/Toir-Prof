using API.Entities;
using API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers;

/// <summary>
/// Контроллер управления заявками на ремонт и обслуживание (создание, назначение бригад, завершение со списанием материалов и закрытие).
/// </summary>
[Authorize]
[Route("api/work-orders")]
public class WorkOrdersController(DbRch2027FdbContext db) : BaseApiController
{
    public record CreateWorkOrderDto(
        int EquipmentId,
        string OrderType,
        string Priority,
        string Description,
        string? FailureReason,
        DateTime PlannedStart,
        DateTime PlannedEnd,
        int? BrigadeId
    );

    public record AssignBrigadeDto(int BrigadeId);
    public record MaterialItemDto(int MaterialId, decimal Quantity, string? Comment);
    public record CompleteOrderDto(string CompletionReport, List<MaterialItemDto> Materials);

    /// <summary>
    /// Возвращает постраничный список заявок с учетом прав доступа роли (цех мастера или бригада рабочего) и фильтров.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? workshop_id,
        [FromQuery] string? status,
        [FromQuery] string? priority,
        [FromQuery] string? type,
        [FromQuery] DateTime? date_from,
        [FromQuery] DateTime? date_to,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25)
    {
        if (CurrentUserRole == "master" && workshop_id.HasValue && workshop_id != CurrentWorkshopId)
            return StatusCode(403, ApiResponse<object>.Fail("Нет доступа к заявкам другого цеха", "FORBIDDEN"));

        var query = db.WorkOrders
            .Include(w => w.Equipment).ThenInclude(e => e.Workshop)
            .Include(w => w.Brigade)
            .AsQueryable();

        // Разграничение видимости заявок: мастер видит свой цех, рабочий — только заявки своей бригады
        if (CurrentUserRole == "master" && CurrentWorkshopId.HasValue)
            query = query.Where(w => w.Equipment.WorkshopId == CurrentWorkshopId.Value);
        else if (workshop_id.HasValue)
            query = query.Where(w => w.Equipment.WorkshopId == workshop_id.Value);

        if (CurrentUserRole == "worker" && CurrentBrigadeId.HasValue)
            query = query.Where(w => w.BrigadeId == CurrentBrigadeId.Value);

        // Применение пользовательских фильтров и поиска по номеру заявки или инвентарному номеру
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(w => w.Status == status);
        if (!string.IsNullOrWhiteSpace(priority)) query = query.Where(w => w.Priority == priority);
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(w => w.OrderType == type);
        if (date_from.HasValue) query = query.Where(w => w.CreatedAt >= date_from.Value);
        if (date_to.HasValue) query = query.Where(w => w.CreatedAt <= date_to.Value);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(w => w.OrderNumber.Contains(search) || w.Equipment.InventoryNumber.Contains(search));

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(w => w.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(w => new
            {
                w.Id,
                w.OrderNumber,
                equipment_name = $"{w.Equipment.EquipmentName} ({w.Equipment.InventoryNumber})",
                workshop_name = w.Equipment.Workshop.WorkshopName,
                w.OrderType,
                w.Priority,
                w.Status,
                brigade_name = w.Brigade != null ? w.Brigade.BrigadeName : null,
                w.CreatedAt,
                w.PlannedStart,
                w.PlannedEnd
            })
            .ToListAsync();

        return Ok(ApiResponse<object>.Ok(new { total, page, pageSize, items }));
    }

    /// <summary>
    /// Возвращает детальную информацию по заявке, списанные материалы и хронологию изменений из журнала аудита.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var wo = await db.WorkOrders
            .Include(w => w.Equipment)
            .Include(w => w.Brigade)
            .Include(w => w.WorkOrderMaterials).ThenInclude(m => m.Material)
            .FirstOrDefaultAsync(w => w.Id == id);

        if (wo == null)
            return NotFound(ApiResponse<object>.Fail("Заявка не найдена", "NOT_FOUND"));

        var timeline = await db.AuditLogs
            .Where(a => a.EntityType == "work_order" && a.EntityId == id)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync();

        return Ok(ApiResponse<object>.Ok(new { work_order = wo, timeline }));
    }

    /// <summary>
    /// Создает новую заявку на ремонт с автоматической генерацией номера и проверкой причины отказа для аварийных заявок.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "master,engineer,admin")]
    public async Task<IActionResult> Create([FromBody] CreateWorkOrderDto dto)
    {
        if (dto.OrderType == "аварийная" && string.IsNullOrWhiteSpace(dto.FailureReason))
            return BadRequest(ApiResponse<object>.Fail("Поле failure_reason обязательно для аварийных заявок", "VALIDATION_ERROR"));

        var equipment = await db.Equipments.FindAsync(dto.EquipmentId);
        if (equipment == null)
            return NotFound(ApiResponse<object>.Fail("Оборудование не найдено", "NOT_FOUND"));

        if (CurrentUserRole == "master" && equipment.WorkshopId != CurrentWorkshopId)
            return StatusCode(403, ApiResponse<object>.Fail("Нельзя создать заявку на оборудование чужого цеха", "FORBIDDEN"));

        // Генерация номера заявки формата Z-ГГГГ-0001
        var year = DateTime.Now.Year;
        var countThisYear = await db.WorkOrders.CountAsync(w => w.CreatedAt.Year == year);
        var orderNumber = $"Z-{year}-{(countThisYear + 1):D4}";

        var wo = new WorkOrder
        {
            OrderNumber = orderNumber,
            EquipmentId = dto.EquipmentId,
            OrderType = dto.OrderType,
            Priority = dto.Priority,
            Status = "создана",
            Description = dto.Description,
            FailureReason = dto.FailureReason,
            CreatedBy = CurrentUserId,
            BrigadeId = dto.BrigadeId,
            CreatedAt = DateTime.Now,
            PlannedStart = dto.PlannedStart,
            PlannedEnd = dto.PlannedEnd
        };

        db.WorkOrders.Add(wo);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = wo.Id }, ApiResponse<object>.Ok(wo, "Заявка создана"));
    }

    /// <summary>
    /// Назначает ремонтную бригаду на заявку с проверкой отсутствия пересечений по времени с другими активными заявками.
    /// </summary>
    [HttpPost("{id:int}/assign")]
    [Authorize(Roles = "master,engineer,admin")]
    public async Task<IActionResult> AssignBrigade(int id, [FromBody] AssignBrigadeDto dto)
    {
        var wo = await db.WorkOrders.FindAsync(id);
        if (wo == null)
            return NotFound(ApiResponse<object>.Fail("Заявка не найдена", "NOT_FOUND"));

        // Проверка занятости выбранной бригады в плановый интервал времени данной заявки
        var hasConflict = await db.WorkOrders.AnyAsync(other =>
            other.Id != id &&
            other.BrigadeId == dto.BrigadeId &&
            other.Status != "выполнена" &&
            other.Status != "закрыта" &&
            other.Status != "отменена" &&
            other.PlannedStart < wo.PlannedEnd &&
            other.PlannedEnd > wo.PlannedStart);

        if (hasConflict)
            return Conflict(ApiResponse<object>.Fail("Бригада уже занята на другой заявке в этот период времени", "BRIGADE_BUSY"));

        var oldStatus = wo.Status;
        wo.BrigadeId = dto.BrigadeId;
        wo.Status = "назначена";

        // Фиксация смены статуса в журнале аудита
        db.AuditLogs.Add(new AuditLog
        {
            UserId = CurrentUserId,
            EntityType = "work_order",
            EntityId = wo.Id,
            ActionType = "STATUS_CHANGE",
            OldValue = oldStatus,
            NewValue = "назначена"
        });

        await db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(wo, "Бригада назначена"));
    }
    /// <summary>
    /// Завершает выполнение ремонтных работ, фиксирует отчет и в рамках транзакции списывает использованные материалы со склада.
    /// </summary>
    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = "master,worker,admin")]
    public async Task<IActionResult> Complete(int id, [FromBody] CompleteOrderDto dto)
    {
        // Открытие транзакции для атомарного списания материалов и обновления статуса заявки
        await using var tx = await db.Database.BeginTransactionAsync();

        var wo = await db.WorkOrders.FindAsync(id);
        if (wo == null)
            return NotFound(ApiResponse<object>.Fail("Заявка не найдена", "NOT_FOUND"));

        // Проверка остатков и списание каждого использованного материала
        foreach (var item in dto.Materials)
        {
            var material = await db.Materials.FindAsync(item.MaterialId);
            if (material == null)
                return NotFound(ApiResponse<object>.Fail($"Материал ID={item.MaterialId} не найден", "NOT_FOUND"));

            if (material.StockQuantity < item.Quantity)
                return BadRequest(ApiResponse<object>.Fail($"Недостаточно материала '{material.MaterialName}' на складе (доступно: {material.StockQuantity})", "INSUFFICIENT_STOCK"));

            material.StockQuantity -= item.Quantity;

            db.WorkOrderMaterials.Add(new WorkOrderMaterial
            {
                WorkOrderId = wo.Id,
                MaterialId = material.Id,
                Quantity = item.Quantity,
                HistoricalPrice = material.UnitPrice,
                CommentText = item.Comment,
                WrittenOffAt = DateTime.Now
            });
        }

        wo.CompletionReport = dto.CompletionReport;
        wo.ActualStart ??= wo.CreatedAt;
        wo.ActualEnd = DateTime.Now;
        wo.Status = "выполнена";

        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return Ok(ApiResponse<object>.Ok(wo, "Работы завершены, материалы списаны"));
    }

    /// <summary>
    /// Окончательно закрывает заявку, рассчитывает фактические часы простоя, возвращает станок в работу и обновляет график ТО.
    /// </summary>
    [HttpPost("{id:int}/close")]
    [Authorize(Roles = "master,admin")]
    public async Task<IActionResult> Close(int id)
    {
        var wo = await db.WorkOrders.Include(w => w.Equipment).FirstOrDefaultAsync(w => w.Id == id);
        if (wo == null)
            return NotFound(ApiResponse<object>.Fail("Заявка не найдена", "NOT_FOUND"));

        // Расчет фактического периода и длительности простоя оборудования
        var start = wo.ActualStart ?? wo.CreatedAt;
        var end = DateTime.Now > start ? DateTime.Now : start.AddMinutes(1);

        wo.Status = "закрыта";
        wo.ActualStart = start;
        wo.ActualEnd = end;
        wo.DowntimeHours = Math.Round((decimal)(end - start).TotalHours, 2);

        // Возврат оборудования в рабочий статус после ремонта
        if (wo.Equipment != null && (wo.Equipment.Status == "в ремонте" || wo.Equipment.Status == "в простое"))
            wo.Equipment.Status = "в работе";

        // Если заявка была создана по графику планового ТО, отмечаем пункт графика выполненным
        if (wo.ScheduleId.HasValue)
        {
            var sched = await db.ScheduleOfPlannedMros.FindAsync(wo.ScheduleId.Value);
            if (sched != null) sched.Status = "выполнено";
        }

        await db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(wo, "Заявка закрыта, простой пересчитан"));
    }
}
