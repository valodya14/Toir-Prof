using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using API.Entities;
using API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers
{
    /// <summary>
    /// Контроллер управления графиком планово-предупредительного технического обслуживания (ТО).
    /// </summary>
    [Authorize]
    [Route("api/schedule")]
    public class ScheduleController(DbRch2027FdbContext db) : BaseApiController
    {
        /// <summary>
        /// Модель данных для добавления новой записи в график планового ТО.
        /// </summary>
        public record CreateScheduleDto(int EquipmentId, int MroTypeId, DateTime PlannedDate, int? ResponsibleBrigadeId);

        /// <summary>
        /// Возвращает график планового ТО с фильтрацией по цеху и диапазону дат, вычисляя признаки просрочки и скорого наступления.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? workshop_id, [FromQuery] DateTime? date_from, [FromQuery] DateTime? date_to)
        {
            var today = DateTime.Today;
            var query = db.ScheduleOfPlannedMros
                .Include(s => s.Equipment)
                .Include(s => s.MroType)
                .Include(s => s.ResponsibleBrigade)
                .AsQueryable();

            // Ограничение выборки по цеху для мастера или по выбранному фильтру
            if (CurrentUserRole == "master" && CurrentWorkshopId.HasValue)
                query = query.Where(s => s.Equipment.WorkshopId == CurrentWorkshopId.Value);
            else if (workshop_id.HasValue)
                query = query.Where(s => s.Equipment.WorkshopId == workshop_id.Value);

            if (date_from.HasValue) query = query.Where(s => s.PlannedDate >= date_from.Value);
            if (date_to.HasValue) query = query.Where(s => s.PlannedDate <= date_to.Value);

            var items = await query
                .OrderBy(s => s.PlannedDate)
                .Select(s => new
                {
                    s.Id,
                    s.EquipmentId,
                    equipment_name = $"{s.Equipment.EquipmentName} ({s.Equipment.InventoryNumber})",
                    s.MroTypeId,
                    mro_type_name = $"{s.MroType.Code} - {s.MroType.TypeName}",
                    s.PlannedDate,
                    // Автоматическая подмена статуса на "просрочено", если плановая дата прошла
                    status = (s.PlannedDate < today && s.Status == "запланировано") ? "просрочено" : s.Status,
                    is_overdue = s.PlannedDate < today && s.Status != "выполнено" && s.Status != "отменено",
                    is_upcoming = s.PlannedDate >= today && s.PlannedDate <= today.AddDays(3) && s.Status == "запланировано",
                    brigade_name = s.ResponsibleBrigade != null ? s.ResponsibleBrigade.BrigadeName : null
                })
                .ToListAsync();

            return Ok(ApiResponse<object>.Ok(items));
        }

        /// <summary>
        /// Возвращает список предстоящих работ по ТО на ближайшие N дней (по умолчанию 7 дней).
        /// </summary>
        [HttpGet("upcoming")]
        public async Task<IActionResult> GetUpcoming([FromQuery] int days = 7)
        {
            var today = DateTime.Today;
            var limit = today.AddDays(days);

            var items = await db.ScheduleOfPlannedMros
                .Include(s => s.Equipment)
                .Include(s => s.MroType)
                .Where(s => s.PlannedDate >= today && s.PlannedDate <= limit && s.Status != "выполнено" && s.Status != "отменено")
                .OrderBy(s => s.PlannedDate)
                .ToListAsync();

            return Ok(ApiResponse<object>.Ok(items));
        }

        /// <summary>
        /// Возвращает список всех просроченных записей графика ТО.
        /// </summary>
        [HttpGet("overdue")]
        public async Task<IActionResult> GetOverdue()
        {
            var today = DateTime.Today;
            var items = await db.ScheduleOfPlannedMros
                .Include(s => s.Equipment)
                .Include(s => s.MroType)
                .Where(s => s.PlannedDate < today && s.Status != "выполнено" && s.Status != "отменено")
                .OrderBy(s => s.PlannedDate)
                .ToListAsync();

            return Ok(ApiResponse<object>.Ok(items));
        }

        /// <summary>
        /// Добавляет новую плановую запись в график ТО.
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "engineer, master, admin")]
        public async Task<IActionResult> Create([FromBody] CreateScheduleDto dto)
        {
            var entry = new ScheduleOfPlannedMro
            {
                EquipmentId = dto.EquipmentId,
                MroTypeId = dto.MroTypeId,
                PlannedDate = dto.PlannedDate,
                Status = "запланировано",
                ResponsibleBrigadeId = dto.ResponsibleBrigadeId
            };

            db.ScheduleOfPlannedMros.Add(entry);
            await db.SaveChangesAsync();
            return StatusCode(201, ApiResponse<object>.Ok(entry, "Запись в график ТО добавлена"));
        }

        /// <summary>
        /// Формирует заявку на ремонт на основании выбранной записи из графика планового ТО.
        /// </summary>
        [HttpPost("{id:int}/create-order")]
        [Authorize(Roles = "engineer, master, admin")]
        public async Task<IActionResult> CreateOrderFromSchedule(int id)
        {
            var sched = await db.ScheduleOfPlannedMros
                .Include(s => s.Equipment)
                .Include(s => s.MroType)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (sched == null)
                return NotFound(ApiResponse<object>.Fail("Запсиь в графике ТО не найдена", "NOT_FOUND"));

            // Генерация уникального номера заявки формата Z-ГГГГ-0001
            var year = DateTime.Now.Year;
            var countThisYear = await db.WorkOrders.CountAsync(w => w.CreatedAt.Year == year);
            var orderNumber = $"Z-{year}-{(countThisYear + 1):D4}";

            // Расчет времени начала работ (если плановая дата уже в прошлом, ставим текущее время + 5 минут)
            var start = sched.PlannedDate.Date.AddHours(9);
            if (start < DateTime.Now) start = DateTime.Now.AddMinutes(5);

            var wo = new WorkOrder
            {
                OrderNumber = orderNumber,
                EquipmentId = sched.EquipmentId,
                ScheduleId = sched.Id,
                OrderType = "плановая",
                Priority = "средний",
                Status = sched.ResponsibleBrigadeId.HasValue ? "назначена" : "создана",
                Description = $"Плановое обслуживание: {sched.MroType.TypeName} ({sched.MroType.Code})",
                CreatedBy = CurrentUserId,
                BrigadeId = sched.ResponsibleBrigadeId,
                CreatedAt = DateTime.Now,
                PlannedStart = start,
                PlannedEnd = start.AddHours((double)sched.MroType.PlannedDurationHours)
            };

            // Перевод записи графика в статус "назначено" и сохранение заявки
            sched.Status = "назначено";
            db.WorkOrders.Add(wo);
            await db.SaveChangesAsync();

            return StatusCode(201, ApiResponse<object>.Ok(wo, "Плановая заявка сформирована из графика ТО"));
        }
    }
}
