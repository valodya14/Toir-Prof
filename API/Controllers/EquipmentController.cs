using API.Entities;
using API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers;

/// <summary>
/// Контроллер управления парком оборудования (просмотр, добавление, редактирование, списание/удаление).
/// </summary>
[Authorize]
[Route("api/equipment")]
public class EquipmentController(DbRch2027FdbContext db) : BaseApiController
{
    /// <summary>
    /// Модель входных данных для создания и обновления карточки оборудования.
    /// </summary>
    public record EquipmentDto(
        string InventoryNumber,
        string EquipmentName,
        string EquipmentModel,
        string? SerialNumber,
        string? Manufacturer,
        DateTime EntryDate,
        DateTime StartedAt,
        DateTime? DecommissionedAt,
        string Status,
        int WorkshopId
    );

    /// <summary>
    /// Возвращает постраничный список оборудования с фильтрацией по цеху, статусу, модели и поисковой строке.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? workshop_id,
        [FromQuery] string? status,
        [FromQuery] string? model,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25)
    {
        // Мастер цеха имеет доступ только к оборудованию своего цеха
        if (CurrentUserRole == "master" && workshop_id.HasValue && workshop_id != CurrentWorkshopId)
            return StatusCode(403, ApiResponse<object>.Fail("Нет доступа к оборудованию другого цеха", "FORBIDDEN"));

        var query = db.Equipments.Include(e => e.Workshop).AsQueryable();

        // Ограничение выборки по цеху для мастера или по переданному фильтру
        if (CurrentUserRole == "master" && CurrentWorkshopId.HasValue)
            query = query.Where(e => e.WorkshopId == CurrentWorkshopId.Value);
        else if (workshop_id.HasValue)
            query = query.Where(e => e.WorkshopId == workshop_id.Value);

        // Применение дополнительных фильтров поиска
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(e => e.Status == status);
        if (!string.IsNullOrWhiteSpace(model)) query = query.Where(e => e.EquipmentModel.Contains(model));
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(e => e.InventoryNumber.Contains(search) || e.EquipmentName.Contains(search));

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(e => e.InventoryNumber)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new
            {
                e.Id,
                e.InventoryNumber,
                e.EquipmentName,
                e.EquipmentModel,
                e.Status,
                e.EntryDate,
                e.StartedAt,
                e.WorkshopId,
                workshop_name = e.Workshop.WorkshopName
            })
            .ToListAsync();

        return Ok(ApiResponse<object>.Ok(new { total, page, pageSize, items }));
    }

    /// <summary>
    /// Возвращает подробную карточку станка вместе с историей смены статусов и списком заявок на ремонт.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var eq = await db.Equipments
            .Include(e => e.Workshop)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (eq == null)
            return NotFound(ApiResponse<object>.Fail("Оборудование не найдено", "NOT_FOUND"));

        if (CurrentUserRole == "master" && eq.WorkshopId != CurrentWorkshopId)
            return StatusCode(403, ApiResponse<object>.Fail("Нет доступа к оборудованию другого цеха", "FORBIDDEN"));

        // Загрузка истории изменений статусов и связанных ремонтных заявок
        var statusHistory = await db.EquipmentStatusHistories
            .Where(h => h.EquipmentId == id)
            .OrderByDescending(h => h.ChangedAt)
            .ToListAsync();

        var workOrders = await db.WorkOrders
            .Where(w => w.EquipmentId == id)
            .OrderByDescending(w => w.CreatedAt)
            .ToListAsync();

        return Ok(ApiResponse<object>.Ok(new { equipment = eq, status_history = statusHistory, work_orders = workOrders }));
    }

    /// <summary>
    /// Регистрирует новую единицу оборудования в системе.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "master,engineer,admin")]
    public async Task<IActionResult> Create([FromBody] EquipmentDto dto)
    {
        if (CurrentUserRole == "master" && dto.WorkshopId != CurrentWorkshopId)
            return StatusCode(403, ApiResponse<object>.Fail("Нельзя добавить оборудование в чужой цех", "FORBIDDEN"));

        var eq = new Equipment
        {
            InventoryNumber = dto.InventoryNumber,
            EquipmentName = dto.EquipmentName,
            EquipmentModel = dto.EquipmentModel,
            SerialNumber = dto.SerialNumber,
            Manufacturer = dto.Manufacturer,
            EntryDate = dto.EntryDate.Date,
            StartedAt = dto.StartedAt.Date,
            DecommissionedAt = dto.DecommissionedAt?.Date,
            Status = dto.Status,
            WorkshopId = dto.WorkshopId,
            CreatedAt = DateTime.Now
        };

        db.Equipments.Add(eq);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = eq.Id }, ApiResponse<object>.Ok(eq, "Оборудование добавлено"));
    }

    /// <summary>
    /// Обновляет параметры оборудования и фиксирует изменение его статуса в журнале истории.
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "master,engineer,admin")]
    public async Task<IActionResult> Update(int id, [FromBody] EquipmentDto dto)
    {
        var eq = await db.Equipments.FindAsync(id);
        if (eq == null)
            return NotFound(ApiResponse<object>.Fail("Оборудование не найдено", "NOT_FOUND"));

        if (CurrentUserRole == "master" && eq.WorkshopId != CurrentWorkshopId)
            return StatusCode(403, ApiResponse<object>.Fail("Нет доступа к оборудованию другого цеха", "FORBIDDEN"));

        // Если статус изменился, записываем событие в историю состояний
        if (eq.Status != dto.Status)
        {
            db.EquipmentStatusHistories.Add(new EquipmentStatusHistory
            {
                EquipmentId = eq.Id,
                OldStatus = eq.Status,
                NewStatus = dto.Status,
                ChangedAt = DateTime.Now,
                ChangedBy = CurrentUserId
            });
        }

        eq.InventoryNumber = dto.InventoryNumber;
        eq.EquipmentName = dto.EquipmentName;
        eq.EquipmentModel = dto.EquipmentModel;
        eq.SerialNumber = dto.SerialNumber;
        eq.Manufacturer = dto.Manufacturer;
        eq.EntryDate = dto.EntryDate.Date;
        eq.StartedAt = dto.StartedAt.Date;
        eq.DecommissionedAt = dto.DecommissionedAt?.Date;
        eq.Status = dto.Status;
        eq.WorkshopId = dto.WorkshopId;
        eq.UpdatedAt = DateTime.Now;

        await db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(eq, "Данные оборудования обновлены"));
    }

    /// <summary>
    /// Удаляет оборудование, если с ним не связаны ремонтные заявки и записи планового ТО.
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "master,engineer,admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var eq = await db.Equipments.FindAsync(id);
        if (eq == null)
            return NotFound(ApiResponse<object>.Fail("Оборудование не найдено", "NOT_FOUND"));

        // Проверка ссылочной целостности перед удалением
        var hasRelated = await db.WorkOrders.AnyAsync(w => w.EquipmentId == id) ||
                         await db.ScheduleOfPlannedMros.AnyAsync(s => s.EquipmentId == id);

        if (hasRelated)
            return Conflict(ApiResponse<object>.Fail("Невозможно удалить оборудование со связанными заявками или графиком ТО", "HAS_RELATED_RECORDS"));

        db.Equipments.Remove(eq);
        await db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(new { id }, "Оборудование удалено"));
    }
}
