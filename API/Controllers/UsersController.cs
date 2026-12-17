using API.Entities;
using API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers;

/// <summary>
/// Контроллер управления учётными записями пользователей, их ролями и привязкой к цехам.
/// </summary>
[Authorize]
[Route("api/users")]
public class UsersController(DbRch2027FdbContext db) : BaseApiController
{
    public record UpdateUserAccessDto(int RoleId, int? WorkshopId, bool IsActive);

    /// <summary>
    /// Возвращает список всех пользователей системы с их ролями и цехами.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var users = await db.Users
            .Include(u => u.Role)
            .Include(u => u.Workshop)
            .OrderBy(u => u.Id)
            .Select(u => new
            {
                u.Id,
                full_name = $"{u.Surname} {u.FirstName} {u.Patronymic}".Trim(),
                u.Email,
                role_id = u.RoleId,
                role_name = u.Role.RoleName,
                workshop_id = u.WorkshopId,
                workshop_name = u.Workshop != null ? u.Workshop.WorkshopName : "Все цеха",
                is_active = u.IsActive == 1
            })
            .ToListAsync();

        var roles = await db.Roles
            .OrderBy(r => r.Id)
            .Select(r => new { r.Id, r.Code, r.RoleName })
            .ToListAsync();

        var workshops = await db.Workshops
            .OrderBy(w => w.Id)
            .Select(w => new { w.Id, w.WorkshopName })
            .ToListAsync();

        return Ok(ApiResponse<object>.Ok(new { users, roles, workshops }));
    }

    /// <summary>
    /// Изменяет роль, цех или статус активности (блокировку) пользователя в БД.
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "admin,engineer")]
    public async Task<IActionResult> UpdateAccess(int id, [FromBody] UpdateUserAccessDto dto)
    {
        var user = await db.Users.FindAsync(id);
        if (user == null)
            return NotFound(ApiResponse<object>.Fail("Пользователь не найден", "NOT_FOUND"));

        user.RoleId = dto.RoleId;
        user.WorkshopId = dto.WorkshopId;
        user.IsActive = (short)(dto.IsActive ? 1 : 0);

        await db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(new { user.Id }, "Права и статус пользователя обновлены"));
    }
}
