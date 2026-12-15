using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using API.Entities;
using API.Models;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers
{
    /// <summary>
    /// Контроллер справочника видов технического обслуживания и планово-предупредительных ремонтов (ТОиР).
    /// </summary>
    [Authorize]
    [Route("api/mro-types")]
    public class MroTypesController(DbRch2027FdbContext db) : BaseApiController
    {
        /// <summary>
        /// Модель данных для создания и изменения вида ТО.
        /// </summary>
        public record MroTypeDto(string Code, string TypeName, int? PeriodDays, decimal PlannedDurationHours, string? Description);

        /// <summary>
        /// Возвращает список видов ТО (по умолчанию только активные записи).
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] bool onlyActive = true)
        {
            var query = db.MroTypes.AsQueryable();
            if (onlyActive) query = query.Where(m => m.IsActive == 1);

            var items = await query.OrderBy(m => m.Code).ToListAsync();
            return Ok(ApiResponse<object>.Ok(items));
        }

        /// <summary>
        /// Создает новый вид технического обслуживания.
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "engineer, admin")]
        public async Task<IActionResult> Create([FromBody] MroTypeDto dto)
        {
            var item = new MroType
            {
                Code = dto.Code,
                TypeName = dto.TypeName,
                PeriodDays = dto.PeriodDays,
                PlannedDurationHours = dto.PlannedDurationHours,
                Description = dto.Description,
                IsActive = 1
            };

            db.MroTypes.Add(item);
            await db.SaveChangesAsync();
            return StatusCode(201, ApiResponse<object>.Ok(item, "Вид ТО добавлен"));
        }

        /// <summary>
        /// Обновляет параметры существующего вида ТО.
        /// </summary>
        [HttpPut("{id:int}")]
        [Authorize(Roles = "engineer, admin")]
        public async Task<IActionResult> Update(int id, [FromBody] MroTypeDto dto)
        {
            var item = await db.MroTypes.FindAsync(id);
            if (item == null) return NotFound(ApiResponse<object>.Fail("Вид ТО не найден", "NOT_FOUND"));
            
            item.Code = dto.Code;
            item.TypeName = dto.TypeName;
            item.PeriodDays = dto.PeriodDays;
            item.PlannedDurationHours = dto.PlannedDurationHours;
            item.Description = dto.Description;

            await db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok(item, "Вид ТО обновлен"));
        }

        /// <summary>
        /// Переводит вид ТО в архив (деактивирует), если по нему нет активных запланированных работ.
        /// </summary>
        [HttpPatch("{id:int}/deactivate")]
        [Authorize(Roles = "engineer, admin")]
        public async Task<IActionResult> Deactivate(int id)
        {
            var item = await db.MroTypes.FindAsync(id);
            if (item == null) return NotFound(ApiResponse<object>.Fail("Вид ТО не найден", "NOT_FOUND"));

            // Проверка наличия незавершенных работ данного типа в графике ТО
            var hasActiveSchedule = await db.ScheduleOfPlannedMros.AnyAsync(s =>
                s.MroTypeId == id && (s.Status == "запланировано" || s.Status == "назначено" || s.Status == "выполняется"));

            if (hasActiveSchedule)
                return Conflict(ApiResponse<object>.Fail("Невозможно деактивировать вид ТО: существуют активные записи в графике ТО", "ACTIVE_SCHEDULE_EXISTS"));

            item.IsActive = 0;
            await db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok(item, "Вид ТО деактивирован"));
        }
    }
}
